using Simulant.Content.U7a.Presets;
using Simulant.Simulation.Runtime;
using System;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Mechanics
{
    /// <summary>直线与后续燃爆同时起读，两者沿同一轴线结算。雷燃爆加宽直线，火燃爆把两侧队员各自向外击退。</summary>
    internal static class 燃烧击
    {
        internal const double KnockbackDelay = 0.41;

        internal static void CastLightning(U7aPreset preset, SimActor caster, ActionDef line, ActionDef burst, Vector2 origin, float heading)
        {
            CastLine(preset, caster, line, origin, heading);
            var hit = preset.AvoidGround("雷燃爆", burst, origin, heading);
            preset.Scene.NextDummy(origin, heading).BeginCast(burst, heading: heading);
            hit.ResolveAfter = burst.CastTime + 0.3;
            preset.Scene.Run(hit);
        }

        internal static void CastFire(U7aPreset preset, SimActor caster, ActionDef line, ActionDef burst, Vector2 origin, float heading, ushort knockbackRow)
        {
            CastLine(preset, caster, line, origin, heading);
            preset.Scene.NextDummy(origin, heading).Cast(burst, heading: heading).OnHit(PushAside);

            void PushAside(ActionResult hit)
            {
                foreach (var side in hit.Hits.GroupBy(member => Math.Sign((member.Position - origin).Project(heading).Right)))
                    SimKnockback.Resolve(preset.Scheduler, side.Select(member => member.Actor),
                        KnockbackEffect.DirectionalFromRow(heading - side.Key * πf / 2, knockbackRow),
                        movementAt: preset.Scheduler.ElapsedSeconds + KnockbackDelay, name: "火燃爆横向击退");
            }
        }

        private static void CastLine(U7aPreset preset, SimActor caster, ActionDef line, Vector2 origin, float heading)
        {
            caster.BeginCast(line, heading: heading, omenPosition: new Vector3(origin, 0));
            var hit = preset.AvoidGround("燃烧击", line, origin, heading, caster);
            hit.ResolveAfter = line.CastTime + 0.3;
            preset.Scene.Run(hit);
        }
    }
}
