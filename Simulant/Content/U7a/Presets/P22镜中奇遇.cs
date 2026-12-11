using Simulant.Content.U7a.Abilities;
using Simulant.Core.Environment;
using Simulant.Core;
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
        protected override void PrepareBosses(Action<SimActor> ready)
            => scene.PrepareIceMaiden(Center, (float)_layout.OpeningDir8.Dir8ToRad(), lightForm: true, ready: ready);

        public override string Name => "P2-2 镜中奇遇";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 26);
        public override string Description => "MT 把首领拉到白镜对侧，T 和近战在首领处引导，治疗和远程在白镜处引导。两组随后分别转到红镜。最后双人分摊或全体分散。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            U7aExerciseOptions.Direction(nameof(BlueDirection), "白镜方位"),
            new ComboBoxOption<RedMirrorAssignment>(nameof(RedAssignment), "镜子对称时，第二次红镜子分配方式",
                RedMirrorAssignment.RangedLeft, new Map<RedMirrorAssignment>
                {
                    [RedMirrorAssignment.RangedLeft] = "[国] 面朝红镜子远左近右",
                    [RedMirrorAssignment.RangedRight] = "面朝红镜子远右近左",
                    [RedMirrorAssignment.Clockwise] = "原地顺时针找红镜子",
                    [RedMirrorAssignment.Counterclockwise] = "原地逆时针找红镜子"
                }, "不对称时，两组各去离首轮站位近的红镜。")
        };

        [SimOption] public ExerciseDirection BlueDirection { get; set; }
        [SimOption] public RedMirrorAssignment RedAssignment { get; set; }
        protected override double OpeningLeadIn => 0.82;

        public P22镜中奇遇() : base(8, 9707)
        {
        }

        protected override void PrepareExercise()
            => _layout = new MirrorLayout(Random, BlueDirection, RedAssignment);

        protected override SimPosition InitialPartyPosition(int slot) => _layout.OpeningParty(slot);

        protected override void SchedulePrelude()
        {
            HoldOpeningTank();
            BeforeOpening(-0.82, () => scene.SetTankTarget(scene.Shiva), "冰巫女仇恨及初始形态");
            BeforeOpening(-0.789, () => AttackTopEnmity(ActionId.AA_P2), "冰巫女普攻");
        }

        private const double MirrorsAppear = 5.082;
        private const double FirstPullStart = MirrorsAppear + 2.5;
        private const double FirstCast = 11.139;
        private const double RedArrive = 26.7;
        private const double RedHold = 27.9;
        private const double RedBaitMoveBy = 25.1;
        private readonly SimActor[] _mirrors = new SimActor[3];
        private bool _redMeleeBaitsStarted;

        private MirrorLayout _layout;

        private static uint MapEffectSlot(int dir8) => (uint)(Mod(-dir8, 8) + 1);

        protected override void PrepareAdditionalActors(Action ready)
        {
            var directions = new[] { _layout.White, _layout.NearRed, _layout.FarRed };
            var actorReady = SimScene.WhenAllActorsReady(directions.Length, ready);
            for (var i = 0; i < directions.Length; i++)
            {
                var index = i;
                var dir8 = directions[i];
                var position = MirrorLayout.MirrorPosition(dir8);
                SpawnMechanicActor(17825, 9317, 476, 0xA5743C, position, (float)(dir8 + 4).Dir8ToRad(), actor =>
                {
                    _mirrors[index] = actor;
                    actorReady();
                });
            }
        }

        internal void HoldOpeningTank()
        {
            var area = _layout.OpeningParty(0).WithPosition(scene.Shiva.Pos);
            var position = scene.Party[0].Pos;
            Move(0, area.Contains(position) ? (SimPosition)position : area, 0, MirrorsAppear, urgent: true);
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            foreach (var time in new[] { 5.234, 8.264, 17.306, 20.303, 23.311, 26.348, 34.386 })
                timeline.At(time, () => AttackTopEnmity(ActionId.AA_P2), "冰巫女普攻");
            timeline.At(0, () => CastFrom(scene.Shiva, ActionId.镜中奇遇, 2.7f), "镜中奇遇读条");
            timeline.At(2.991, () => scene.Shiva.ExecuteActionEffect(ActionId.镜中奇遇, scene.Shiva, null, null, 1, 2.1f), "镜中奇遇结算");
            timeline.At(MirrorsAppear, ShowMirrors, "一白两红镜面出现");
            timeline.At(FirstPullStart, StartFirstPull, "镜面出现 2.5 秒后 MT 开始拉怪");
            timeline.At(FirstCast, () =>
            {
                scene.Shiva.FollowTopEnmity = EnmityFollowMode.Disabled;
                CastFrom(scene.Shiva, ActionId.镰形回旋踢, 5.7f);
                var boss = scene.Shiva.Pos;
                foreach (var slot in NearGroup)
                    Move(slot, _layout.BossBait(slot, boss), 15.8, 18.02, urgent: true);

                scene.Yell(scene.Shiva, 8205520, 12809, 18188);
            }, "镰踢读条与喊话");
            timeline.At(12.124, () => scene.Shiva.ActorControl(ActorControlCategory.SetModelAttributes, 249), "镰踢模型属性");
            timeline.At(17.107, () =>
            {
                ShivaActions.Kick(this, scene.Shiva, ActionId.镰形回旋踢, ShivaActions.KickDonut);
                scene.PlayMapEffect(MapEffectSlot(_layout.NearRed), 0x800, 1);
                scene.PlayMapEffect(MapEffectSlot(_layout.FarRed), 0x800, 1);
            }, "首领月环及红镜蓄力");
            timeline.At(17.237, () =>
            {
                ShivaActions.Kick(this, _mirrors[0], ActionId.连锁反射镰形回旋踢_白镜, ShivaActions.KickDonut);
                CastFrom(_mirrors[1], ActionId.连锁反射镰形回旋踢_红镜, 9.7f);
                CastFrom(_mirrors[2], ActionId.连锁反射镰形回旋踢_红镜, 9.7f);
            }, "白镜月环与红镜读条");
            timeline.At(17.807, () => scene.Run(光之海啸.Cones(this, PartySnapshot.Capture(scene.Party), _mirrors[0].Pos, 4, FarGroup)), "白镜四道扇形");
            timeline.At(17.944, () => scene.Run(光之海啸.Cones(this, PartySnapshot.Capture(scene.Party), scene.Shiva.Pos, 0, NearGroup)), "首领四道扇形");
            timeline.At(18.476, () => scene.Shiva.ActorControl(ActorControlCategory.SetModelAttributes, 252), "恢复首领模型属性");
            timeline.At(19.180, () =>
            {
                scene.PlayMapEffect(MapEffectSlot(_layout.White), 8, 4);
                scene.EntityManager.SetEnemyListVisibility(_mirrors[0], false);
            }, "白镜退场");
            timeline.At(19.21, MoveToRedMirrors, "远程转镜，MT 第二次拉怪");
            timeline.At(RedBaitMoveBy, MoveOtherMeleeToRedBaits, "近战组最迟开始红镜分散");
            timeline.At(27.148, ResolveRedDonuts, "两面红镜月环同时结算");
            timeline.At(27.825, () =>
            {
                var snapshot = PartySnapshot.Capture(scene.Party);
                scene.Run(光之海啸.Cones(this, snapshot, _mirrors[1].Pos, 4, NearGroup).Concat(光之海啸.Cones(this, snapshot, _mirrors[2].Pos, 0, FarGroup)));
            }, "两面红镜的八道扇形");
            timeline.At(RedHold, () => scene.Shiva.FollowTopEnmity = EnmityFollowMode.Disabled, "红镜站位结束，首领停止追仇");
            timeline.At(29.224, () =>
            {
                scene.PlayMapEffect(MapEffectSlot(_layout.NearRed), 8, 4);
                scene.PlayMapEffect(MapEffectSlot(_layout.FarRed), 8, 4);
                scene.EntityManager.SetEnemyListVisibility(_mirrors[1], false);
                scene.EntityManager.SetEnemyListVisibility(_mirrors[2], false);
            }, "红镜退场");
            强放逐.Add(timeline, this, _layout.Spread, castAt: 28.259, effectAt: 33.265, circlesAt: 33.330, move: MoveForBanish);
            timeline.At(35.2, () =>
            {
                scene.Shiva.FollowTopEnmity = EnmityFollowMode.Disabled;
                Complete();
            }, "镜中奇遇结束");
            return timeline;
        }

        private void ShowMirrors()
        {
            scene.PlayMapEffect(MapEffectSlot(_layout.NearRed), 0x200, 0x100);
            scene.PlayMapEffect(MapEffectSlot(_layout.FarRed), 0x200, 0x100);
            scene.PlayMapEffect(MapEffectSlot(_layout.White), 2, 1);
            foreach (var mirror in _mirrors)
                scene.EntityManager.SetEnemyListVisibility(mirror, true);

            scene.Shiva.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
            FollowOtherMelee(FirstCast);
            Move(0, scene.Party[0].Pos, FirstPullStart, FirstPullStart, urgent: true);
            foreach (var slot in FarGroup)
                Move(slot, _layout.WhiteBait(slot), 15.8, 18.02);
        }

        private void StartFirstPull()
        {
            PullTank(_layout.FirstPull, () => scene.Shiva.Pos, FirstCast, FirstCast,
                () => scene.Shiva.FollowTopEnmity = EnmityFollowMode.Disabled);
        }

        private void MoveToRedMirrors()
        {
            scene.Shiva.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
            foreach (var slot in FarGroup)
                Move(slot, _layout.RedBait(slot), RedArrive, RedHold, urgent: true);

            FollowOtherMelee(RedBaitMoveBy);
            var tankBait = _layout.RedBait(0);
            var turnPoint = _layout.SecondPullTurnPoint(scene.Shiva.Pos, tankBait);
            PullTank(turnPoint, () => tankBait, RedArrive, RedHold, MoveOtherMeleeToRedBaits);
        }

        private void FollowOtherMelee(double until)
        {
            foreach (var slot in NearGroup.Skip(1))
                if (slot != Self)
                    scene.Party[slot].FollowForMechanic(() => Spot(scene.Shiva.Pos, 2.5f), Origin + until);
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
            var tank = scene.Party[0];
            if (Self == 0)
            {
                CheckPlayerArrival();
                return;
            }

            var sampledTurnPoint = turnPoint.Sample(Random);
            tank.MoveNetworkTo(sampledTurnPoint, speedParam: 60, onArrived: () =>
            {
                if (Now >= hold)
                    return;

                onTurn?.Invoke();
                var standingPosition = destination();

                // 折返点就是最终站位时保持已到达的落点，避免再次抽点。
                if (standingPosition.Equals(turnPoint))
                    standingPosition = sampledTurnPoint;

                Move(0, standingPosition, arrive, hold, urgent: true);
            });

            void CheckPlayerArrival()
            {
                if (Now >= hold)
                    return;

                if (turnPoint.Contains(tank.Pos))
                    onTurn?.Invoke();
                else
                    Scheduler.ScheduleAfter(0.1, CheckPlayerArrival, "检查本机 MT 是否到达折返点");
            }
        }

        private void MoveForBanish(double arrive, double hold)
            => MoveAll(_layout.BanishPositions(强放逐.Partners, scene.Shiva.Pos, scene.Shiva.Entity.HitboxRadius),
                arrive, hold, urgent: true);

        private void ResolveRedDonuts()
        {
            scene.Run(_mirrors.Skip(1).Select(actor => HitArea("红镜月环", ShivaActions.KickDonut, actor.Pos, actor.Heading, result =>
                actor.ExecuteActionEffect(ActionId.连锁反射镰形回旋踢_红镜, actor, result.Heading, result.HitActors, 8, 2.1f), Array.Empty<int>())));
        }
    }

    /// <summary>镜中奇遇的镜面布局，同时提供光之失控开场沿用的上一轮站位。</summary>
    internal sealed class MirrorLayout
    {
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

        internal Func<int, SimPosition> BanishPositions(int[] partners, Vector2 boss, float hitboxRadius)
        {
            var near = Spread ? NearBanishSpread(boss, hitboxRadius) : NearBanishStack(boss);
            return slot =>
            {
                if (IsNear(slot))
                    return near(slot);
                var spreadCenter = FarBanishSpreadCenter(slot);
                if (Spread)
                    return SimPosition.Ellipse(spreadCenter, FarSpreadTolerance);

                var midpoint = (spreadCenter + FarBanishSpreadCenter(partners[slot])) * 0.5f;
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
            // H2 沿远红镜方向留在场内，H1 偏离近红镜。D3、D4 站远红镜两侧。
            var spreadOffset = FarSpreadOffsets[slot < 4 ? slot - 2 : slot - 4];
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
