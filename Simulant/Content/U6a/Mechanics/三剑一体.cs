using Simulant.Content.U6a.ActionDefs;
using Simulant.Content.U6a.Presets;
using Simulant.Content.U6a.StatusDefs;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6a.Presets.U6aPreset;

namespace Simulant.Content.U6a.Mechanics
{
    internal static class 三剑一体
    {
        /// <summary>一刀由一次起手和依次结算的一仇暗刀、二仇光刀、最近引导组成。</summary>
        internal static SimTimeline Build(U6aPreset preset, string name, double hit, int number, int expectedBait,
            (Vector2 Point, float Heading)[] swordOrigins, (Vector2 Point, float Heading)? baitOrigin = null)
        {
            var timeline = new SimTimeline();
            timeline.At(hit - 1.07, () => preset.Scene.龙威骑神托尔丹.Execute(Actions.三剑一体_起手), name + "起手");
            timeline.At(hit, () => ResolveTrinity(preset, $"{name}／第 {number} 刀", expectedBait, swordOrigins, baitOrigin),
                name + "结算");
            return timeline;
        }

        private static void ResolveTrinity(U6aPreset preset, string name, int expectedBait,
            (Vector2 Point, float Heading)[] swordOrigins, (Vector2 Point, float Heading)? baitOrigin)
        {
            var scene = preset.Scene;
            var actions = new[] { Actions.三剑一体_一仇暗刀, Actions.三剑一体_二仇光刀, Actions.三剑一体_最近引导 };
            for (var i = 0; i < actions.Length; i++)
                RunHit(i);

            void RunHit(int index)
            {
                var label = name + (index == 0 ? "／一仇暗刀" : index == 1 ? "／二仇光刀" : "／最近引导");
                var target = 0;
                var addsDark = index != 1;
                var addsLight = index != 0;
                var check = new AreaCheck(label, actions[index])
                {
                    Rule = CheckHit,
                    Visual = PlayHit,
                    Failed = result => preset.Report(result.DescribeBaitFailure(label, index == 2 ? expectedBait : target, target), result)
                };
                check.CenterAtResolve = ResolveCenter;
                scene.Run(check);

                Vector2 ResolveCenter(PartySnapshot snapshot)
                {
                    if (index == 2)
                    {
                        var nearest = snapshot.Alive().Nearest(Center);
                        if (!nearest.HasValue)
                            preset.Fail(MechanicError.Rule(label, Array.Empty<int>(), "没有存活的队员引导最近一刀。"));
                        target = nearest.Value.Slot;
                    }
                    else
                    {
                        var order = scene.龙威骑神托尔丹.GetPartyEnmityOrder();
                        if (order.Length <= index)
                            preset.Fail(MechanicError.Rule(label, Array.Empty<int>(), $"仇恨列表中不足 {index + 1} 名存活队员。"));
                        target = scene.Party.IndexOf(order[index]);
                    }
                    check.RequireSlots(target);
                    return snapshot.Get(target).Position;
                }

                string CheckHit(IReadOnlyList<PartyMemberSnapshot> hits)
                {
                    if (index == 2 && target != expectedBait)
                        return "引导以结算时离托尔丹最近的队员为准。";
                    var self = hits.FirstOrDefault(hit => hit.Slot == preset.Self).Actor;
                    if (self == null)
                        return null;
                    if (addsDark && self.StatusStacks(Statuses.暗属性耐性降低) >= 2)
                        return "自身暗属性耐性降低叠至 3 层或以上。";
                    if (addsLight && self.StatusStacks(Statuses.光属性耐性降低) >= 2)
                        return "自身光属性耐性降低叠至 3 层或以上。";
                    return null;
                }

                void PlayHit(CheckResult result)
                {
                    // 暗刀、光刀和最近引导默认依次从后、右、左三剑的位置发出。
                    var (point, heading) = index == 2 && baitOrigin.HasValue ? baitOrigin.Value : swordOrigins[2 - index];
                    var actor = scene.NextDummy(point, heading);
                    actor.Execute(actions[index], scene.Party[target], result: result);
                    foreach (var hit in result.Participants)
                    {
                        if (addsDark)
                            hit.Actor.AdjustStatusStacks(Statuses.暗属性耐性降低, 1, source: actor);
                        if (addsLight)
                            hit.Actor.AdjustStatusStacks(Statuses.光属性耐性降低, 1, source: actor);
                        if (index == 2)
                            hit.Actor.SetStatus(Statuses.物理受伤加重, source: actor);
                    }
                }
            }
        }
    }
}
