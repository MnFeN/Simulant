using Simulant.Content.U6b.ActionDefs;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Timeline;
using System.Numerics;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>场中半径 6 米的圆形起爆，随后每约 2.06 秒向外扩一环，每环宽 6 米。</summary>
    internal static class 速射式波动炮
    {
        internal static SimTimeline Build(SimPresetBase<Scene> preset, int round)
        {
            var scene = preset.Scene;
            var name = $"第 {round} 次速射式波动炮";
            var timeline = new SimTimeline();
            timeline.At(0, Start, name);
            timeline.Repeat(7.06, 2.06, 3, Ring, name + "扩散");
            return timeline;

            void Start()
            {
                scene.NextDummy(Center, πf).CastUntargeted(Actions.速射式波动炮, new Vector3(Center, 0), πf)
                    .OnHit(hit => scene.Run(new AreaCheck(name + "内圈", hit).RequireSlots().ReportTo(preset)));
            }

            void Ring(int index)
            {
                var action = Actions.速射式波动炮_环[index];
                scene.Run(preset.Avoid($"{name}第 {index + 2} 圈", action, Center));
            }
        }
    }
}
