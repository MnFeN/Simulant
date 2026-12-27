using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Presets;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Linq;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Mechanics
{
    /// <summary>首段朝每名队员各引导一道扇形，后三段沿用首段方向，从第三段起每次顺时针转 22.5°。第二段同时结算分散或双人分摊。</summary>
    internal static class 暴风破
    {
        // 按 MT、ST、H1、H2、D1、D2、D3、D4 排列。
        internal static readonly int[] Partners = { 6, 7, 4, 5, 2, 3, 0, 1 };

        internal const int WaveCount = 4;

        internal static double HitAt(ActionDef cast, int wave) => cast.CastTime + 0.92 + 2.07 * wave;

        internal static SimTimeline Build(U7aPreset preset, SimActor caster, ActionDef cast, bool pairs)
        {
            var scene = preset.Scene;
            var headings = new float[8];
            return new SimTimeline()
                .At(0, () => caster.Cast(cast), "暴风破读条")
                .At(HitAt(cast, 0), Bait, "暴风破首段引导")
                .At(HitAt(cast, 1), () => Sweep(0), "暴风破第二段")
                .At(HitAt(cast, 1), pairs ? (Action)ResolvePairs : ResolveSpread, pairs ? "暴风破双人分摊" : "暴风破分散")
                .At(HitAt(cast, 2), () => Sweep(1), "暴风破第三段")
                .At(HitAt(cast, 3), () => Sweep(2), "暴风破第四段");

            void Bait()
            {
                var snapshot = scene.Snapshot();
                foreach (var target in snapshot.Members)
                {
                    var cone = preset.Bait("暴风破首段", Actions.暴风破_首段, caster.Pos, target);
                    cone.FailureSeverity = MechanicFailureSeverity.Warning;
                    headings[target.Slot] = cone.Heading;
                    scene.Run(snapshot, cone);
                }
            }

            void Sweep(int step)
            {
                foreach (var heading in headings)
                    scene.Run(preset.Avoid("暴风破扇形", Actions.暴风破_后续, caster.Pos, heading - step * πf / 8,
                        severity: MechanicFailureSeverity.Warning));
            }

            void ResolveSpread()
            {
                foreach (var slot in Enumerable.Range(0, 8))
                    scene.Run(preset.GroundHit("暴风破分散", Actions.罪雷_暴风破, slot, slot));
            }

            void ResolvePairs()
            {
                foreach (var slot in Enumerable.Range(4, 4))
                    scene.Run(preset.GroundHit("暴风破双人分摊", Actions.罪炎_暴风破, slot, slot, Partners[slot]));
            }
        }
    }
}
