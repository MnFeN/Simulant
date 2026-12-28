using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Presets;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Mechanics
{
    /// <summary>朝一名队员引导扇形，原地再判定一次，随后每次顺时针旋转 22.5°。</summary>
    internal static class 暴风破
    {
        internal const int WaveCount = 4;
        internal const double Interval = 2.07;

        internal static double HitAt(ActionDef cast, int wave) => cast.CastTime + 0.92 + Interval * wave;

        internal static void Fire(U7aPreset preset, Vector2 origin, PartyMemberSnapshot target)
        {
            var first = preset.Bait("暴风破首段", Actions.暴风破_首段, origin, target);
            first.FailureSeverity = MechanicFailureSeverity.Warning;
            var heading = first.Heading;
            preset.Scene.Run(first);
            preset.Scheduler.Play(new SimTimeline().Repeat(Interval, Interval, WaveCount - 1, Sweep, "暴风破后续扇形"));

            void Sweep(int step)
            {
                preset.Scene.Run(preset.Avoid($"暴风破第 {step + 2} 段扇形", Actions.暴风破_后续, origin,
                    heading - step * πf / 8, severity: MechanicFailureSeverity.Warning));
            }
        }
    }
}
