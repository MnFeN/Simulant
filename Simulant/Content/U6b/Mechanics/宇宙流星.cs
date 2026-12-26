using Simulant.Content.U6b.ActionDefs;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Timeline;
using System.Linq;
using static Simulant.Content.U6b.Scene;
using static Simulant.Simulation.SimPresetBase;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>宇宙流星的两批四人分散与每名核爆持有者各自的距离衰减判定。</summary>
    internal static class 宇宙流星
    {
        /// <summary>每轮独立抽签，前后两批间隔 1.03 秒，每人一次半径 5 米的分散。</summary>
        internal static SimTimeline BuildSpreads(SimPresetBase<Scene> preset, int round)
        {
            var scene = preset.Scene;
            var order = preset.Random.Shuffled(AllSlots);
            var name = $"宇宙流星第 {round} 轮分散";
            var timeline = new SimTimeline();
            for (var i = 0; i < order.Length; i++)
            {
                var slot = order[i];
                timeline.At(i / 4 * 1.03, Resolve, name);

                void Resolve()
                    => scene.Run(new AreaCheck(name, Actions.宇宙流星_分散, slot)
                        .RequireSlots(slot).ReportTo(preset, slot).FromDummy(scene, scene.Party[slot], Center));
            }
            return timeline;
        }

        /// <summary>核爆由场中木人朝目标释放，半径 100 米。20 米内仅提示伤害偏高。</summary>
        internal static void Flare(SimPresetBase<Scene> preset, int slot)
        {
            var scene = preset.Scene;
            var name = $"{Roles[slot]} 的宇宙流星核爆";
            scene.Run(new AreaCheck(name, Actions.宇宙流星_核爆, slot)
            {
                Resolved = CheckDistance
            }.FromDummy(scene, scene.Party[slot], Center));

            void CheckDistance(CheckResult result)
            {
                var close = result.Participants.Where(member => member.Slot != slot && Distance(member.Position, result.Center) < 20)
                    .Select(member => member.Slot).ToArray();
                if (close.Length > 0)
                    preset.Report(MechanicError.Rule(name, close, "距离核爆中心不足 20 米，受到的伤害较高。"));
            }
        }
    }
}
