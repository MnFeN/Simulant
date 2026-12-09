using Simulant.Content.U6a.Presets;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6a.Abilities
{
    internal sealed class 三剑一体
    {
        private readonly U6aPreset _fight;

        internal 三剑一体(U6aPreset fight) => _fight = fight;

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

        internal void Add(SimTimeline timeline, int group, double firstHit, double earliest = 0)
        {
            var firstBait = BaitSlot(_fight.BaitOrder, group);
            var expectedTank = group % 2;
            var name = $"第 {group + 1} 组三剑一体";
            Vector2 front = default;
            timeline.At(Math.Max(earliest, firstHit - 3.8), () =>
            {
                front = _fight.MainTankDirection;
                var order = _fight.Arena.EntityManager.GetPartyEnmityOrder(_fight.Boss);
                if (expectedTank != _fight.PlayerIndex && order.FirstOrDefault() != _fight.Arena.Party[expectedTank])
                    _fight.Arena.EntityManager.UsePartyEnmityAction(_fight.Arena.Party[expectedTank], provoke: true, target: _fight.Boss);
                foreach (var slot in U6aPreset.Slots)
                {
                    var hold = slot == firstBait || slot == firstBait + 1 ? firstHit + 0.12 : firstHit + 4.18;
                    _fight.Move(slot, Position(front, slot, firstBait), firstHit - 0.12, hold, urgent: true);
                }
            }, name + "调整双坦仇恨与首刀引导");
            timeline.At(firstHit + 0.12, () =>
            {
                _fight.Move(firstBait, Position(front, firstBait, firstBait + 1), firstHit + 3.9, firstHit + 4.22, urgent: true);
                _fight.Move(firstBait + 1, Position(front, firstBait + 1, firstBait + 1), firstHit + 3.9, firstHit + 4.22, urgent: true);
            }, name + "交换第二刀引导");
            for (var i = 0; i < 2; i++)
            {
                var pulse = i;
                var at = firstHit + i * 4.05;
                timeline.At(at - 1.07, () => _fight.BossEffect(ActionId.三剑一体_起手), name + "起手");
                // 百京后的首刀会用到场中的钢铁或月环施法者。其他刀由三处起始施法者接手。
                var helpers = group % 3 == 0 && pulse == 0 ? new[] { 2, 1, 3 } : new[] { 2, 1, 0 };
                timeline.At(at, () => ResolveTrinity($"{name}／第 {pulse + 1} 刀", expectedTank, firstBait + pulse, helpers), name + "结算");
            }
        }

        private readonly (int Stacks, double Until)[,] _trinityVulnerability = new (int, double)[2, 8];

        private void ResolveTrinity(string name, int expectedTank, int expectedBait, int[] helpers)
        {
            var snapshot = PartySnapshot.Capture(_fight.Arena.Party);
            var tankOrder = _fight.Arena.EntityManager.GetPartyEnmityOrder(_fight.Boss);
            var first = _fight.Arena.Party.IndexOf(tankOrder.ElementAtOrDefault(0));
            var second = _fight.Arena.Party.IndexOf(tankOrder.ElementAtOrDefault(1));
            var closest = snapshot.Nearest(U6aPreset.Center)?.Slot ?? expectedBait;
            var targets = new[] { first < 0 ? expectedTank : first, second < 0 ? 1 - expectedTank : second, closest };
            var expected = new[] { expectedTank, 1 - expectedTank, expectedBait };
            var actions = new[] { ActionId.三剑一体_一仇暗刀, ActionId.三剑一体_二仇光刀, ActionId.三剑一体_最近引导 };
            _fight.Resolve(targets.Select((target, index) =>
            {
                var point = snapshot.Get(target).Position;
                var label = name + (index == 0 ? "／一仇暗刀" : index == 1 ? "／二仇光刀" : "／最近引导");
                return new AreaMechanic(label, ActionArea.FromAction(actions[index]), point)
                {
                    LockedSnapshot = snapshot,
                    Check = players => target == expected[index] ? AreaMechanic.CheckPartyAssignment(players, new[] { target }) :
                        index == 2 ? "引导以结算时离托尔丹最近的队员为准。" : "双坦需要按组交替一仇，防止同色易伤叠高。",
                    Visual = result =>
                    {
                        var actor = _fight.Helpers[helpers[index]];
                        actor.ExecuteActionEffect(actions[index], _fight.Arena.Party[target], hitTargets: result.HitActors, packetTargetCapacity: 8);
                        foreach (var hit in result.Participants)
                        {
                            if (index != 1)
                                ApplyTrinityStatus(hit.Slot, 0, actor);
                            if (index != 0)
                                ApplyTrinityStatus(hit.Slot, 1, actor);
                            if (index == 2)
                                hit.Actor.SetStatus(StatusId.物理受伤加重, 60, 0, actor);
                        }
                    },
                    Failed = result => _fight.Report(result.DescribeBaitFailure(label, new[] { expected[index] },
                        expected[index], target), result)
                };
            }));
        }

        private void ApplyTrinityStatus(int slot, int element, SimActor source)
        {
            const float duration = 37;
            var now = _fight.Scheduler.ElapsedSeconds;
            var previous = _trinityVulnerability[element, slot];
            var stacks = previous.Until > now ? previous.Stacks + 1 : 1;
            _trinityVulnerability[element, slot] = (stacks, now + duration);
            var status = element == 0 ? StatusId.暗属性耐性降低 : StatusId.光属性耐性降低;
            _fight.Arena.Party[slot].SetStatus(status, duration, (ushort)stacks, source);
        }
    }
}
