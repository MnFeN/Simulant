using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Presets;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Timeline;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Mechanics
{
    /// <summary>希瓦在场边起手，每段由独立的假人读条，沿同一朝向推进。两组光波可同时存在。</summary>
    internal static class 光之巨浪
    {
        internal static double HitAt(int step) => 3 + 2 * step;
        internal static Vector2 Position(int dir4, int step) => Scene.Center + PolarDir4(step * 10 - 20, dir4);

        internal static SimTimeline Build(U7aPreset preset, int dir4, int wave)
        {
            var scene = preset.Scene;
            var heading = (float)dir4.Dir4ToRad();
            var timeline = new SimTimeline();
            for (var step = 0; step < 4; step++)
            {
                var first = step == 0;
                var action = first ? Actions.光之巨浪_首段 : Actions.光之巨浪_后续;
                var point = Position(dir4, step);
                var position = new Vector3(point, 0);
                var name = $"第 {wave + 1} 组光波第 {step + 1} 次";
                AreaCheck hit = null;
                timeline.At(first ? 0 : HitAt(step - 1), Cast, "光波预兆与读条");
                timeline.At(HitAt(step), () => scene.Run(hit), name);

                void Cast()
                {
                    if (first)
                    {
                        scene.ShivaP4.FaceNetwork(heading);
                        scene.ShivaP4.CastUntargeted(Actions.光之巨浪_读条, position, heading);
                        scene.Party[preset.Self].Entity.PlayPositionVfx(2269, position);
                    }

                    var caster = scene.NextDummy(point, heading);
                    caster.BeginCastUntargeted(action, position, heading);
                    hit = preset.AvoidGround(name, action, point, heading, caster, MechanicFailureSeverity.Warning);
                }
            }
            return timeline;
        }
    }
}
