using Simulant.Content.U7b.Abilities;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Game;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(5.9)]
    internal sealed class P5完整 : U7bPreset
    {
        public override string Name => "P5 完整阶段";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            P52癫狂交响曲.SpreadOption(),
            P53三星.TowerOrderOption(),
            P53三星.IdleClockwiseOption(),
            P54混沌末世.AuxiliaryLinesOption(),
            P54混沌末世.ExaflareOrderOption(nameof(LeftExaFlareOrder), "左上"),
            P54混沌末世.ExaflareOrderOption(nameof(RightExaFlareOrder), "右上")
        };

        private static readonly SimHealthTrack HealthTrack = new SimHealthTrack(
            (0, Scene.BossMaxHp), (9.921, 54_248_910), (19.953, 51_193_373), (29.928, 48_461_318),
            (39.655, 45_859_301), (49.311, 43_800_640), (59.952, 41_377_109), (69.707, 39_398_192),
            (79.844, 37_047_158), (89.722, 33_045_581), (99.832, 30_441_928), (109.962, 27_500_080),
            (119.747, 25_258_514), (129.916, 23_252_548), (139.867, 21_189_049), (149.902, 18_172_703),
            (159.848, 15_378_014), (169.907, 12_673_618), (179.863, 10_638_384), (189.957, 8_433_627),
            (199.983, 5_684_175), (209.957, 1_466_491), (212.818, 10_116));

        [SimOption] public OrchestraSpread Spread { get; set; }
        [SimOption] public TowerRotation TowerOrder { get; set; }
        [SimOption] public bool IdleClockwise { get; set; } = true;
        [SimOption] public ExaFlareOrder LeftExaFlareOrder { get; set; }
        [SimOption] public ExaFlareOrder RightExaFlareOrder { get; set; }
        [SimOption] public bool EnableAuxiliaryLines { get; set; }

        public P5完整() : base(12)
        {
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () => HealthTrack.Play(scene.Kefka, Scheduler, Origin), "开始回放本体血量");

            // 时间轴以本体可选中为零点。
            BuildUltima(timeline, 3.13);
            魔击.Add(timeline, this, new[] { 13.08, 16.25, 19.37 }, 0);
            const double flood = 19.69;
            timeline.At(flood, P51洪水.BuildFlood(this, flood));
            AddOrchestra(32.87, 0);
            魔击.Add(timeline, this, new[] { 50.07, 53.20 }, 1, invulnerableTank: true);
            const double towers = 54.63;
            timeline.At(towers, P53三星.BuildRound(this, towers, TowerOrder, IdleClockwise));
            BuildUltima(timeline, 85.09);
            魔击.Add(timeline, this, new[] { 95.02, 98.18 }, 1);
            const double exaflares = 99.61;
            timeline.At(exaflares, P54混沌末世.BuildRound(this, exaflares, LeftExaFlareOrder, RightExaFlareOrder,
                EnableAuxiliaryLines));
            AddOrchestra(124.93, 1);
            魔击.Add(timeline, this, new[] { 142.09, 145.22, 148.35 }, 0, invulnerableTank: true);
            const double forsaken = 149.68;
            timeline.At(forsaken, P55遗弃末世.BuildRound(this, forsaken, completePhase: true));
            timeline.At(194.25, () => scene.CastKefka(ActionId.遗弃末点, 25.7f), "遗弃末点读条");
            timeline.At(212.913, () =>
            {
                scene.Kefka.StopCasting();
                scene.Kefka.Entity.SetNetworkVitals(0);
                scene.Kefka.ActorControl(ActorControlCategory.DeathAnimation);
                scene.Kefka.ActorControl(ActorControlCategory.SetStatus, 2);
                scene.Kefka.SetTargetable(false);
                scene.EntityManager.SetCombatTarget(null);
            }, "完成阶段，凯夫卡倒下");
            Finish(timeline, 214.3);
            return timeline;

            void AddOrchestra(double offset, int opener)
                => timeline.At(offset, P52癫狂交响曲.BuildRound(this, offset, Spread, opener));
        }

        private void BuildUltima(SimTimeline timeline, double start)
        {
            timeline.At(start, () => scene.CastKefka(ActionId.连续究极_读条, 3.7f), "连续究极读条");
            timeline.At(start + 3.98, () => scene.PlayKefkaEffect(ActionId.连续究极_读条), "连续究极起手");
            timeline.Repeat(start + 5.1, 0.7, 4, hit =>
            {
                var caster = scene.PlaceHelper(hit, Center, scene.Kefka.Heading);
                caster.ExecuteActionEffect(ActionId.连续究极_结算, caster, hitTargets: scene.Party, packetTargetCapacity: 8);
            }, "连续究极结算");
        }
    }
}
