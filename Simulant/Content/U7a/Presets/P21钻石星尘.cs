using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.StatusDefs;
using Simulant.Content.U7a.Entities;
using Simulant.Content.U7a.Mechanics;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game;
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
    [PhaseSelectionOrder(2.1)]
    internal sealed class P21钻石星尘 : U7aPreset
    {
        private readonly IcePuddles _icePuddles = new IcePuddles();

        public override PhaseData Phase => Scene.P2;
        protected override SimActor PrepareBosses()
            => Scene.PrepareIceMaiden(Center, 0, lightForm: false);

        public override string Name => "P2-1 钻石星尘";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 26);
        public override string Description => "钢铁月环 + 扇形/冰花，击退后分摊放圈，处理背对、滑冰、双剑技。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> 
        { 
            Role8Option()
        };

        private const double SouthernJumpAt = -1.367;

        protected override double OpeningLeadIn => -SouthernJumpAt;

        // 从第二批冰柱读条到结算，两批冰柱共取用 6 个假人，扇形和冰石各取用 4 个，冰针取用 12 个。
        public P21钻石星尘() : base(26)
        {
        }

        protected override void PrepareExercise()
            => AssignPositions(Random.Next(2) == 0, Random.Next(2) == 0,
                Random.Next(2) == 0, Random.Next(4), Random.Next(8), Random.Next(8));

        protected override SimPosition InitialPartyPosition(int slot) => OpeningArea(Center, slot);

        protected override void BeforeMainTimeline()
        {
            ScheduleAtOrNow(SouthernJumpAt, () =>
            {
                Scene.Shiva.ActorControl(ActorControlCategory.SetModelState, 4);
                Scene.SetTankTarget(Scene.Shiva);
            }, "冰巫女仇恨及初始形态");
            ScheduleAtOrNow(SouthernJumpAt, () => Scene.StartJump(Scene.Shiva, SouthernLanding, 0), "冰巫女跳向南侧");
            ScheduleAtOrNow(-0.567, () => Scene.FinishJump(Scene.Shiva, SouthernLanding, 0), "冰巫女在南侧落地");
            ScheduleAtOrNow(-0.455, () => AttackTopEnmity(Actions.AutoAttack_P2), "冰巫女普攻");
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

        internal SimPosition OpeningArea(Vector2 center, int slot)
            => SimPosition.Ellipse(center + PolarDir8(4, P2SpreadDir8[slot]), MaxTolerance);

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

        private double KnockbackHeading(int group) => (First + group * 4).Dir8ToRad();

        internal SimPosition KnockbackArea(Vector2 center, int group)
        {
            const float inner = 4;
            // 击退十二米后接近二十米电网，外沿留五厘米用于坐标量化。
            const float outer = 7.95f;
            return SimPosition.AnnularSector(center, (inner + outer) / 2, KnockbackHeading(group), (outer - inner) / 2, 10.Deg());
        }

        internal SimPosition FlowerDodgeArea(Vector2 center, int group)
            => SimPosition.AnnularSector(center, 17.35f, KnockbackHeading(group), 0.38f, 2.8.Deg());

        private int TrailCase => Mod(Reflection - First, 4);

        private int TrailIndex(int group)
        {
            var relative = Mod(Reflection - First - group * 4, 8);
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
            var heading = StackAngle(route, wave).Deg().ToWorldHeading(ReflectionHeading);
            return SimPosition.AnnularSector(center, radius, heading, radius == 18.75f ? 1.15f : 1.2f, 3.3.Deg());
        }

        internal bool StartsBehind(int group) => Math.Abs(StackAngle(TrailIndex(group), 3)) < 90;

        internal bool IsBehind(Vector2 center, Vector2 position) => Vector2.Dot(position - center, PolarDir8(1, Reflection)) > 0;

        private Vector2 IceOffset(float slot, bool behind)
        {
            var side = behind ? 1 : -1;
            // 同轴时两侧落点横向让开冰圈，给正式滑冰留出穿场通道。
            var aligned = ReflectionOnKnockbackAxis;
            var shift = aligned ? 4.1f * side : 0;
            var distance = aligned ? 15.95f : 16.15f;
            return PolarDir8(distance * side, Reflection) + PolarDir8((slot - 3.5f) * 0.14f + shift, Reflection + 2);
        }

        internal SimPosition IceArea(Vector2 center, int slot, bool behind)
            => SimPosition.Ellipse(center + IceOffset(slot, behind), 1.04f, 0.8f, Reflection.Dir8ToRad());

        internal SimPosition IceStartArea(Vector2 center, int group)
        {
            var behind = StartsBehind(group);
            var offset = IceOffset(3.5f, behind);
            var dir8 = behind ? Reflection : Reflection + 4;
            var lateral = PolarDir8(1, dir8 + 2);
            // 同轴与垂轴时，移动起滑区中心给残留留出通道。镜像背后的同轴区域还要留出第一刀的角度。
            if (ReflectionOnKnockbackAxis)
            {
                offset += lateral * 0.5f;
                if (behind)
                    return SimPosition.Ellipse(center + offset + PolarDir8(1.4f, dir8), 2, 1.7f, Reflection.Dir8ToRad());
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
            // 集合区对齐近战突进落点；半径 8.5 米时，径向 ±1.6 米、角度 ±3° 的外侧角点距中点约 1.67 米。
            return SimPosition.AnnularSector(center, radius, side.Heading(), radialTolerance, 3.Deg());
        }

        private SimPosition BaitArea(Vector2 center, int slot, bool marked, float radius, float radialTolerance, double angleTolerance)
        {
            var parity = (First % 2) ^ (marked ? 1 : 0);
            return SimPosition.AnnularSector(center, radius, (Cardinal[slot] + parity).Dir8ToRad(), radialTolerance, angleTolerance.Deg());
        }

        private const ushort HeavenlyStrikeKnockback = 156;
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
        private readonly bool[] _sliding = new bool[8];
        private SimActor _reflection;
        private bool _bossAppeared;
        private int _lateWalkBackSlot = -1;
        private float _rayHeading;

        private Vector2 ReflectionPoint => Center + PolarDir8(10, Reflection);
        private float ReflectionHeading => (float)(Reflection + 4).Dir8ToRad();
        private Vector2 GazePoint => Center + PolarDir8(20, Gaze);
        private float GazeHeading => (float)(Gaze + 4).Dir8ToRad();
        private static Vector2 SouthernLanding => Center + new Vector2(0, 5);

        protected override void PrepareAdditionalActors()
        {
            // 镜像提前在场中生成，显现时留在原位。
            var spec = Scene.MechanicSpec(17824, 13554, Scene.LightShivaModel, 0xA55BF9, Center, 0);
            spec.EventId = _host.ZoneService.ContentDirectorId;
            spec.DisplayFlags = 0x6000B;
            _reflection = Scene.EntityManager.PrepareNpc(spec);
        }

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
                timeline.At(time, () => AttackTopEnmity(Actions.AutoAttack_P2), "冰巫女普攻");
            timeline.At(0, () =>
            {
                Scene.Shiva.ActorMove(Scene.Shiva.Pos3D, πf, 90);
                Scene.Shiva.Cast(Actions.镜中显影, heading: πf);
            }, "本体转向场中，镜中显影读条");
            timeline.At(5.020, () => Scene.PlayMapEffect(0, 2, 1), "镜中显影场地变化");
            timeline.At(5.091, () =>
            {
                Scene.Shiva.Cast(Actions.钻石星尘);
                Scene.Shiva.PlayVoice(8205523);
            }, "钻石星尘读条及语音");
            timeline.At(6.061, () =>
            {
                _reflection.PlayTimeline(4566);
                _reflection.SetEnemyListVisibility(true);
            }, "巫女的镜像显现");
            timeline.At(9.111, () => Scene.PlayMapEffect(0, 8, 4), "镜中显影场效结束");
        }

        private void AddKickAndIceMarkers(SimTimeline timeline)
        {
            for (var wave = 0; wave < 3; wave++)
            {
                var first = wave == 2 ? 6 : 2 * wave;
                var count = wave == 1 ? 4 : 2;
                AddIcicles(timeline, first, count, 12.704 + 4.0345 * wave, 21.709 + 3.9955 * wave);
            }
            var kick = Axe ? Actions.阔斧回旋踢 : Actions.镰形回旋踢;
            timeline.At(12.979, () =>
            {
                _reflection.ActorMove(_reflection.Pos3D, πf, 90);
                _reflection.BeginCast(kick, πf);
                Scene.Yell(_reflection, Axe ? 8205519u : 8205520u, 13554, Axe ? (ushort)18187 : (ushort)18188);
            }, "分身斧踢或镰踢读条与喊话");
            timeline.At(13.165, () =>
            {
                Scene.Shiva.SetTargetable(false);
                foreach (var slot in Marked)
                    Icon(slot, 345);
                MoveAll(slot => KickArea(Center, slot), 18.35, 19.78);
            }, "本体不可选中，分配冰石头标和扇形站位");
            timeline.At(13.247, () => Scene.Shiva.PlayTimeline(4581), "本体隐去");
            timeline.At(14.018, () => _reflection.ActorControl(ActorControlCategory.SetModelAttributes, 249), "回旋踢模型属性");
            timeline.At(18.947, () =>
            {
                Scene.Run(AvoidFrom(Axe ? "斧踢" : "镰踢月环", kick, _reflection));
                foreach (var slot in Marked)
                    Move(slot, IceMarkerArea(Center, slot), 21.02, 21.30, urgent: true);
            }, "斧踢或镰踢结算与冰石外放");
            timeline.At(19.751, () =>
            {
                光之海啸.Resolve(this, (Center, Unmarked));
                foreach (var slot in Unmarked)
                    Move(slot, IceMarkerArea(Center, slot),
                        21.52, 21.72, urgent: true);
            }, "无标四人引导扇形后躲开首批冰柱");
            timeline.At(20.355, () => _reflection.ActorControl(ActorControlCategory.SetModelAttributes, 252), "恢复镜像模型属性");
        }

        private void AddKnockbackAndFlowers(SimTimeline timeline)
        {
            timeline.At(21.74, () => MoveAll(slot => KnockbackArea(Center, slot % 2), 25.24, KnockbackStartsAt, urgent: true),
                "两队就位等待天降一击");
            timeline.At(22.432, () => Scene.StartJump(_reflection, ReflectionPoint, (float)Reflection.Dir8ToRad()), "镜像跳向场边");
            timeline.At(23.138, () => _reflection.ActorSetPos(new Vector3(ReflectionPoint, 0), ReflectionHeading), "镜像跳跃落地");
            timeline.At(23.361, () => Scene.Shiva.ActorSetPos(new Vector3(Center, 0), 0), "本体回到场中");
            timeline.At(21.288, 冰花.Build(this, Marked));
            timeline.At(23.447, () => Scene.Shiva.PlayTimeline(7747), "本体在中央显现");
            timeline.At(23.768, () => _reflection.Cast(Actions.罪神圣_读条, heading: ReflectionHeading), "罪神圣读条");
            timeline.At(25.582, HeavenlyStrike, "天降一击结算");
        }

        private void AddStackTrail(SimTimeline timeline)
        {
            timeline.At(28.43, () => MoveToStack(0), "冰花结算后开始第一轮分摊走位");
            timeline.At(28.704, () => Scene.Shiva.PlayTimeline(4581), "本体再次隐去");
            timeline.At(30.761, () => Scene.Shiva.ActorSetPos(new Vector3(GazePoint, 0), GazeHeading), "本体移至场边");
            timeline.At(30.847, () => Scene.Shiva.PlayTimeline(7747), "本体在场边重新出现");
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
                Scene.PlayMapEffect(23, 32, 16);
            }, "场地结冰");
            timeline.At(38.282, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    Status(slot, Statuses.冰面, 0x140);
            }, "施加冰面状态");
            // 180° 同轴时本体脚下可能有冰圈，跳过读条前的随机穿场。
            if (!ReflectionOnKnockbackAxis)
                timeline.At(IceFloorAt + 1, () => TryExtraSlide(FirstSlideAt), "冰面生成一秒后的随机提前滑冰");
        }

        private void AddIcicles(SimTimeline timeline, int first, int count, double castAt, double hitAt)
        {
            var icicles = new AreaCheck[count];
            timeline.At(castAt, CastIcicles, "冰柱冲击预兆");
            timeline.At(hitAt, () => Scene.Run(icicles), "冰柱冲击结算");

            void CastIcicles()
            {
                for (var i = 0; i < count; i++)
                {
                    var dir8 = IcicleDirections[first + i];
                    var center = Center + PolarDir8(16, dir8);
                    var caster = Scene.NextDummy(center, (float)(dir8 + 4).Dir8ToRad());
                    caster.BeginCastUntargeted(Actions.冰柱冲击, new Vector3(center, 0));
                    var hit = AvoidArea("冰柱冲击", Actions.冰柱冲击, center, 0, MechanicFailureSeverity.Warning);
                    hit.Visual = Resolve;
                    icicles[i] = hit;

                    void Resolve(CheckResult result)
                    {
                        caster.ActorSetPos(new Vector3(center, 0), 0);
                        result.ApplyAt(caster, Actions.冰柱冲击, Scene.Ground(center));
                    }
                }
            }
        }

        private void HeavenlyStrike()
        {
            var hit = Scene.Shiva.Execute(Actions.天降一击, heading: 0);
            // 效果项 0x1F 指向 Knockback 156；本机在结算包后约 0.79 秒开始位移。
            SimKnockback.Resolve(Scheduler, hit.HitActors, KnockbackEffect.RadialFromRow(Center, HeavenlyStrikeKnockback),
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
            var snapshot = Scene.Snapshot();
            Scene.Run(snapshot, Stack(0), Stack(1));

            AreaCheck Stack(int side)
            {
                var group = Enumerable.Range(0, 4).Select(index => side + 2 * index).ToArray();
                var position = snapshot.Get(2 + side).Position;
                var hit = GroundHit("罪神圣四人分摊", Actions.罪神圣_分摊, position, group);
                hit.Visual += _ => _icePuddles.Add(this, 2 * wave + side, position,
                    PuddleSpawnAt(wave), PuddleFadeAt(wave), PuddleRemovalAt(wave));
                return hit;
            }
        }

        private void SwapArmor()
        {
            // 交换形态后两人的武器状态均为常驻。
            const ushort iceTransformation = 540;
            _reflection.ActorControl(ActorControlCategory.StanceChange, 17);
            _reflection.ActorControl(ActorControlCategory.GainEffect, Statuses.武器状态.Id, iceTransformation);
            if (_host.ZoneService.ContentDirectorId == 0x800375BF)
                Scene.Party[Self].ActorControlSelf(ActorControlCategory.DirectorUpdate, 0x800375BF, 0x80000027,
                    4, 2, 12809, Scene.Shiva.Id);

            var shiva = Scene.Shiva;
            shiva.ActorControl(ActorControlCategory.SetModelAttributes, Scene.LightShivaModelAttributes);
            shiva.ActorControl(ActorControlCategory.StanceChange, 44);
            shiva.ActorControl(ActorControlCategory.GainEffect, Statuses.武器状态.Id, Scene.LightShivaTransformation);
            _reflection.SetStatus(Statuses.武器状态, iceTransformation, _reflection);
            shiva.SetStatus(Statuses.武器状态, Scene.LightShivaTransformation, shiva);
        }

        private void FaceAway()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                if (slot == Self)
                    continue;
                var actor = Scene.Party[slot];
                actor.SuspendBehavior(0.65);
                actor.ActorMove(actor.Pos3D, (float)GazePoint.HeadingTo(actor.Pos), 0);
            }
        }

        private void ArmorEffects()
        {
            Scene.NextDummy(ReflectionPoint, ReflectionHeading).Execute(Actions.冰霜护甲, heading: ReflectionHeading);
            var look = Scene.NextDummy(GazePoint, GazeHeading);
            var result = look.Execute(Actions.闪光护甲);
            if (result.Hits.Count == 0)
                return;
            Scheduler.ScheduleRelativeToNode(0.237, Stun, "闪光护甲施加眩晕和伤害降低", finishOnMechanicFailure: true);
            Report(MechanicError.Rule("闪光护甲", result.Hits.Select(player => player.Slot), "结算时面朝了闪光护甲。"));

            void Stun()
            {
                foreach (var player in result.Hits)
                {
                    player.Actor.RefreshStatus(Statuses.眩晕.Duration(10), source: look);
                    player.Actor.SuspendBehavior(10);
                }
                ApplyDamageDown(result);
            }
        }

        private void AddSwords(SimTimeline timeline)
        {
            var front = FrontFirst;
            var firstAction = front ? Actions.静寂的双剑技_读条 : Actions.闲寂的双剑技_读条;
            var secondAction = front ? Actions.静寂的双剑技_结算 : Actions.闲寂的双剑技_结算;
            timeline.At(41.020, () =>
            {
                _reflection.ActorControl(ActorControlCategory.SetModelAttributes, 243);
                Scene.LogNpcYell(_reflection.Id, 13554, front ? (ushort)18189 : (ushort)18190);
            }, "双剑技喊话与模型属性");
            timeline.At(41.083, () =>
            {
                _reflection.BeginCast(firstAction, SwordHeading(front));
                _reflection.PlayVoice(front ? 8205521u : 8205522u);
                Scene.Shiva.PlayTimeline(4581);
            }, "双剑技第一击读条，本体隐去");
            timeline.At(FirstSlideAt, () => SlideParty(front, SecondSlideAt), "滑到双剑第一击的安全侧");
            timeline.At(FirstSword, () => ResolveSword(firstAction, front), "双剑技第一击");
            timeline.At(SecondSlideAt, () => SlideParty(SecondSafeBehind, BossAppearsAt), "滑到双剑第二击的安全侧");
            timeline.At(45.291, () => _reflection.ActorControl(ActorControlCategory.SetModelState, 5), "双剑技第二击蓄力姿态");
            timeline.At(46.595, () => _reflection.ActorControl(ActorControlCategory.SetModelAttributes, 240), "恢复双剑模型属性");
            timeline.At(SecondSword, () =>
            {
                ResolveSword(secondAction, !front);
                TryExtraSlide(BossAppearsAt, walkBack: true);
            }, "双剑技第二击及随机额外滑冰");
            timeline.At(47.404, () => _reflection.ActorControl(ActorControlCategory.SetModelState, 0), "双剑技姿态恢复");
            timeline.At(49.712, () =>
            {
                _reflection.PlayTimeline(4580);
                _reflection.SetEnemyListVisibility(false);
            }, "镜像退场");
            timeline.At(50.139, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    ClearStatus(slot, Statuses.冰面);
                Scene.PlayMapEffect(23, 0x40, 1);
                Scene.Shiva.ActorSetPos(new Vector3(Center, 0), πf);
                Scene.Shiva.SetTargetable(true);
            }, "恢复普通地面、本体归位并可选中");
            timeline.At(BossAppearsAt, () =>
            {
                Scene.Shiva.PlayTimeline(7747);
                if (!Scene.Shiva.Entity.IsTargetable)
                    Scene.Shiva.SetTargetable(true);
                _bossAppeared = true;
                for (var slot = 0; slot < 8; slot++)
                    if (!_sliding[slot])
                        MoveToRay(slot);
            }, "本体显现及同侧神圣射线站位");
            timeline.At(51.0, () => _reflection.Despawn(), "回收巫女的镜像");
        }

        private float SwordHeading(bool front) => front ? ReflectionHeading : (float)Reflection.Dir8ToRad();

        private void ResolveSword(ActionDef action, bool front)
        {
            // 两刀演出都朝分身正面，背后判定只调整伤害范围的方向。
            var hit = AvoidArea("双剑技", action, ReflectionPoint, SwordHeading(front), MechanicFailureSeverity.Warning);
            Scene.Run(hit.From(_reflection, heading: ReflectionHeading));
        }

        private bool CanSlide(int slot)
        {
            if (slot == Self || _sliding[slot])
                return false;
            var actor = Scene.Party[slot];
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
            var behind = IsBehind(Center, Scene.Party[slot].Pos);
            if (walkBack)
                _lateWalkBackSlot = slot;
            Slide(slot, !behind, holdUntil);
        }

        private void SlideParty(bool behind, double holdUntil)
        {
            foreach (var slot in Enumerable.Range(0, 8).Where(CanSlide))
            {
                var actor = Scene.Party[slot];
                if (IsBehind(Center, actor.Pos) == behind)
                    actor.SuspendBehavior(Math.Max(0, holdUntil - Now));
                else
                    Slide(slot, behind, holdUntil);
            }
        }

        private void Slide(int slot, bool behind, double holdUntil)
        {
            var actor = Scene.Party[slot];
            actor.SuspendBehavior(Math.Max(SlideDuration, holdUntil - Now));
            var destination = new Vector3(IceArea(Center, slot, behind).Sample(Random), actor.Pos3D.Z);
            var heading = (float)actor.Pos.HeadingTo(new Vector2(destination.X, destination.Y));
            var xy = (uint)PacketCodec.EncodeUShortCoord(destination.X) << 16 | PacketCodec.EncodeUShortCoord(destination.Z);
            var zh = (uint)PacketCodec.EncodeUShortCoord(destination.Y) << 16 | PacketCodec.EncodeUShortHeading(heading);
            // 网络队友用 0xDF / 0xEF 播放滑冰，本机由冰面状态保留玩家控制。
            _sliding[slot] = true;
            actor.ActorControl(ActorControlCategory.PlayRemoteTimelineMove, xy, zh, 1, 3788);
            Scheduler.ScheduleAfter(SlideDuration, Land, "滑冰落点同步", finishOnMechanicFailure: true);

            void Land()
            {
                _sliding[slot] = false;
                if (!actor.IsActive)
                    return;
                actor.ActorControl(ActorControlCategory.FinishTimelineMoveAtServerPosition);
                actor.ActorSetPos(destination, heading);
                if (!Scheduler.IsDrainingFailure && _bossAppeared)
                    MoveToRay(slot);
            }
        }

        private void MoveToRay(int slot)
        {
            if (slot == Self)
                return;
            var actor = Scene.Party[slot];
            if (!actor.IsActive || actor.Entity.HP == 0)
                return;
            var melee = SimJobActions.For(actor.Job)?.Melee == true;
            if (melee && slot != _lateWalkBackSlot)
                actor.GapCloseForMechanic(Origin + 58.2);
            else
                Move(slot, RayGatherArea(Center, Scene.Shiva.Entity.HitboxRadius), 55.8, 58.2, urgent: true);
        }

        private void AddRay(SimTimeline timeline)
        {
            timeline.At(52.409, () => Scene.Shiva.Cast(Actions.神圣射线_读条), "神圣射线读条");
            timeline.At(57.942, () =>
            {
                // 射线特效跟随本体模型。结算前同步转向，判定使用同一朝向。
                _rayHeading = (float)Center.HeadingTo(Scene.Party[0].JudgementPosition);
                Scene.Shiva.ActorMove(Scene.Shiva.Pos3D, _rayHeading, 90);
            }, "神圣射线锁定面向");
            timeline.At(58.068, ResolveRay, "神圣射线直线分摊结算");

            void ResolveRay()
            {
                var group = Enumerable.Range(0, 8).ToArray();
                Scene.Run(AssignedArea("神圣射线直线分摊", Actions.神圣射线_结算, Center, group, _rayHeading)
                    .From(Scene.Shiva, heading: _rayHeading));
            }
        }
    }
}
