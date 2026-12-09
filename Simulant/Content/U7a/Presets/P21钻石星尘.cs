using Simulant.Content.U7a.Abilities;
using Simulant.Core.Entity;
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
using static Simulant.Utils.Maths.Angles;

namespace Simulant.Content.U7a.Presets
{
    [PhaseSelectionOrder(2.1)]
    internal sealed class P21钻石星尘 : U7aPreset
    {
        private readonly IcePuddles _icePuddles = new IcePuddles();

        public override PhaseData Phase => Scene.P2;
        protected override void PrepareBosses(Action<SimActor> ready)
            => Eden.PrepareIceMaiden(Center, 0, lightForm: false, ready: ready);

        public override string Name => "P2-1 钻石星尘";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 26);
        public override string Description => "钢铁月环 + 扇形/冰花，击退后分摊放圈，处理背对、滑冰、双剑技。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { U7aExerciseOptions.Player() };

        private const double SouthernJumpAt = -1.367;

        protected override double OpeningLeadIn => -SouthernJumpAt;

        public P21钻石星尘() : base(24, 9707)
        {
        }

        protected override void PrepareExercise()
            => AssignPositions(Random.Next(2) == 0, Random.Next(2) == 0,
                Random.Next(2) == 0, Random.Next(4), Random.Next(8), Random.Next(8));

        protected override SimPosition InitialPartyPosition(int slot) => OpeningArea(Center, slot);

        protected override void SchedulePrelude()
        {
            BeforeOpening(SouthernJumpAt, () =>
            {
                Shiva.ActorControl(ActorControlCategory.SetModelState, 4);
                Eden.SetTankTarget(Shiva);
            }, "冰巫女仇恨及初始形态");
            BeforeOpening(SouthernJumpAt, StartSouthernJump, "冰巫女跳向南侧");
            BeforeOpening(-0.567, FinishSouthernJump, "冰巫女在南侧落地");
            BeforeOpening(-0.455, () => AttackTopEnmity(ActionId.攻撃_冰巫女), "冰巫女普攻");
        }

        private const float MaxTolerance = 2;
        private static readonly int[] Cardinal = { 0, 6, 2, 4, 2, 4, 0, 6 };
        private static readonly (int Start, int Step)[] TrailAngles =
        {
            (160, -32), (135, -25), (90, -20), (45, 25)
        };

        internal bool Axe { get; private set; }
        internal bool FrontFirst { get; private set; }
        internal bool SecondSafeBehind => !FrontFirst;
        internal bool ReflectionOnKnockbackAxis => TrailCase == 0;
        internal int First { get; private set; }
        internal int Reflection { get; private set; }
        internal int Gaze { get; private set; }
        internal int[] Marked { get; private set; }
        internal int[] Unmarked { get; private set; }
        internal int[] IcicleDirections { get; private set; }

        internal void AssignPositions(bool axe, bool frontFirst, bool markersOnDamageDealers, int first, int reflection, int gaze)
        {
            Axe = axe;
            FrontFirst = frontFirst;
            First = first % 4;
            Reflection = reflection;
            Gaze = gaze;
            Marked = Enumerable.Range(markersOnDamageDealers ? 4 : 0, 4).ToArray();
            Unmarked = Enumerable.Range(markersOnDamageDealers ? 0 : 4, 4).ToArray();
            IcicleDirections = new[] { First, First + 4 }.Concat(Enumerable.Range(0, 8).Where(dir => dir % 2 != First % 2))
                .Concat(new[] { (First + 2) % 8, (First + 6) % 8 }).ToArray();
        }

        internal static Vector2 At(int direction, float radius) => AtDegrees(direction * 45, radius);

        private static Vector2 AtDegrees(int angle, float radius)
        {
            var heading = Math.PI + angle * Math.PI / 180;
            return new Vector2((float)Math.Sin(heading), (float)Math.Cos(heading)) * radius;
        }

        internal SimPosition OpeningArea(Vector2 center, int slot)
            => SimPosition.Ellipse(center + At((int)U7aPartyPositions.EightWayDirection(slot), 4), MaxTolerance);

        internal SimPosition KickArea(Vector2 center, int slot)
        {
            var marked = Marked.Contains(slot);
            var radius = Axe ? (marked ? 19.2f : 17f) : marked ? 3.4f : 1.7f;
            var tolerance = Axe ? (marked ? 0.65f : 0.7f) : marked ? 0.5f : 0.65f;
            // 钢铁的站位离场心较远，按扇环角点不超过两米预先限幅。
            var angle = Axe ? (marked ? 5.55 : 6.19) : marked ? 7 : 9;
            return BaitArea(center, slot, marked, radius, tolerance, angle);
        }

        internal SimPosition IceMarkerArea(Vector2 center, int slot)
        {
            if (!Marked.Contains(slot))
                return BaitArea(center, slot, false, Axe ? 4.75f : 1.7f, 0.65f, 9);

            // 远端冰花的双十字需要给两处击退落点留出横向通道。
            return BaitArea(center, slot, true, Axe ? 19.2f : 8.05f, 0.55f, Axe ? 1.55 : 3.1);
        }

        private double KnockbackHeading(int group) => Math.PI + Deg(45 * (First + group * 4));

        internal SimPosition KnockbackArea(Vector2 center, int group)
        {
            const float inner = 4;
            // 击退十二米后接近二十米电网，外沿留五厘米用于坐标量化。
            const float outer = 7.95f;
            return SimPosition.AnnularSector(center, (inner + outer) / 2, KnockbackHeading(group), (outer - inner) / 2, Deg(10));
        }

        internal SimPosition FlowerDodgeArea(Vector2 center, int group)
            => SimPosition.AnnularSector(center, 17.35f, KnockbackHeading(group), 0.38f, Deg(2.8));

        private int TrailCase => (Reflection - First + 8) % 4;

        private int TrailIndex(int group)
        {
            var relative = (Reflection - First - group * 4 + 8) % 8;
            return relative >= 4 ? 0 : 1;
        }

        private int StackAngle(int route, int wave)
        {
            var angles = TrailAngles[TrailCase];
            return angles.Start + angles.Step * wave - 180 * route;
        }

        internal SimPosition StackArea(Vector2 center, int group, int wave)
        {
            var route = TrailIndex(group);
            var radius = TrailCase == 0 ? 16f : TrailCase == 3 || TrailCase == 2 && route == 1 ? 18.75f : 18f;
            var heading = Math.PI + Deg(Reflection * 45 + StackAngle(route, wave));
            return SimPosition.AnnularSector(center, radius, heading, radius == 18.75f ? 1.15f : 1.2f, Deg(3.3));
        }

        internal bool StartsBehind(int group) => Math.Cos(Deg(StackAngle(TrailIndex(group), 3))) > 0;

        internal bool IsBehind(Vector2 center, Vector2 position) => Vector2.Dot(position - center, At(Reflection, 1)) > 0;

        private Vector2 IceOffset(float slot, bool behind)
        {
            var axis = At(Reflection, 1);
            var side = behind ? 1 : -1;
            // 同轴时两侧落点横向让开冰圈，给正式滑冰留出穿场通道。
            var aligned = ReflectionOnKnockbackAxis;
            var shift = aligned ? 4.1f * side : 0;
            var distance = aligned ? 15.95f : 16.15f;
            return axis * (distance * side) + new Vector2(axis.Y, -axis.X) * ((slot - 3.5f) * 0.14f + shift);
        }

        internal SimPosition IceArea(Vector2 center, int slot, bool behind)
            => SimPosition.Ellipse(center + IceOffset(slot, behind), 1.04f, 0.8f, Math.PI + Deg(Reflection * 45));

        internal SimPosition IceStartArea(Vector2 center, int group)
        {
            var behind = StartsBehind(group);
            var offset = IceOffset(3.5f, behind);
            var outward = At(Reflection, behind ? 1 : -1);
            var lateral = new Vector2(outward.Y, -outward.X);
            // 同轴与垂轴时，移动起滑区中心给残留留出通道。镜像背后的同轴区域还要留出第一刀的角度。
            if (ReflectionOnKnockbackAxis)
            {
                offset += lateral * 0.5f;
                if (behind)
                    return SimPosition.Ellipse(center + offset + outward * 1.4f, 2, 1.7f, Math.PI + Deg(Reflection * 45));
            }
            else if (TrailCase == 2)
                offset -= lateral * (behind ? 0.75f : 0.45f);
            return SimPosition.Ellipse(center + offset, 2);
        }

        internal SimPosition RayGatherArea(Vector2 center, float hitboxRadius)
        {
            var side = IceOffset(3.5f, SecondSafeBehind);
            var radius = Math.Max(1, hitboxRadius + 0.5f);
            var radialTolerance = Math.Min(1.6f, radius - 0.5f);
            // 目标圈半径取自首领，仍需按实际半径限制最外侧角点。
            var angleLimit = Math.Acos(1 - (MaxTolerance * MaxTolerance - radialTolerance * radialTolerance) /
                (2.0 * radius * (radius + radialTolerance)));
            return SimPosition.AnnularSector(center, radius, Math.Atan2(side.X, side.Y), radialTolerance, Math.Min(Deg(3), angleLimit));
        }

        private SimPosition BaitArea(Vector2 center, int slot, bool marked, float radius, float radialTolerance, double angleTolerance)
        {
            var parity = (First % 2) ^ (marked ? 1 : 0);
            return SimPosition.AnnularSector(center, radius, Math.PI + Deg(45 * (Cardinal[slot] + parity)), radialTolerance, Deg(angleTolerance));
        }

        private const ushort HeavenlyStrikeKnockback = 156;
        private const StatusId ThinIce = StatusId.冰面;
        private const StatusId WeaponState = StatusId.武器状态;
        private const StatusId GazeStun = StatusId.眩晕;
        private const int FlowerHelper = 8;
        private const int ConeHelper = 20;
        private const double KnockbackStartsAt = 26.372;
        private const double GazeAt = 38.040;
        private const double IceFloorAt = 38.162;
        private const double FirstSlideAt = 41.49;
        private const double FirstSword = 44.529;
        private const double SecondSlideAt = 44.59;
        private const double SecondSword = 46.654;
        private const double BossAppearsAt = 50.247;
        private const double SlideDuration = 1.73;
        private const int StackRounds = 4;
        private static double StackHitAt(int wave) => 29.652 + 1.560 * wave;
        private static double PuddleSpawnAt(int wave) => 30.535 + 1.608 * wave;
        private static double PuddleFadeAt(int wave) => 41.259 + 1.566 * wave;
        private static double PuddleRemovalAt(int wave) => wave == StackRounds - 1 ? 48.982 : 44.579 + 1.602 * wave;
        private static readonly ActionArea FlowerCross = ActionArea.Cross(40, 5);
        private static readonly ActionArea FlowerCircle = ActionArea.Circle(5);
        private readonly Vector2[] _flowers = new Vector2[4];
        private readonly bool[] _sliding = new bool[8];
        private SimActor _reflection;
        private bool _bossAppeared;
        private int _lateWalkBackSlot = -1;
        private float _rayHeading;

        private Vector2 ReflectionPoint => Center + At(Reflection, 10);
        private Vector2 GazePoint => Center + At(Gaze, 20);
        private float ReflectionHeading => Heading(Center - ReflectionPoint);
        private static Vector2 SouthernLanding => Center + new Vector2(0, 5);

        protected override void PrepareAdditionalActors(Action ready)
            => Eden.EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 17824,
                BNpcNameId = 13554,
                ModelCharaId = Scene.LightShivaModel,
                LayoutId = 0xA55BF9,
                EventId = _host.ZoneService.ContentDirectorId,
                Pos = new Vector3(Center, 0),
                Heading = 0,
                Level = 100,
                // 国服回放中，镜像提前以此标志生成在场中，显现时不移动。
                DisplayFlags = 0x6000B,
                Targetable = false,
                EnemyListVisibility = false
            }, actor =>
            {
                _reflection = actor;
                ready();
            });

        internal void StartSouthernJump()
            => IceMaidenActions.StartJump(Shiva, SouthernLanding, 0);

        internal void FinishSouthernJump()
            => IceMaidenActions.FinishJump(Shiva, SouthernLanding, 0);

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            AddOpening(timeline);
            AddKickAndIceMarkers(timeline);
            AddKnockbackAndFlowers(timeline);
            AddStackTrail(timeline);
            AddGazeAndIce(timeline);
            AddSwords(timeline);
            AddRay(timeline);
            timeline.At(63.55, Complete, "钻石星尘及神圣射线结束");
            return timeline;
        }

        private void AddOpening(SimTimeline timeline)
        {
            foreach (var time in new[] { 52.290, 60.400, 63.388 })
                timeline.At(time, () => AttackTopEnmity(ActionId.攻撃_冰巫女), "冰巫女普攻");
            timeline.At(0, () =>
            {
                Shiva.ActorMove(Shiva.Pos3D, (float)Math.PI, 90);
                CastFrom(Shiva, ActionId.镜中显影, 2.7f, (float)Math.PI);
            }, "本体转向场中，镜中显影读条");
            timeline.At(2.923, () => Shiva.ExecuteActionEffect(ActionId.镜中显影, Shiva, null, null, 1, 2.1f), "镜中显影结算");
            timeline.At(5.020, () => Map(0, 2, 1), "镜中显影场地变化");
            timeline.At(5.091, () =>
            {
                CastFrom(Shiva, ActionId.钻石星尘, 4.7f);
                Voice(Shiva, 8205523);
            }, "钻石星尘读条及语音");
            timeline.At(6.061, () =>
            {
                Play(_reflection, 4566);
                Eden.EntityManager.SetEnemyListVisibility(_reflection, true);
            }, "巫女的镜像显现");
            timeline.At(9.111, () => Map(0, 8, 4), "镜中显影场效结束");
            timeline.At(10.079, () => Shiva.ExecuteActionEffect(ActionId.钻石星尘, Shiva, null, Eden.Party, 8, 2.6f), "钻石星尘全屏伤害");
        }

        private void AddKickAndIceMarkers(SimTimeline timeline)
        {
            for (var wave = 0; wave < 3; wave++)
            {
                var first = wave == 2 ? 6 : 2 * wave;
                var count = wave == 1 ? 4 : 2;
                AddIcicles(timeline, first, count, 12.704 + 4.0345 * wave, 21.709 + 3.9955 * wave);
            }
            var kick = Axe ? ActionId.阔斧回旋踢 : ActionId.镰形回旋踢;
            timeline.At(12.979, () =>
            {
                _reflection.ActorMove(_reflection.Pos3D, (float)Math.PI, 90);
                CastFrom(_reflection, kick, 5.7f, (float)Math.PI);
                Eden.Yell(_reflection, Axe ? 8205519u : 8205520u, 13554, Axe ? (ushort)18187 : (ushort)18188);
            }, "分身斧踢或镰踢读条与喊话");
            timeline.At(13.165, () =>
            {
                Shiva.SetTargetable(false);
                foreach (var slot in Marked)
                    Icon(slot, 345);
                MoveAll(slot => KickArea(Center, slot), 18.35, 19.78);
            }, "本体不可选中，分配冰石头标和扇形站位");
            timeline.At(13.247, () => Play(Shiva, 4581), "本体隐去");
            timeline.At(14.018, () => _reflection.ActorControl(ActorControlCategory.SetModelAttributes, 249), "回旋踢模型属性");
            timeline.At(18.947, () =>
            {
                IceMaidenActions.Kick(this, _reflection, kick, Axe ? ActionArea.Circle(16) : IceMaidenActions.KickDonut);
                foreach (var slot in Marked)
                    Move(slot, IceMarkerArea(Center, slot), 21.02, 21.30, urgent: true);
            }, "斧踢或镰踢结算与冰石外放");
            timeline.At(19.751, () =>
            {
                Run(光之海啸.Cones(this, PartySnapshot.Capture(Eden.Party), Center, ConeHelper, Unmarked));
                foreach (var slot in Unmarked)
                    Move(slot, IceMarkerArea(Center, slot),
                        21.52, 21.72, urgent: true);
            }, "无标四人引导扇形后躲开首批冰柱");
            timeline.At(20.355, () => _reflection.ActorControl(ActorControlCategory.SetModelAttributes, 252), "恢复镜像模型属性");
            timeline.At(21.288, ResolveIceMarkers, "四枚冰石结算并锁定冰花中心");
        }

        private void AddKnockbackAndFlowers(SimTimeline timeline)
        {
            timeline.At(21.74, () => MoveAll(slot => KnockbackArea(Center, slot % 2), 25.24, KnockbackStartsAt, urgent: true),
                "两队就位等待天降一击");
            timeline.At(22.432, () => _reflection.ExecuteActionEffectAt(ActionId.跳跃_光, new Vector3(ReflectionPoint, -0.0153f),
                Heading(ReflectionPoint - Center), 1.6f), "镜像跳向场边");
            timeline.At(23.138, () => _reflection.ActorSetPos(new Vector3(ReflectionPoint, 0), ReflectionHeading), "镜像跳跃落地");
            timeline.At(23.361, () =>
            {
                Shiva.ActorSetPos(new Vector3(Center, 0), 0);
                CastFlowers();
            }, "本体回到场中，四组冰针开始读条");
            timeline.At(23.447, () => Play(Shiva, 7747), "本体在中央显现");
            timeline.At(23.768, () => CastFrom(_reflection, ActionId.罪神圣_读条, 4.7f, ReflectionHeading), "罪神圣读条");
            timeline.At(25.582, HeavenlyStrike, "天降一击结算");
            timeline.At(28.387, ResolveFlowers, "四个冰花的圆形和双十字结算");
        }

        private void AddStackTrail(SimTimeline timeline)
        {
            timeline.At(28.43, () => MoveToStack(0), "冰花结算后开始第一轮分摊走位");
            timeline.At(28.704, () => Play(Shiva, 4581), "本体再次隐去");
            timeline.At(28.758, () => _reflection.ExecuteActionEffect(ActionId.罪神圣_读条, _reflection, ReflectionHeading, null, 1, 3.1f),
                "罪神圣读条结算");
            timeline.At(30.761, () => Shiva.ActorSetPos(new Vector3(GazePoint, 0), Heading(Center - GazePoint)), "本体移至场边");
            timeline.At(30.847, () => Play(Shiva, 7747), "本体在场边重新出现");
            for (var i = 0; i < StackRounds; i++)
            {
                var wave = i;
                timeline.At(StackHitAt(wave), () =>
                {
                    ResolveStack(wave);
                    if (wave < StackRounds - 1)
                        MoveToStack(wave + 1);
                    else
                        MoveAll(slot => IceStartArea(Center, slot % 2), 37.60, FirstSlideAt, urgent: true);
                }, "双四人罪神圣及冰圈");
            }
        }

        private void AddGazeAndIce(SimTimeline timeline)
        {
            timeline.At(32.916, SwapArmor, "冰光形态交换及副本台词");
            timeline.At(37.73, FaceAway, "假队友背对闪光护甲");
            timeline.At(GazeAt, ArmorEffects, "冰霜护甲和闪光护甲结算");
            timeline.At(IceFloorAt, () =>
            {
                _reflection.ActorControl(ActorControlCategory.SetModelAttributes, 240);
                Map(23, 32, 16);
            }, "场地结冰");
            timeline.At(38.282, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    Status(slot, ThinIce, 12, 0x140);
            }, "施加冰面状态");
            // 180° 同轴时本体脚下可能有冰圈，跳过读条前的随机穿场。
            if (!ReflectionOnKnockbackAxis)
                timeline.At(IceFloorAt + 1, () => TryExtraSlide(FirstSlideAt), "冰面生成一秒后的随机提前滑冰");
        }

        private void AddIcicles(SimTimeline timeline, int first, int count, double castAt, double hitAt)
        {
            timeline.At(castAt, () =>
            {
                for (var i = first; i < first + count; i++)
                {
                    var center = Center + At(IcicleDirections[i], 16);
                    CastFrom(Helper(i, center, Heading(Center - center)), ActionId.冰柱冲击, 8.7f, ground: center);
                }
            }, "冰柱冲击预兆");
            timeline.At(hitAt, () => Run(Enumerable.Range(first, count).Select(index =>
            {
                var position = Center + At(IcicleDirections[index], 16);
                return HitArea("冰柱冲击", ActionArea.Circle(10), position, 0, result =>
                    GroundEffect(index, ActionId.冰柱冲击, position, result.HitActors), Array.Empty<int>());
            })), "冰柱冲击结算");
        }

        private void ResolveIceMarkers()
        {
            var snapshot = PartySnapshot.Capture(Eden.Party);
            Run(Marked.Select((slot, i) =>
            {
                var position = _flowers[i] = snapshot.Get(slot).Position;
                var mechanic = HitArea("冰石分散", FlowerCircle, position, 0, result =>
                {
                    GroundEffect(ConeHelper + i, ActionId.冰石, position, result.HitActors);
                    Vulnerability(result, Helpers[ConeHelper + i], 1.956f);
                }, new[] { slot });
                mechanic.LockedSnapshot = snapshot;
                return (SimMechanic)mechanic;
            }));
        }

        private void CastFlowers()
        {
            for (var i = 0; i < _flowers.Length; i++)
            {
                var index = FlowerHelper + 3 * i;
                for (var shape = 0; shape < 3; shape++)
                    CastFrom(Helper(index + shape, _flowers[i], shape == 2 ? -(float)Math.PI / 4 : 0),
                        shape == 0 ? ActionId.冰针_圆形 : ActionId.冰针_十字, 4.7f);
            }
        }

        private void ResolveFlowers()
        {
            Run(Enumerable.Range(0, 12).Select(i =>
            {
                var helper = Helpers[FlowerHelper + i];
                var heading = i % 3 == 2 ? -(float)Math.PI / 4 : 0;
                var position = _flowers[i / 3];
                var circle = i % 3 == 0;
                return HitArea("冰针", circle ? FlowerCircle : FlowerCross, position, heading, result =>
                    helper.ExecuteActionEffect(circle ? ActionId.冰针_圆形 : ActionId.冰针_十字, helper, heading, result.HitActors, 8, 2.1f),
                    Array.Empty<int>());
            }));
        }

        private void HeavenlyStrike()
        {
            Shiva.ExecuteActionEffect(ActionId.天降一击, Shiva, 0, Eden.Party, 8, 3.1f);
            // 效果项 0x1F 指向 Knockback 156；本机在结算包后约 0.79 秒开始位移。
            SimKnockback.Resolve(Scheduler, Eden.Party, KnockbackEffect.RadialFromRow(Center, HeavenlyStrikeKnockback),
                movementAt: Origin + KnockbackStartsAt,
                // 强制移动开始后排队，队友实际落地就能向场边躲冰花。
                afterMovement: () => MoveAll(slot => FlowerDodgeArea(Center, slot % 2), 28.24, 28.42, urgent: true),
                name: "天降一击径向击退");
        }

        private void MoveToStack(int wave)
            => MoveAll(slot => StackArea(Center, slot % 2, wave),
                StackHitAt(wave) - 0.12, StackHitAt(wave) + 0.02, urgent: true);

        private void ResolveStack(int wave)
        {
            var snapshot = PartySnapshot.Capture(Eden.Party);
            Run(Enumerable.Range(0, 2).Select(i =>
            {
                var group = Enumerable.Range(0, 4).Select(index => i + 2 * index).ToArray();
                var position = snapshot.Get(2 + i).Position;
                var mechanic = HitArea("罪神圣四人分摊", ActionArea.Circle(6), position, 0, result =>
                {
                    GroundEffect(ConeHelper + i, ActionId.罪神圣_分摊, position, result.HitActors, 1.6f);
                    Vulnerability(result, Helpers[ConeHelper + i], 0.956f);
                    _icePuddles.Add(this, 2 * wave + i, position, 6, PuddleSpawnAt(wave), PuddleFadeAt(wave), PuddleRemovalAt(wave));
                }, group);
                mechanic.LockedSnapshot = snapshot;
                return (SimMechanic)mechanic;
            }));
        }

        private void SwapArmor()
        {
            // 交换形态后两人的武器状态均为常驻。
            const ushort iceTransformation = 540;
            _reflection.ActorControl(ActorControlCategory.StanceChange, 17);
            _reflection.ActorControl(ActorControlCategory.GainEffect, (uint)WeaponState, iceTransformation);
            if (_host.ZoneService.ContentDirectorId == 0x800375BF)
                Eden.Party[Self].ActorControlSelf(ActorControlCategory.DirectorUpdate, 0x800375BF, 0x80000027,
                    4, 2, 12809, Shiva.Id);

            var shiva = Shiva;
            shiva.ActorControl(ActorControlCategory.SetModelAttributes, Scene.LightShivaModelAttributes);
            shiva.ActorControl(ActorControlCategory.StanceChange, 44);
            shiva.ActorControl(ActorControlCategory.GainEffect, (uint)WeaponState, Scene.LightShivaTransformation);
            _reflection.SetStatus(WeaponState, 0, iceTransformation);
            shiva.SetStatus(WeaponState, 0, Scene.LightShivaTransformation);
        }

        private void FaceAway()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                if (slot == Self)
                    continue;
                var actor = Eden.Party[slot];
                actor.SuspendBehavior(0.65);
                actor.ActorMove(actor.Pos3D, Heading(actor.Pos - GazePoint), 0);
            }
        }

        private void ArmorEffects()
        {
            var frost = Helper(22, ReflectionPoint, ReflectionHeading);
            frost.ExecuteActionEffect(ActionId.冰霜护甲, frost, ReflectionHeading, null, 1, 2.1f);
            var look = Helper(23, GazePoint, Heading(Center - GazePoint));
            var hit = PartySnapshot.Capture(Eden.Party).Members.Where(player =>
                P31时间压缩绝.FacingGaze(player.Actor, player.Position, GazePoint)).ToArray();
            look.ExecuteActionEffect(ActionId.闪光护甲, look, look.Heading, hit.Select(player => player.Actor), 8, 2.1f);
            if (hit.Length == 0)
                return;
            Scheduler.ScheduleRelativeToNode(0.237, () =>
            {
                foreach (var player in hit)
                {
                    RefreshStatus(player.Slot, GazeStun, 10, look);
                    player.Actor.SuspendBehavior(10);
                }
                ApplyDamageDown(hit.Select(player => player.Slot), look);
            }, "闪光护甲施加眩晕和伤害降低", finishOnMechanicFailure: true);
            Report(MechanicError.Rule("闪光护甲", hit.Select(player => player.Slot), "结算时面朝了闪光护甲。"));
        }

        private void AddSwords(SimTimeline timeline)
        {
            var front = FrontFirst;
            var firstAction = front ? ActionId.静寂的双剑技_读条 : ActionId.闲寂的双剑技_读条;
            var secondAction = front ? ActionId.静寂的双剑技_结算 : ActionId.闲寂的双剑技_结算;
            timeline.At(41.020, () =>
            {
                _reflection.ActorControl(ActorControlCategory.SetModelAttributes, 243);
                Eden.LogNpcYell(_reflection.Id, 13554, front ? (ushort)18189 : (ushort)18190);
            }, "双剑技喊话与模型属性");
            timeline.At(41.083, () =>
            {
                CastFrom(_reflection, firstAction, 3.2f, SwordHeading(front));
                Voice(_reflection, front ? 8205521u : 8205522u);
                Play(Shiva, 4581);
            }, "双剑技第一击读条，本体隐去");
            timeline.At(FirstSlideAt, () => SlideParty(front, SecondSlideAt), "滑到双剑第一击的安全侧");
            timeline.At(FirstSword, () => ResolveSword(firstAction, front, 2.1f), "双剑技第一击");
            timeline.At(SecondSlideAt, () => SlideParty(SecondSafeBehind, BossAppearsAt), "滑到双剑第二击的安全侧");
            timeline.At(45.291, () => _reflection.ActorControl(ActorControlCategory.SetModelState, 5), "双剑技第二击蓄力姿态");
            timeline.At(46.595, () => _reflection.ActorControl(ActorControlCategory.SetModelAttributes, 240), "恢复双剑模型属性");
            timeline.At(SecondSword, () =>
            {
                ResolveSword(secondAction, !front, 3.1f);
                TryExtraSlide(BossAppearsAt, walkBack: true);
            }, "双剑技第二击及随机额外滑冰");
            timeline.At(47.404, () => _reflection.ActorControl(ActorControlCategory.SetModelState, 0), "双剑技姿态恢复");
            timeline.At(49.712, () =>
            {
                Play(_reflection, 4580);
                Eden.EntityManager.SetEnemyListVisibility(_reflection, false);
            }, "镜像退场");
            timeline.At(50.139, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    ClearStatus(slot, ThinIce);
                Map(23, 0x40, 1);
                Shiva.ActorSetPos(new Vector3(Center, 0), (float)Math.PI);
                Shiva.SetTargetable(true);
            }, "恢复普通地面、本体归位并可选中");
            timeline.At(BossAppearsAt, () =>
            {
                Play(Shiva, 7747);
                if (!Shiva.Entity.IsTargetable)
                    Shiva.SetTargetable(true);
                _bossAppeared = true;
                for (var slot = 0; slot < 8; slot++)
                    if (!_sliding[slot])
                        MoveToRay(slot);
            }, "本体显现及同侧神圣射线站位");
            timeline.At(51.0, () => Eden.EntityManager.Delete(_reflection), "回收巫女的镜像");
        }

        private float SwordHeading(bool front) => front ? ReflectionHeading : Heading(ReflectionPoint - Center);

        private void ResolveSword(ActionId action, bool front, float animationLock)
            => Run(HitArea("双剑技", ActionArea.Cone(front ? 30 : 40, front ? 270 : 90), ReflectionPoint, SwordHeading(front),
                result => _reflection.ExecuteActionEffect(action, _reflection, ReflectionHeading, result.HitActors, 8, animationLock),
                Array.Empty<int>()));

        private bool CanSlide(int slot)
        {
            if (slot == Self || _sliding[slot])
                return false;
            var actor = Eden.Party[slot];
            return actor.IsActive && !actor.MovementLocked && actor.Entity.HP != 0;
        }

        private void TryExtraSlide(double holdUntil, bool walkBack = false)
        {
            if (Random.Next(3) != 0)
                return;
            var candidates = Enumerable.Range(0, 8).Where(CanSlide).ToArray();
            if (candidates.Length == 0)
                return;
            var slot = candidates[Random.Next(candidates.Length)];
            var behind = IsBehind(Center, Eden.Party[slot].Pos);
            if (walkBack)
                _lateWalkBackSlot = slot;
            Slide(slot, !behind, holdUntil);
        }

        private void SlideParty(bool behind, double holdUntil)
        {
            foreach (var slot in Enumerable.Range(0, 8).Where(CanSlide))
            {
                var actor = Eden.Party[slot];
                if (IsBehind(Center, actor.Pos) == behind)
                    actor.SuspendBehavior(Math.Max(0, holdUntil - Now));
                else
                    Slide(slot, behind, holdUntil);
            }
        }

        private void Slide(int slot, bool behind, double holdUntil)
        {
            var actor = Eden.Party[slot];
            actor.SuspendBehavior(Math.Max(SlideDuration, holdUntil - Now));
            var destination = new Vector3(IceArea(Center, slot, behind).Sample(Random), actor.Pos3D.Z);
            var heading = Heading(new Vector2(destination.X, destination.Y) - actor.Pos);
            var xy = (uint)PacketCodec.EncodeUShortCoord(destination.X) << 16 | PacketCodec.EncodeUShortCoord(destination.Z);
            var zh = (uint)PacketCodec.EncodeUShortCoord(destination.Y) << 16 | PacketCodec.EncodeUShortHeading(heading);
            // 网络队友沿回放的 0xDF / 0xEF 分支播放滑冰；本机由冰面状态保留玩家控制。
            _sliding[slot] = true;
            actor.ActorControl(ActorControlCategory.PlayRemoteTimelineMove, xy, zh, 1, 3788);
            Scheduler.ScheduleAfter(SlideDuration, () =>
            {
                _sliding[slot] = false;
                if (!actor.IsActive)
                    return;
                actor.ActorControl(ActorControlCategory.FinishTimelineMoveAtServerPosition);
                actor.ActorSetPos(destination, heading);
                if (!Scheduler.IsDrainingFailure && _bossAppeared)
                    MoveToRay(slot);
            }, "滑冰落点同步", finishOnMechanicFailure: true);
        }

        private void MoveToRay(int slot)
        {
            if (slot == Self)
                return;
            var actor = Eden.Party[slot];
            if (!actor.IsActive || actor.Entity.HP == 0)
                return;
            var melee = SimJobActions.For(actor.Job)?.Melee == true;
            if (melee && slot != _lateWalkBackSlot)
                actor.GapCloseForMechanic(Origin + 58.2);
            else
                Move(slot, RayGatherArea(Center, Shiva.Entity.HitboxRadius), 55.8, 58.2, urgent: true);
        }

        private void AddRay(SimTimeline timeline)
        {
            timeline.At(52.409, () => CastFrom(Shiva, ActionId.神圣射线_读条, 4.7f), "神圣射线读条");
            timeline.At(57.368, () => Shiva.ExecuteActionEffect(ActionId.神圣射线_读条, Shiva, null, null, 1, 0.4f), "神圣射线读条结算");
            timeline.At(57.942, () =>
            {
                // 射线特效跟随本体模型。按回放在结算前同步转向，再用同一朝向判定。
                _rayHeading = Heading(Eden.Party[0].JudgementPosition - Center);
                Shiva.ActorMove(Shiva.Pos3D, _rayHeading, 90);
            }, "神圣射线锁定面向");
            timeline.At(58.068, () =>
                Run(HitArea("神圣射线直线分摊", ActionArea.Rectangle(65, 6), Center, _rayHeading,
                    result => Shiva.ExecuteActionEffect(ActionId.神圣射线_结算, Shiva, _rayHeading, result.HitActors, 8, 3.1f),
                    Enumerable.Range(0, 8).ToArray())), "神圣射线直线分摊结算");
        }
    }
}
