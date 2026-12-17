using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Presets;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System.Collections.Generic;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Mechanics
{
    /// <summary>冰石结算时锁定点名者的位置。每处落点随后同时出现圆形和相差 45° 的两道十字冰针。</summary>
    internal static class 冰花
    {
        internal static SimTimeline Build(U7aPreset preset, int[] marked)
        {
            var scene = preset.Scene;
            var positions = new Vector2[marked.Length];
            var needles = new List<AreaCheck>();
            return new SimTimeline()
                .At(0, ResolveStones, "四枚冰石结算并锁定冰花中心")
                .At(2.073, CastNeedles, "四组冰针开始读条")
                .At(7.099, () => scene.Run(needles), "四个冰花的圆形和双十字结算");

            void ResolveStones()
            {
                var snapshot = scene.Snapshot();
                var stones = new AreaCheck[marked.Length];
                for (var i = 0; i < marked.Length; i++)
                {
                    positions[i] = snapshot.Get(marked[i]).Position;
                    stones[i] = preset.GroundHit("冰石分散", Actions.冰石, positions[i], marked[i]);
                }
                scene.Run(snapshot, stones);
            }

            void CastNeedles()
            {
                foreach (var position in positions)
                {
                    Cast(position, Actions.冰针_圆形);
                    Cast(position, Actions.冰针_十字);
                    Cast(position, Actions.冰针_十字, -πf / 4);
                }
            }

            void Cast(Vector2 position, ActionDef action, float heading = 0)
            {
                var caster = scene.NextDummy(position, heading);
                caster.BeginCast(action);
                needles.Add(preset.AvoidArea("冰针", action, position, heading, MechanicFailureSeverity.Warning)
                    .From(caster, heading: heading));
            }
        }
    }
}
