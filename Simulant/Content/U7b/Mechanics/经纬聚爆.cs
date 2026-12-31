using Simulant.Content.U7b.ActionDefs;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Mechanics
{
    internal static class 经纬聚爆
    {
        /// <summary>按起读时卡奥斯的位置与朝向锁定两对冲击波，返回判定中心与第一对的轴线方向。</summary>
        internal static (Vector2 Center, double Axis) Cast(SimPresetBase<Scene> preset, SimActor chaos, bool longitudinal)
        {
            var center = chaos.Pos;
            var axis = chaos.Heading + (longitudinal ? 0 : π / 2);
            chaos.Cast(longitudinal ? Actions.经度聚爆 : Actions.纬度聚爆);
            var timeline = new SimTimeline();
            timeline.At(5.67, () => Pair(axis, "聚爆第一轮"), "第一对冲击波");
            timeline.At(7.70, () => Pair(axis + π / 2, "聚爆第二轮"), "第二对冲击波");
            preset.Scheduler.Play(timeline);
            return (center, axis);

            void Pair(double angle, string name)
            {
                preset.Scene.Run(preset.Avoid(name, Actions.聚爆_扇形判定, center, (float)NormalizeRad(angle)));
                preset.Scene.Run(preset.Avoid(name, Actions.聚爆_扇形判定, center, (float)NormalizeRad(angle + π)));
            }
        }
    }
}
