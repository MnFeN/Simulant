using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Mechanics;
using Simulant.Core.Environment;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Presets
{
    internal enum CyclonicBreakType
    {
        [RandomEnum(Pairs, Spread)]
        Random,
        Pairs,
        Spread
    }

    [PhaseSelectionOrder(1.1)]
    internal sealed class P11暴风破 : U7aPreset
    {
        public override PhaseData Phase => Scene.P1;
        protected override void PrepareBosses() => Scene.PrepareFatebreaker();

        public override string Name => "P1-1 暴风破";
        public override string Author => "Akitokunnn";
        public override DateTime LastUpdated => new DateTime(2026, 12, 27);
        public override string Description => null;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            TypeOption()
        };

        // DPS 分别与 H1、H2、MT、ST 配对，分身暴风破沿用同一分工。
        private static readonly int[] Partners = { 6, 7, 4, 5, 2, 3, 0, 1 };

        public CyclonicBreakType Type { get; set; }
        private bool Pairs => Type == CyclonicBreakType.Pairs;
        private ActionDef Cast => Pairs ? Actions.暴风破_分摊读条 : Actions.暴风破_分散读条;

        protected override int HelperCount => 24;

        protected override void LoadSubPresetOptions(PresetConfiguration options)
            => Type = CyclonicBreakType.Random.ResolveRandom(Random);

        protected override SimPosition InitialPartyPosition(int slot) => WaitingPosition(slot, Pairs);

        protected override SimTimeline BuildExercise()
            => BuildMechanic().At(14.5, Complete, "暴风破结束");

        internal static ComboBoxOption<CyclonicBreakType> TypeOption()
            => Choice(nameof(Type), "雷火类型", CyclonicBreakType.Random,
                (CyclonicBreakType.Random, "随机"),
                (CyclonicBreakType.Pairs, "火分摊"),
                (CyclonicBreakType.Spread, "雷分散"));

        internal SimTimeline BuildMechanic()
        {
            var timeline = new SimTimeline();
            timeline.At(0, BuildStorm(this, Scene.Fatebreaker, Cast, Pairs));
            timeline.At(0, () => MoveAll(slot => WaitingPosition(slot, Pairs), 2.332, HitAt(0) - 1.5), "暴风破前八方站位");
            timeline.At(Cast.CastTime + 0.3, () => Scene.Fatebreaker.PlayVoice(8202400), "绝命战士语音");
            timeline.At(HitAt(0) - 1.5, () => MoveTo(0), "暴风破拉开引导");
            for (var wave = 1; wave < 暴风破.WaveCount; wave++)
            {
                var next = wave;
                timeline.At(HitAt(wave - 1) + 0.15, () => MoveTo(next), $"暴风破第 {wave + 1} 段站位");
            }
            return timeline;
        }

        internal static SimTimeline BuildStorm(U7aPreset preset, SimActor caster, ActionDef cast, bool pairs)
        {
            var scene = preset.Scene;
            return new SimTimeline()
                .At(0, () => caster.Cast(cast), "暴风破读条")
                .At(暴风破.HitAt(cast, 0), BaitCones, "暴风破首段引导");

            void BaitCones()
            {
                var origin = caster.Pos;
                foreach (var target in scene.Snapshot().Members)
                    暴风破.Fire(preset, origin, target);

                // 同刻先结算各自的原地扇形，再结算分摊或分散。
                preset.Scheduler.ScheduleRelativeToNode(暴风破.Interval, pairs ? (Action)ResolvePairs : ResolveSpread,
                    pairs ? "暴风破双人分摊" : "暴风破分散");
            }

            void ResolveSpread()
            {
                foreach (var slot in AllSlots)
                    scene.Run(preset.Spread("暴风破分散", slot, Actions.罪雷_暴风破, MechanicFailureSeverity.Warning));
            }

            void ResolvePairs()
            {
                for (var slot = 4; slot < Partners.Length; slot++)
                    scene.Run(preset.Targeted("暴风破双人分摊", Actions.罪炎_暴风破, slot,
                        new[] { slot, Partners[slot] }, MechanicFailureSeverity.Warning));
            }
        }

        private double HitAt(int wave) => 暴风破.HitAt(Cast, wave);

        private void MoveTo(int wave)
            => MoveAll(slot => StandingPosition(slot, wave, Pairs), HitAt(wave) - 0.1, HitAt(wave) + 0.15, urgent: true);

        // 按 MT、ST、H1、H2、D1、D2、D3、D4 排列的离场心距离。
        private static readonly float[] SpreadWaitRadii = { 7.6f, 6.2f, 9, 4.8f, 6.9f, 7, 10.1f, 12.4f };
        private static readonly float[] SpreadBaitRadii = { 7.8f, 5.8f, 14.5f, 12.2f, 6.9f, 7, 15, 12.3f };
        private static readonly float[] SpreadDodgeRadii = { 6.2f, 6, 16, 13, 7.7f, 6.3f, 15.5f, 14 };
        private static readonly float[] PairBaitRadii = { 9.9f, 6.4f, 10, 7.7f, 5.6f, 7.7f, 9.7f, 7.9f };
        private const float PairDodgeRadius = 8.6f;

        internal static SimPosition WaitingPosition(int slot, bool pairs)
            => Spot(Center + PolarDir8((pairs ? PairBaitRadii : SpreadWaitRadii)[slot], P2SpreadDir8[slot]), 0.2f);

        /// <summary>第一、三段站在引导方向。第二、四段 T 和治疗与相邻的 DPS 各向对方走半格，在同一方向分摊，或分列内外。</summary>
        internal static SimPosition StandingPosition(int slot, int wave, bool pairs)
        {
            if (wave % 2 == 0)
                return Spot(Center + PolarDir8((pairs ? PairBaitRadii : SpreadBaitRadii)[slot], P2SpreadDir8[slot]), 0.2f);
            return Spot(Center + PolarDir8(pairs ? PairDodgeRadius : SpreadDodgeRadii[slot], P2SpreadDir8[slot] + (slot < 4 ? 0.5 : -0.5)), 0.2f);
        }
    }
}
