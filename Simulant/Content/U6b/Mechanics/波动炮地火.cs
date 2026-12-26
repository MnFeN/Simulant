using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Presets;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Timeline;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>一条地火从场外 24 米处起爆，沿直径每秒推进 8 米，穿过场中后再炸三次。</summary>
    internal static class 波动炮地火
    {
        internal static SimTimeline Build(U6bPreset preset, int line, int dir8)
        {
            var scene = preset.Scene;
            var name = $"第 {line + 1} 条波动炮地火";
            var heading = (float)dir8.Dir8ToRad();
            var inward = (float)(dir8 + 4).Dir8ToRad();
            return new SimTimeline()
                .At(0, Start, name + "读条")
                .Repeat(13.1, 1, 6, Step, name + "推进");

            void Start()
            {
                scene.NextDummy(Center + Polar(24, heading), inward)
                    .Cast(Actions.波动炮_地火首段, heading: inward)
                    .OnHit(hit => scene.Run(new AreaCheck(name + "首段", hit).RequireSlots().ReportTo(preset)));
            }

            void Step(int index)
            {
                // 后续各段的木人面向起点，行进方向与木人面向相反。
                var position = Center + Polar(16 - 8 * index, heading);
                scene.Run(preset.Avoid($"{name}第 {index + 2} 段", Actions.波动炮_地火后续, position, heading));
            }
        }
    }
}
