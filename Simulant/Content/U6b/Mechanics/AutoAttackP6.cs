using Simulant.Content.U6b.ActionDefs;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Timeline;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>本体出手后约 0.8 秒，一仇和距本体最远的队员各引导一次半径 5 米的普攻。</summary>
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
                // 两个目标可以是同一人，最远引导不排除一仇。
                if (!(scene.Snapshot().Alive().Farthest(boss.Pos) is PartyMemberSnapshot farthest))
                    return;
                var first = scene.Party.IndexOf(boss.GetPartyEnmityOrder()[0]);
                var tank = first == 1 ? 1 : 0;
                Hit("一仇普攻", first, tank);
                Hit("最远普攻", farthest.Slot, 1 - tank);
            }

            void Hit(string name, int slot, int expected)
            {
                var check = new AreaCheck(name, Actions.AutoAttack_P6命中, slot)
                {
                    Failed = result => preset.Report(result.DescribeBaitFailure(name, expected, slot), result)
                };
                scene.Run(check.RequireSlots(expected).FromDummy(scene, scene.Party[slot], boss.Pos, boss.Heading));
            }
        }
    }
}
