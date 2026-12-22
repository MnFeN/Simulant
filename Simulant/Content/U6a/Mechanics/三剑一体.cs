using Simulant.Content.U6a.ActionDefs;
using Simulant.Content.U6a.Presets;
using Simulant.Content.U6a.StatusDefs;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Timeline;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6a.Mechanics
{
    internal static class 三剑一体
    {
        internal const double Lead = 3.8;

        private static int BaitSlot(TrinityOrder order, int group)
        {
            switch (order)
            {
                case TrinityOrder.HealersMeleeRanged:
                    return 2 + 2 * (group % 3);
                case TrinityOrder.MeleeRanged:
                    return group % 2 == 0 ? 4 : 6;
                default:
                    return (group % 3 + 1) % 3 * 2 + 2;
            }
        }

        internal static Vector2 Position(Vector2 front, int slot, int bait)
        {
            if (slot == 0)
                return U6aPreset.Relative(front, -5.9f, 3.5f);
            if (slot == 1)
                return U6aPreset.Relative(front, 5.9f, 3.5f);
            return slot == bait ? U6aPreset.Relative(front, 0, -1) : U6aPreset.Relative(front, (slot - 4.5f) * 0.32f, -10.5f);
        }

        internal static SimTimeline Build(U6aPreset preset, TrinityOrder baitOrder, int group, double firstHit = Lead)
        {
            var scene = preset.Scene;
            var timeline = new SimTimeline();
            var firstBait = BaitSlot(baitOrder, group);
            var expectedTank = group % 2;
            var name = $"第 {group + 1} 组三剑一体";
            Vector2 front = default;
            timeline.At(0, PositionBaits, name + "调整双坦仇恨与首刀引导");
            timeline.At(firstHit + 0.12, () =>
            {
                for (var slot = firstBait; slot <= firstBait + 1; slot++)
                    preset.Move(slot, SimPosition.Ellipse(Position(front, slot, firstBait + 1), 0.22f),
                        firstHit + 3.9, firstHit + 4.22, urgent: true);
            }, name + "交换第二刀引导");
            for (var i = 0; i < 2; i++)
            {
                var pulse = i;
                var at = firstHit + i * 4.05;
                timeline.At(at - 1.07, () => scene.ThordanP7.Execute(Actions.三剑一体_起手), name + "起手");
                // 百京后的首刀会用到场中的钢铁或月环施法者。其他刀由三处起始施法者接手。
                var helpers = group % 3 == 0 && pulse == 0 ? new[] { 2, 1, 3 } : new[] { 2, 1, 0 };
                timeline.At(at, () => ResolveTrinity(preset, $"{name}／第 {pulse + 1} 刀", expectedTank, firstBait + pulse, helpers), name + "结算");
            }
            return timeline;

            void PositionBaits()
            {
                front = scene.MainTankDirection;
                var order = scene.ThordanP7.GetPartyEnmityOrder();
                if (expectedTank != preset.Self && order.FirstOrDefault() != scene.Party[expectedTank])
                    scene.Party[expectedTank].Provoke(scene.ThordanP7);
                foreach (var slot in U6aPreset.Slots)
                {
                    var hold = slot == firstBait || slot == firstBait + 1 ? firstHit + 0.12 : firstHit + 4.18;
                    preset.Move(slot, SimPosition.Ellipse(Position(front, slot, firstBait), 0.22f), firstHit - 0.12, hold, urgent: true);
                }
            }
        }

        private static void ResolveTrinity(U6aPreset preset, string name, int expectedTank, int expectedBait, int[] helpers)
        {
            var scene = preset.Scene;
            var snapshot = scene.Snapshot();
            var tankOrder = scene.ThordanP7.GetPartyEnmityOrder();
            var first = scene.Party.IndexOf(tankOrder.ElementAtOrDefault(0));
            var second = scene.Party.IndexOf(tankOrder.ElementAtOrDefault(1));
            var closest = snapshot.Nearest(U6aPreset.Center)?.Slot ?? expectedBait;
            var targets = new[] { first < 0 ? expectedTank : first, second < 0 ? 1 - expectedTank : second, closest };
            var expected = new[] { expectedTank, 1 - expectedTank, expectedBait };
            var actions = new[] { Actions.三剑一体_一仇暗刀, Actions.三剑一体_二仇光刀, Actions.三剑一体_最近引导 };
            scene.Run(snapshot, targets.Select(CreateHit));

            AreaCheck CreateHit(int target, int index)
            {
                var label = name + (index == 0 ? "／一仇暗刀" : index == 1 ? "／二仇光刀" : "／最近引导");
                return new AreaCheck(label, actions[index], centerSlot: target)
                {
                    Rule = _ => target == expected[index] ? null :
                        index == 2 ? "引导以结算时离托尔丹最近的队员为准。" : "双坦需要按组交替一仇，防止同色易伤叠高。",
                    Visual = PlayHit,
                    Failed = result => preset.Report(result.DescribeBaitFailure(label, expected[index], target), result)
                }.RequireSlots(target);

                void PlayHit(CheckResult result)
                {
                    var actor = scene.Helpers[helpers[index]];
                    result.Apply(actor, actions[index], scene.Party[target]);
                    foreach (var hit in result.Participants)
                    {
                        if (index != 1)
                            hit.Actor.AdjustStatusStacks(Statuses.暗属性耐性降低, 1, source: actor);
                        if (index != 0)
                            hit.Actor.AdjustStatusStacks(Statuses.光属性耐性降低, 1, source: actor);
                        if (index == 2)
                            hit.Actor.SetStatus(Statuses.物理受伤加重, source: actor);
                    }
                }
            }
        }
    }
}
