using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Presets;
using Simulant.Game;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Timeline;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Content.U7a.Mechanics
{
    internal static class 强放逐
    {
        internal static readonly int[] Partners = { 4, 5, 6, 7, 0, 1, 2, 3 };

        internal const double HitAt = 5.06;

        internal static SimTimeline Build(U7aPreset preset, bool spread, int[] partners)
        {
            var scene = preset.Scene;
            var cast = spread ? Actions.强放逐_分散读条 : Actions.强放逐_分摊读条;
            var circles = spread ? Actions.分裂强放逐 : Actions.强放逐_分摊;
            return new SimTimeline()
                .At(0, StartCast, spread ? "放逐：分散读条" : "放逐：双人分摊读条")
                .At(HitAt, ResolveCircles, "放逐范围判定");

            void StartCast()
            {
                var shiva = scene.ShivaP2;
                shiva.Cast(cast);
                // 两个读条同名。Action 各自引用一颗／四颗光球的咏唱特效，模拟读条需要显式播放。
                var vfx = cast.Row.VFX.ValueNullable?.VFX.RowId ?? 0;
                if (vfx != 0)
                    shiva.ActorControl(ActorControlCategory.TargetVFX, vfx, shiva.Id, shiva.Id, 4700);
                shiva.PlayVoice(8205525);
            }

            void ResolveCircles()
            {
                var snapshot = scene.Snapshot();
                var targets = spread ? Enumerable.Range(0, 8) : Enumerable.Range(4, 4);
                var name = spread ? "放逐分散" : "放逐双人分摊";
                var hits = new List<AreaCheck>();
                foreach (var target in targets)
                {
                    var assignment = spread ? new[] { target } : new[] { target, partners[target] };
                    hits.Add(preset.GroundHit(name, circles, snapshot.Get(target).Position, assignment));
                }
                scene.Run(snapshot, hits);
            }
        }
    }
}
