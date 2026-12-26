using Simulant.Content.U6b.ActionDefs;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Timeline;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>本体出手后 0.8 秒，在当时的一、二仇脚下分别结算半径 5 米的普攻。</summary>
    internal static class AutoAttackP6
    {
        internal static SimTimeline Build(SimPresetBase<Scene> preset)
        {
            var scene = preset.Scene;
            var boss = scene.OmegaP6;
            return new SimTimeline()
                .At(0, () => boss.Execute(Actions.AutoAttack_P6), "双坦普攻")
                .At(0.8, Resolve, "双坦普攻命中");

            void Resolve()
            {
                var order = boss.GetPartyEnmityOrder();
                for (var i = 0; i < 2; i++)
                {
                    var slot = scene.Party.IndexOf(order[i]);
                    var check = new AreaCheck($"普攻第 {i + 1} 仇恨", Actions.AutoAttack_P6命中, slot);
                    scene.Run(check.RequireSlots(slot).ReportTo(preset, slot).FromDummy(scene, order[i], boss.Pos, boss.Heading));
                }
            }
        }
    }
}
