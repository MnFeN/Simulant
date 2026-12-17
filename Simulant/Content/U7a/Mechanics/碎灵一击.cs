using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Presets;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using System;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Mechanics
{
    /// <summary>读条结束后按分散站位点名，跳跃演出和延迟击退沿用锁定时的命中名单。</summary>
    internal static class 碎灵一击
    {
        internal const double HitAt = 3.28;

        internal static SimTimeline Build(U7aPreset preset, bool jump = true)
        {
            var scene = preset.Scene;
            var source = scene.Oracle;
            return new SimTimeline()
                .At(0, () => source.CastUntargeted(Actions.碎灵一击_读条), "碎灵一击读条")
                .At(HitAt, Strike, "碎灵一击锁定与跳跃");

            void Strike()
            {
                var crystal = scene.Crystal;
                var snapshot = scene.Snapshot();
                var positions = Enumerable.Range(0, scene.Party.Count).Select(i => snapshot.Get(i).Position).ToArray();
                var slot = SelectTarget(positions, preset.Self, Actions.碎灵一击_结算.Area,
                    crystal?.Pos, crystal?.HitboxRadius ?? 0, preset.Random);
                var target = snapshot.Get(slot);
                var center = target.Position;
                float? heading = null;
                if (jump)
                {
                    heading = (float)source.Pos.HeadingTo(center);
                    source.ActorMove(source.Pos3D, heading.Value, 0);
                }

                var hit = source.Execute(Actions.碎灵一击_结算, target.Actor, heading, snapshot: snapshot);
                var check = new AreaCheck("碎灵一击分散", hit)
                {
                    ResolveAfter = 0.934,
                    Visual = result => SimKnockback.Resolve(preset.Scheduler, result.HitActors,
                        KnockbackEffect.Radial(center, 40, 0.8f), exclude: target.Actor)
                };
                if (jump)
                {
                    var landing = U7aPreset.JumpLanding(source, center);
                    preset.Scheduler.ScheduleRelativeToNode(0.716, Land, "碎灵一击落点同步", finishOnMechanicFailure: true);
                    scene.Run(preset.CheckSpread(check, slot));

                    void Land()
                    {
                        if (source.IsActive)
                            source.ActorMove(new Vector3(landing, 0), heading.Value, 0);
                    }
                }
                else
                {
                    var expected = new[] { slot };
                    scene.Run(preset.CheckTarget(check.RequireSlots(expected), slot, expected));
                }
            }
        }

        internal static int SelectTarget(Vector2[] positions, int self, ActionArea area,
            Vector2? crystal, float crystalRadius, Random random)
        {
            if (crystal.HasValue && area.IntersectsCircle(crystal.Value, crystalRadius, positions[self]))
                return self;

            var nearby = Enumerable.Range(0, positions.Length)
                .Where(slot => slot != self && area.Contains(positions[self], positions[slot], 0)).ToArray();
            return nearby.Length != 0 ? nearby[random.Next(nearby.Length)] : random.Next(positions.Length);
        }
    }
}
