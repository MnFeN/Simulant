using Simulant.Content.U7a.Presets;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Runtime;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Abilities
{
    internal static class 光之海啸
    {
        internal static IEnumerable<AreaMechanic> Cones(U7aPreset preset, PartySnapshot snapshot, Vector2 source, int firstHelper, int[] expected,
            ActionId action = ActionId.光之海啸_扇形, Action<MechanicResult, SimActor> onHit = null)
        {
            var scene = preset.Scene;
            var targets = snapshot.Nearest(source, expected.Length);
            var area = ActionArea.Cone(60, 30);
            for (var i = 0; i < targets.Count; i++)
            {
                var target = targets[i];
                var index = firstHelper + i;
                var heading = (float)source.HeadingTo(target.Position);
                var cone = preset.HitArea("光之海啸扇形", area, source, heading, result =>
                {
                    var helper = scene.PlaceHelper(index, source, heading);
                    helper.ExecuteActionEffect(action, helper, heading, result.HitActors, 1, 2.1f);
                    if (onHit == null)
                        preset.RefreshStatus(result, StatusId.魔法受伤加重, 1.956f, helper);
                    else
                        onHit(result, helper);
                }, expected.Contains(target.Slot) ? new[] { target.Slot } : Array.Empty<int>());
                cone.LockedSnapshot = snapshot;
                yield return cone;
            }
        }
    }
}
