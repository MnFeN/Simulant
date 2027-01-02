using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.StatusDefs;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Content.U7b.Mechanics
{
    internal static class 暴雷
    {
        internal const double FirstHit = 5.06;

        /// <summary>艾克斯迪司只读一次条，两发伤害各自选取结算时离它最近的队员。</summary>
        internal static SimTimeline Build(SimPresetBase<Scene> preset, SimActor exdeath, int round, int first, int second)
        {
            var scene = preset.Scene;
            var name = $"第 {round} 轮暴雷";
            return new SimTimeline()
                .At(0, () => exdeath.Cast(Actions.暴雷_死刑读条), name)
                .At(FirstHit, () => Hit(1, first), name + "首发")
                .At(8.10, () => Hit(2, second), name + "二段");

            void Hit(int number, int expected)
            {
                var center = exdeath.Pos;
                var nearest = scene.Snapshot().Alive().Nearest(center);
                if (!nearest.HasValue)
                    return;
                var target = nearest.Value;
                var label = $"{name}第 {number} 发";
                var check = new AreaCheck(label, Actions.暴雷_死刑, centerSlot: target.Slot)
                {
                    Rule = CheckThunder,
                    Failed = result => preset.Report(result.DescribeBaitFailure(label, expected, target.Slot), result)
                };
                scene.Run(check.RequireSlots(expected).FromDummy(scene, target.Actor, center, exdeath.Heading));

                string CheckThunder(IReadOnlyList<PartyMemberSnapshot> hits)
                {
                    if (target.Slot != expected)
                        return "由距离艾克斯迪司最近的玩家引导。";
                    if (hits.Any(member => member.Actor.HasStatus(Statuses.雷属性耐性大幅降低) && !member.Actor.JudgementInvulnerable))
                        return "雷属性耐性大幅降低期间再次受击，需要无敌覆盖第二发。";
                    return null;
                }
            }
        }
    }
}
