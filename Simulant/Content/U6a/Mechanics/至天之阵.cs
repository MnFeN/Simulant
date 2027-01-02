using Simulant.Content.U6a.Presets;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6a.Mechanics
{
    /// <summary>风枪和死刻共用的至天之阵释放和离场。</summary>
    internal static class 至天之阵
    {
        internal static SimTimeline Build(U6aPreset preset, ActionDef action, (uint Start, uint Departure) hp)
        {
            var scene = preset.Scene;
            return new SimTimeline()
                .At(0, Start, "至天之阵")
                .At(3.01, Leave, "骑神和骑士团离场");

            void Start()
            {
                new SimHpTrack((0, hp.Start), (2.96, hp.Departure)).Play(scene.骑神托尔丹, preset.TimelineOrigin);
                scene.骑神托尔丹.Execute(action);
                preset.Poll(0.05, CheckArena, "骑神再临场地边界");
            }

            void Leave()
            {
                scene.骑神托尔丹.SetTargetable(false);
                scene.骑神托尔丹.PlayTimeline(7737);
                foreach (var knight in scene.至天骑士团)
                    knight.PlayTimeline(7737);
                scene.维德佛尔尼尔.PlayTimeline(7737);
                scene.暗鳞黑龙.PlayTimeline(7738);
                scene.维德弗尼尔.PlayTimeline(7738);
            }

            bool CheckArena()
            {
                var outside = scene.Snapshot().Alive().Members
                    .Where(m => Vector2.DistanceSquared(Scene.Center, m.Position) >= 22 * 22).Select(m => m.Slot).ToArray();
                if (outside.Length != 0)
                    preset.Fail(MechanicError.Rule("骑神再临", outside, "越过场地边界。").WithAttribution(outside));
                return true;
            }
        }
    }
}
