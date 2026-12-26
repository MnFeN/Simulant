using Simulant.Content.U6b.ActionDefs;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>单只手朝最近的队员读条，随后沿头标方向每次旋转 20°，连续追击五次。</summary>
    internal static class 超能脉冲_转转手
    {
        internal static void Fire(SimPresetBase<Scene> preset, SimActor arm, int spin)
        {
            var scene = preset.Scene;
            var target = scene.Snapshot().Nearest(arm.Pos).Value;
            var aim = arm.Pos.HeadingTo(target.Position);
            var heading = (float)aim;
            arm.ActorMove(arm.Pos3D, heading, 0);
            arm.Cast(Actions.超能脉冲_转转手, heading: heading).OnHit(CheckFirstPulse);
            preset.Scheduler.Play(new SimTimeline().Repeat(3.1, 0.575, 5, Rotate, "旋转超能脉冲"));

            void CheckFirstPulse(ActionResult hit)
                => scene.Run(new AreaCheck("超能脉冲／第一发", hit).RequireSlots().ReportTo(preset));

            void Rotate(int step)
            {
                var facing = (float)NormalizeRad(aim + spin * (step + 1) * 20.Deg());
                scene.Run(preset.Avoid($"超能脉冲／第 {step + 2} 发", Actions.超能脉冲_追击, arm.Pos, facing, arm));
            }
        }
    }
}
