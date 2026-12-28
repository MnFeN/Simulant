using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Mechanics;
using Simulant.Content.U7a.StatusDefs;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Presets
{
    internal enum DarklitSolution
    {
        RopeTHMR, RopeHTMR, RopeHTRM
    }

    internal enum DiagonalSwap
    {
        Main, Anti
    }

    internal enum SideSwap
    {
        Left, Right
    }

    internal enum SomberDanceBait
    {
        MTInvulnerable, STInvulnerable, MTThenST, STThenMT
    }

    internal enum DarklitDebuff
    {
        // 连线、无线各四人，其中各一人带水；按实际人数分布随机自身点名。
        [RandomEnum(ChainWater, Chain, Chain, Chain, ProteanWater, Protean, Protean, Protean)]
        Random,
        ChainWater, Chain, ProteanWater, Protean
    }

    internal enum WingSide
    {
        [RandomEnum(Left, Right)]
        Random,
        Left, Right
    }

    internal enum RopeShape
    {
        Butterfly, Square, Hourglass
    }

    [PhaseSelectionOrder(4.1)]
    internal sealed class P41光与暗的龙诗 : U7aPreset
    {
        public override string Name => "P4-1 光与暗的龙诗";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 27);
        public override PhaseData Phase => Scene.P4;
        public override string Description => null;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(Solution), "攻略解法", DarklitSolution.RopeTHMR,
                (DarklitSolution.RopeTHMR, "国服翻绳（MT ST H1 H2 | D1-4）"),
                (DarklitSolution.RopeHTMR, "日服翻绳（H1 H2 MT ST | D1-4）"),
                (DarklitSolution.RopeHTRM, "美服翻绳（H1 H2 MT ST | D3 D4 D1 D2）")),
            Choice(nameof(HourglassSwap), "沙漏换位", DiagonalSwap.Anti,
                (DiagonalSwap.Main, "主斜向（左上↔右下）"),
                (DiagonalSwap.Anti, "副斜向（右上↔左下）国/日/美服")),
            Choice(nameof(SquareSwap), "方形换位", SideSwap.Left,
                (SideSwap.Left, "左侧（左上↔左下）国服"),
                (SideSwap.Right, "右侧（右上↔右下）美/日")),
            Choice(nameof(TankBait), "死刑跳跃引导", SomberDanceBait.MTInvulnerable,
                (SomberDanceBait.MTInvulnerable, "MT 无敌两次"),
                (SomberDanceBait.STInvulnerable, "ST 无敌两次"),
                (SomberDanceBait.MTThenST, "MT → ST"),
                (SomberDanceBait.STThenMT, "ST → MT")),
            Choice(nameof(Initial), "初始点名", DarklitDebuff.Random,
                (DarklitDebuff.Random, "全随机"),
                (DarklitDebuff.ChainWater, "连线 + 水分摊"),
                (DarklitDebuff.Chain, "连线，无水分摊"),
                (DarklitDebuff.ProteanWater, "无连线 + 水分摊"),
                (DarklitDebuff.Protean, "无连线，无水分摊")),
            Choice(nameof(Wing), "神圣之翼", WingSide.Random,
                (WingSide.Random, "随机"),
                (WingSide.Left, "左侧刀（右侧安全）"),
                (WingSide.Right, "右侧刀（左侧安全）")),
            U7aExerciseOptions.FastOpeningOption()
        };

        public DarklitSolution Solution { get; set; }
        public DiagonalSwap HourglassSwap { get; set; }
        public SideSwap SquareSwap { get; set; }
        public SomberDanceBait TankBait { get; set; }
        public DarklitDebuff Initial { get; set; }
        public WingSide Wing { get; set; }
        public bool FastOpening { get; set; }
        protected override void PrepareBosses() => Scene.PrepareDarklit();
        protected override int HelperCount => 11;
        protected override double OpeningLeadIn => FastOpening ? -3.7 : 0;
        private const int TowerPlayers = 2;
        private readonly int[] _towerStates = { -1, -1 };

        protected override void PrepareExercise() => AssignPositions(Self, Initial, Solution, HourglassSwap,
            SquareSwap, TankBait, Wing, Random);

        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            Solution = options.Read(nameof(Solution), DarklitSolution.RopeTHMR);
            HourglassSwap = options.Read(nameof(HourglassSwap), DiagonalSwap.Anti);
            SquareSwap = options.Read(nameof(SquareSwap), SideSwap.Left);
            TankBait = options.Read(nameof(TankBait), SomberDanceBait.MTInvulnerable);
            PrepareExercise();
        }

        protected override void SetOpeningEnmity()
        {
            Scene.SetCombatTarget(Scene.ShivaP4);
            Scene.EntityManager.SetSecondaryBossEnmity(Scene.OracleP4);
        }

        private void CastOpening()
        {
            Scene.OracleP4.FaceNetwork(0);
            Scene.ShivaP4.FaceNetwork(πf);
            var dark = Actions.光与暗的龙诗_暗;
            var light = Actions.光与暗的龙诗_光;
            if (FastOpening)
            {
                dark = dark.Duration(1);
                light = light.Duration(1);
            }
            Scene.OracleP4.Cast(dark);
            Scene.ShivaP4.Cast(light);
            foreach (var slot in Waters)
                Icon(slot, 62);
            MoveAll(InitialPosition, (2.5, 5.4), 5.8);
        }

        protected override SimTimeline BuildExercise() => BuildMechanic().At(33, Complete, "完成光与暗的龙诗练习");

        internal SimTimeline BuildMechanic()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () => ShowDialogue(6, Scene.ShivaP4), "ShowDialogue 希瓦·米特隆：编织出新的龙诗！");
            timeline.At(0, CastOpening, "光与暗的龙诗双读条");
            timeline.At(5, () =>
            {
                foreach (var slot in Waters)
                    延迟咏唱.ApplyDarkWater(this, Scene.OracleP4, slot, 19.1f, 14.015f, ResolveWater);
            }, "给予两组延迟水分摊");
            timeline.At(5.79, () =>
            {
                for (var i = 0; i < 8; i++)
                    Scene.Party[i].SetStatus(Statuses.过量光.Duration(600), 3, Scene.OracleP4);
                Tethers(110);
                MoveAll(TowerOrBait, (9.9, 14.9), 17.15);
            }, "光之锁连线、换位与双塔");
            timeline.At(7.956, () => ShowDialogue(7, Scene.GaiaPhantom), "ShowDialogue 盖娅的幻影：你看，做成项链不错吧！");
            timeline.At(8.06, () =>
            {
                Scene.PlayMapEffect(0x2A, 2);
                Scene.PlayMapEffect(0x2B, 2);
                Scene.PlayMapEffect(0x2C, 1);
                Scene.PlayMapEffect(0x2D, 1);
                Poll(0.1, RefreshTowerPreview, "更新双人塔人数提示");
            }, "双塔与光之波动场地预兆");
            timeline.At(16.1, () =>
            {
                Scene.PlayMapEffect(0x2A, 8);
                Scene.PlayMapEffect(0x2B, 8);
            }, "双塔场地预兆结束");
            timeline.At(8.13, () => Scene.ShivaP4.Cast(Actions.光之波动_双塔读条), "光之波动读条与双塔预兆");
            timeline.At(12.76, () => Tethers(111), "转为无尽光之束缚");
            timeline.At(12.962, () => ShowDialogue(8, Scene.RynePhantom), "ShowDialogue 琳的幻影：好漂亮！这个配你真的很合适！");
            timeline.At(16.2, ResolveTowers, "南北双人塔判定");
            timeline.At(16.2, 碎灵一击.Build(this, Scene.OracleP4));
            timeline.At(17.04, ResolveProteans, "四近点光之波动判定");
            timeline.At(17.15, () => MoveAll(Spread, 19.15, 20.55, true), "后退分散，避开北侧水晶");
            timeline.At(18.951, () => ShowDialogue(9, Scene.GaiaPhantom), "ShowDialogue 盖娅的幻影：诶？给我戴着吗？这不是你的……");
            timeline.At(19.3, () => Scene.ShivaP4.BeginCastUntargeted(WingAction, new Vector3(WingOrigin, 0), πf), "希瓦神圣之翼半场刀");
            timeline.At(20.55, () =>
            {
                var safeDistance = Scene.Crystal.HitboxRadius + Actions.黑暗狂水_分摊.Row.EffectRange;
                MoveAll(slot => Stack(slot, Scene.Crystal.Pos, safeDistance), (22.3, 23.55), 24.3);
            }, "穿到安全半场，南北四人分摊");
            timeline.At(22.35, () => Scene.OracleP4.Cast(Actions.真夜舞蹈_读条), "真夜舞蹈读条");
            timeline.At(24.2, () => Scene.Run(AvoidGround("神圣之翼", WingAction, WingOrigin, πf, Scene.ShivaP4)), "半场刀判定");
            timeline.At(24.35, () => MoveAll(FirstBait, (26, 27.25), 27.9), "指定坦克引导最远死刑");
            timeline.At(26.3, () =>
            {
                if (NeedsInvulnerability && FirstTank != Self)
                    Scene.Party[FirstTank].UseInvulnerability();
            }, "假坦克开启本职业无敌");
            timeline.At(27.3, () =>
            {
                foreach (var slot in Cycle)
                {
                    Scene.Party[slot].CancelTether();
                    Scene.Party[slot].RemoveStatus(Statuses.光之束缚);
                }
                for (var slot = 0; slot < 8; slot++)
                    Scene.Party[slot].RemoveStatus(Statuses.过量光);
            }, "光之锁解除");
            timeline.At(27.78, () => ResolveDance(false), "真夜舞蹈最远死刑");
            timeline.At(31.02, () => ResolveDance(true), "真夜舞蹈最近死刑");
            return timeline;
        }

        private void ResolveWater(SimActor holder)
        {
            var target = Scene.Party.IndexOf(holder);
            Scene.Run(延迟咏唱.DarkWater(this, Scene.OracleP4, Roles[target] + "的黑暗狂水", target, Group(Quadrants[target])));
        }

        private bool RefreshTowerPreview()
        {
            if (Now >= 16.1)
                return false;
            var snapshot = Scene.Snapshot();
            var area = Actions.侵蚀光.Area;
            for (var tower = 0; tower < 2; tower++)
            {
                var state = snapshot.InArea(area, Tower(tower)).Count == TowerPlayers ? 0x80 : 0x20;
                if (_towerStates[tower] != state)
                {
                    Scene.PlayMapEffect((uint)(0x2A + tower), (ushort)state);
                    _towerStates[tower] = state;
                }
            }
            return true;
        }

        private void Tethers(uint id)
        {
            for (var index = 0; index < 4; index++)
            {
                var actor = Scene.Party[Cycle[index]];
                actor.CancelTether();
                if (id == 111)
                    actor.RemoveStatus(Statuses.光之锁);
                actor.SetStatus(id == 110 ? Statuses.光之锁 : Statuses.光之束缚, source: Scene.OracleP4);
                actor.TetherTo(Scene.Party[Cycle[(index + 1) % 4]], id);
            }
        }

        private void ResolveTowers()
        {
            for (var half = 0; half < 2; half++)
            {
                var expected = Soakers.Skip(half * TowerPlayers).Take(TowerPlayers).ToArray();
                var point = Tower(half);
                Scene.Run(new AreaCheck(half == 0 ? "北侧双人塔" : "南侧双人塔", Actions.侵蚀光, point)
                {
                    RequiredPlayers = TowerPlayers,
                    Rule = members => members.Any(p => !Cycle.Contains(p.Slot)) ? "无连线玩家不应踩塔。" : null,
                    Failed = result => ReportSelfMismatch(result, "双人塔", expected)
                }.FromDummy(Scene));
            }
        }

        private void ResolveProteans()
        {
            foreach (var target in Scene.Snapshot().Nearest(Center, 4))
            {
                var bait = Bait(Roles[target.Slot] + "引导的光之波动", Actions.光之波动_引导, Center, target);
                bait.Rule = _ => Cycle.Contains(target.Slot) ? "连线玩家不应引导光之波动。" : null;
                Scene.Run(bait);
            }
        }

        private void ResolveDance(bool second)
        {
            var snapshot = Scene.Snapshot();
            var target = second ? snapshot.Nearest(Scene.OracleP4.Pos).Value.Slot :
                snapshot.Members.OrderByDescending(p => Vector2.DistanceSquared(p.Position, Scene.OracleP4.Pos)).First().Slot;
            var expected = second ? SecondTank : FirstTank;
            var targetPosition = snapshot.Get(target).Position;
            var landing = JumpLanding(Scene.OracleP4, targetPosition);
            var heading = (float)Scene.OracleP4.Pos.HeadingTo(targetPosition);
            var actor = Scene.Party[target];
            var repeated = second && actor.HasStatus(Statuses.暗属性耐性大幅降低) && !actor.JudgementInvulnerable;
            var action = second ? Actions.真夜舞蹈_最近 : Actions.真夜舞蹈_最远;
            var name = second ? "真夜舞蹈最近死刑" : "真夜舞蹈最远死刑";
            Scene.OracleP4.ActorMove(Scene.OracleP4.Pos3D, heading, 0);
            var check = new AreaCheck(name, action, centerSlot: target)
            {
                MaxPlayers = 1,
                Rule = _ => target != expected ? "未由约定坦克引导跳跃。" :
                    repeated ? "连续承受两次死刑，需要本职业无敌。" : null,
                Failed = result => ReportSelf(result, result.DescribeFailure(name, new[] { expected }, target),
                    target == Self || expected == Self || result.Contains(Self), "自身引导位置或无敌时机不正确")
            }.From(Scene.OracleP4, actor, heading);
            check.Visual += Jump;
            Scene.Run(snapshot, ProtectCrystal(check, target));
            if (!second)
                MoveAll(slot => SecondBait(slot, landing), 30.3, 31.2, true);

            void Jump(CheckResult result)
            {
                // 真夜舞蹈波及队员时，模拟沿用碎灵一击的击退距离和速度。
                SimKnockback.Resolve(Scheduler, result.HitActors, KnockbackEffect.RadialFromRow(targetPosition, SpiritTakerKnockbackRow),
                    movementAt: Scheduler.ElapsedSeconds + 1.05, exclude: actor,
                    beforeMovement: () => Scene.OracleP4.ActorMove(new Vector3(landing, 0), heading, 0), name: "真夜舞蹈落点与击退");
                Scene.Party[target].SetStatus(Statuses.暗属性耐性大幅降低.Duration(10).Delay(0), source: Scene.OracleP4);
            }
        }

        internal int[] Cycle;
        internal int[] Waters;
        // 均按左上、右上、左下、右下排列。
        internal int[] Soakers;
        internal int[] Baiters;
        internal readonly int[] Quadrants = new int[8];
        internal int[] Priority;
        internal int FirstTank;
        internal int SecondTank;
        internal bool NeedsInvulnerability;
        internal bool RightSafe;
        internal RopeShape Shape;
        private int[] _lineup;
        internal ActionDef WingAction => RightSafe ? Actions.神圣之翼_左 : Actions.神圣之翼_右;
        // 半场刀读条包中的技能坐标；希瓦本体始终留在场中。
        internal Vector2 WingOrigin => Center + new Vector2(RightSafe ? -20 : 20, 40);

        internal void AssignPositions(int self, DarklitDebuff initial, DarklitSolution solution, DiagonalSwap diagonal,
            SideSwap side, SomberDanceBait tanks, WingSide wing, Random random)
        {
            initial = initial.ResolveRandom(random);
            var chained = initial == DarklitDebuff.Chain || initial == DarklitDebuff.ChainWater;
            var water = initial == DarklitDebuff.ChainWater || initial == DarklitDebuff.ProteanWater;
            int[] Pick(int start, int count, int take)
            {
                var candidates = Enumerable.Range(start, count).Where(i => i != self).OrderBy(_ => random.Next()).ToList();
                if (chained && self >= start && self < start + count)
                    candidates.Insert(0, self);
                return candidates.Take(take).ToArray();
            }
            // 连线固定一坦、一奶、两名输出；分摊各点一名连线和无连线玩家。
            Cycle = Pick(0, 2, 1).Concat(Pick(2, 2, 1)).Concat(Pick(4, 4, 2)).OrderBy(_ => random.Next()).ToArray();
            var unchained = Enumerable.Range(0, 8).Where(i => !Cycle.Contains(i)).ToArray();
            Waters = new[]
            {
                chained && water ? self : Cycle.Where(i => i != self).OrderBy(_ => random.Next()).First(),
                !chained && water ? self : unchained.Where(i => i != self).OrderBy(_ => random.Next()).First()
            };
            Priority = solution == DarklitSolution.RopeHTMR ? new[] { 2, 3, 0, 1, 4, 5, 6, 7 } :
                solution == DarklitSolution.RopeHTRM ? new[] { 2, 3, 0, 1, 6, 7, 4, 5 } : Enumerable.Range(0, 8).ToArray();
            _lineup = Enumerable.Range(0, 8).OrderBy(i => Priority[i]).ToArray();
            var anchor = Cycle.OrderBy(i => Priority[i]).First();
            var offset = Array.IndexOf(Cycle, anchor);
            var ring = Enumerable.Range(0, 4).Select(i => Cycle[(offset + i) % 4]).ToArray();
            if (Priority[ring[1]] > Priority[ring[3]])
                ring = new[] { ring[0], ring[3], ring[2], ring[1] };
            Shape = Priority[ring[1]] > Priority[ring[2]] ? RopeShape.Butterfly :
                Priority[ring[2]] > Priority[ring[3]] ? RopeShape.Square : RopeShape.Hourglass;
            int[] mapping;
            if (Shape == RopeShape.Butterfly)
                mapping = new[] { 0, 2, 1, 3 };
            else if (Shape == RopeShape.Square)
                mapping = side == SideSwap.Left ? new[] { 3, 1, 0, 2 } : new[] { 0, 2, 3, 1 };
            else
                mapping = diagonal == DiagonalSwap.Main ? new[] { 3, 1, 2, 0 } : new[] { 0, 2, 1, 3 };
            Soakers = mapping.Select(i => ring[i]).ToArray();
            Baiters = _lineup.Where(i => !Cycle.Contains(i)).ToArray();
            var waterQuadrant = Array.IndexOf(Baiters, Waters[1]);
            if ((Array.IndexOf(Soakers, Waters[0]) < 2) == (waterQuadrant < 2))
                (Baiters[waterQuadrant], Baiters[waterQuadrant ^ 2]) = (Baiters[waterQuadrant ^ 2], Baiters[waterQuadrant]);
            for (var i = 0; i < 4; i++)
            {
                Quadrants[Soakers[i]] = i;
                Quadrants[Baiters[i]] = i;
            }
            FirstTank = tanks == SomberDanceBait.STInvulnerable || tanks == SomberDanceBait.STThenMT ? 1 : 0;
            SecondTank = tanks == SomberDanceBait.MTThenST ? 1 : tanks == SomberDanceBait.STThenMT ? 0 : FirstTank;
            NeedsInvulnerability = FirstTank == SecondTank;
            RightSafe = wing.ResolveRandom(random) == WingSide.Left;
        }

        internal int[] Group(int quadrant) => Enumerable.Range(0, 8).Where(i => Quadrants[i] / 2 == quadrant / 2).ToArray();
        internal Vector2 Tower(int northSouth) => Center + new Vector2(0, northSouth == 0 ? -8 : 8);
        internal SimPosition InitialPosition(int slot)
        {
            var index = Array.IndexOf(_lineup, slot);
            return SimPosition.Ellipse(Center + new Vector2((index % 4 - 1.5f) * 2.5f, index < 4 ? -5 : 5), 0.5f);
        }

        internal SimPosition TowerOrBait(int slot)
        {
            var quadrant = Quadrants[slot];
            var signX = quadrant % 2 == 0 ? -1 : 1;
            var signY = quadrant < 2 ? -1 : 1;
            return SimPosition.Ellipse(Center + (Cycle.Contains(slot) ? new Vector2(signX * 2, signY * 10)
                : new Vector2(signX * 4.53154f, signY * 2.11309f)), Cycle.Contains(slot) ? 0.45f : 0.12f);
        }

        internal SimPosition Spread(int slot)
        {
            var q = Quadrants[slot];
            var x = (q % 2 == 0 ? -1 : 1) * (Cycle.Contains(slot) ? 3.4f : 8.2f);
            var y = (q < 2 ? -1 : 1) * (Cycle.Contains(slot) ? q < 2 ? 7.1f : 8.2f : 3.4f);
            return SimPosition.Ellipse(Center + new Vector2(x, y), 0.25f);
        }

        internal SimPosition Stack(int slot, Vector2 crystal, float safeDistance)
        {
            if (Quadrants[slot] >= 2)
                return SimPosition.Ellipse(Center + new Vector2(RightSafe ? 2.5f : -2.5f, 9), 2);

            // 北侧点名者必须比队友更靠场中；跟着队友站位会使分摊波及水晶。
            var targeted = Waters.Contains(slot);
            return SimPosition.AnnularSector(crystal, safeDistance + (targeted ? 1.05f : -1),
                (RightSafe ? 15 : -15).Deg(), targeted ? 0.95f : 1, (targeted ? 5 : 13).Deg());
        }
        internal SimPosition FirstBait(int slot) => SimPosition.Ellipse(Center +
            (slot == FirstTank ? new Vector2(RightSafe ? 15 : -15, 11) : new Vector2(RightSafe ? 2 : -2, 0)), 0.45f);
        internal SimPosition SecondBait(int slot, Vector2 landing) => SimPosition.Ellipse(
            slot == SecondTank ? landing + Vector2.Normalize(Center - landing) * 1.5f : Center, slot == SecondTank ? 0.3f : 1.1f);
    }
}
