using Simulant.Content.U6b.ActionDefs;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>起读时朝最近的队员锁定首发方向。后五发沿头标方向每次旋转 20°。</summary>
    internal static class 超能脉冲_转转手
    {
        internal static void Fire(SimPresetBase<Scene> preset, SimActor arm, int spin)
        {
            var scene = preset.Scene;
            if (!(scene.Snapshot().Alive().Nearest(arm.Pos) is PartyMemberSnapshot target))
                return;
            var aim = arm.Pos.HeadingTo(target.Position);
            var heading = (float)aim;
            arm.ActorMove(arm.Pos3D, heading, 0);
            // 读条起点在手臂后方 1 米，首发仍从手臂位置判定。
            var castPosition = arm.Pos3D - new Vector3(UnitVector(heading), 0);
            arm.Cast(Actions.超能脉冲_转转手, heading: heading, castPosition: castPosition).OnHit(CheckFirstPulse);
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
