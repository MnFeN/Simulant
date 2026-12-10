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
        internal static IEnumerable<AreaMechanic> Cones(U7aPreset fight, PartySnapshot snapshot, Vector2 source, int firstHelper, int[] expected,
            ActionId action = ActionId.光之海啸_扇形, Action<MechanicResult, SimActor> onHit = null)
        {
            var targets = U7aPreset.Nearest(snapshot, source, expected.Length);
            var area = ActionArea.Cone(60, 30);
            for (var i = 0; i < targets.Length; i++)
            {
                var target = targets[i];
                var index = firstHelper + i;
                var heading = (float)source.HeadingTo(snapshot.Get(target).Position);
                var cone = fight.HitArea("光之海啸扇形", area, source, heading, result =>
                {
                    var helper = fight.Helper(index, source, heading);
                    helper.ExecuteActionEffect(action, helper, heading, result.HitActors, 1, 2.1f);
                    if (onHit == null)
                        fight.Vulnerability(result, helper, 1.956f);
                    else
                        onHit(result, helper);
                }, expected.Contains(target) ? new[] { target } : Array.Empty<int>());
                cone.LockedSnapshot = snapshot;
                yield return cone;
            }
        }
    }
}
