using Simulant.Content.U7a.EntityDefs;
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
        protected override void PrepareBosses()
        {
            Scene.PrepareIceMaiden(Center, 0, lightForm: false);
            Scene.PrepareReflection();
        }

        public override string Name => "P2-1 钻石星尘";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 27);
        public override string Description => "从钻石星尘至双剑技。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option()
        };

        // 以冰巫女跳向南侧为零点，镜中显影起读的时刻。
        internal const double FirstCastAt = 1.367;

        // 第三批冰柱从读条到结算，冰柱共读条 2 次、结算 8 次，
        // 期间还有 4 次冰石、12 次冰针读条和 12 次冰针结算，以及 2 次罪神圣。
        protected override int HelperCount => 40;

        protected override void PrepareExercise()
            => AssignPositions(Random.Next(2) == 0, Random.Next(2) == 0,
                Random.Next(2) == 0, Random.Next(4), Random.Next(8), Random.Next(8));

        protected override SimPosition InitialPartyPosition(int slot) => OpeningArea(Center, slot);

        protected override void LoadSubPresetOptions(PresetConfiguration options) => PrepareExercise();

        protected override void BeforeMainTimeline() => Scene.ShivaP2.SetModelState(Npcs.希瓦战斗姿态);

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
        private bool _bossAppeared;
        private int _lateWalkBackSlot = -1;

        private Vector2 ReflectionPoint => Center + PolarDir8(10, Reflection);
        private float ReflectionHeading => (float)(Reflection + 4).Dir8ToRad();
        private Vector2 GazePoint => Center + PolarDir8(20, Gaze);
        private float GazeHeading => (float)(Gaze + 4).Dir8ToRad();
        private static Vector2 SouthernLanding => Center + new Vector2(0, 5);

        protected override SimTimeline BuildExercise()
            => BuildMechanic().At(FirstCastAt + 63.55, Complete, "钻石星尘及神圣射线结束");

        internal SimTimeline BuildMechanic()
        {
            var timeline = 跳跃.Build(Scene.ShivaP2, Actions.跳跃_光, Scene.Ground(SouthernLanding), 0.800, 0);
            timeline.At(0.912, () => AttackTopEnmity(Scene.ShivaP2, Actions.AutoAttack_P2), "冰巫女普攻");
            timeline.At(FirstCastAt, BuildDiamondDust());
            return timeline;
        }

        private SimTimeline BuildDiamondDust()
        {
            var timeline = new SimTimeline();
            AddOpening(timeline);
            AddKickAndIceMarkers(timeline);
            AddKnockbackAndFlowers(timeline);
            AddStackTrail(timeline);
            AddGazeAndIce(timeline);
            AddSwords(timeline);
            AddRay(timeline);
            return timeline;
        }

        private void AddOpening(SimTimeline timeline)
        {
            foreach (var time in new[] { 52.290, 60.400, 63.388 })
                timeline.At(time, () => AttackTopEnmity(Scene.ShivaP2, Actions.AutoAttack_P2), "冰巫女普攻");
            timeline.At(0, () =>
            {
                Scene.ShivaP2.ActorMove(Scene.ShivaP2.Pos3D, πf, 90);
                Scene.ShivaP2.Cast(Actions.镜中显影, heading: πf);
            }, "本体转向场中，镜中显影读条");
            timeline.At(5.020, () => Scene.PlayMapEffect(0, 2, 1), "镜中显影场地变化");
            timeline.At(5.091, () =>
            {
                Scene.ShivaP2.Cast(Actions.钻石星尘);
                Scene.ShivaP2.PlayVoice(8205523);
            }, "钻石星尘读条及语音");
            timeline.At(6.061, () =>
            {
                Scene.ReflectionP2.PlayTimeline(4566);
                Scene.ReflectionP2.SetEnemyListVisibility(true);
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
                Scene.ReflectionP2.ActorMove(Scene.ReflectionP2.Pos3D, πf, 90);
                Scene.ReflectionP2.BeginCast(kick, heading: πf);
                Scene.ReflectionP2.NpcYell((ushort)(Axe ? 18187 : 18188));
                Scene.ReflectionP2.PlayVoice(Axe ? 8205519u : 8205520u);
            }, "分身斧踢或镰踢读条与喊话");
            timeline.At(13.165, () =>
            {
                Scene.ShivaP2.SetTargetable(false);
                foreach (var slot in Marked)
                    Icon(slot, 345);
                MoveAll(slot => KickArea(Center, slot), (15.5, 18.35), 19.78);
            }, "本体不可选中，分配冰石头标和扇形站位");
            timeline.At(13.247, () => Scene.ShivaP2.PlayTimeline(4581), "本体隐去");
            timeline.At(14.018, () => Scene.ReflectionP2.SetModelAttributes(Npcs.希瓦镰踢部件), "回旋踢模型属性");
            timeline.At(18.947, () =>
            {
                Scene.Run(AvoidFrom(Axe ? "斧踢" : "镰踢月环", kick, Scene.ReflectionP2));
                foreach (var slot in Marked)
                    Move(slot, IceMarkerArea(Center, slot), 21.02, 21.30, urgent: true);
            }, "斧踢或镰踢结算与冰石外放");
            timeline.At(19.751, () =>
            {
                光之海啸.Resolve(this, Center, Unmarked);
                foreach (var slot in Unmarked)
                    Move(slot, IceMarkerArea(Center, slot),
                        21.52, 21.72, urgent: true);
            }, "无标四人引导扇形后躲开首批冰柱");
            timeline.At(20.355, () => Scene.ReflectionP2.SetModelAttributes(Npcs.光巫女.ModelAttributeFlags), "恢复镜像模型属性");
        }

        private void AddKnockbackAndFlowers(SimTimeline timeline)
        {
            timeline.At(21.74, () => MoveAll(slot => KnockbackArea(Center, slot % 2), (23.8, 25), 28.42),
                "两队就位等待天降一击");
            timeline.At(22.432, () => Scene.ReflectionP2.ExecuteAt(Actions.跳跃_光, Scene.Ground(ReflectionPoint),
                (float)Reflection.Dir8ToRad()), "镜像跳向场边");
            timeline.At(23.138, () => Scene.ReflectionP2.ActorSetPos(new Vector3(ReflectionPoint, 0), ReflectionHeading), "镜像跳跃落地");
            timeline.At(23.361, () => Scene.ShivaP2.ActorSetPos(new Vector3(Center, 0), 0), "本体回到场中");
            foreach (var slot in Marked)
                timeline.At(21.288, BuildIceFlower(slot));
            timeline.At(23.447, () => Scene.ShivaP2.PlayTimeline(7747), "本体在中央显现");
            timeline.At(23.768, () => Scene.ReflectionP2.Cast(Actions.罪神圣_读条, heading: ReflectionHeading), "罪神圣读条");
            timeline.At(25.582, HeavenlyStrike, "天降一击结算");
        }

        /// <summary>冰石结算时锁定点名者的位置，随后在落点生成圆形冰针和相差 45° 的两道十字冰针。</summary>
        private SimTimeline BuildIceFlower(int target)
        {
            var position = Vector2.Zero;
            const double castAt = 2.073;
            return new SimTimeline()
                .At(0, ResolveStone, "冰石结算并锁定冰花中心")
                .At(castAt, CastNeedles, "冰针开始读条");

            void ResolveStone()
            {
                var stone = GroundHit("冰石分散", Actions.冰石, target, target);
                stone.Resolved = result => position = result.Center;
                Scene.Run(stone);
            }

            void CastNeedles()
            {
                Cast(Actions.冰针_圆形);
                Cast(Actions.冰针_十字);
                Cast(Actions.冰针_十字, -πf / 4);
            }

            void Cast(ActionDef action, float heading = 0)
            {
                Scene.NextDummy(position, heading).BeginCast(action);
                var needle = Avoid("冰针", action, position, heading, severity: MechanicFailureSeverity.Warning);
                needle.ResolveAfter = 7.099 - castAt;
                Scene.Run(needle);
            }
        }

        private void AddStackTrail(SimTimeline timeline)
        {
            timeline.At(28.43, () => MoveToStack(0), "冰花结算后开始第一轮分摊走位");
            timeline.At(28.704, () => Scene.ShivaP2.PlayTimeline(4581), "本体再次隐去");
            timeline.At(30.761, () => Scene.ShivaP2.ActorSetPos(new Vector3(GazePoint, 0), GazeHeading), "本体移至场边");
            timeline.At(30.847, () => Scene.ShivaP2.PlayTimeline(7747), "本体在场边重新出现");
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
                Scene.ReflectionP2.SetModelAttributes(Npcs.希瓦冰面部件);
                Scene.PlayMapEffect(23, 32, 16);
            }, "场地结冰");
            timeline.At(38.282, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    Scene.Party[slot].SetStatus(Statuses.冰面, 0x140, Scene.ShivaP2);
            }, "施加冰面状态");
            // 180° 同轴时本体脚下可能有冰圈，跳过读条前的随机穿场。
            if (!ReflectionOnKnockbackAxis)
                timeline.At(IceFloorAt + 1, () => TryExtraSlide(FirstSlideAt), "冰面生成一秒后的随机提前滑冰");
        }

        private void AddIcicles(SimTimeline timeline, int first, int count, double castAt, double hitAt)
        {
            timeline.At(castAt, CastIcicles, "冰柱冲击预兆");

            void CastIcicles()
            {
                for (var i = 0; i < count; i++)
                {
                    var dir8 = IcicleDirections[first + i];
                    var center = Center + PolarDir8(16, dir8);
                    Scene.NextDummy(center, (float)(dir8 + 4).Dir8ToRad())
                        .BeginCastUntargeted(Actions.冰柱冲击, new Vector3(center, 0));
                    var hit = AvoidArea("冰柱冲击", Actions.冰柱冲击, center, 0, MechanicFailureSeverity.Warning);
                    hit.Visual = result => Scene.NextDummy(center).ExecuteAt(Actions.冰柱冲击, Scene.Ground(center), result: result);
                    hit.ResolveAfter = hitAt - castAt;
                    Scene.Run(hit);
                }
            }
        }

        private void HeavenlyStrike()
        {
            Scene.ShivaP2.Execute(Actions.天降一击.OnKnockback(DodgeFlowers), heading: 0);

            // 强制移动开始后排队，队友实际落地就能向场边躲冰花。
            void DodgeFlowers()
                => MoveAll(slot => FlowerDodgeArea(Center, slot % 2), 28.24, 28.42, urgent: true);
        }

        private void MoveToStack(int wave)
            => MoveAll(slot => StackArea(Center, slot % 2, wave),
                StackHitAt(wave) - 0.12, StackHitAt(wave) + 0.02, urgent: true);

        private void ResolveStack(int wave)
        {
            Scene.Run(Stack(0));
            Scene.Run(Stack(1));

            AreaCheck Stack(int side)
            {
                var group = Enumerable.Range(0, 4).Select(index => side + 2 * index).ToArray();
                var hit = GroundHit("罪神圣四人分摊", Actions.罪神圣_分摊, 2 + side, group);
                hit.Visual += result => _icePuddles.Add(this, 2 * wave + side, result.Center,
                    PuddleSpawnAt(wave), PuddleFadeAt(wave), PuddleRemovalAt(wave));
                return hit;
            }
        }

        private void SwapArmor()
        {
            Scene.ReflectionP2.BeginFormChange(Npcs.冰巫女);
            var shiva = Scene.ShivaP2;
            ShowDialogue(4, shiva);
            shiva.SetModelAttributes(Npcs.光巫女.ModelAttributeFlags);
            shiva.BeginFormChange(Npcs.光巫女);
            Scene.ReflectionP2.SetFormStatus(Npcs.冰巫女);
            shiva.SetFormStatus(Npcs.光巫女);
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
            var gaze = Scene.NextDummy(GazePoint, GazeHeading).Execute(Actions.闪光护甲);
            var hits = gaze.Hits;
            if (hits.Count == 0)
                return;
            var stun = Statuses.眩晕.Duration(10).Delay(0.237);
            foreach (var player in hits)
                player.Actor.RefreshStatus(stun, source: gaze.Caster);
            ApplyDamageDown(gaze, delay: stun.DelaySeconds);
            Scheduler.ScheduleRelativeToNode(stun.DelaySeconds, Stun, "闪光护甲眩晕期间暂停行动", finishOnMechanicFailure: true);
            var slots = hits.Select(player => player.Slot).ToArray();
            Report(MechanicError.Rule("闪光护甲", slots, "结算时面朝了闪光护甲。").WithAttribution(slots));

            void Stun()
            {
                foreach (var player in hits)
                    player.Actor.SuspendBehavior(stun.Seconds);
            }
        }

        private void AddSwords(SimTimeline timeline)
        {
            var front = FrontFirst;
            var firstAction = front ? Actions.静寂的双剑技_读条270 : Actions.闲寂的双剑技_读条90;
            var secondAction = front ? Actions.静寂的双剑技_二段90 : Actions.闲寂的双剑技_二段270;
            timeline.At(41.020, () => Scene.ReflectionP2.SetModelAttributes(Npcs.希瓦双剑部件), "双剑技模型属性");
            timeline.At(41.083, () =>
            {
                Scene.ReflectionP2.BeginCast(firstAction, heading: SwordHeading(front));
                Scene.ReflectionP2.NpcYell((ushort)(front ? 18189 : 18190));
                Scene.ReflectionP2.PlayVoice(front ? 8205521u : 8205522u);
                Scene.ShivaP2.PlayTimeline(4581);
            }, "双剑技第一击读条与喊话，本体隐去");
            timeline.At(FirstSlideAt, () => SlideParty(front, SecondSlideAt), "滑到双剑第一击的安全侧");
            timeline.At(FirstSword, () => ResolveSword(firstAction, front), "双剑技第一击");
            timeline.At(SecondSlideAt, () => SlideParty(SecondSafeBehind, BossAppearsAt), "滑到双剑第二击的安全侧");
            timeline.At(45.291, () => Scene.ReflectionP2.SetModelState(Npcs.希瓦双剑蓄力), "双剑技第二击蓄力姿态");
            timeline.At(46.595, () => Scene.ReflectionP2.SetModelAttributes(Npcs.希瓦冰面部件), "恢复双剑模型属性");
            timeline.At(SecondSword, () =>
            {
                ResolveSword(secondAction, !front);
                TryExtraSlide(BossAppearsAt, walkBack: true);
            }, "双剑技第二击及随机额外滑冰");
            timeline.At(47.404, () => Scene.ReflectionP2.SetModelState(Npcs.希瓦镜像.ModelState), "双剑技姿态恢复");
            timeline.At(49.712, () =>
            {
                Scene.ReflectionP2.PlayTimeline(4580);
                Scene.ReflectionP2.SetEnemyListVisibility(false);
            }, "镜像退场");
            timeline.At(50.139, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    Scene.Party[slot].RemoveStatus(Statuses.冰面);
                Scene.PlayMapEffect(23, 0x40, 1);
                Scene.ShivaP2.ActorSetPos(new Vector3(Center, 0), πf);
                Scene.ShivaP2.SetTargetable(true);
            }, "恢复普通地面、本体归位并可选中");
            timeline.At(BossAppearsAt, () =>
            {
                Scene.ShivaP2.PlayTimeline(7747);
                if (!Scene.ShivaP2.Entity.IsTargetable)
                    Scene.ShivaP2.SetTargetable(true);
                _bossAppeared = true;
                for (var slot = 0; slot < 8; slot++)
                    if (!_sliding[slot])
                        MoveToRay(slot);
            }, "本体显现及同侧神圣射线站位");
            timeline.At(51.0, () => Scene.ReflectionP2.Despawn(), "回收巫女的镜像");
        }

        private float SwordHeading(bool front) => front ? ReflectionHeading : (float)Reflection.Dir8ToRad();

        private void ResolveSword(ActionDef action, bool front)
        {
            // 两刀演出都朝分身正面，背后判定只调整伤害范围的方向。
            var hit = AvoidArea("双剑技", action, ReflectionPoint, SwordHeading(front), MechanicFailureSeverity.Warning);
            Scene.Run(hit.From(Scene.ReflectionP2, heading: ReflectionHeading));
        }

        private bool CanSlide(int slot)
        {
            if (slot == Self || _sliding[slot])
                return false;
            var actor = Scene.Party[slot];
            return actor.IsActive && !actor.MovementLocked && actor.Entity.Hp != 0;
        }

        private void TryExtraSlide(double holdUntil, bool walkBack = false)
        {
            if (MovementRandom.Next(3) != 0)
                return;
            var candidates = Enumerable.Range(0, 8).Where(CanSlide).ToArray();
            if (candidates.Length == 0)
                return;
            var slot = candidates[MovementRandom.Next(candidates.Length)];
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
            var destination = new Vector3(IceArea(Center, slot, behind).Sample(MovementRandom), actor.Pos3D.Z);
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
            if (!actor.IsActive || actor.Entity.Hp == 0)
                return;
            var melee = SimJobActions.For(actor.Job)?.Melee == true;
            if (melee && slot != _lateWalkBackSlot)
                actor.GapCloseForMechanic(TimelineOrigin + 58.2);
            else
                Move(slot, RayGatherArea(Center, Scene.ShivaP2.Entity.HitboxRadius), (52.5, 55.8), 58.2);
        }

        private void AddRay(SimTimeline timeline)
        {
            var heading = 0f;
            timeline.At(52.409, () => Scene.ShivaP2.Cast(Actions.神圣射线_读条), "神圣射线读条");
            timeline.At(57.942, LockRay, "神圣射线锁定一仇方向");
            timeline.At(58.068, ResolveRay, "神圣射线直线分摊结算");

            void LockRay()
            {
                // 即使没有按分工换仇，射线演出和判定仍沿用实际一仇的方向。
                var target = Scene.ShivaP2.GetPartyEnmityOrder()[0];
                heading = (float)Center.HeadingTo(target.JudgementPosition);
                Scene.ShivaP2.ActorMove(Scene.ShivaP2.Pos3D, heading, 90);
                var slot = Scene.Party.IndexOf(target);
                if (slot != 0)
                {
                    var error = MechanicError.Fixed("神圣射线换仇", new[] { 0 }, new[] { slot }, "射线锁定前应由 MT 拿回一仇。");
                    ReportSelf(null, error, Self == 0 || Self == 1 && slot == 1, "请检查自己的挑衅时机");
                }
            }

            void ResolveRay()
            {
                Scene.Run(AssignedArea("神圣射线直线分摊", Actions.神圣射线_结算, Center, AllSlots, heading)
                    .From(Scene.ShivaP2, heading: heading));
            }
        }
    }
}
