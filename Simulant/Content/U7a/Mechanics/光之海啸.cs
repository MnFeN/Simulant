using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Presets;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using System;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Mechanics
{
    internal static class 光之海啸
    {
        internal static void Resolve(U7aPreset preset, Vector2 source, int[] expected)
            => Resolve(preset, source, expected, Actions.光之海啸_扇形, null);

        /// <summary>一个施法点一次选出距离最近的几名队员，每道扇形独立结算。</summary>
        internal static void Resolve(U7aPreset preset, Vector2 source, int[] expected, ActionDef action,
            Action<CheckResult, SimActor> onHit)
        {
            var scene = preset.Scene;
            foreach (var target in scene.Snapshot().Nearest(source, expected.Length))
            {
                var heading = (float)source.HeadingTo(target.Position);
                var slots = expected.Contains(target.Slot) ? new[] { target.Slot } : Array.Empty<int>();
                var cone = preset.AssignedArea("光之海啸扇形", action, source, slots, heading);
                cone.Visual = ResolveCone;
                scene.Run(cone);

                void ResolveCone(CheckResult result)
                {
                    var caster = scene.NextDummy(source, heading);
                    caster.Execute(action, heading: heading, result: result);
                    onHit?.Invoke(result, caster);
                }
            }
        }
    }
}
