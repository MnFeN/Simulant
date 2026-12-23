using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.StatusDefs;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U7b.Presets.TowerColor;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(5.3)]
    internal sealed class P53三星 : U7bPreset
    {
        public override string Name => "P5-3 三星（三色塔）";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 23);
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(Assignment), "自身点名", TowerAssignment.Random,
                (TowerAssignment.Random, "随机"),
                (TowerAssignment.Marked, "有点名"),
                (TowerAssignment.Idle, "无点名")),
            Choice(nameof(TowerOrder), "火易伤组首轮找塔方式", TowerRotation.Clockwise,
                (TowerRotation.Clockwise, "去火塔顺时针方向"),
                (TowerRotation.Counterclockwise, "去火塔逆时针方向"),
                (TowerRotation.火雷冰, "固定找雷"),
                (TowerRotation.火冰雷, "固定找冰")),
            Choice(nameof(IdleClockwise), "闲人组踩同色双塔中哪一个", true,
                (true, "偏顺时针／面向场外偏右"),
                (false, "偏逆时针／面向场外偏左"))
        };

        public TowerAssignment Assignment { get; set; }
        public TowerRotation TowerOrder { get; set; }
        public bool IdleClockwise { get; set; } = true;

        protected override int HelperCount => 6;

        protected override SimTimeline BuildExercise()
        {
            var timeline = Build(this, Assignment, TowerOrder, IdleClockwise);
            timeline.At(29, Complete, "三星结束");
            return timeline;
        }

        private static readonly Dictionary<TowerColor, (string Name, uint BaseId, ActionDef Hit, ActionDef Miss, StatusDef Status)> Elements =
            new Dictionary<TowerColor, (string Name, uint BaseId, ActionDef Hit, ActionDef Miss, StatusDef Status)>
            {
                [火] = ("火塔", 2015294, Actions.爆炎, Actions.三星_漏火塔, Statuses.火属性耐性大幅降低),
                [雷] = ("雷塔", 2015296, Actions.暴雷, Actions.三星_漏雷塔, Statuses.雷属性耐性大幅降低),
                [冰] = ("冰塔", 2015295, Actions.冰封, Actions.三星_漏冰塔, Statuses.冰属性耐性大幅降低)
            };

        private static readonly double[] TowerTimes = { 7.97, 14.00, 20.03, 26.06 };

        internal static SimTimeline Build(U7bPreset preset, TowerAssignment assignment, TowerRotation order, bool idleClockwise)
        {
            var random = preset.Random;
            // 正北逆时针每个塔的类型: [火,火,火,冰,冰,冰,雷,雷,雷]
            var colorByDirN9 = ShuffleColorsByDirN9(random);
            // 每轮双塔的类型: [火,雷,冰]
            var doubleColors = random.Shuffled(火, 雷, 冰);
            // 抽选结果: [[火1, 雷1, 冰1, 额外1], [火2, 雷2, 冰2, 额外2], [火3, 雷3, 冰3, 额外3]]
            var rounds = ShuffleTowerRounds(random, colorByDirN9, doubleColors);

            var statusBySlot = DrawStatuses(random, preset.Self, assignment);
            var fireDebuffTowers = FireDebuffTowers(colorByDirN9, order);

            var scene = preset.Scene;
            var towers = new EventObject[9];
            var timeline = new SimTimeline();
            timeline.At(0, () =>
            {
                // 两次灾祟之间也保持位置和朝向，完整阶段到连续究极起读时恢复追仇。
                scene.Kefka.FollowTopEnmity = EnmityFollowMode.Disabled;
                scene.Kefka.Cast(Actions.三星_读条)
                    .OnHit(_ => ShowTowers(scene, towers, colorByDirN9, statusBySlot));
            }, "三星读条");
            for (var round = 0; round < rounds.Length; round++)
            {
                var dirN9BySlot = AssignTowers(rounds[round], doubleColors[round], statusBySlot, fireDebuffTowers[round], idleClockwise);
                AddRound(timeline, preset, towers, colorByDirN9, round, dirN9BySlot);
            }
            timeline.At(27.1, () => RemoveTowers(scene, towers), "移除三星塔与练习用元素易伤");
            return timeline;
        }

        internal static TowerColor[] ShuffleColorsByDirN9(Random random) =>
            random.Shuffled(火, 雷, 冰).SelectMany(color => Enumerable.Repeat(color, 3)).ToArray();

        internal static int[][] ShuffleTowerRounds(Random random, TowerColor[] colorByDirN9, TowerColor[] doubleColors)
        {
            // 每轮依次存放火、雷、冰和同色双塔中多出的一座。
            var rounds = new[] { new int[4], new int[4], new int[4] };
            for (var firstDirN9 = 0; firstDirN9 < colorByDirN9.Length; firstDirN9 += 3)
            {
                var color = colorByDirN9[firstDirN9];
                var prevDirN9s = Array.Empty<int>();
                for (var round = 0; round < rounds.Length; round++)
                {
                    // 本轮本颜色抽取数量
                    var count = doubleColors[round] == color ? 2 : 1;
                    // 随机抽取上一轮未抽取过的塔
                    var activeDirN9s = DrawTowers(random, firstDirN9, count, prevDirN9s);
                    rounds[round][(int)color] = activeDirN9s[0];
                    if (count == 2)
                        rounds[round][3] = activeDirN9s[1];
                    prevDirN9s = activeDirN9s;
                }
            }
            return rounds;
        }

        /// <summary>
        /// 本轮从该颜色 [first, first+1, first+2] 三座塔中随机抽取 count 个不包含于 prevDirN9s 的塔。
        /// firstDirN9 为 0/3/6。
        /// </summary>
        private static int[] DrawTowers(Random random, int firstDirN9, int count, params int[] prevDirN9s)
        {
            var available = Enumerable.Range(firstDirN9, 3).Except(prevDirN9s).ToArray();
            AssignmentRandom.Shuffle(available, random);
            return available.Take(count).ToArray();
        }

        private static TowerColor?[] DrawStatuses(Random random, int self, TowerAssignment assignment) =>
            AssignmentRandom.Draw(
                new TowerColor?[] { 火, 火, 雷, 雷, 冰, 冰, null, null },
                random,
                self,
                status => status.HasValue == (assignment == TowerAssignment.Marked));

        internal static int[] AssignTowers(int[] activeDirsN9, TowerColor doubleColor, TowerColor?[] statusBySlot,
            TowerColor fireTarget, bool idleClockwise)
        {
            // 同色塔按逆时针连续排列，偏顺时针的塔编号较小。
            var dirN9ByColor = activeDirsN9.Take(3).ToArray();
            var idleDirN9 = activeDirsN9[3];
            var markedDirN9 = dirN9ByColor[(int)doubleColor];
            if (idleClockwise ? idleDirN9 > markedDirN9 : idleDirN9 < markedDirN9)
                (idleDirN9, dirN9ByColor[(int)doubleColor]) = (markedDirN9, idleDirN9);

            // 火、雷、冰依次编号为 0、1、2，火组的目标色就是各组相对初始易伤色的偏移量。
            var shift = (int)fireTarget;
            return statusBySlot.Select(status =>
                status is TowerColor color ? dirN9ByColor[((int)color + shift) % 3] : idleDirN9).ToArray();
        }

        /// <summary>
        /// 火易伤组三轮踩塔顺序，根据攻略配置决定。
        /// </summary>
        internal static TowerColor[] FireDebuffTowers(TowerColor[] colorByDirN9, TowerRotation order)
        {
            if (order == TowerRotation.火雷冰)
                return new[] { 雷, 冰, 火 };
            if (order == TowerRotation.火冰雷)
                return new[] { 冰, 雷, 火 };

            var fireDirN9 = Array.IndexOf(colorByDirN9, 火);
            var step = order == TowerRotation.Clockwise ? -3 : 3;
            return new[] { colorByDirN9[Mod(fireDirN9 + step, 9)], colorByDirN9[Mod(fireDirN9 - step, 9)], 火 };
        }

        private static Vector2 TowerPosition(int dirN9) => Center + PolarDir(10, dirN9, -9);

        internal static SimPosition TowerArea(int dirN9, bool isRing, bool isTank)
        {
            // 塔心距场中 10 米，塔半径 3 米。T 最远取 10.4 米避免拉动 Boss。
            var heading = dirN9.DirToRad(-9);
            // 月环和钢铁分别在 10 米分界线内外留出 0.2 米。
            if (isRing)
                return SimPosition.AnnularSector(Center, 8.9f, heading, 0.9f, 12.Deg());
            return isTank ? SimPosition.AnnularSector(Center, 10.3f, heading, 0.1f, 15.Deg())
                : SimPosition.AnnularSector(Center, 11.1f, heading, 0.9f, 10.Deg());
        }

        private static void ShowTowers(Scene scene, EventObject[] towers, TowerColor[] colorByDirN9, TowerColor?[] statusBySlot)
        {
            for (var dirN9 = 0; dirN9 < towers.Length; dirN9++)
            {
                var position = TowerPosition(dirN9);
                towers[dirN9] = scene.SpawnEObj(new EventObjectSpawnSpec
                {
                    Index = (byte)dirN9,
                    BaseId = Elements[colorByDirN9[dirN9]].BaseId,
                    Pos = new Vector3(position, 0),
                    Heading = (float)position.HeadingTo(Center),
                    SharedTimelineState = 2
                });
            }

            foreach (var slot in AllSlots)
                if (statusBySlot[slot] is TowerColor color)
                    scene.Party[slot].SetStatus(Elements[color].Status, source: scene.Kefka);
        }

        private static void AddRound(SimTimeline timeline, U7bPreset preset, EventObject[] towers, TowerColor[] colorByDirN9,
            int round, int[] dirN9BySlot)
        {
            var scene = preset.Scene;
            var hitAt = TowerTimes[round + 1];
            // 第二轮没有钢铁月环，按月环站内侧。
            var isRing = round == 1 || preset.Random.Next(2) == 0;
            var groups = AllSlots.GroupBy(slot => dirN9BySlot[slot]).OrderBy(group => group.Key).ToArray();
            timeline.At(TowerTimes[round], LightTowers, $"第 {round + 1} 轮三色塔发光");

            if (round != 1)
                Add二选一的灾祟(timeline, preset, hitAt, isRing);

            timeline.At(hitAt - 4.35, MoveToTowers, $"第 {round + 1} 轮走向分配塔");
            timeline.At(hitAt, ResolveTowers, $"第 {round + 1} 轮三星踩塔");

            void LightTowers()
            {
                foreach (var group in groups)
                    scene.PlayEObjAnimation(towers[group.Key], sharedTimelineState: 0x10, bitMask: 0x20);
            }

            void MoveToTowers()
            {
                preset.MoveAll(slot => TowerArea(dirN9BySlot[slot], isRing, slot < 2), hitAt - 0.24, hitAt + 0.35);
            }

            void ResolveTowers()
            {
                // 本轮熄灭与下一轮发光同刻，按入队顺序先熄后亮。
                foreach (var group in groups)
                {
                    scene.PlayEObjAnimation(towers[group.Key], sharedTimelineState: 1, bitMask: 0x40);
                    scene.Run(CreateTowerCheck(preset, round, colorByDirN9, group));
                }
            }
        }

        private static void Add二选一的灾祟(SimTimeline timeline, U7bPreset preset, double hitAt, bool isRing)
        {
            var scene = preset.Scene;
            var cast = isRing ? Actions.二选一的灾祟_龙卷读条 : Actions.二选一的灾祟_地震读条;
            var action = isRing ? Actions.龙卷 : Actions.地震;
            var name = isRing ? "龙卷（月环）" : "地震（钢铁）";
            timeline.At(hitAt - 4.91, () => scene.Kefka.Cast(cast), "二选一的灾祟读条");
            timeline.At(hitAt + 0.18, () => scene.Run(preset.Avoid(name, action, Center, πf)), isRing ? "龙卷结算" : "地震结算");
        }

        private static AreaCheck CreateTowerCheck(U7bPreset preset, int round, TowerColor[] colorByDirN9, IGrouping<int, int> group)
        {
            var dirN9 = group.Key;
            var element = Elements[colorByDirN9[dirN9]];
            var name = $"三星第 {round + 1} 轮／{element.Name}";
            var position = TowerPosition(dirN9);
            return new AreaCheck(name, element.Hit, position)
            {
                Visual = PlayTower
            }.RequireSlots(group.ToArray()).ReportTo(preset);

            void PlayTower(CheckResult result)
            {
                var actor = preset.Scene.NextDummy(position);
                if (result.Participants.Count == 0)
                    actor.Execute(element.Miss, snapshot: result.Snapshot);
                else
                    actor.Execute(element.Hit, result: result);
                // 各施法者的易伤独立计时，踩塔时保留其他来源的同名易伤。
                foreach (var member in result.Participants)
                    member.Actor.SetStatus(element.Status, source: actor);
            }
        }

        private static void RemoveTowers(Scene scene, EventObject[] towers)
        {
            foreach (var tower in towers)
                scene.RemoveEObj(tower);
            foreach (var actor in scene.Party)
                foreach (var element in Elements.Values)
                    actor.RemoveStatus(element.Status);
        }
    }

    internal enum TowerColor { 火, 雷, 冰 }

    internal enum TowerAssignment
    {
        [RandomEnum(Marked, Idle)] // 为了增加练习闲人的概率，按照有无点名取等概率，而非按照每种点名等概率。
        Random,
        Marked,
        Idle
    }

    internal enum TowerRotation
    {
        Clockwise,
        Counterclockwise,
        火雷冰,
        火冰雷
    }
}
