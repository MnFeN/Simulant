using Simulant.Content.U7a.EntityDefs;
using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Mechanics;
using Simulant.Core.Environment;
using Simulant.Core;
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
    internal enum RedMirrorAssignment
    {
        RangedLeft,
        RangedRight,
        Clockwise,
        Counterclockwise
    }

    [PhaseSelectionOrder(2.2)]
    internal sealed class P22镜中奇遇 : U7aPreset
    {
        private static readonly int[] NearGroup = { 0, 1, 4, 5 };
        private static readonly int[] FarGroup = { 2, 3, 6, 7 };

        public override PhaseData Phase => Scene.P2;
        protected override SimActor PrepareBosses()
            => Scene.PrepareIceMaiden(Center, (float)_layout.OpeningDir8.Dir8ToRad(), lightForm: true);

        public override string Name => "P2-2 镜中奇遇";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 27);
        public override string Description => "MT 把首领拉到白镜对侧，T 和近战在首领处引导，治疗和远程在白镜处引导。两组随后分别转到红镜。最后双人分摊或全体分散。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            U7aExerciseOptions.Direction(nameof(BlueDirection), "白镜方位"),
            Choice(nameof(RedAssignment), "镜子对称时，第二次红镜子分配方式", RedMirrorAssignment.RangedLeft,
                "不对称时，两组各去离首轮站位近的红镜。",
                (RedMirrorAssignment.RangedLeft, "[国] 面朝红镜子远左近右"),
                (RedMirrorAssignment.RangedRight, "面朝红镜子远右近左"),
                (RedMirrorAssignment.Clockwise, "原地顺时针找红镜子"),
                (RedMirrorAssignment.Counterclockwise, "原地逆时针找红镜子"))
        };

        public ExerciseDirection BlueDirection { get; set; }
        public RedMirrorAssignment RedAssignment { get; set; }
        protected override double OpeningLeadIn => 0.82;

        protected override int HelperCount => 8;

        protected override void PrepareExercise()
            => _layout = new MirrorLayout(Random, BlueDirection, RedAssignment);

        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            BlueDirection = ExerciseDirection.Random;
            RedAssignment = options.Read(nameof(RedAssignment), RedMirrorAssignment.RangedLeft);
            PrepareExercise();
        }

        protected override SimPosition InitialPartyPosition(int slot) => _layout.OpeningParty(slot);

        protected override void BeforeMainTimeline()
        {
            HoldOpeningTank();
            ScheduleAtOrNow(-0.789, () => AttackTopEnmity(Actions.AutoAttack_P2), "冰巫女普攻");
        }

        private const double MirrorsAppear = 5.082;
        private const double FirstPullStart = MirrorsAppear + 2.5;
        private const double FirstCast = 11.139;
        private const double RedArrive = 26.7;
        private const double RedHold = 27.9;
        private const double RedBaitMoveBy = 25.1;
        private bool _redMeleeBaitsStarted;

        private MirrorLayout _layout;

        private static uint MapEffectSlot(int dir8) => (uint)(Mod(-dir8, 8) + 1);

        protected override void PrepareAdditionalActors() => Scene.PrepareMirrors();

        private void HoldOpeningTank()
        {
            var area = _layout.OpeningParty(0).WithPosition(Scene.ShivaP2.Pos);
            var position = Scene.Party[0].Pos;
            Move(0, area.Contains(position) ? (SimPosition)position : area, 0, MirrorsAppear, urgent: true);
        }

        protected override SimTimeline BuildExercise() => BuildMirrors().At(35.2, Complete, "镜中奇遇结束");

        internal SimTimeline BuildMechanic() => BuildMirrors().At(0, HoldOpeningTank, "主坦到首领脚下准备拉怪");

        private SimTimeline BuildMirrors()
        {
            var timeline = new SimTimeline();
            foreach (var time in new[] { 5.234, 8.264, 17.306, 20.303, 23.311, 26.348, 34.386 })
                timeline.At(time, () => AttackTopEnmity(Actions.AutoAttack_P2), "冰巫女普攻");
            timeline.At(0, () => Scene.ShivaP2.Cast(Actions.镜中奇遇), "镜中奇遇读条");
            timeline.At(MirrorsAppear, ShowMirrors, "一白两红镜面出现");
            timeline.At(FirstPullStart, StartFirstPull, "镜面出现 2.5 秒后 MT 开始拉怪");
            timeline.At(FirstCast, () =>
            {
                Scene.ShivaP2.FollowTopEnmity = EnmityFollowMode.Disabled;
                Scene.ShivaP2.BeginCast(Actions.镰形回旋踢);
                var boss = Scene.ShivaP2.Pos;
                foreach (var slot in NearGroup)
                    Move(slot, _layout.BossBait(slot, boss), (13, 15.8), 18.02);

                Scene.ShivaP2.NpcYell(18188);
                Scene.ShivaP2.PlayVoice(8205520);
            }, "镰踢读条与喊话");
            timeline.At(12.124, () => Scene.ShivaP2.SetModelAttributes(Npcs.希瓦镰踢部件), "镰踢模型属性");
            timeline.At(17.107, () =>
            {
                Scene.Run(AvoidFrom("镰踢月环", Actions.镰形回旋踢, Scene.ShivaP2));
                Scene.PlayMapEffect(MapEffectSlot(_layout.NearRed), 0x800, 1);
                Scene.PlayMapEffect(MapEffectSlot(_layout.FarRed), 0x800, 1);
            }, "首领月环及红镜蓄力");
            timeline.At(17.237, () =>
            {
                Scene.Run(AvoidFrom("镰踢月环", Actions.连锁反射镰形回旋踢_白镜, Scene.Mirrors[0]));
                Scene.Mirrors[1].BeginCast(Actions.连锁反射镰形回旋踢_红镜);
                Scene.Mirrors[2].BeginCast(Actions.连锁反射镰形回旋踢_红镜);
            }, "白镜月环与红镜读条");
            timeline.At(17.807, () => 光之海啸.Resolve(this, Scene.Mirrors[0].Pos, FarGroup), "白镜四道扇形");
            timeline.At(17.944, () => 光之海啸.Resolve(this, Scene.ShivaP2.Pos, NearGroup), "首领四道扇形");
            timeline.At(18.476, () => Scene.ShivaP2.SetModelAttributes(Npcs.光巫女.ModelAttributeFlags), "恢复首领模型属性");
            timeline.At(19.180, () =>
            {
                Scene.PlayMapEffect(MapEffectSlot(_layout.White), 8, 4);
                Scene.Mirrors[0].SetEnemyListVisibility(false);
            }, "白镜退场");
            timeline.At(19.21, MoveToRedMirrors, "远程转镜，MT 第二次拉怪");
            timeline.At(RedBaitMoveBy, MoveOtherMeleeToRedBaits, "近战组最迟开始红镜分散");
            timeline.At(27.148, () =>
            {
                foreach (var mirror in Scene.Mirrors.Skip(1))
                    Scene.Run(AvoidFrom("红镜月环", Actions.连锁反射镰形回旋踢_红镜, mirror));
            }, "两面红镜月环结算");
            timeline.At(27.825, () =>
            {
                光之海啸.Resolve(this, Scene.Mirrors[1].Pos, NearGroup);
                光之海啸.Resolve(this, Scene.Mirrors[2].Pos, FarGroup);
            }, "两面红镜的八道扇形");
            timeline.At(RedHold, () => Scene.ShivaP2.FollowTopEnmity = EnmityFollowMode.Disabled, "红镜站位结束，首领停止追仇");
            timeline.At(29.224, () =>
            {
                Scene.PlayMapEffect(MapEffectSlot(_layout.NearRed), 8, 4);
                Scene.PlayMapEffect(MapEffectSlot(_layout.FarRed), 8, 4);
                Scene.Mirrors[1].SetEnemyListVisibility(false);
                Scene.Mirrors[2].SetEnemyListVisibility(false);
            }, "红镜退场");
            const double banishCast = 28.259;
            const double banishHit = banishCast + 强放逐.HitAt;
            timeline.At(banishCast, 强放逐.Build(this, _layout.Spread, MirrorLayout.BanishPartners));
            timeline.At(banishCast, () => MoveForBanish(banishHit), "移动到放逐站位");
            return timeline;
        }

        private void ShowMirrors()
        {
            Scene.PlayMapEffect(MapEffectSlot(_layout.NearRed), 0x200, 0x100);
            Scene.PlayMapEffect(MapEffectSlot(_layout.FarRed), 0x200, 0x100);
            Scene.PlayMapEffect(MapEffectSlot(_layout.White), 2, 1);
            var directions = new[] { _layout.White, _layout.NearRed, _layout.FarRed };
            for (var i = 0; i < directions.Length; i++)
            {
                var position = MirrorLayout.MirrorPosition(directions[i]);
                Scene.Mirrors[i].ActorSetPos(new Vector3(position, 0), (float)(directions[i] + 4).Dir8ToRad());
                Scene.Mirrors[i].SetEnemyListVisibility(true);
            }

            Scene.ShivaP2.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
            FollowOtherMelee(FirstCast);
            Move(0, Scene.Party[0].Pos, FirstPullStart, FirstPullStart, urgent: true);
            foreach (var slot in FarGroup)
                Move(slot, _layout.WhiteBait(slot), (10.8, 15.8), 18.02);
        }

        private void StartFirstPull()
        {
            PullTank(_layout.FirstPull, () => Scene.ShivaP2.Pos, FirstCast, FirstCast,
                () => Scene.ShivaP2.FollowTopEnmity = EnmityFollowMode.Disabled);
        }

        private void MoveToRedMirrors()
        {
            Scene.ShivaP2.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
            // 白镜和红镜的引导点都贴近场边，向外绕路会越过 20 米边界。
            foreach (var slot in FarGroup)
                Move(slot, _layout.RedBait(slot), RedArrive, RedHold, urgent: true);

            FollowOtherMelee(RedBaitMoveBy);
            var tankBait = _layout.RedBait(0);
            var turnPoint = _layout.SecondPullTurnPoint(Scene.ShivaP2.Pos, tankBait);
            PullTank(turnPoint, () => tankBait, RedArrive, RedHold, MoveOtherMeleeToRedBaits);
        }

        private void FollowOtherMelee(double until)
        {
            foreach (var slot in NearGroup.Skip(1))
                if (slot != Self)
                    Scene.Party[slot].FollowForMechanic(() => Spot(Scene.ShivaP2.Pos, 2.5f), TimelineOrigin + until);
        }

        private void MoveOtherMeleeToRedBaits()
        {
            if (_redMeleeBaitsStarted)
                return;

            _redMeleeBaitsStarted = true;
            foreach (var slot in NearGroup.Skip(1))
                Move(slot, _layout.RedBait(slot), RedArrive, RedHold, urgent: true);
        }

        private void PullTank(SimPosition turnPoint, Func<SimPosition> destination, double arrive, double hold, Action onTurn)
        {
            var tank = Scene.Party[0];
            if (Self == 0)
            {
                Poll(0.1, CheckPlayerArrival, "检查本机 MT 是否到达折返点");
                return;
            }

            var origin = TimelineOrigin;
            var sampledTurnPoint = turnPoint.Sample(MovementRandom);
            tank.MoveNetworkTo(sampledTurnPoint, speedParam: 60, onArrived: Turn);

            void Turn()
            {
                // 全队共用一个移动节点，到达回调里读到的不一定是本段的起点。
                Scheduler.CurrentTimelineOrigin = origin;
                if (Now >= hold)
                    return;

                onTurn();
                var standingPosition = destination();

                // 折返点就是最终站位时保持已到达的落点，避免再次抽点。
                if (standingPosition.Equals(turnPoint))
                    standingPosition = sampledTurnPoint;

                Move(0, standingPosition, arrive, hold, urgent: true);
            }

            bool CheckPlayerArrival()
            {
                if (Now >= hold)
                    return false;
                if (!turnPoint.Contains(tank.Pos))
                    return true;
                onTurn();
                return false;
            }
        }

        private void MoveForBanish(double hit)
            => MoveAll(_layout.BanishPositions(Scene.ShivaP2.Pos, Scene.ShivaP2.Entity.HitboxRadius),
                (hit - 3, hit - 0.5), hit + 0.2);
    }

    /// <summary>镜中奇遇的镜面布局，同时提供光之失控开场沿用的上一轮站位。</summary>
    internal sealed class MirrorLayout
    {
        internal static readonly int[] BanishPartners = { 4, 5, 6, 7, 0, 1, 2, 3 };
        private const float NearSpreadTolerance = 2;
        private const float FarSpreadTolerance = 1;
        private const float FarSpreadRadius = 18.9f;
        private static Vector2 Center => Scene.Center;
        private static readonly Vector2 FarHealerAwayOffset = new Vector2(-7.5f, 6);
        private static readonly Vector2 FarDpsSpreadOffset = Polar(FarSpreadRadius, 11.5.Deg());
        private static readonly Vector2[] FarSpreadOffsets =
        {
            FarHealerAwayOffset,
            new Vector2(0, 9),
            FarDpsSpreadOffset,
            new Vector2(-FarDpsSpreadOffset.X, FarDpsSpreadOffset.Y)
        };
        // 镜边两侧的落点角度控制在距轴线 80°～84°，给场边留出余量。
        private static readonly (int Angle, int Tolerance)[] WhiteOffsets =
        {
            (25, 5), (-25, 5), (-82, 2), (82, 2), (75, 5), (-75, 5), (-40, 5), (40, 5)
        };
        private static readonly (int Angle, int Tolerance)[] RedOffsetsNearClockwise =
        {
            (-82, 2), (82, 2), (-82, 2), (82, 2), (-5, 5), (40, 5), (-40, 5), (5, 5)
        };
        private static readonly (int Angle, int Tolerance)[] RedOffsetsNearCounterclockwise =
        {
            (-82, 2), (82, 2), (-82, 2), (82, 2), (-40, 5), (5, 5), (-5, 5), (40, 5)
        };
        private readonly (int Angle, int Tolerance)[] _redOffsets;
        private readonly int _outerHealer;

        internal int White { get; }
        internal int NearRed { get; }
        internal int FarRed { get; }
        internal bool Spread { get; }
        internal int OpeningDir8 { get; }
        internal SimPosition OpeningParty(int slot) => slot == 0
            ? SimPosition.Ellipse(Center, 1)
            : SimPosition.Ellipse(Center + PolarDir8(5, OpeningDir8), 3);
        internal SimPosition FirstPull => SimPosition.Ellipse(Center - PolarDir8(16.3f, White), 0.12f);

        internal MirrorLayout(Random random, ExerciseDirection white, RedMirrorAssignment assignment)
            : this((int)white.ResolveRandom(random), RedMidpointOffset(random.Next(6)), assignment,
                1 + 2 * random.Next(4), random.Next(2) == 0)
        {
        }

        internal MirrorLayout(int white, int redMidpointOffset, RedMirrorAssignment assignment, int opening, bool spread)
        {
            White = white;
            Spread = spread;
            OpeningDir8 = opening;
            var midpoint = (White + redMidpointOffset) % 8;
            var left = Mod(midpoint + 1, 8);
            var right = Mod(midpoint - 1, 8);
            var symmetric = redMidpointOffset == 0 || redMidpointOffset == 4;

            // 正反两种对称镜型对应相反的原地顺逆方向。
            var rangedLeft = assignment == RedMirrorAssignment.RangedLeft ||
                (assignment == RedMirrorAssignment.Clockwise && redMidpointOffset == 4) ||
                (assignment == RedMirrorAssignment.Counterclockwise && redMidpointOffset == 0);
            var farGoesLeft = symmetric ? rangedLeft : redMidpointOffset > 4;
            FarRed = farGoesLeft ? left : right;
            NearRed = farGoesLeft ? right : left;
            _redOffsets = farGoesLeft ? RedOffsetsNearClockwise : RedOffsetsNearCounterclockwise;
            _outerHealer = farGoesLeft ? 2 : 3;
        }

        internal static Vector2 MirrorPosition(int dir8) => Center + PolarDir8(20, dir8);

        internal SimPosition BossBait(int slot, Vector2 boss)
            => Bait(boss, boss.HeadingTo(MirrorPosition(White)), WhiteOffsets[slot].Angle, 2);

        internal SimPosition WhiteBait(int slot)
        {
            var (angle, tolerance) = WhiteOffsets[slot];
            return Bait(MirrorPosition(White), White.Dir8ToRad(), angle, tolerance);
        }

        internal SimPosition RedBait(int slot)
        {
            var mirror = IsNear(slot) ? NearRed : FarRed;
            var (angle, tolerance) = _redOffsets[slot];
            return Bait(MirrorPosition(mirror), mirror.Dir8ToRad(), angle, tolerance);
        }

        internal SimPosition SecondPull
            => SimPosition.Ellipse(Center + PolarDir8(16, NearRed) + PolarDir8(6, NearRed - 2), 1);

        internal SimPosition SecondPullTurnPoint(Vector2 boss, SimPosition tankBait)
        {
            var right = PolarDir8(1, NearRed - 2);
            var bossSide = Vector2.Dot(boss - Center, right);
            var tankSide = Vector2.Dot(tankBait.Midpoint() - Center, right);
            return Math.Abs(bossSide) > SimMovementController.NetworkArrivalTolerance && bossSide * tankSide < 0
                ? tankBait
                : SecondPull;
        }

        internal Func<int, SimPosition> BanishPositions(Vector2 boss, float hitboxRadius)
        {
            var near = Spread ? NearBanishSpread(boss, hitboxRadius) : NearBanishStack(boss);
            return slot =>
            {
                if (IsNear(slot))
                    return near(slot);
                var spreadCenter = FarBanishSpreadCenter(slot);
                if (Spread)
                    return SimPosition.Ellipse(spreadCenter, FarSpreadTolerance);

                var midpoint = (spreadCenter + FarBanishSpreadCenter(BanishPartners[slot])) * 0.5f;
                return SimPosition.Ellipse(midpoint, 0.2f);
            };
        }

        private Func<int, SimPosition> NearBanishStack(Vector2 boss)
        {
            var distance = Distance(boss, Center);
            var heading = distance > 0.01f ? Center.HeadingTo(boss) : NearRed.Dir8ToRad();
            var midpoint = Center + Polar(Math.Min(distance, 16.5f) - 2.9f, heading);
            var lateral = Polar(3, heading + π / 2);
            return slot => SimPosition.Ellipse(midpoint + ((slot & 1) == 0 ? lateral : -lateral), 0.2f);
        }

        private Vector2 FarBanishSpreadCenter(int slot)
        {
            // 离近红镜较远的治疗往外让，另一名治疗沿远红镜方向留在场内。D3、D4 站远红镜两侧。
            var spreadOffset = FarSpreadOffsets[slot >= 4 ? slot - 4 : slot == _outerHealer ? 0 : 1];
            var sideDir8 = slot < 4 ? NearRed : FarRed + 2;
            return Center + PolarDir8(spreadOffset.Y, FarRed) + PolarDir8(spreadOffset.X, sideDir8);
        }

        private Func<int, SimPosition> NearBanishSpread(Vector2 boss, float hitboxRadius)
        {
            const float safeRadius = 20 - NearSpreadTolerance - 0.05f;
            const float farGap = 5 + NearSpreadTolerance + FarSpreadTolerance + 0.05f;
            var forward = PolarDir8(1, NearRed);
            var left = PolarDir8(1, NearRed + 2);
            var towardFar = PolarDir8(1, FarRed);
            var offset = boss - Center;

            // 四个对角点以目标圈为基准，间距不足时扩大方形，给两边各两米容差。
            var reservedSide = farGap - FarHealerAwayOffset.Y;
            var spacingLimit = (safeRadius - reservedSide) / (float)Math.Sqrt(5);
            var halfSpacing = Math.Max(4.55f, Math.Min(spacingLimit, hitboxRadius / (float)Math.Sqrt(2)));

            var depthLimit = (float)Math.Sqrt(safeRadius * safeRadius - halfSpacing * halfSpacing) - halfSpacing;
            var depth = Math.Max(-depthLimit, Math.Min(depthLimit, Vector2.Dot(offset, forward)));
            var (minSide, maxSide) = SideLimits(depth);

            // 原深度没有横向空间时才往场内收，预留能避开远程组的平移距离。
            if (maxSide < minSide)
            {
                var cornerSide = 2 * halfSpacing + reservedSide;
                depthLimit = (float)Math.Sqrt(safeRadius * safeRadius - cornerSide * cornerSide) - halfSpacing;
                depth = Math.Max(-depthLimit, Math.Min(depthLimit, depth));
                (minSide, maxSide) = SideLimits(depth);
            }

            var side = Math.Max(minSide, Math.Min(maxSide, Vector2.Dot(offset, towardFar)));
            return slot =>
            {
                var row = slot < 2 ? halfSpacing : -halfSpacing;
                var column = (slot & 1) == 0 ? halfSpacing : -halfSpacing;
                return SimPosition.Ellipse(Center + forward * (depth + row) + towardFar * side + left * column,
                    NearSpreadTolerance);
            };

            (float Min, float Max) SideLimits(float atDepth)
            {
                var cornerDepth = Math.Abs(atDepth) + halfSpacing;
                var wallLimit = (float)Math.Sqrt(Math.Max(0, safeRadius * safeRadius - cornerDepth * cornerDepth)) - halfSpacing;
                var towardFarLimit = wallLimit;
                foreach (var farOffset in FarSpreadOffsets)
                    towardFarLimit = LimitNearSpreadSide(towardFarLimit, atDepth, halfSpacing, farGap, farOffset);
                return (-wallLimit, towardFarLimit);
            }
        }

        private static float LimitNearSpreadSide(float limit, float depth, float halfSpacing, float minGap, Vector2 farOffset)
        {
            var distance = Math.Min(Math.Abs(depth - halfSpacing - farOffset.X),
                Math.Abs(depth + halfSpacing - farOffset.X));
            if (distance >= minGap)
                return limit;

            var horizontalGap = (float)Math.Sqrt(minGap * minGap - distance * distance);
            return Math.Min(limit, farOffset.Y - horizontalGap - halfSpacing);
        }

        private static SimPosition Bait(Vector2 source, double northHeading, int angle, int tolerance)
            => SimPosition.AnnularSector(source, 3.3f, angle.Deg().ToWorldHeading(northHeading), 0.2f, tolerance.Deg());

        private static bool IsNear(int slot) => slot < 2 || (slot >= 4 && slot < 6);
        private static int RedMidpointOffset(int index) => index == 0 ? 0 : index + 1;
    }
}
