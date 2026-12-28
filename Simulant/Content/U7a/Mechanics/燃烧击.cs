using Simulant.Content.U7a.Presets;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Mechanics
{
    /// <summary>直线与后续燃爆同时起读，两者沿同一轴线结算。雷燃爆加宽直线，火燃爆把两侧队员各自向外击退。</summary>
    internal static class 燃烧击
    {
        private const double KnockbackDelay = 0.41;

        internal static double HitAt(ActionDef action) => action.CastTime + 0.3;

        internal static void CastLightning(U7aPreset preset, SimActor caster, ActionDef line, ActionDef burst, Vector2 origin, float heading)
        {
            CastLine(preset, caster, line, origin, heading);
            preset.Scene.NextDummy(origin, heading).BeginCast(burst, heading: heading);
            var hit = preset.AvoidArea("雷燃爆", burst, origin, heading, MechanicFailureSeverity.Fatal).FromDummy(preset.Scene);
            hit.ResolveAfter = HitAt(burst);
            preset.Scene.Run(hit);
        }

        internal static void CastFire(U7aPreset preset, SimActor caster, ActionDef line, ActionDef burst, Vector2 origin, float heading)
        {
            CastLine(preset, caster, line, origin, heading);
            preset.Scene.NextDummy(origin, heading).Cast(burst, heading: heading).OnHit(PushAside);

            void PushAside(ActionResult hit)
            {
                var movementAt = preset.Scheduler.ElapsedSeconds + KnockbackDelay;
                // 两种火燃爆均按线的左右侧选择击退行，方向相对于施法朝向。
                foreach (var side in hit.Hits.GroupBy(member => (member.Position - origin).Project(heading).Right >= 0))
                {
                    var knockback = side.Key
                        ? KnockbackEffect.DirectionalFromRow(heading - πf / 2, 134)
                        : KnockbackEffect.DirectionalFromRow(heading + πf / 2, 135);
                    SimKnockback.Resolve(preset.Scheduler, side.Select(member => member.Actor), knockback,
                        movementAt: movementAt, name: "火燃爆横向击退");
                }
            }
        }

        private static void CastLine(U7aPreset preset, SimActor caster, ActionDef line, Vector2 origin, float heading)
        {
            caster.BeginCast(line, heading: heading, omenPosition: new Vector3(origin, 0));
            var hit = preset.AvoidArea("燃烧击", line, origin, heading, MechanicFailureSeverity.Fatal).From(caster, heading: heading);
            hit.ResolveAfter = HitAt(line);
            preset.Scene.Run(hit);
        }
    }
}
