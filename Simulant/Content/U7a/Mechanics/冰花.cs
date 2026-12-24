using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Presets;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Mechanics
{
    /// <summary>冰石结算时锁定点名者的位置。每处落点随后同时出现圆形和相差 45° 的两道十字冰针。</summary>
    internal static class 冰花
    {
        internal static SimTimeline Build(U7aPreset preset, int target)
        {
            var scene = preset.Scene;
            var position = Vector2.Zero;
            const double castAt = 2.073;
            return new SimTimeline()
                .At(0, ResolveStone, "冰石结算并锁定冰花中心")
                .At(castAt, CastNeedles, "冰针开始读条");

            void ResolveStone()
            {
                var stone = preset.GroundHit("冰石分散", Actions.冰石, target, target);
                stone.Resolved = result => position = result.Center;
                scene.Run(stone);
            }

            void CastNeedles()
            {
                Cast(Actions.冰针_圆形);
                Cast(Actions.冰针_十字);
                Cast(Actions.冰针_十字, -πf / 4);
            }

            void Cast(ActionDef action, float heading = 0)
            {
                scene.NextDummy(position, heading).BeginCast(action);
                var needle = preset.Avoid("冰针", action, position, heading, severity: MechanicFailureSeverity.Warning);
                needle.ResolveAfter = 7.099 - castAt;
                scene.Run(needle);
            }
        }
    }
}
