using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Presets;
using Simulant.Simulation.Timeline;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Mechanics
{
    /// <summary>一座沙漏朝最近的队员发射激光，随后从初始朝向起每次旋转 15°。</summary>
    internal static class 罪熔毁
    {
        internal static Vector2 Origin(int dir8) => Scene.Center + PolarDir8(9.5f, dir8);

        internal static (int Target, float Heading) Fire(U7aPreset preset, int dir8, int spin)
        {
            var origin = Origin(dir8);
            var target = preset.Scene.Snapshot().Nearest(origin).Value;
            var first = preset.Bait("沙漏初始激光", Actions.罪熔毁_初始, origin, target);
            preset.Scene.Run(first);
            var heading = first.Heading;
            preset.Scheduler.Play(new SimTimeline().Repeat(2.10, 1.067, 9, Rotate, "旋转激光判定"));
            return (target.Slot, heading);

            void Rotate(int step)
            {
                var facing = heading + (spin * (step + 1) * 15f).Deg();
                preset.Scene.Run(preset.Avoid("沙漏旋转激光", Actions.罪熔毁_旋转, origin, facing));
            }
        }
    }
}
