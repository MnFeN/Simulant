using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using static Simulant.Utils.Maths.Angles;

namespace Simulant.Content.U7a.Presets
{
    internal enum ApocalypseSolution
    {
        DoubleCN, DoubleHTDH, DoubleNA,
        SingleTHD, SingleReverseD, SingleHTDH, SingleJP, SingleBalanced
    }

    internal enum ApocalypseReference
    {
        FirstFire, GroupSafe, DriverSafe
    }

    internal enum ApocalypseHalf
    {
        NorthToSouthwest, NortheastToWest
    }

    internal enum ApocalypseDebuff
    {
        [RandomEnum(None, ShortWater, MediumWater, LongWater)]
        Random = -1,
        None, ShortWater, MediumWater, LongWater
    }

    [PhaseSelectionOrder(3.2)]
    internal sealed class P32启示 : U7aPreset
    {
        protected override void PrepareBosses(Action<SimActor> ready) => Eden.PrepareOracle(ready);

        public override string Name => "P3-2 启示";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 16);
        public override PhaseData Phase => Scene.P3;
        public override string Description => "从黑暗狂水点名开始，处理三轮四人分摊、碎灵一击、启示地火、八人分散及死刑击退。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            U7aExerciseOptions.Player(),
            new ComboBoxOption<ApocalypseSolution>(nameof(Solution), "分散与分摊的分组及优先级", ApocalypseSolution.SingleReverseD, new Map<ApocalypseSolution>
            {
                [ApocalypseSolution.DoubleCN] = "双分组：H12 > T12 > D1-4（MMW）",
                [ApocalypseSolution.DoubleHTDH] = "双分组：H1 > T12 > D1-4 > H2",
                [ApocalypseSolution.DoubleNA] = "双分组：H21 > T21 > D1-4（美服）",
                [ApocalypseSolution.SingleTHD] = "单分组：T12 > H12 > D1-4",
                [ApocalypseSolution.SingleReverseD] = "单分组：T12 > H12 > D4-1（MMW）",
                [ApocalypseSolution.SingleHTDH] = "单分组：H1 > T12 > D1-4 > H2",
                [ApocalypseSolution.SingleJP] = "单分组：H21 > T21 > D1-4（日服）",
                [ApocalypseSolution.SingleBalanced] = "单分组：自动分配每组双近双远（含头顶标点）"
            }),
            new CheckBoxOption(nameof(SwapMeleeSpread), "地火分散同组近战点位互换", false,
                "交换每组靠外的两个地火分散点，以分组换位后分到的点位为准。\n\n" +
                "地火分散时，同组四个点位的分配在不同攻略中可能有所出入。\n" +
                "如果你认为地火分散时，同组近战两人的点位与你的预期不同，可切换此选项令同组的两人站位互换。\n\n" +
                "注意，单分组攻略换位后存在灵性分配站位的弊端，不属于此选项范畴。比如此选项不会使换到另一组的近战挤走 T 的位置。"),
            new CheckBoxOption(nameof(SwapRangedSpread), "地火分散同组远程点位互换", false,
                "交换每组靠外的两个地火分散点，以分组换位后分到的点位为准，详见前一选项。"),
            new ComboBoxOption<ApocalypseReference>(nameof(HalfReference), "地火分散划分半场的方式", ApocalypseReference.GroupSafe, new Map<ApocalypseReference>
            {
                [ApocalypseReference.FirstFire] = "初始地火基准，然后反向找安全区（美服）",
                [ApocalypseReference.GroupSafe] = "三人安全区基准，即地火逆 45° 的安全区",
                [ApocalypseReference.DriverSafe] = "单人安全区基准，即地火垂直 90° 的安全区"
            }),
            new ComboBoxOption<ApocalypseHalf>(nameof(Half), "半场分界线", ApocalypseHalf.NorthToSouthwest, new Map<ApocalypseHalf>
            {
                [ApocalypseHalf.NorthToSouthwest] = "正北至西南为 MT 组（国/美服）",
                [ApocalypseHalf.NortheastToWest] = "东北至正西为 MT 组（日服）"
            }),
            new ComboBoxOption<BaitTank>(nameof(BaitTank), "死刑跳跃引导", BaitTank.MT,
                new Map<BaitTank> { [BaitTank.MT] = "MT", [BaitTank.ST] = "ST" }),
            new ComboBoxOption<ApocalypseDebuff>(nameof(Initial), "初始点名", ApocalypseDebuff.Random, new Map<ApocalypseDebuff>
            {
                [ApocalypseDebuff.Random] = "随机",
                [ApocalypseDebuff.None] = "无水",
                [ApocalypseDebuff.ShortWater] = "短水",
                [ApocalypseDebuff.MediumWater] = "中水",
                [ApocalypseDebuff.LongWater] = "长水"
            }),
            new CheckBoxOption(nameof(EqualGroups), "等概率分组代替等概率点名", true,
                "对于优先级靠近两侧的职能，等概率点名的真随机会导致很难练到换位的情况，故此推荐等概率分组的伪随机点名以便练习。\n\n" +
                "开启此选项后，会调整全队点名的生成算法，使玩家当前所选职能被分到两组的概率相等。\n\n" +
                "此选项对于优先级最高、最低的玩家无效。"),
            U7aExerciseOptions.Direction(nameof(StartDirection), "地火起始方向"),
            U7aExerciseOptions.Turn("地火旋转")
        };

        [SimOption] public ApocalypseSolution Solution { get; set; }
        [SimOption] public bool SwapMeleeSpread { get; set; }
        [SimOption] public bool SwapRangedSpread { get; set; }
        [SimOption] public ApocalypseReference HalfReference { get; set; }
        [SimOption] public ApocalypseHalf Half { get; set; }
        [SimOption] public BaitTank BaitTank { get; set; }
        [SimOption] public ApocalypseDebuff Initial { get; set; }
        [SimOption] public bool EqualGroups { get; set; }
        [SimOption] public ExerciseDirection StartDirection { get; set; }
        [SimOption] public ExerciseTurn Rotation { get; set; }
        private readonly List<EventObject> _lights = new List<EventObject>();
        private Vector2 _dance;
        private float _danceHeading;

        protected override void PrepareExercise() => AssignPositions(Self, Initial, Solution, HalfReference, Half,
            StartDirection, Rotation, Random, GameDataService.Instance.GetSheet<Lumina.Excel.Sheets.Action>().GetRow(40289).EffectRange,
            BaitTank, SwapMeleeSpread, SwapRangedSpread, EqualGroups);

        protected override SimPosition InitialPartyPosition(int slot)
            => IsSingleGroup ? Preposition(slot) : base.InitialPartyPosition(slot);

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () =>
            {
                for (var i = 0; i < 8; i++)
                    if (Orders[i] != 0)
                        Icon(i, 62);
                Eden.Oracle.Cast(ActionId.黑暗狂水_读条, executeOnFinish: false);
                if (IsSingleGroup)
                    MoveAll(slot => Eden.Party[slot].Pos, 13.9, 15.65);
                else
                    MoveAll(InitialStack, 13.9, 15.65);
            }, "黑暗狂水读条并显示分摊标记");
            timeline.At(4.88, () => Eden.Oracle.ExecuteActionEffect(ActionId.黑暗狂水_读条, Eden.Oracle), "黑暗狂水读条结束演出");
            timeline.At(4.98, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    if (Orders[slot] != 0)
                        TargetEffect(slot, ActionId.黑暗狂水_点名, slot);
            }, "延迟水点名演出");
            timeline.At(5.54, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    if (GroupMarkers[slot] is MarkerType marker)
                        MarkPartyMember(slot, marker);

                for (var i = 0; i < 8; i++)
                    if (Orders[i] != 0)
                    {
                        var round = Orders[i];
                        var (waterSeconds, markerSeconds) = round == 1 ? (10, 5) : round == 2 ? (29, 23) : (38, 33);
                        ApplyDelayedDarkWater(i, waterSeconds, markerSeconds);
                    }
                if (IsSingleGroup)
                    for (var slot = 0; slot < 8; slot++)
                        if (PositionOwners[slot] != slot)
                            Move(slot, InitialStack(slot), 13.9, 15.65);
            }, "赋予三组延迟水分摊");
            var waterMarks = new[] { 10.52, 28.52, 38.55 };
            timeline.AtEach(Enumerable.Range(0, waterMarks.Length), round => waterMarks[round], round =>
            {
                for (var group = 0; group < 2; group++)
                    ShowDarkWaterStackMarker(Target(round, group));
            }, _ => "延迟水分摊标记");
            timeline.At(8.05, () => Eden.Oracle.Cast(ActionId.启示_读条, target: Eden.Oracle), "启示读条");
            timeline.At(8.42, SpawnLights, "生成启示地火光点");
            timeline.At(12.77, () => Map(0x29, 0x20), "启示场地魔法阵");
            timeline.At(37.96, () => Map(0x29, 8), "启示地火场地效果结束");
            timeline.At(14.17, () => Eden.Oracle.Cast(ActionId.碎灵一击_读条, executeOnFinish: false), "碎灵一击读条");
            timeline.At(15.56, () => ResolveWater(0), "第一轮四人水分摊");
            timeline.At(15.61, () =>
            {
                var positions = SampleFirstJump(Random);
                MoveAll(slot => positions[slot], 17.32, 18.7, true);
            }, "水分摊后散开躲碎灵一击");
            timeline.At(17.24, () => Eden.Oracle.ExecuteActionEffect(ActionId.碎灵一击_读条, Eden.Oracle), "碎灵一击读条结束演出");
            timeline.At(17.52, () => ResolveSpiritTaker(Eden.Oracle), "碎灵一击锁定与跳跃");
            timeline.At(20.34, () =>
            {
                Eden.Oracle.ExecuteActionEffectAt(ActionId.跳跃_暗, new Vector3(Center, 0), (float)Math.PI);
                Eden.Oracle.ActorMove(new Vector3(Center, 0), (float)Math.PI, 0);
                MoveAll(Spread, 25.1, 28.95, true);
            }, "回场并进入启示分散安全区");
            timeline.At(23.7, () =>
            {
                Eden.Oracle.Cast(ActionId.暗炎喷发_读条, executeOnFinish: false);
                for (var i = 0; i < 8; i++)
                    Icon(i, 139);
            }, "暗炎喷发八人分散读条");
            timeline.AtEach(Enumerable.Range(0, ExplosionCount), ExplosionAt,
                wave => Run(Explosions(wave).Select(point => Avoid("启示地火", ActionId.启示_地火, point,
                    severity: MechanicFailureSeverity.Warning))), wave => $"第 {wave + 1} 轮启示地火");
            timeline.At(27.64, () => Eden.Oracle.ExecuteActionEffect(ActionId.暗炎喷发_读条, Eden.Oracle), "暗炎喷发读条结束演出");
            timeline.At(28.69, () => Run(Enumerable.Range(0, 8).Select(i => Spread(Roles[i] + "的暗炎喷发", i))), "八人暗炎喷发判定");
            // 外侧两人先经过前方近战的分散点，再回分摊组，不能斜穿相邻地火的圆边。
            timeline.At(28.74, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    Move(slot, ReturnGate(slot), SpreadIndices[slot] >= 2 ? 30.2 : 29.65, 30.45, true);
            }, "分散后离开地火夹角");
            timeline.At(30.45, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    Move(slot, SecondStack(slot), 33.4, 34.65, true);
            }, "沿安全方向按分摊组回中");
            timeline.At(31.41, () => Eden.Oracle.Cast(ActionId.暗夜舞蹈_读条, executeOnFinish: false), "至黑之舞读条");
            timeline.At(34.53, () => ResolveWater(1), "第二轮四人水分摊");
            timeline.At(34.55, () => Move(TankSlot, TankPosition, 36.35, 37.84, true), "分摊后坦克边出人群边转至 45° 贴边引导");
            timeline.At(36.35, () => Eden.Oracle.ExecuteActionEffect(ActionId.暗夜舞蹈_读条, Eden.Oracle), "至黑之舞读条结束演出");
            timeline.At(36.81, BeginDance, "至黑之舞远点跳跃");
            timeline.At(39.599, Knockback, "至黑之舞击退演出与锁定");
            timeline.At(40.5, () => MoveAll(i => FinalStack(i, _dance), 42.6, 44.2, true, gapClose: true), "击退后近战突进并准备第三轮分摊");
            timeline.At(43.56, () => ResolveWater(2), "第三轮四人水分摊");
            timeline.At(43.65, () => MoveAll(_ => AfterFinalStack(_dance), 45.2, 49.1), "分摊结束后回到 Boss 身后集合");
            timeline.At(43.96, () => Eden.Oracle.Cast(ActionId.脉冲星震波, target: Eden.Oracle), "脉冲星震波读条");
            timeline.At(49.1, Complete, "完成启示练习");
            return timeline;
        }

        private void ResolveWater(int round)
        {
            var mechanics = new List<SimMechanic>();
            for (var group = 0; group < 2; group++)
            {
                var target = Target(round, group);
                mechanics.Add(DarkWaterStack($"第{round + 1}轮{Roles[target]}的黑暗狂水", target, Group(group)));
            }
            var water = new MechanicGroup(mechanics);
            if (round == 2)
                water.Resolved = _ => ClearPartyMarks();
            Run(water);
        }

        private void BeginDance()
        {
            var snapshot = PartySnapshot.Capture(Eden.Party);
            var target = snapshot.Members.OrderByDescending(p => Vector2.DistanceSquared(p.Position, Eden.Oracle.Pos)).First().Slot;
            var targetPosition = snapshot.Get(target).Position;
            _dance = JumpLanding(Eden.Oracle, targetPosition);
            _danceHeading = Heading(targetPosition - Eden.Oracle.Pos);
            var buster = Spread("至黑之舞死刑", target, ActionId.暗夜舞蹈_死刑, false);
            buster.LockedSnapshot = snapshot;
            buster.Check = _ => target != TankSlot ? $"应由 {Roles[TankSlot]} 引导，实际为 {Roles[target]}。" : null;
            buster.Failed = result => Report(result.DescribeBaitFailure("至黑之舞死刑", new[] { TankSlot }, TankSlot, target)
                .WithAttribution(target == Self || TankSlot == Self || result.Participants.Any(p => p.Slot == Self)
                    ? new[] { Self } : Array.Empty<int>()), result);
            buster.Visual = result =>
            {
                Eden.Oracle.ActorMove(Eden.Oracle.Entity.Pos3D, _danceHeading, 0);
                Eden.Oracle.ExecuteActionEffect(ActionId.暗夜舞蹈_死刑, Eden.Party[target], _danceHeading, result.HitActors);
                SimKnockback.Resolve(Scheduler, result.HitActors, KnockbackEffect.RadialFromRow(targetPosition, SpiritTakerKnockbackRow),
                    movementAt: Scheduler.ElapsedSeconds + 1.02, exclude: Eden.Party[target],
                    beforeMovement: () => Eden.Oracle.ActorMove(new Vector3(_dance, 0), _danceHeading, 0),
                    afterMovement: () => ReturnForKnockback(target), name: "至黑之舞落点与死刑击退");
            };
            Run(buster);
            for (var i = 0; i < 8; i++)
                if (i != target)
                    ReturnForKnockback(i);
        }

        private void ReturnForKnockback(int slot)
        {
            var angle = Heading(Center - _dance) + Deg(StackGroups[slot] == 0 ? -15 : 15);
            // 此公式大致可以使 30 度击退时，位于 r_max 的玩家被击退到贴场边。
            var maxRadius = 0.8f * (Vector2.Distance(_dance, Center) - 2);
            Move(slot, SimPosition.AnnularSector(_dance, maxRadius * 0.75f, angle, maxRadius * 0.25f, Deg(5)), 39.15, 40.4, true);
        }

        private void Knockback()
        {
            // 回放：技能包 39.599 秒；录制者 40.350～40.870 秒击退，40.953 秒恢复普通移动。
            SimKnockback.Resolve(Scheduler, Eden.Party, KnockbackEffect.RadialFromRow(_dance, 201),
                movementAt: Origin + 40.35, name: "至黑之舞击退位移开始");
            Eden.Oracle.ActorMove(new Vector3(_dance, 0), _danceHeading, 0);
            Eden.Oracle.ExecuteActionEffectAt(ActionId.暗夜舞蹈_跳跃, new Vector3(_dance, 0), _danceHeading);
        }

        private void SpawnLights()
        {
            for (var i = 0; i < 10; i++)
            {
                var direction = i < 8 ? i : FirstLightDirection + (i == 8 ? 0 : 4);
                var point = i < 8 ? Center + 14 * Direction(Angle(direction)) : Center;
                _lights.Add(Eden.EntityManager.SpawnEObj(new EventObjectSpawnSpec
                {
                    Index = (byte)(20 + i),
                    BaseId = 0x1EB0FF,
                    EventId = 0x800375BF,
                    Pos = new Vector3(point, 0),
                    // 场中光点直接朝起始方向；外围 EObj 按切线朝向播放圆弧动画。
                    Heading = (float)(Angle(direction) - (i < 8 ? Deg(Turn * 90) : 0)),
                    SharedTimelineState = 4,
                    SharedGroupState = (uint)((i < 8 ? 0x42 + Mod(-i, 8) : i == 8 ? 0x40 : 0x41) << 16) | 3,
                    TargetableFlags = 5
                }));
            }
            for (var step = 0; step < LightAnimationCount; step++)
            {
                var beat = step;
                Scheduler.Schedule(Origin + LightAnimationAt(step), () =>
                {
                    if (beat <= 1)
                    {
                        Eden.EntityManager.PlayEObjAnimation(_lights[8], 4, 1);
                        Eden.EntityManager.PlayEObjAnimation(_lights[9], 4, 1);
                    }
                    // 顺逆时针分别使用 0x10/0x20、0x40/0x80 播放及收尾；每拍最多续播三组圆弧。
                    var animation = (ushort)(Turn > 0 ? beat == 4 ? 0x20 : 0x10 : beat == 4 ? 0x80 : 0x40);
                    for (var trail = Math.Max(0, beat - 2); trail <= beat; trail++)
                    {
                        var direction = Mod(FirstLightDirection - Turn * trail, 8);
                        Eden.EntityManager.PlayEObjAnimation(_lights[direction], 4, animation);
                        Eden.EntityManager.PlayEObjAnimation(_lights[(direction + 4) % 8], 4, animation);
                    }
                }, "启示光点步进演出");
            }
        }

        private static readonly int[] BalancedPriority = { 0, 1, 4, 5, 2, 3, 6, 7 };
        private static readonly Lazy<List<int[]>[,,]> BalancedAssignments = new Lazy<List<int[]>[,,]>(CreateBalancedAssignments);
        internal const int LightAnimationCount = 5;
        internal const int ExplosionCount = 6;
        internal static double LightAnimationAt(int step) => 14.816 + 2.003 * step;
        internal static double ExplosionAt(int volley) => 26.013 + 2.006 * volley;
        internal int[] Orders;
        internal readonly int[] StackGroups = new int[8];
        internal readonly int[] SpreadGroups = new int[8];
        internal readonly int[] SpreadIndices = new int[8];
        internal readonly MarkerType?[] GroupMarkers = new MarkerType?[8];
        /// <summary>点名后的站位编号：普通单分组继承换位对象，标点分组改用组内头标顺序。</summary>
        internal readonly int[] PositionOwners = Enumerable.Range(0, 8).ToArray();
        internal int FirstLightDirection;
        internal int Turn;
        internal int ThreeDirection;
        internal int TankSlot;
        internal int TankDirection;
        internal bool IsSingleGroup { get; private set; }
        private readonly Vector2[] _firstJump = new Vector2[8];
        private float _spiritTakerRadius;
        internal int TwoDirection => Mod(ThreeDirection + Turn, 8);

        internal void AssignPositions(int self, ApocalypseDebuff debuff, ApocalypseSolution solution, ApocalypseReference reference, ApocalypseHalf half,
            ExerciseDirection start, ExerciseTurn turn, Random random, float spiritTakerRadius, BaitTank tank = BaitTank.MT,
            bool swapMeleeSpreadPositions = false, bool swapRangedSpreadPositions = false, bool equalGroups = true)
        {
            _spiritTakerRadius = spiritTakerRadius;
            IsSingleGroup = solution > ApocalypseSolution.DoubleNA;
            var initial = (int)debuff.ResolveRandom(random);
            var prio = solution == ApocalypseSolution.DoubleCN ? new[] { 2, 3, 0, 1, 4, 5, 6, 7 } :
                solution == ApocalypseSolution.DoubleHTDH || solution == ApocalypseSolution.SingleHTDH ? new[] { 2, 0, 1, 4, 5, 6, 7, 3 } :
                solution == ApocalypseSolution.DoubleNA || solution == ApocalypseSolution.SingleJP ? new[] { 3, 2, 1, 0, 4, 5, 6, 7 } :
                solution == ApocalypseSolution.SingleReverseD ? new[] { 0, 1, 2, 3, 7, 6, 5, 4 } :
                solution == ApocalypseSolution.SingleBalanced ? BalancedPriority : Enumerable.Range(0, 8).ToArray();
            var rank = Array.IndexOf(prio, self);
            // 两端职能保持原规则，其他职能可先等概率选择自身的组别。
            var balanceSelf = equalGroups && rank > 0 && rank < prio.Length - 1;
            Orders = balanceSelf && solution == ApocalypseSolution.SingleBalanced
                ? DrawBalanced(self, initial, random)
                : AssignmentRandom.Draw(Enumerable.Range(0, 8).Select(i => i / 2).ToArray(), random, self,
                    value => value == initial, balanceSelf ? prio : null);
            var ordered = OrderForGroups(Orders, prio, solution == ApocalypseSolution.SingleBalanced);
            var doubleGroups = !IsSingleGroup;
            // 同点名的两人按优先级分为左、右；单分组只让原侧别不符的人换位。
            for (var i = 0; i < 8; i++)
                StackGroups[ordered[i]] = i % 2;
            if (solution == ApocalypseSolution.SingleBalanced)
            {
                var markers = new[] { MarkerType.Attack1, MarkerType.Attack2, MarkerType.Attack3, MarkerType.Attack4,
                    MarkerType.Bind1, MarkerType.Bind2, MarkerType.Bind3, MarkerType.Square };
                for (var group = 0; group < 2; group++)
                {
                    var members = prio.Where(slot => StackGroups[slot] == group).ToArray();
                    for (var index = 0; index < members.Length; index++)
                    {
                        PositionOwners[members[index]] = group * 4 + index;
                        GroupMarkers[members[index]] = markers[group * 4 + index];
                    }
                }
            }
            else if (!doubleGroups)
                AssignSwaps();
            for (var i = 0; i < 8; i++)
            {
                SpreadGroups[i] = doubleGroups ? i / 4 : StackGroups[i];
                SpreadIndices[i] = PositionOwners[i] % 4;
            }

            // 碎灵一击先按左右分摊组展开，与稍后的地火分散使用不同站位。
            var farHealer = prio.First(i => i == 2 || i == 3);
            var farRanged = StackGroups[7] == 1 ? 7 : 6;
            for (var slot = 0; slot < 8; slot++)
            {
                var side = StackGroups[slot] == 0 ? -1 : 1;
                if (doubleGroups)
                {
                    _firstJump[slot] = slot == 0 ? new Vector2(0, -7.5f) : slot == 1 ? Vector2.Zero :
                        slot == 4 ? new Vector2(side * 7.5f, 0) : slot == 5 ? new Vector2(0, 7.5f) :
                        slot == farHealer ? new Vector2(-13, 0) : slot == farRanged ? new Vector2(13, 0) :
                        new Vector2(side * 7.071068f, slot < 4 ? -7.071068f : 7.071068f);
                }
                else
                {
                    var index = SpreadIndices[slot];
                    // 左组面朝场中时，纵向后退对应 X 负向，横向对应 Y；右组整体旋转 180°。
                    var position = new Vector2(index < 2 ? -4.5f : -13, index % 2 == 0 ? -4.5f : 4.5f);
                    _firstJump[slot] = side < 0 ? position : -position;
                }
            }

            for (var slot = 0; slot < 8; slot++)
                if (SpreadIndices[slot] < 2 ? swapMeleeSpreadPositions : swapRangedSpreadPositions)
                    SpreadIndices[slot] ^= 1;

            FirstLightDirection = (int)start.ResolveRandom(random);
            Turn = turn.ResolveRandom(random) == ExerciseTurn.Clockwise ? 1 : -1;
            var d = FirstLightDirection;
            ThreeDirection = half == ApocalypseHalf.NorthToSouthwest
                ? reference == ApocalypseReference.FirstFire
                    ? Mod(d, 4) + Turn : reference == ApocalypseReference.GroupSafe
                        ? Mod(d + Turn, 4) : Mod(d + 2, 4) - Turn
                : reference == ApocalypseReference.FirstFire
                    ? Mod(d + 1, 4) - 1 + Turn : reference == ApocalypseReference.GroupSafe
                        ? Mod(d + 1 + Turn, 4) - 1 : Mod(d + 3, 4) - 1 - Turn;
            ThreeDirection = Mod(ThreeDirection, 8);
            TankSlot = (int)tank;
            TankDirection = Mod(TwoDirection + StackGroups[TankSlot] * 4, 8);
        }

        private static int[] DrawBalanced(int self, int initial, Random random)
        {
            var group = random.Next(2);
            var candidates = BalancedAssignments.Value[self, initial, group];
            return candidates[random.Next(candidates.Count)].ToArray();
        }

        private static List<int[]>[,,] CreateBalancedAssignments()
        {
            // 自动双近双远还取决于其他点名组合；只枚举一次全部 2520 种合法点名，再按自身点名和组别直接抽取。
            var assignments = new List<int[]>[8, 4, 2];
            for (var self = 0; self < 8; self++)
                for (var kind = 0; kind < 4; kind++)
                    for (var group = 0; group < 2; group++)
                        assignments[self, kind, group] = new List<int[]>();
            var orders = new int[8];
            var remaining = new[] { 2, 2, 2, 2 };
            Add(0);
            return assignments;

            void Add(int slot)
            {
                if (slot == orders.Length)
                {
                    var candidate = orders.ToArray();
                    var ordered = OrderForGroups(candidate, BalancedPriority, true);
                    for (var index = 0; index < ordered.Length; index++)
                        assignments[ordered[index], candidate[ordered[index]], index % 2].Add(candidate);
                    return;
                }
                for (var kind = 0; kind < remaining.Length; kind++)
                    if (remaining[kind] > 0)
                    {
                        orders[slot] = kind;
                        remaining[kind]--;
                        Add(slot + 1);
                        remaining[kind]++;
                    }
            }
        }

        private static int[] OrderForGroups(int[] orders, int[] priority, bool balanced)
        {
            var ordered = priority.OrderBy(slot => orders[slot]).ToArray();
            if (!balanced)
                return ordered;

            var mixed = Enumerable.Range(0, 4).Where(i => Near(ordered[i * 2]) != Near(ordered[i * 2 + 1])).ToArray();
            for (var i = mixed.Length / 2; i < mixed.Length; i++)
            {
                var offset = mixed[i] * 2;
                (ordered[offset + 1], ordered[offset]) = (ordered[offset], ordered[offset + 1]);
            }
            if (Array.IndexOf(ordered, 0) % 2 != 0)
                for (var i = 0; i < 8; i += 2)
                {
                    (ordered[i + 1], ordered[i]) = (ordered[i], ordered[i + 1]);
                }
            return ordered;
        }

        private void AssignSwaps()
        {
            // 站位顺序固定为 T12 H12、D1234，与点名分组优先级无关；按序填对侧空位，未换组者保持原位。
            var left = Enumerable.Range(0, 4).Where(slot => StackGroups[slot] == 1).ToArray();
            var right = Enumerable.Range(4, 4).Where(slot => StackGroups[slot] == 0).ToArray();
            for (var i = 0; i < left.Length; i++)
            {
                PositionOwners[left[i]] = right[i];
                PositionOwners[right[i]] = left[i];
            }
        }

        private static bool Near(int slot) => slot < 2 || slot == 4 || slot == 5;
        internal static int Mod(int value, int divisor) => (value % divisor + divisor) % divisor;
        internal static double Angle(int direction) => Math.PI + Deg(direction * 45);
        internal int Target(int round, int group) => Enumerable.Range(0, 8).Single(i => Orders[i] == round + 1 && StackGroups[i] == group);
        internal int[] Group(int group) => Enumerable.Range(0, 8).Where(i => StackGroups[i] == group).ToArray();
        internal SimPosition Preposition(int slot) => PrepositionFor(slot);

        private static SimPosition PrepositionFor(int owner)
        {
            var diagonal = (float)(1.5 / Math.Sqrt(2));
            var index = owner % 4;
            var position = new Vector2(-8 + (index < 2 ? diagonal : -diagonal), index % 2 == 0 ? -diagonal : diagonal);
            return SimPosition.Ellipse(Center + (owner < 4 ? position : -position), 1);
        }

        internal SimPosition InitialStack(int slot)
        {
            if (IsSingleGroup)
                return PrepositionFor(PositionOwners[slot]);
            var center = Center + new Vector2(StackGroups[slot] == 0 ? -8 : 8, 0);
            var towardSpread = Vector2.Normalize(FirstJump(slot).Midpoint() - center);
            return SimPosition.Ellipse(center + 1.5f * towardSpread, 0.5f);
        }

        internal SimPosition FirstJump(int slot) => SimPosition.Ellipse(Center + _firstJump[slot], IsSingleGroup ? 1 : 0.1f);

        internal Vector2[] SampleFirstJump(Random random)
        {
            var positions = new Vector2[8];
            var minimum = _spiritTakerRadius + 0.1f;
            // 保留各点指定的容差，避免随机落点使假队员互相波及。
            for (var attempt = 0; attempt < 32; attempt++)
            {
                for (var slot = 0; slot < 8; slot++)
                    positions[slot] = FirstJump(slot).Sample(random);
                if (Enumerable.Range(0, 8).All(slot => Enumerable.Range(0, slot)
                    .All(other => Vector2.DistanceSquared(positions[slot], positions[other]) > minimum * minimum)))
                    return positions;
            }
            return Enumerable.Range(0, 8).Select(slot => FirstJump(slot).Midpoint()).ToArray();
        }

        internal SimPosition Spread(int slot)
        {
            var angle = Angle(ThreeDirection + SpreadGroups[slot] * 4);
            var n = Direction(angle);
            var t = Direction(angle + Deg(90));
            var index = SpreadIndices[slot];
            var position = index == 0 ? Center + 10.25f * n : index == 1 ? Center + 10.25f * Direction(angle + Deg(Turn * 45))
                : Center + 17.5f * n + (index == 2 ? -3.5f : 3.5f) * t;
            return SimPosition.Ellipse(position, 0.25f);
        }

        internal SimPosition ReturnGate(int slot)
        {
            var direction = (SpreadIndices[slot] == 1 ? TwoDirection : ThreeDirection) + SpreadGroups[slot] * 4;
            return SimPosition.Ellipse(Center + (SpreadIndices[slot] < 2 ? 4.5f : 10.25f) * Direction(Angle(direction)), 0.1f);
        }

        internal SimPosition SecondStack(int slot)
        {
            // 从人群方向朝单人方向为正；人群 -5°～30°，引导 T 固定 30°，判定后再边出去边修正至 45°。
            var angle = Angle(ThreeDirection + StackGroups[slot] * 4);
            return SimPosition.AnnularSector(Center, 4.4f, angle + Deg(Turn * (slot == TankSlot ? 30 : 12.5)),
                0.4f, Deg(slot == TankSlot ? 0 : 17.5));
        }

        internal Vector2 TankPosition => Center + 18 * Direction(Angle(TankDirection));
        private static double OutwardHeading(Vector2 landing) => Math.Atan2(landing.X - Center.X, landing.Y - Center.Y);
        internal SimPosition FinalStack(int slot, Vector2 landing)
            => SimPosition.AnnularSector(landing, Near(slot) ? 12 : 14,
                OutwardHeading(landing) + Math.PI + Deg(StackGroups[slot] == 0 ? -25 : 25),
                1, Deg(8));

        internal SimPosition AfterFinalStack(Vector2 landing)
            => SimPosition.Ellipse(landing + 7 * Direction(OutwardHeading(landing) + Math.PI), 3);

        internal Vector2[] Explosions(int volley)
        {
            var result = new List<Vector2>();
            for (var step = volley; step >= volley - 2; step--)
            {
                if (step < -1)
                    continue;
                var position = step == -1 ? Center : Center + 14 * Direction(Angle(FirstLightDirection - Turn * step));
                result.Add(position);
                result.Add(2 * Center - position);
            }
            return result.ToArray();
        }
    }
}
