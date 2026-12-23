using Simulant.Content.U6a.ActionDefs;
using Simulant.Content.U6a.Presets;
using Simulant.Content.U6a.StatusDefs;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6a.Presets.U6aPreset;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6a.Mechanics
{
    internal static class 三剑一体
    {
        internal const double Lead = 3.8;
        internal const double SecondHitDelay = 4.05;

        private static double OffTankHeading(Vector2 front, Vector2 current)
        {
            var side = front.RelAngleTo(current - Center) < 0 ? -1 : 1;
            return front.Heading() + side * 45.Deg();
        }

        internal static Vector2 OffTankPosition(Vector2 front, Vector2 current, float radius, Random random)
        {
            var area = OutsideHitbox(radius, OffTankHeading(front, current), 30.Deg());
            var point = area.Sample(random);
            // 一仇可在正面整段径向范围内站位，二仇要避开距自己最近的一仇落点。
            var nearest = Center + front * Math.Max(radius, Vector2.Dot(point - Center, front));
            return Actions.三剑一体_一仇暗刀.Area.Contains(point, nearest, 0) ? area.Midpoint() : point;
        }

        internal static double PartyHeading(Vector2 front, Vector2 current, bool melee)
        {
            var angle = front.RelAngleTo(current - Center);
            // 近战就近站在背后 120° 内。其他人距二仇最靠侧面的 75° 至少留出 22°，避开三米光刀。
            var offset = (angle < 0 ? -1 : 1) * Math.Max(Math.Abs(angle), melee ? 120.Deg() : 97.Deg());
            return front.Heading() + offset;
        }

        private static bool IsMelee(int slot) => slot == 4 || slot == 5;

        internal static void MoveInside(U6aPreset preset, int group, Vector2 front, double fourthWave)
        {
            var scene = preset.Scene;
            var (first, second) = scene.EnmitySlots();
            var bait = preset.BaitSlot(group);
            foreach (var slot in U6aPreset.AllSlots)
            {
                double heading;
                if (slot == first)
                    heading = front.Heading();
                else if (slot == second)
                    heading = OffTankHeading(front, scene.Party[slot].Pos);
                else if (IsMelee(slot))
                    // 向背后多留 4°，让半径 0.4 米的整个圆都在背后 120° 内。
                    heading = slot == bait ? (-front).Heading() : front.Heading() + (slot == 4 ? 124 : -124).Deg();
                else
                    continue;

                // 第四波火心最近距场中 3 × 7 - 8 = 13 米，六米火圈内沿距场中七米。
                var inside = SimPosition.Ellipse(Center + Polar(6.5, heading), 0.4f);
                preset.Move(slot, inside, fourthWave - 0.12, fourthWave, urgent: true);
            }
        }

        internal static SimTimeline Build(U6aPreset preset, int group, double firstHit = Lead,
            float? exaflareHeading = null)
        {
            var scene = preset.Scene;
            var timeline = new SimTimeline();
            var firstBait = preset.BaitSlot(group);
            (int First, int Second) tanks = default;
            var name = $"第 {group + 1} 组三剑一体";
            Vector2 front = default;
            timeline.At(0, PositionBaits, name + "准备首刀引导");
            timeline.At(firstHit + 0.12, ExchangeBaits, name + "交换第二刀引导");
            for (var i = 0; i < 2; i++)
            {
                var pulse = i;
                var at = firstHit + i * SecondHitDelay;
                timeline.At(at - 1.07, () => scene.ThordanP7.Execute(Actions.三剑一体_起手), name + "起手");
                timeline.At(at, () => ResolveTrinity(preset, $"{name}／第 {pulse + 1} 刀", firstBait + pulse,
                    pulse == 0 ? exaflareHeading : null), name + "结算");
            }
            return timeline;

            SimPosition Bait() => SimPosition.Ellipse(Center - 2 * front, 2);

            SimPosition Outside(int slot) => OutsideHitbox(scene.ThordanP7.Entity.HitboxRadius,
                PartyHeading(front, scene.Party[slot].Pos, IsMelee(slot)));

            void PositionBaits()
            {
                front = UnitVector(exaflareHeading ?? scene.ThordanP7.Heading);
                tanks = scene.EnmitySlots();
                PositionTanks(firstHit - 0.12);
                foreach (var slot in U6aPreset.AllSlots)
                {
                    if (slot == tanks.First || slot == tanks.Second)
                        continue;
                    if (exaflareHeading.HasValue && slot != firstBait && !IsMelee(slot))
                        continue;
                    var hold = slot == firstBait || slot == firstBait + 1 ? firstHit + 0.12 : firstHit + 4.18;
                    preset.Move(slot, slot == firstBait ? Bait() : Outside(slot), firstHit - 0.12, hold, urgent: true);
                }
            }

            void ExchangeBaits()
            {
                var order = scene.EnmitySlots();
                if (order != tanks)
                {
                    tanks = order;
                    PositionTanks(firstHit + 3.9);
                }
                preset.Move(firstBait, Outside(firstBait), firstHit + 3.9, firstHit + 4.22, urgent: true);
                preset.Move(firstBait + 1, Bait(), firstHit + 3.9, firstHit + 4.22, urgent: true);
            }

            void PositionTanks(double arrive)
            {
                var radius = scene.ThordanP7.Entity.HitboxRadius;
                var second = OffTankPosition(front, scene.Party[tanks.Second].Pos, radius, preset.Random);
                preset.Move(tanks.First, OutsideHitbox(radius, front.Heading()), arrive, firstHit + 4.18, urgent: true);
                preset.Move(tanks.Second, second, arrive, firstHit + 4.18, urgent: true);
            }
        }

        private static void ResolveTrinity(U6aPreset preset, string name, int expectedBait, float? centerHeading)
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
                    target = index == 0 ? scene.EnmitySlots().First : index == 1 ? scene.EnmitySlots().Second
                        : snapshot.Nearest(Center)?.Slot ?? expectedBait;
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
                    // 暗刀、光刀和最近引导依次从后、右、左三剑的位置发出。地火后的首刀由场中发出最近引导。
                    var (point, heading) = index == 2 && centerHeading.HasValue
                        ? (Center, centerHeading.Value) : preset.SwordOrigins[2 - index];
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
