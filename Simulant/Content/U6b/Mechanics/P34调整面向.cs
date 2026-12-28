using Simulant.Content.U6b.ActionDefs;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System.Numerics;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>屏幕探测和 P4 波动炮前，本体先按当前面向原地归位，下一次起读时再转向正北。</summary>
    internal static class P34调整面向
    {
        internal static SimTimeline Build(SimActor boss)
            => new SimTimeline()
                .At(0, () => boss.ExecuteAt(Actions.调整面向, new Vector3(Scene.Center, 0), boss.Heading,
                    hits: new[] { boss }), "欧米茄调整面向")
                .At(0.6, () => Scene.FinishJump(boss, Scene.Center, boss.Heading), "欧米茄归位");
    }
}
