using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Mechanics;
using Simulant.Content.U7a.StatusDefs;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game.FFCS.Client.Game.UI;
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
        protected override void PrepareBosses() => Scene.PrepareOracle();

        public override string Name => "P3-2 启示";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 16);
        public override PhaseData Phase => Scene.P3;
        public override string Description => "从黑暗狂水点名开始，至最后的击退分摊。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(Solution), "分散与分摊的分组及优先级", ApocalypseSolution.SingleReverseD,
                (ApocalypseSolution.DoubleCN, "双分组：H12 > T12 > D1-4（MMW）"),
                (ApocalypseSolution.DoubleHTDH, "双分组：H1 > T12 > D1-4 > H2"),
                (ApocalypseSolution.DoubleNA, "双分组：H21 > T21 > D1-4（美服）"),
                (ApocalypseSolution.SingleTHD, "单分组：T12 > H12 > D1-4"),
                (ApocalypseSolution.SingleReverseD, "单分组：T12 > H12 > D4-1（MMW）"),
                (ApocalypseSolution.SingleHTDH, "单分组：H1 > T12 > D1-4 > H2"),
                (ApocalypseSolution.SingleJP, "单分组：H21 > T21 > D1-4（日服）"),
                (ApocalypseSolution.SingleBalanced, "单分组：自动分配每组双近双远（含头顶标点）")),
            new CheckBoxOption(nameof(SwapMeleeSpread), "地火分散同组近战点位互换", false,
                "交换每组靠外的两个地火分散点，以分组换位后分到的点位为准。\n\n" +
                "地火分散时，同组四个点位的分配在不同攻略中可能有所出入。\n" +
                "如果你认为地火分散时，同组近战两人的点位与你的预期不同，可切换此选项令同组的两人站位互换。\n\n" +
                "注意，单分组攻略换位后存在灵性分配站位的弊端，不属于此选项范畴。比如此选项不会使换到另一组的近战挤走 T 的位置。"),
            new CheckBoxOption(nameof(SwapRangedSpread), "地火分散同组远程点位互换", false,
                "交换每组靠外的两个地火分散点，以分组换位后分到的点位为准，详见前一选项。"),
            Choice(nameof(HalfReference), "地火分散划分半场的方式", ApocalypseReference.GroupSafe,
                (ApocalypseReference.FirstFire, "初始地火基准，然后反向找安全区（美服）"),
                (ApocalypseReference.GroupSafe, "三人安全区基准，即地火逆 45° 的安全区"),
                (ApocalypseReference.DriverSafe, "单人安全区基准，即地火垂直 90° 的安全区")),
            Choice(nameof(Half), "半场分界线", ApocalypseHalf.NorthToSouthwest,
                (ApocalypseHalf.NorthToSouthwest, "正北至西南为 MT 组（国/美服）"),
                (ApocalypseHalf.NortheastToWest, "东北至正西为 MT 组（日服）")),
            RoleOption(nameof(BaitTank), "死刑跳跃引导", Role8.MT, Role8.ST),
            Choice(nameof(Initial), "初始点名", ApocalypseDebuff.Random,
                (ApocalypseDebuff.Random, "随机"),
                (ApocalypseDebuff.None, "无水"),
                (ApocalypseDebuff.ShortWater, "短水"),
                (ApocalypseDebuff.MediumWater, "中水"),
                (ApocalypseDebuff.LongWater, "长水")),
            new CheckBoxOption(nameof(EqualGroups), "等概率分组代替等概率点名", true,
                "对于优先级靠近两侧的职能，等概率点名的真随机会导致很难练到换位的情况，故此推荐等概率分组的伪随机点名以便练习。\n\n" +
                "开启此选项后，会调整全队点名的生成算法，使玩家当前所选职能被分到两组的概率相等。\n\n" +
                "此选项对于优先级最高、最低的玩家无效。"),
            U7aExerciseOptions.Direction(nameof(StartDirection), "地火起始方向"),
            U7aExerciseOptions.Turn(nameof(Rotation), "地火旋转")
        };

        public ApocalypseSolution Solution { get; set; }
        public bool SwapMeleeSpread { get; set; }
        public bool SwapRangedSpread { get; set; }
        public ApocalypseReference HalfReference { get; set; }
        public ApocalypseHalf Half { get; set; }
        public Role8 BaitTank { get; set; } = Role8.MT;
        public ApocalypseDebuff Initial { get; set; }
        public bool EqualGroups { get; set; }
        public ExerciseDirection StartDirection { get; set; }
        public ExerciseTurn Rotation { get; set; }
        private Vector2 _dance;
        private float _danceHeading;

        // 第二轮六个地火落点结算后 0.671 秒紧接八人分散，分别使用独立的技能假人。
        protected override int HelperCount => 14;

        protected override void PrepareExercise() => AssignPositions(Self, Initial, Solution, HalfReference, Half,
            StartDirection, Rotation, Random, Actions.碎灵一击_结算.Row.EffectRange,
            BaitTank, SwapMeleeSpread, SwapRangedSpread, EqualGroups);

        protected override SimPosition InitialPartyPosition(int slot)
            => IsSingleGroup ? Preposition(slot) : base.InitialPartyPosition(slot);

        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            Solution = options.Read(nameof(Solution), ApocalypseSolution.SingleReverseD);
            SwapMeleeSpread = options.Read(nameof(SwapMeleeSpread), false);
            SwapRangedSpread = options.Read(nameof(SwapRangedSpread), false);
            HalfReference = options.Read(nameof(HalfReference), ApocalypseReference.GroupSafe);
            Half = options.Read(nameof(Half), ApocalypseHalf.NorthToSouthwest);
            BaitTank = options.Read(nameof(BaitTank), Role8.MT);
            Initial = ApocalypseDebuff.Random;
            StartDirection = ExerciseDirection.Random;
            PrepareExercise();
        }

        protected override SimTimeline BuildExercise() => BuildMechanic().At(49.1, Complete, "完成启示练习");

        internal SimTimeline BuildMechanic()
        {
            var timeline = new SimTimeline();
            timeline.At(0, CastWater, "黑暗狂水读条并显示分摊标记");
            timeline.At(5.1, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    if (Orders[slot] != 0)
                    {
                        var member = Scene.Party[slot];
                        Scene.NextDummy(member.Pos).Execute(Actions.黑暗狂水_点名, member);
                    }
            }, "延迟水点名演出");
            timeline.At(5.54, AssignWater, "赋予三组延迟水分摊");
            timeline.At(ApocalypseAt, BuildApocalypse());
            timeline.At(SpiritTakerAt, 碎灵一击.Build(this, Scene.OracleP3));
            timeline.At(15.61, () =>
            {
                var positions = SampleFirstJump(MovementRandom);
                MoveAll(slot => positions[slot], 17.32, 18.7, true);
            }, "水分摊后散开躲碎灵一击");
            timeline.At(20.34, () =>
            {
                Scene.OracleP3.ExecuteAt(Actions.跳跃_暗, new Vector3(Center, 0), πf);
                Scene.OracleP3.ActorMove(new Vector3(Center, 0), πf, 0);
                MoveAll(Spread, (22.8, 25.1), 28.95);
            }, "回场并进入启示分散安全区");
            timeline.At(23.7, () =>
            {
                Scene.OracleP3.Cast(Actions.暗炎喷发_读条);
                for (var i = 0; i < 8; i++)
                    Icon(i, 139);
            }, "暗炎喷发八人分散读条");
            timeline.At(28.69, ResolveEruptions, "八人暗炎喷发判定");
            // 外侧两人先经过前方近战的分散点，再回分摊组，不能斜穿相邻地火的圆边。
            timeline.At(28.74, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    Move(slot, ReturnGate(slot), SpreadIndices[slot] >= 2 ? 30.2 : 29.65, 30.45, true);
            }, "分散后离开地火夹角");
            timeline.At(30.45, () => MoveAll(SecondStack, 33.4, 34.65, true), "沿安全方向按分摊组回中");
            timeline.At(31.41, () => Scene.OracleP3.CastUntargeted(Actions.暗夜舞蹈_读条), "至黑之舞读条");
            timeline.At(34.55, () => Move(TankSlot, TankPosition, 36.35, 37.84, true), "分摊后坦克边出人群边转至 45° 贴边引导");
            timeline.At(36.81, BeginDance, "至黑之舞远点跳跃");
            timeline.At(39.599, Knockback, "至黑之舞击退演出与锁定");
            timeline.At(40.5, () => MoveAll(i => FinalStack(i, _dance), 42.6, 44.2, true, gapClose: true), "击退后近战突进并准备第三轮分摊");
            timeline.At(43.65, () => MoveAll(AfterFinalStack(_dance), (44.6, 46), 49.1), "分摊结束后回到 Boss 身后集合");
            timeline.At(43.96, () =>
            {
                Scene.OracleP3.PlayVoice(8205574);
                Scene.OracleP3.Cast(Actions.脉冲星震波);
            }, "脉冲星震波读条及语音");
            return timeline;
        }

        private SimTimeline BuildApocalypse()
        {
            var lights = new EventObject[10];
            return new SimTimeline()
                .At(0, () => ShowDialogue(11, Scene.OracleP3), "ShowDialogue 暗之巫女：混沌的黑暗！从天而降，熄灭光明！")
                .At(0, () => Scene.OracleP3.Cast(Actions.启示_读条), "启示读条")
                .At(0.37, SpawnLights, "生成启示地火光点")
                .At(4.72, () => Scene.PlayMapEffect(0x29, 0x20), "启示场地魔法阵")
                .Repeat(6.766, 2.003, 5, AnimateLights, "启示光点步进演出")
                .AtEach(Enumerable.Range(0, 6), 启示地火.ExplosionAt, Explode, wave => $"第 {wave + 1} 轮启示地火")
                .At(29.91, () => Scene.PlayMapEffect(0x29, 8), "启示地火场地效果结束");

            void Explode(int wave)
            {
                foreach (var point in Explosions(wave))
                    Scene.Run(AvoidGround("启示地火", Actions.启示_地火, point, severity: MechanicFailureSeverity.Warning));
            }

            void SpawnLights()
            {
                for (var i = 0; i < lights.Length; i++)
                {
                    var dir8 = i < 8 ? i : FirstLightDir8 + (i == 8 ? 0 : 4);
                    var point = i < 8 ? Scene.Center + PolarDir8(14, dir8) : Scene.Center;
                    lights[i] = Scene.SpawnEObj(new EventObjectSpawnSpec
                    {
                        Index = (byte)(20 + i),
                        BaseId = 0x1EB0FF,
                        Pos = new Vector3(point, 0),
                        // 场中光点直接朝起始方向，外围 EObj 按切线朝向播放圆弧动画。
                        Heading = (float)(dir8 - (i < 8 ? Turn * 2 : 0)).Dir8ToRad(),
                        SharedTimelineState = 4
                    });
                }
            }

            void AnimateLights(int beat)
            {
                if (beat <= 1)
                {
                    Scene.PlayEObjAnimation(lights[8], 4, 1);
                    Scene.PlayEObjAnimation(lights[9], 4, 1);
                }
                foreach (var (dir8, animation) in 启示地火.Arcs(FirstLightDir8, Turn, beat))
                {
                    Scene.PlayEObjAnimation(lights[dir8], 4, animation);
                    Scene.PlayEObjAnimation(lights[(dir8 + 4) % 8], 4, animation);
                }
            }
        }

        private void CastWater()
        {
            for (var i = 0; i < 8; i++)
                if (Orders[i] != 0)
                    Icon(i, 62);
            var oracle = Scene.OracleP3;
            oracle.Cast(Actions.黑暗狂水_读条).OnHit(_ =>
            {
                // 完整阶段由上一段读条赋予递进，单练直接从黑暗狂水开始。
                var status = Statuses.延迟咏唱_递进;
                if (oracle.HasStatus(status))
                    status.Apply(Scheduler, () => oracle.RemoveStatus(status, oracle));
            });
            if (IsSingleGroup)
                MoveAll(slot => Scene.Party[slot].Pos, 13.9, 15.65);
            else
                MoveAll(InitialStack, (8.9, 13.9), 15.65);
        }

        private void AssignWater()
        {
            MarkParty(AllSlots.Where(slot => GroupMarkers[slot].HasValue)
                .Select(slot => (Scene.Party[slot], GroupMarkers[slot].Value)).ToArray());

            for (var round = 0; round < 3; round++)
            {
                var (waterSeconds, markerSeconds) = round == 0 ? (10, 5) : round == 1 ? (29, 23) : (38, 33);
                for (var group = 0; group < 2; group++)
                    延迟咏唱.ApplyDarkWater(this, Scene.OracleP3, Target(round, group), waterSeconds, markerSeconds, ResolveWater);
            }
            if (IsSingleGroup)
                for (var slot = 0; slot < 8; slot++)
                    if (PositionOwners[slot] != slot)
                        Move(slot, InitialStack(slot), (8.9, 13.9), 15.65);
        }

        private void ResolveWater(SimActor holder)
        {
            var target = Scene.Party.IndexOf(holder);
            var round = Orders[target];
            var group = StackGroups[target];
            var water = 延迟咏唱.DarkWater(this, Scene.OracleP3, $"第{round}轮{Roles[target]}的黑暗狂水", target, Group(group));
            if (round == 3 && group == 1)
                water.Resolved += _ => ClearPartyMarks();
            Scene.Run(water);
        }

        private void ResolveEruptions()
        {
            for (var i = 0; i < 8; i++)
                Scene.Run(Spread(Roles[i] + "的暗炎喷发", i, Actions.暗炎喷发_结算));
        }

        private void BeginDance()
        {
            var snapshot = Scene.Snapshot();
            var target = snapshot.Members.OrderByDescending(p => Vector2.DistanceSquared(p.Position, Scene.OracleP3.Pos)).First().Slot;
            var targetPosition = snapshot.Get(target).Position;
            _dance = JumpLanding(Scene.OracleP3, targetPosition);
            _danceHeading = (float)Scene.OracleP3.Pos.HeadingTo(targetPosition);
            const string name = "至黑之舞死刑";
            Scene.OracleP3.ActorMove(Scene.OracleP3.Pos3D, _danceHeading, 0);
            var buster = new AreaCheck(name, Actions.暗夜舞蹈_死刑, centerSlot: target)
            {
                MaxPlayers = 1,
                Rule = _ => target != TankSlot ? $"应由 {Roles[TankSlot]} 引导，实际为 {Roles[target]}。" : null,
                Failed = result => ReportSelf(result, result.DescribeBaitFailure(name, TankSlot, target),
                    target == Self || TankSlot == Self || result.Contains(Self))
            }.From(Scene.OracleP3, Scene.Party[target], _danceHeading);
            buster.Visual += Jump;
            Scene.Run(snapshot, buster);
            for (var i = 0; i < 8; i++)
                if (i != target)
                    ReturnForKnockback(i);

            void Jump(CheckResult result)
            {
                SimKnockback.Resolve(Scheduler, result.HitActors, KnockbackEffect.RadialFromRow(targetPosition, SpiritTakerKnockbackRow),
                    movementAt: Scheduler.ElapsedSeconds + 1.02, exclude: Scene.Party[target],
                    beforeMovement: () => Scene.OracleP3.ActorMove(new Vector3(_dance, 0), _danceHeading, 0),
                    afterMovement: () => ReturnForKnockback(target), name: "至黑之舞落点与死刑击退");
            }
        }

        private void ReturnForKnockback(int slot)
        {
            var angle = (float)_dance.HeadingTo(Center) + (StackGroups[slot] == 0 ? -15 : 15).Deg();
            // 此公式大致可以使 30 度击退时，位于 r_max 的玩家被击退到贴场边。
            var maxRadius = 0.8f * (Distance(_dance, Center) - 2);
            Move(slot, SimPosition.AnnularSector(_dance, maxRadius * 0.75f, angle, maxRadius * 0.25f, 5.Deg()), 39.15, 40.5, true);
        }

        private void Knockback()
        {
            // 演出时锁定受击者和落点，位移开始时按各自的实际站位计算方向。
            Scene.OracleP3.ActorMove(new Vector3(_dance, 0), _danceHeading, 0);
            Scene.OracleP3.ExecuteAt(Actions.暗夜舞蹈_跳跃, new Vector3(_dance, 0), _danceHeading);
        }

        private static readonly int[] BalancedPriority = { 0, 1, 4, 5, 2, 3, 6, 7 };
        private static readonly Lazy<List<int[]>[,,]> BalancedAssignments = new Lazy<List<int[]>[,,]>(CreateBalancedAssignments);
        internal const double SpiritTakerAt = 14.17;
        private const double ApocalypseAt = 8.05;
        internal static double ExplosionAt(int volley) => ApocalypseAt + 启示地火.ExplosionAt(volley);
        internal int[] Orders;
        internal readonly int[] StackGroups = new int[8];
        internal readonly int[] SpreadGroups = new int[8];
        internal readonly int[] SpreadIndices = new int[8];
        internal readonly MarkerType?[] GroupMarkers = new MarkerType?[8];
        /// <summary>点名后的站位编号：普通单分组继承换位对象，标点分组改用组内头标顺序。</summary>
        internal readonly int[] PositionOwners = Enumerable.Range(0, 8).ToArray();
        internal int FirstLightDir8;
        internal int Turn;
        internal int ThreeDir8;
        internal int TankSlot;
        internal int TankDir8;
        internal bool IsSingleGroup { get; private set; }
        private readonly Vector2[] _firstJump = new Vector2[8];
        private float _spiritTakerRadius;
        internal int TwoDir8 => Mod(ThreeDir8 + Turn, 8);

        internal void AssignPositions(int self, ApocalypseDebuff debuff, ApocalypseSolution solution, ApocalypseReference reference, ApocalypseHalf half,
            ExerciseDirection start, ExerciseTurn turn, Random random, float spiritTakerRadius, Role8 tank = Role8.MT,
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
                : AssignmentRandom.EqualDraw(Enumerable.Range(0, 8).Select(i => i / 2).ToArray(), random, self,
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

            FirstLightDir8 = (int)start.ResolveRandom(random);
            Turn = turn.ResolveRandom(random) == ExerciseTurn.Clockwise ? 1 : -1;
            var halfStart = half == ApocalypseHalf.NorthToSouthwest ? 0 : -1;
            var dir8 = reference == ApocalypseReference.FirstFire ? Mod(FirstLightDir8, 4, halfStart) + Turn
                : reference == ApocalypseReference.GroupSafe ? Mod(FirstLightDir8 + Turn, 4, halfStart)
                : Mod(FirstLightDir8 + 2, 4, halfStart) - Turn;
            ThreeDir8 = Mod(dir8, 8);
            TankSlot = (int)tank - 1;
            TankDir8 = Mod(TwoDir8 + StackGroups[TankSlot] * 4, 8);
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
            return SimPosition.Ellipse(center + Polar(1.5f, center.HeadingTo(FirstJump(slot).Midpoint())), 0.5f);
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
            var dir8 = ThreeDir8 + SpreadGroups[slot] * 4;
            var index = SpreadIndices[slot];
            var offset = index < 2 ? PolarDir8(10.25f, dir8 + index * Turn)
                : PolarDir8(17.5f, dir8) + PolarDir8(index == 2 ? -3.5f : 3.5f, dir8 + 2);
            return SimPosition.Ellipse(Center + offset, 0.25f);
        }

        internal SimPosition ReturnGate(int slot)
        {
            var dir8 = (SpreadIndices[slot] == 1 ? TwoDir8 : ThreeDir8) + SpreadGroups[slot] * 4;
            return SimPosition.Ellipse(Center + PolarDir8(SpreadIndices[slot] < 2 ? 4.5f : 10.25f, dir8), 0.1f);
        }

        internal SimPosition SecondStack(int slot)
        {
            // 从人群方向朝单人方向为正；人群 -5°～30°，引导 T 固定 30°，判定后再边出去边修正至 45°。
            var dir8 = ThreeDir8 + StackGroups[slot] * 4;
            return SimPosition.AnnularSector(Center, 4.4f, dir8.Dir8ToRad() + (Turn * (slot == TankSlot ? 30 : 12.5)).Deg(),
                0.4f, (slot == TankSlot ? 0 : 17.5).Deg());
        }

        internal Vector2 TankPosition => Center + PolarDir8(18, TankDir8);
        internal SimPosition FinalStack(int slot, Vector2 landing)
            => SimPosition.AnnularSector(landing, Near(slot) ? 12 : 14,
                landing.HeadingTo(Center) + (StackGroups[slot] == 0 ? -25 : 25).Deg(),
                1, 8.Deg());

        internal SimPosition AfterFinalStack(Vector2 landing)
            => SimPosition.Ellipse(landing + Polar(7, landing.HeadingTo(Center)), 3);

        // 两路以场中为中心对称，每一步依次判定两侧。即使落点都在场中，也各结算一次。
        internal IEnumerable<Vector2> Explosions(int volley)
        {
            foreach (var point in 启示地火.Plan(FirstLightDir8, Turn, volley))
            {
                yield return point;
                yield return 2 * Center - point;
            }
        }
    }
}
