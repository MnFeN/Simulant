using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.Presets;
using Simulant.Content.U7b.StatusDefs;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Mechanics
{
    internal static class 魔击
    {
        private static readonly int[] Healers = { 2, 3 };
        private static readonly int[] DamageDealers = { 4, 5, 6, 7 };
        internal static readonly int[] Tanks = { 0, 1 };

        internal static SimTimeline Build(U7bPreset preset, params double[] hits) => Build(preset, null, hits);

        internal static SimTimeline Build(U7bPreset preset, Func<int> flareTank, params double[] hits)
        {
            var scene = preset.Scene;
            var timeline = new SimTimeline();
            var holdUntil = hits[hits.Length - 1] + 0.1;
            timeline.At(0, () => preset.MoveAll(StartPosition, hits[0] - 0.12, holdUntil, urgent: true),
                "按职能集合准备魔击");

            // 第二轮癫狂后有第三击，等第二击结算再让核爆坦回正北。
            if (flareTank != null && hits.Length == 3)
                timeline.At(hits[1] + 0.1, () =>
                {
                    var slot = flareTank();
                    preset.Move(slot, Position(slot), hits[2] - 0.12, holdUntil, urgent: true);
                }, "核爆坦回正北分摊第三次魔击");

            for (var i = 0; i < hits.Length; i++)
            {
                var number = i + 1;
                var healer = Target(Healers);
                var damage = Target(DamageDealers);
                timeline.At(hits[i] - 0.8, () => scene.Kefka.Execute(Actions.魔击_本体), "魔击起手");
                timeline.At(hits[i], Resolve, "三项职能分摊结算");

                void Resolve()
                {
                    var first = scene.Party.IndexOf(scene.Kefka.GetPartyEnmityOrder()[0]);
                    // 治疗和输出分摊检查此前各圈已经施加的易伤。
                    scene.Run(CheckTanks(preset, $"第 {number} 次魔击（坦克）", first));
                    scene.Run(CheckOverlap(preset, $"第 {number} 次魔击（治疗）", Actions.魔击_H, healer));
                    scene.Run(CheckOverlap(preset, $"第 {number} 次魔击（输出）", Actions.魔击_D, damage));
                }
            }
            return timeline;

            SimPosition StartPosition(int slot)
            {
                // 癫狂后前两击由神圣坦无敌单吃，核爆坦在西北（MT）或东北（ST）等候。
                if (slot == flareTank?.Invoke())
                    return SimPosition.Ellipse(U7bPreset.Center + PolarDir8(9, slot == 0 ? 1 : -1), 1.5f);
                return Position(slot);
            }

            int Target(int[] group) => group.Contains(preset.Self) ? preset.Self : group[preset.Random.Next(group.Length)];
        }

        private static AreaCheck CheckTanks(U7bPreset preset, string name, int first)
        {
            var scene = preset.Scene;
            var expected = Tanks;
            return new AreaCheck(name, Actions.魔击_T, centerSlot: first)
            {
                Rule = Check,
                Failed = result => preset.Report(result.DescribeFailure(name, expected, first), result)
            }.FromDummy(scene, scene.Party[first], U7bPreset.Center, scene.Kefka.Heading);

            string Check(IReadOnlyList<PartyMemberSnapshot> players)
            {
                if (Tanks.Contains(first) && scene.Party[first].JudgementInvulnerable && !players.Any(player => player.Slot == 1 - first))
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
            }.FromDummy(scene, scene.Party[target], U7bPreset.Center, scene.Kefka.Heading);

            string Check(IReadOnlyList<PartyMemberSnapshot> players)
            {
                overlap = players.Where(player => player.Actor.HasStatus(Statuses.魔法受伤加重))
                    .Select(player => player.Slot).ToArray();
                return overlap.Length == 0 ? null : $"魔击点名 {U7bPreset.Roles[target]}，上述队员受击时已有魔法受伤加重。";
            }
        }

        internal static SimPosition Position(int slot)
        {
            var offset = slot < 2 ? PolarDir3(7, 0) : PolarDir3(6, slot < 4 ? 1 : 2);
            return SimPosition.Ellipse(U7bPreset.Center + offset, 1.5f);
        }
    }
}
