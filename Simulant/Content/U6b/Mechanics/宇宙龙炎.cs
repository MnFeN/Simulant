using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Presets;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Timeline;
using System.Linq;
using static Simulant.Content.U6b.Scene;
using static Simulant.Simulation.SimPresetBase;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>天箭或地火后的宇宙龙炎。读条结束后再按实际站位选出双死刑和分摊目标。</summary>
    internal static class 宇宙龙炎
    {
        internal static SimTimeline Build(U6bPreset preset, double hitAt)
            => new SimTimeline()
                .At(0, () => preset.Scene.OmegaP6.Cast(Actions.宇宙龙炎_读条), "宇宙龙炎读条")
                .At(hitAt, () => ResolveDive(preset), "宇宙龙炎判定");

        /// <summary>两次近点死刑和远点分摊共用一次引导名单。</summary>
        private static void ResolveDive(U6bPreset preset)
        {
            var scene = preset.Scene;
            var order = scene.Snapshot().Nearest(Center, 8);
            scene.Run(CreateDive(order[7].Slot, false));
            scene.Run(CreateDive(order[0].Slot, true));
            scene.Run(CreateDive(order[1].Slot, true));

            AreaCheck CreateDive(int slot, bool tank)
            {
                var action = tank ? Actions.宇宙龙炎_死刑 : Actions.宇宙龙炎_分摊;
                // 龙炎的完整特效需要指定引导者为目标。
                var target = scene.Party[slot];
                return new AreaCheck(tank ? "宇宙龙炎近点死刑" : "宇宙龙炎远点分摊", action, centerSlot: slot)
                {
                    RequiredPlayers = tank ? 1 : 6,
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    Heading = scene.OmegaP6.Heading,
                    Failed = result => ReportFailure(result, slot, tank),
                    Rule = members => tank
                        ? (slot < 2 && members.All(member => member.Slot < 2) ? null : "死刑必须由双 T 在近点单独引导。")
                        : (slot >= 2 && members.All(member => member.Slot >= 2) ? null : "分摊必须由非坦克在远点引导，由六名非坦克共同承担。")
                }.FromDummy(scene, target, scene.OmegaP6.Pos);
            }

            void ReportFailure(CheckResult result, int target, bool tank)
            {
                var error = !tank
                    ? result.DescribeFailure($"{Roles[target]} 引导的宇宙龙炎分摊", Enumerable.Range(2, 6), target)
                    : target < 2
                        ? result.DescribeFailure($"{Roles[target]} 引导的宇宙龙炎死刑", new[] { target }, target)
                        : MechanicError.Rule($"{Roles[target]} 误引导宇宙龙炎死刑", result.Participants.Select(member => member.Slot), result.Reason);
                if (tank ? target >= 2 : target < 2)
                    error.WithAttribution(new[] { target }, tank ? "自身误引导了近点死刑" : "自身误引导了远点分摊");
                preset.Report(error, result);
            }
        }
    }
}
