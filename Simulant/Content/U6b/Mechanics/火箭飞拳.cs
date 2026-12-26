using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Presets;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>飞拳锁定地面落点，读条包的朝向固定为北，结算时才转向落点。命中约 0.7 秒后飞拳移到落点。</summary>
    internal static class 火箭飞拳
    {
        internal static void Cast(U6bPreset preset, SimActor fist, Vector2 point, bool paired)
        {
            var action = paired ? Actions.飞拳爆炸 : Actions.飞拳大爆炸;
            var landing = new Vector3(point, 0);
            fist.BeginCastUntargeted(action, landing, πf);
            preset.Scheduler.ScheduleRelativeToNode(3, Resolve, "火箭飞拳判定");

            void Resolve()
            {
                var heading = (float)fist.Pos.HeadingTo(point);
                var hit = fist.ExecuteAt(action, landing, heading);
                fist.ActorMove(fist.Pos3D, heading, 0);
                preset.Scheduler.ScheduleAfter(0.7, () => fist.ActorMove(landing, heading, 0), "火箭飞拳落地");
                var name = paired ? "火箭飞拳／爆炸" : "火箭飞拳／大爆炸（两米内没有异色拳）";
                preset.Scene.Run(new AreaCheck(name, hit).RequireSlots().ReportTo(preset));
            }
        }
    }
}
