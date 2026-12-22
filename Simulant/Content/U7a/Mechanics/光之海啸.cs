using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Presets;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Mechanics
{
    internal static class 光之海啸
    {
        internal static void Resolve(U7aPreset preset, params (Vector2 source, int[] expected)[] waves)
            => Resolve(preset, Actions.光之海啸_扇形, null, waves);

        /// <summary>各施法点按同一份站位选取最近的队员，每道扇形独立结算。</summary>
        internal static void Resolve(U7aPreset preset, ActionDef action, Action<CheckResult, SimActor> onHit,
            params (Vector2 source, int[] expected)[] waves)
        {
            var scene = preset.Scene;
            var snapshot = scene.Snapshot();
            var cones = new List<AreaCheck>();
            foreach (var (source, expected) in waves)
                foreach (var target in snapshot.Nearest(source, expected.Length))
                {
                    var heading = (float)source.HeadingTo(target.Position);
                    var slots = expected.Contains(target.Slot) ? new[] { target.Slot } : Array.Empty<int>();
                    var cone = preset.AssignedArea("光之海啸扇形", action, source, slots, heading);
                    cone.Visual = ResolveCone;
                    cones.Add(cone);

                    void ResolveCone(CheckResult result)
                    {
                        var caster = scene.NextDummy(source, heading);
                        result.Apply(caster, action, heading: heading);
                        onHit?.Invoke(result, caster);
                    }
                }
            scene.Run(snapshot, cones);
        }
    }
}
