using Simulant.Content.U7a.EntityDefs;
using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Mechanics;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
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
    internal enum UtopianSkyType
    {
        [RandomEnum(Stack, Spread)]
        Random,
        Stack,
        Spread
    }

    [PhaseSelectionOrder(1.2)]
    internal sealed class P12乐园绝技 : U7aPreset
    {
        public override PhaseData Phase => Scene.P1;
        protected override SimActor PrepareBosses() => Scene.PrepareFatebreaker();

        public override string Name => "P1-2 乐园绝技";
        public override string Author => "Akitokunnn";
        public override DateTime LastUpdated => new DateTime(2026, 12, 27);
        public override string Description =>
            "MT 死刑后进入浓雾，八方各看一只分身。MT、H1、D1、D3 去安全轴偏西的一端，ST、H2、D2、D4 去另一端，南北轴安全时前者去北。\n" +
            "分摊版每组四人分摊。分散版治疗靠内，T 在外侧正中，DPS 在外侧两旁。\n" +
            "分身暴风破后，MT、ST、D3 从北侧、其余从南侧躲横向雷燃爆，再绕到小光轮一侧。\n" +
            "T 和治疗走北道、DPS 走南道，贴近中线被火燃爆击退，回到光轮内侧四人分摊。两条连线在同一组时，序号靠前的连线者换道，对面由 MT 或 D1 换回。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(FogType), "乐园绝技类型", UtopianSkyType.Random,
                (UtopianSkyType.Random, "随机"),
                (UtopianSkyType.Stack, "四人分摊"),
                (UtopianSkyType.Spread, "分散")),
            P11暴风破.TypeOption()
        };

        public UtopianSkyType FogType { get; set; }
        public CyclonicBreakType Type { get; set; }
        private bool FogSpread => FogType == UtopianSkyType.Spread;
        private bool Pairs => Type == CyclonicBreakType.Pairs;
        private ActionDef CloneCast => Pairs ? Actions.暴风破_分身分摊读条 : Actions.暴风破_分身分散读条;

        private const double FogAt = 15.810;
        private const double SinboundAt = 30.919;
        private const double CloneCastAt = 29.626;
        private const double LightningCastAt = 37.640;
        private const double FireCastAt = 43.652;
        private const double StackAt = 59.641;

        // 以下各表按 MT、ST、H1、H2、D1、D2、D3、D4 排列，角度从正北顺时针计。
        // ST 比 D3 更靠近 MT，使爆印的第二个目标落在 ST。
        private static readonly (double Angle, float Radius)[] FogSpots =
        {
            (4, 18.3f), (41, 18.2f), (269, 17.6f), (180, 17), (227, 16.4f), (135, 17.1f), (310, 18.7f), (96, 17)
        };
        private static readonly int[] FogGroups = { 0, 1, 0, 1, 0, 1, 0, 1 };
        private static readonly float[] FogStackRadii = { 15.5f, 14.4f, 14.1f, 14, 16.4f, 14.5f, 14.7f, 14.1f };
        // 相对安全轴一端的偏角。
        private static readonly (double Angle, float Radius)[] FogSpreadSpots =
        {
            (0, 19), (0, 19), (0, 13), (0, 13), (-18, 19), (-18, 19), (18, 19), (18, 19)
        };
        private static readonly (double Angle, float Radius)[] ThirdWaveSpots =
        {
            (0, 13.7f), (45, 7.1f), (225, 11), (180, 10), (225, 10.4f), (180, 12.8f), (315, 9.7f), (90, 9.3f)
        };
        private static readonly (double Angle, float Radius)[] FourthWaveSpots =
        {
            (337.5, 15.1f), (22.5, 13.4f), (202.5, 14.4f), (202.5, 14.4f), (202.5, 14.2f), (202.5, 13.2f), (337.5, 9.5f), (112.5, 8.5f)
        };
        // 小光轮在东侧时的位置，在西侧时左右镜像。
        private static readonly Vector2[] LightningDodgeOffsets =
        {
            new Vector2(4.1f, -13.5f), new Vector2(2, -14.2f), new Vector2(6.2f, 13.2f), new Vector2(4.5f, 13.5f),
            new Vector2(4.1f, 15.3f), new Vector2(5.7f, 15.6f), new Vector2(2.7f, -14), new Vector2(3.7f, 12.1f)
        };

        private int _safeAxis;
        private int[] _firingDir8;
        private bool _fireInWest;
        private bool _fireSummoned;
        private int[] _tethered;
        private int[] _lanes;
        private readonly SimActor[] _halos = new SimActor[8];

        protected override int HelperCount => 40;

        private SimActor StormClone => Scene.Clones[8];
        private SimActor LightningClone => Scene.Clones[9];
        private SimActor FireClone => Scene.Clones[10];
        private SimActor HaloClone => Scene.Clones[11];
        private IEnumerable<SimActor> FogClones => Scene.Clones.Take(8);
        private IEnumerable<SimActor> FiringClones => _firingDir8.Select(dir8 => Scene.Clones[dir8]);

        protected override void PrepareExercise()
        {
            _safeAxis = Random.Next(4);
            // 其余三条轴线各由任意一端的分身放出直线。
            _firingDir8 = Enumerable.Range(0, 4).Where(axis => axis != _safeAxis).Select(axis => axis + 4 * Random.Next(2)).ToArray();
            _fireInWest = Random.Next(2) == 0;
            _fireSummoned = Random.Next(2) == 0;
            _tethered = Random.Shuffled(AllSlots).Take(2).ToArray();
            AssignLanes();
        }

        /// <summary>T 和治疗走北道，DPS 走南道。两条连线同组时，序号靠前的连线者去对面，对面由第一名无连线者换回。</summary>
        private void AssignLanes()
        {
            _lanes = AllSlots.Select(slot => slot / 4).ToArray();
            var lane = _lanes[_tethered[0]];
            if (lane != _lanes[_tethered[1]])
                return;
            _lanes[_tethered.Min()] = 1 - lane;
            _lanes[(1 - lane) * 4] = lane;
        }

        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            FogType = UtopianSkyType.Random.ResolveRandom(Random);
            Type = CyclonicBreakType.Random.ResolveRandom(Random);
            PrepareExercise();
        }

        protected override void PrepareAdditionalActors() => Scene.PrepareClones(14);

        protected override SimPosition InitialPartyPosition(int slot) => Spot(Clockwise(FogSpots[slot].Angle, 6));

        protected override SimTimeline BuildExercise()
            => BuildMechanic().At(62, Complete, "乐园绝技结束");

        internal SimTimeline BuildMechanic()
        {
            var timeline = new SimTimeline();
            timeline.At(0, 连锁爆印.Build(this, 0, 0.270));
            timeline.At(0, BuildFog());
            timeline.At(0, BuildCloneStorm());
            timeline.At(0, BuildHalos());
            timeline.At(0, BuildTethers());
            timeline.At(7.391, () => AttackTopEnmity(Actions.AutoAttack_P1), "绝命战士普攻");
            timeline.At(9.083, () => Boss.ExecuteAt(Actions.瞬移_P1, Scene.Ground(Center), Boss.Heading), "绝命战士跳回场中");
            timeline.At(9.983, () => Scene.FinishJump(Boss, Center, Boss.Heading), "绝命战士落地");
            timeline.At(10.418, () => AttackTopEnmity(Actions.AutoAttack_P1), "绝命战士普攻");
            timeline.At(60.977, () =>
            {
                Boss.ActorSetPos(new Vector3(Center, 0), πf);
                Boss.SetTargetable(true);
            }, "绝命战士回到场中");
            timeline.At(61.064, () => Boss.PlayTimeline(7747), "绝命战士现身");
            return timeline;
        }

        private SimTimeline BuildFog()
        {
            var timeline = new SimTimeline();
            timeline.At(11.76, () => ShowDialogue(1, Boss), "ShowDialogue 绝命战士：让我看看你的力量究竟有多强！");
            timeline.At(11.848, () => Boss.Cast(FogSpread ? Actions.乐园绝技_分散读条 : Actions.乐园绝技_分摊读条, heading: πf), "乐园绝技读条");
            timeline.At(FogAt, () =>
            {
                Boss.SetTargetable(false);
                SetWeather(Scene.P1_Fog.Weather, 3);
            }, "绝命战士消失并起雾");
            timeline.At(FogAt, () => MoveAll(slot => Spot(Clockwise(FogSpots[slot].Angle, FogSpots[slot].Radius), 0.3f), 19.280, 22.080), "雾中八方站位");
            timeline.At(18.834, PlaceFogClones, "八只分身就位");
            timeline.At(18.922, () => PlayAll(FogClones, 7747), "八只分身现身");
            timeline.At(20.985, () => SetFiringState(4), "三只分身举手");
            timeline.At(21.067, () =>
            {
                for (var i = 0; i < _firingDir8.Length; i++)
                    Scene.NextDummy(Center).Cast(Actions.爆破领域_读条);
            }, "爆破领域读条");
            timeline.At(22.080, () => MoveAll(FogPosition, 27.280, SinboundAt + 0.2), "两组去安全轴两端");
            timeline.At(24.176, () =>
            {
                PlayAll(FiringClones, 4576);
                PlayAll(FogClones.Except(FiringClones), 4575);
            }, "分身出手");
            timeline.At(30.110, () =>
            {
                foreach (var clone in FiringClones)
                    Scene.Run(AvoidArea("爆破领域", Actions.爆破领域, clone.Pos, clone.Heading, MechanicFailureSeverity.Fatal)
                        .From(clone, heading: clone.Heading));
            }, "爆破领域直线");
            timeline.At(30.873, () => SetFiringState(0), "三只分身恢复姿态");
            timeline.At(SinboundAt, FogSpread ? (Action)ResolveSpread : ResolveStacks, FogSpread ? "罪暴雷分散" : "罪爆炎四人分摊");
            timeline.At(32.472, () => SetWeather(Scene.P1.Weather, 3), "雾散");
            timeline.At(32.523, () => PlayAll(FiringClones, 7737), "三只分身退场");
            return timeline;

            void PlaceFogClones()
            {
                for (var dir8 = 0; dir8 < 8; dir8++)
                    Place(Scene.Clones[dir8], Center + PolarDir8(20, dir8), dir8 + 4);
            }

            void SetFiringState(byte state)
            {
                foreach (var clone in FiringClones)
                    clone.SetModelState(state);
            }

            void ResolveStacks()
            {
                for (var healer = 2; healer < 4; healer++)
                    Scene.Run(GroundHit("罪爆炎四人分摊", Actions.罪爆炎, healer,
                        AllSlots.Where(slot => FogGroups[slot] == FogGroups[healer]).ToArray()));
            }

            void ResolveSpread()
            {
                foreach (var slot in AllSlots)
                    Scene.Run(GroundHit("罪暴雷分散", Actions.罪暴雷, slot, slot));
            }

            SimPosition FogPosition(int slot)
            {
                var end = -45 * (_safeAxis + 4 * FogGroups[slot]);
                var (angle, radius) = FogSpread ? FogSpreadSpots[slot] : (0, FogStackRadii[slot]);
                return Spot(Clockwise(end + angle, radius), 0.3f);
            }
        }

        private SimTimeline BuildCloneStorm()
        {
            var timeline = new SimTimeline();
            timeline.At(28.420, () => Place(StormClone, Center, 4), "暴风破分身就位");
            timeline.At(28.507, () => Appear(StormClone), "暴风破分身现身");
            timeline.At(CloneCastAt, 暴风破.Build(this, StormClone, CloneCast, Pairs));
            timeline.At(31.2, () => MoveAll(slot => P11暴风破.WaitingPosition(slot, Pairs), 35.380, HitAt(0) - 1.5), "暴风破前八方站位");
            timeline.At(HitAt(0) - 1.5, () => MoveTo(slot => P11暴风破.StandingPosition(slot, 0, Pairs), 0), "暴风破拉开引导");
            timeline.At(HitAt(0) + 0.15, () => MoveTo(slot => P11暴风破.StandingPosition(slot, 1, Pairs), 1), "暴风破第 2 段站位");
            // 后两段在躲开扇形的同时，逐步靠向横向直线两侧。
            timeline.At(HitAt(1) + 0.15, () => MoveTo(slot => Spot(Clockwise(ThirdWaveSpots[slot].Angle, ThirdWaveSpots[slot].Radius), 0.2f), 2), "暴风破第 3 段站位");
            timeline.At(HitAt(2) + 0.15, () => MoveTo(slot => Spot(Clockwise(FourthWaveSpots[slot].Angle, FourthWaveSpots[slot].Radius), 0.2f), 3), "暴风破第 4 段站位");
            timeline.At(40.079, () => Leave(StormClone), "暴风破分身退场");
            return timeline;

            double HitAt(int wave) => CloneCastAt + 暴风破.HitAt(CloneCast, wave);

            void MoveTo(Func<int, SimPosition> position, int wave)
                => MoveAll(position, HitAt(wave) - 0.1, HitAt(wave) + 0.15, urgent: true);
        }

        private SimTimeline BuildHalos()
        {
            var lightningBurstAt = LightningCastAt + Actions.雷燃爆_光轮.CastTime + 0.3;
            var fireLineAt = FireCastAt + Actions.燃烧击_光轮火.CastTime + 0.3;
            var fireBurstAt = FireCastAt + Actions.火燃爆_光轮.CastTime + 0.3;
            var timeline = new SimTimeline();
            timeline.At(36.436, () =>
            {
                Place(LightningClone, Center + new Vector2(-20, 0), 6);
                Place(HaloClone, Center + new Vector2(0, -7.5f), 4);
            }, "西侧分身和光轮分身就位");
            timeline.At(36.532, () => Appear(HaloClone, LightningClone), "西侧分身和光轮分身现身");
            timeline.At(LightningCastAt, () =>
            {
                HaloClone.Cast(_fireSummoned ? Actions.光轮召唤_火 : Actions.光轮召唤_雷).OnHit(_ => HaloClone.PlayVoice(8202406));
                燃烧击.CastLightning(this, LightningClone, Actions.燃烧击_光轮雷, Actions.雷燃爆_光轮, Center + new Vector2(-60, 0), πf / 2);
            }, "光轮召唤与横向雷燃爆读条");
            timeline.At(42.444, () => Place(FireClone, Center + new Vector2(0, -20), 4), "北侧分身就位");
            timeline.At(42.534, () => Appear(FireClone), "北侧分身现身");
            timeline.At(43.625, () => MoveAll(slot => Spot(OnSmallHaloSide(LightningDodgeOffsets[slot]), 0.3f), lightningBurstAt - 0.4, lightningBurstAt + 0.1, urgent: true),
                "去南北两侧躲横向直线");
            timeline.At(FireCastAt, () => 燃烧击.CastFire(this, FireClone, Actions.燃烧击_光轮火, Actions.火燃爆_光轮,
                Center + new Vector2(0, -60), 0, 135), "纵向火燃爆读条");
            timeline.At(44.762, SpawnHalos, "八个光轮出现");
            timeline.At(47.080, () => Leave(HaloClone), "光轮分身退场");
            timeline.At(lightningBurstAt + 0.1, () => MoveAll(slot => Lane(slot, 6.5f, 5.6f, 0.3f), fireLineAt - 0.6, fireLineAt), "绕到小光轮一侧躲纵向直线");
            timeline.At(47.748, () => ForEachHalo((halo, flame) => halo.BeginCast(flame)), "光炎读条");
            timeline.At(49.704, () => Leave(LightningClone), "西侧分身退场");
            timeline.At(fireLineAt + 0.05, () => MoveAll(slot => Lane(slot, 0.65f, 5.6f, 0.1f), fireBurstAt - 0.2, fireBurstAt, urgent: true), "贴近中线准备击退");
            timeline.At(54.65, () => MoveAll(slot => Lane(slot, 4.8f, 4.6f, 0.2f), 56.5, StackAt, urgent: true), "回到光轮内侧四人分摊");
            timeline.At(55.716, () => ForEachHalo((halo, flame) => Scene.Run(AvoidArea("光炎", flame, halo.Pos, halo.Heading, MechanicFailureSeverity.Fatal).From(halo, heading: halo.Heading))), "光炎爆炸");
            timeline.At(55.716, () => Leave(FireClone), "北侧分身退场");
            timeline.At(57.768, () => ForEachHalo((halo, _) => halo.ActorControl(ActorControlCategory.ActorVisualControl, halo.Id, 1, 0, 100)), "光轮淡出");
            timeline.At(59.195, () => ForEachHalo((halo, _) => halo.Despawn()), "回收光轮");
            return timeline;

            void SpawnHalos()
            {
                for (var i = 0; i < 8; i++)
                {
                    var dir8 = i;
                    var npc = IsFire(dir8) ? Npcs.火之光轮 : Npcs.雷之光轮;
                    Scene.EntityManager.SpawnNetworkBNpc(npc.At(Center + PolarDir8(15, dir8), (float)(dir8 + 4).Dir8ToRad()),
                        actor => _halos[dir8] = actor);
                }
            }

            // 与召唤读条同属性的光轮放大圈，另一属性放小圈。
            void ForEachHalo(Action<SimActor, ActionDef> action)
            {
                for (var dir8 = 0; dir8 < 8; dir8++)
                    action(_halos[dir8], IsFire(dir8) == _fireSummoned ? Actions.光炎_大 : Actions.光炎_小);
            }
        }

        private SimTimeline BuildTethers()
        {
            var timeline = new SimTimeline();
            timeline.At(44.444, () =>
            {
                Place(Scene.Clones[12], Center + PolarDir8(20, 5), 1);
                Place(Scene.Clones[13], Center + PolarDir8(20, 3), 7);
            }, "连线分身就位");
            timeline.At(44.536, () => ForEachTether((clone, _) => Appear(clone)), "连线分身现身");
            timeline.At(45.604, () => ForEachTether((clone, target) => clone.TetherTo(target, 249)), "两名队员连线");
            timeline.At(45.659, () => ForEachTether((clone, _) => clone.Cast(Actions.罪壤刺)), "罪壤刺读条");
            timeline.At(56.262, () => ForEachTether((clone, target) => 罪壤断.Restrain(Scene, clone, target)), "解除连线并施加浮空拘束");
            timeline.At(56.740, () => ForEachTether((clone, _) => clone.SetModelState(Npcs.绝命战士罪壤断蓄力)), "连线分身蓄力姿态");
            timeline.At(58.312, () => ForEachTether((clone, target) => clone.Execute(Actions.急冲刺_光轮, target)), "连线分身冲锋");
            timeline.At(59.378, () => ForEachTether((clone, target) => Scene.FinishJump(clone, JumpLanding(clone, target.Pos), clone.Heading)), "连线分身落地");
            timeline.At(StackAt, () =>
            {
                foreach (var slot in _tethered)
                    Scene.Run(GroundHit("罪炎四人分摊", Actions.罪炎_光轮, slot, AllSlots.Where(member => _lanes[member] == _lanes[slot]).ToArray()));
            }, "罪炎四人分摊");
            timeline.At(59.767, () => ForEachTether((clone, _) => clone.SetModelState(Npcs.绝命战士分身.ModelState)), "连线分身恢复姿态");
            timeline.At(61.378, () => ForEachTether((clone, _) => Leave(clone)), "连线分身退场");
            return timeline;

            void ForEachTether(Action<SimActor, SimActor> action)
            {
                for (var i = 0; i < _tethered.Length; i++)
                    action(Scene.Clones[12 + i], Scene.Party[_tethered[i]]);
            }
        }

        // 正北到西南的四个光轮同属性，其余四个为另一属性。
        private bool IsFire(int dir8) => (dir8 < 4) == _fireInWest;

        private Vector2 OnSmallHaloSide(Vector2 offset)
            => Center + new Vector2(_fireInWest == _fireSummoned ? offset.X : -offset.X, offset.Y);

        private SimPosition Lane(int slot, float distance, float offset, float radius)
            => Spot(OnSmallHaloSide(new Vector2(distance, _lanes[slot] == 0 ? -offset : offset)), radius);

        private static Vector2 Clockwise(double degrees, float radius) => Center + Polar(radius, π - degrees.Deg());

        private static void Place(SimActor clone, Vector2 position, int facingDir8)
            => clone.ActorSetPos(new Vector3(position, 0), (float)facingDir8.Dir8ToRad());

        private static void PlayAll(IEnumerable<SimActor> clones, uint animation)
        {
            foreach (var clone in clones)
                clone.PlayTimeline(animation);
        }

        private static void Appear(params SimActor[] clones)
        {
            PlayAll(clones, 7747);
            foreach (var clone in clones)
                clone.SetEnemyListVisibility(true);
        }

        private static void Leave(params SimActor[] clones)
        {
            PlayAll(clones, 7737);
            foreach (var clone in clones)
                clone.SetEnemyListVisibility(false);
        }
    }
}
