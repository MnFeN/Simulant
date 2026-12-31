using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.Presets;
using Simulant.Content.U7b.StatusDefs;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Content.U7b.Mechanics
{
    internal static class 魔击
    {
        /// <summary>一次魔击依次结算坦克、治疗和输出的分摊，坦克目标在命中时取一仇。</summary>
        internal static SimTimeline Build(U7bPreset preset, double hit, int number, int healer, int damage)
        {
            var scene = preset.Scene;
            var timeline = new SimTimeline();
            timeline.At(hit - 0.80, () => scene.KefkaP5.Execute(Actions.魔击_本体), "魔击起手");
            timeline.At(hit, Resolve, "三项职能分摊结算");
            return timeline;

            void Resolve()
            {
                var first = scene.Party.IndexOf(scene.KefkaP5.GetPartyEnmityOrder()[0]);
                // 治疗和输出分摊检查此前各圈已经施加的易伤。
                scene.Run(CheckTanks(preset, $"第 {number} 次魔击（坦克）", first));
                scene.Run(CheckOverlap(preset, $"第 {number} 次魔击（治疗）", Actions.魔击_H, healer));
                scene.Run(CheckOverlap(preset, $"第 {number} 次魔击（输出）", Actions.魔击_D, damage));
            }
        }

        private static AreaCheck CheckTanks(U7bPreset preset, string name, int first)
        {
            var scene = preset.Scene;
            var expected = U7bPreset.Tanks;
            return new AreaCheck(name, Actions.魔击_T, centerSlot: first)
            {
                Rule = Check,
                Failed = result => preset.Report(result.DescribeFailure(name, expected, first), result)
            }.FromDummy(scene, scene.Party[first], U7bPreset.Center, scene.KefkaP5.Heading);

            string Check(IReadOnlyList<PartyMemberSnapshot> players)
            {
                if (U7bPreset.Tanks.Contains(first) && scene.Party[first].JudgementInvulnerable && !players.Any(player => player.Slot == 1 - first))
                    expected = new[] { first };
                return AreaCheck.CheckPartyAssignment(players, expected);
            }
        }

        private static AreaCheck CheckOverlap(U7bPreset preset, string name, ActionDef action, int target)
        {
            var scene = preset.Scene;
            int[] overlap = null;
            return new AreaCheck(name, action, centerSlot: target)
            {
                Rule = Check,
                Failed = result => preset.Report(MechanicError.Rule(name, overlap, result.Reason), result)
            }.FromDummy(scene, scene.Party[target], U7bPreset.Center, scene.KefkaP5.Heading);

            string Check(IReadOnlyList<PartyMemberSnapshot> players)
            {
                overlap = players.Where(player => player.Actor.HasStatus(Statuses.魔法受伤加重))
                    .Select(player => player.Slot).ToArray();
                return overlap.Length == 0 ? null : $"魔击点名 {U7bPreset.Roles[target]}，上述队员受击时已有魔法受伤加重。";
            }
        }
    }
}
