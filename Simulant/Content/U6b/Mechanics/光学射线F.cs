using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Presets;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>光学单元沿眼睛朝向发射宽 16 米的直线。</summary>
    internal static class 光学射线F
    {
        internal static void Cast(U6bPreset preset, SimActor eye)
            => eye.Cast(Actions.光学射线F).OnHit(hit =>
                preset.Scene.Run(new AreaCheck("光学射线 F", hit).RequireSlots().ReportTo(preset)));
    }
}
