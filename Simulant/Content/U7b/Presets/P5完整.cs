using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.Mechanics;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Simulation;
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
            Role8Option(),
            new LabelOption("八方站位沿用「P5-2 癫狂交响曲」，找塔方式沿用「P5-3 三星」，斜向辅助线沿用「P5-4 混沌末世」。")
        };

        private static readonly SimHealthTrack HealthTrack = new SimHealthTrack(
            (0, Scene.BossMaxHp), (9.921, 54_248_910), (19.953, 51_193_373), (29.928, 48_461_318),
            (39.655, 45_859_301), (49.311, 43_800_640), (59.952, 41_377_109), (69.707, 39_398_192),
            (79.844, 37_047_158), (89.722, 33_045_581), (99.832, 30_441_928), (109.962, 27_500_080),
            (119.747, 25_258_514), (129.916, 23_252_548), (139.867, 21_189_049), (149.902, 18_172_703),
            (159.848, 15_378_014), (169.907, 12_673_618), (179.863, 10_638_384), (189.957, 8_433_627),
            (199.983, 5_684_175), (209.957, 1_466_491), (212.818, 10_116));

        public P5完整() : base(12)
        {
        }

        protected override SimTimeline BuildExercise()
        {
            var configuration = _host.Configuration;
            var spread = configuration.OptionsFor<P52癫狂交响曲>().Read(nameof(P52癫狂交响曲.Spread), OrchestraSpread.Eden);
            var towerOptions = configuration.OptionsFor<P53三星>();
            var towerOrder = towerOptions.Read(nameof(P53三星.TowerOrder), TowerRotation.Clockwise);
            var idleClockwise = towerOptions.Read(nameof(P53三星.IdleClockwise), true);
            var auxiliaryLines = configuration.OptionsFor<P54混沌末世>().Read(nameof(P54混沌末世.EnableAuxiliaryLines), true);
            var leftOrder = ExaFlareOrder.Random.ResolveRandom(Random);
            var rightOrder = ExaFlareOrder.Random.ResolveRandom(Random);
            var timeline = new SimTimeline();
            timeline.At(0, () => HealthTrack.Play(Scene.Kefka, Origin), "开始回放本体血量");

            // 时间轴以本体可选中为零点。
            timeline.At(3.13, BuildUltima());
            timeline.At(9.08, 魔击.Build(this, new[] { 4.00, 7.17, 10.29 }, 0));
            timeline.At(19.69, P51洪水.Build(this));
            timeline.At(32.87, P52癫狂交响曲.Build(this, spread, 0));
            timeline.At(46.07, 魔击.Build(this, new[] { 4.00, 7.13 }, 1, invulnerableTank: true));
            timeline.At(54.63, P53三星.Build(this, towerOrder, idleClockwise));
            timeline.At(85.09, BuildUltima());
            timeline.At(91.02, 魔击.Build(this, new[] { 4.00, 7.16 }, 1));
            timeline.At(99.61, P54混沌末世.Build(this, leftOrder, rightOrder, auxiliaryLines));
            timeline.At(124.93, P52癫狂交响曲.Build(this, spread, 1));
            timeline.At(138.09, 魔击.Build(this, new[] { 4.00, 7.13, 10.26 }, 0, invulnerableTank: true));
            timeline.At(149.68, P55遗弃末世.Build(this, completePhase: true));
            timeline.At(194.25, () => Scene.Kefka.BeginCast(Actions.遗弃末点), "遗弃末点读条");
            timeline.At(212.913, () =>
            {
                Scene.Kefka.StopCasting();
                Scene.DefeatBoss(Scene.Kefka);
            }, "完成阶段，凯夫卡倒下");
            timeline.At(214.3, Complete, "凯夫卡战斗结束");
            return timeline;
        }

        private SimTimeline BuildUltima()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () => Scene.Kefka.BeginCast(Actions.连续究极_读条), "连续究极读条");
            timeline.At(3.98, () => Scene.Kefka.Execute(Actions.连续究极_读条), "连续究极起手");
            timeline.Repeat(5.1, 0.7, 4, _ => Scene.NextDummy(Center, Scene.Kefka.Heading)
                .Execute(Actions.连续究极_结算), "连续究极结算");
            return timeline;
        }
    }
}
