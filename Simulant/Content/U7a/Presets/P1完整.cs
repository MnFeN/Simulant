using Simulant.Content.U7a.EntityDefs;
using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Mechanics;
using Simulant.Core.Environment;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System.Numerics;
using System;

namespace Simulant.Content.U7a.Presets
{
    [PhaseSelectionOrder(1.9)]
    internal sealed class P1完整 : U7aPreset
    {
        public override PhaseData Phase => Scene.P1;

        public override string Name => "P1 完整";
        public override string Author => "Akitokunnn";
        public override DateTime LastUpdated => new DateTime(2026, 12, 27);
        public override string Description => "连续练习 P1 的完整机制。\n\n" + ManualStartHint;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            new LabelOption("沿用各阶段模拟中的可用选项。"),
            Role8Option()
        };

        private const double DefeatAt = 157.082;

        // 以下站位按 MT、ST、H1、H2、D1、D2、D3、D4 排列。
        private static readonly Vector2[] PullPositions =
        {
            new Vector2(99.9f, 107.7f), new Vector2(98.7f, 94.3f), new Vector2(92.8f, 107.6f), new Vector2(101, 107.3f),
            new Vector2(96.3f, 98.1f), new Vector2(100, 95.5f), new Vector2(97.7f, 111.5f), new Vector2(109.5f, 103)
        };
        private static readonly Vector2[] OpeningPositions =
        {
            new Vector2(100.2f, 98.3f), new Vector2(103.3f, 101.5f), new Vector2(90.7f, 99.9f), new Vector2(100.5f, 107.3f),
            new Vector2(95.5f, 104.8f), new Vector2(100.4f, 105.7f), new Vector2(91.5f, 102.6f), new Vector2(109.2f, 96)
        };
        private static readonly Vector2[] AfterCyclonicBreak =
        {
            new Vector2(100.1f, 94.6f), new Vector2(99.8f, 93.6f), new Vector2(90.6f, 100.1f), new Vector2(100.1f, 104.1f),
            new Vector2(97.3f, 103.2f), new Vector2(103.7f, 104.7f), new Vector2(92.8f, 92.8f), new Vector2(111.6f, 94)
        };
        private static readonly Vector2[] AfterUtopianSky =
        {
            new Vector2(94.7f, 99.7f), new Vector2(100.1f, 94.8f), new Vector2(94.7f, 92.8f), new Vector2(93.9f, 96.8f),
            new Vector2(103.7f, 94.4f), new Vector2(103.3f, 96.7f), new Vector2(105.5f, 101.2f), new Vector2(104.6f, 105.2f)
        };
        private static readonly Vector2[] AfterFallOfFaith =
        {
            new Vector2(99.2f, 96.4f), new Vector2(99.7f, 95), new Vector2(99.6f, 105.8f), new Vector2(98.6f, 105.6f),
            new Vector2(102.1f, 105.1f), new Vector2(98.1f, 104.4f), new Vector2(100, 107.1f), new Vector2(101.9f, 105.1f)
        };

        private static readonly SimHpTrack HpTrack = new SimHpTrack(
            (0, Npcs.绝命战士.MaxHp), (10.46, 20361178), (20.51, 17114535), (30.84, 15085885),
            (81.00, 13975230), (91.16, 12035867), (101.28, 10263504), (111.39, 8888034),
            (121.60, 7298532), (131.63, 5380173), (141.66, 2216906), (151.73, 578547), (156.405, 19869));

        public override bool ManualStart => true;
        protected override double StartDelay => 0;
        protected override int HelperCount => 40;

        protected override void PrepareBosses()
        {
            Scene.PrepareFatebreaker(full: true);
            Scene.PrepareClones(15);
        }

        protected override SimPosition InitialPartyPosition(int slot) => Spot(PullPositions[slot], 0.3f);

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () => HpTrack.Play(Scene.Fatebreaker, Origin), "开始回放绝命战士血量");
            timeline.At(0, () => Gather(OpeningPositions, 3, 6.5), "开场站位");
            timeline.At(0.226, () => Scene.Fatebreaker.MoveNetworkTo(new Vector2(99.93f, 100.24f), 90), "绝命战士走向场中");
            timeline.At(1.5, () => Scene.Fatebreaker.FollowTopEnmity = EnmityFollowMode.FacingOnly, "绝命战士跟随一仇转向");
            foreach (var time in new[] { 0, 3.028, 6.048, 81.350, 123.879 })
                timeline.At(time, () => 绝命战士普攻.Resolve(this), "绝命战士普攻");
            timeline.At(0.051, () => ShowDialogue(0, Scene.Fatebreaker), "ShowDialogue 绝命战士：现在是履行诺言的时候了……");
            timeline.At(7.168, CreateSubPreset<P11暴风破>().BuildMechanic());
            timeline.At(19.220, CreateSubPreset<P12乐园绝技>().BuildMechanic());
            timeline.At(20.713, () => Gather(AfterCyclonicBreak, 23.5, 35), "暴风破后回到首领身边");
            timeline.At(80.197, () => Gather(AfterUtopianSky, 88, 95), "分摊后回到首领身边");
            timeline.At(81.443, () => Scene.Fatebreaker.Cast(Actions.光焰圆光), "光焰圆光读条");
            timeline.At(92.981 - P13罪壤断.FirstCastAt, CreateSubPreset<P13罪壤断>().BuildMechanic());
            timeline.At(114.925, () => Gather(AfterFallOfFaith, 120.925, 136), "罪壤断后回到首领身边");
            timeline.At(116.925, () => Scene.Fatebreaker.Cast(Actions.光焰圆光), "光焰圆光读条");
            timeline.At(125.440, CreateSubPreset<P14六人塔>().BuildMechanic());
            timeline.At(149.013, () => 绝命战士普攻.Resolve(this), "绝命战士普攻");
            timeline.At(151.013, () => ShowDialogue(2, Scene.Fatebreaker), "ShowDialogue 绝命战士：只有我才能保护她！");
            timeline.At(151.104, () => Scene.Fatebreaker.Cast(Actions.光焰圆光_狂暴), "光焰圆光狂暴读条");
            timeline.At(DefeatAt, () => Scene.DefeatBoss(Scene.Fatebreaker, deathAnimation: 0xFFFF, resetTimeline: true), "绝命战士倒下");
            timeline.At(DefeatAt, Complete, "P1 结束");
            return timeline;

            void Gather(Vector2[] positions, double arrive, double hold)
                => MoveAll(slot => Spot(positions[slot], 0.3f), arrive, hold);
        }
    }
}
