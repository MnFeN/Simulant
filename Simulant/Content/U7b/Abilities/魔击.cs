using Simulant.Content.U7b.Presets;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Timeline;
using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7b.Abilities
{
    internal static class 魔击
    {
        private static readonly int[] Healers = { 2, 3 };
        private static readonly int[] DamageDealers = { 4, 5, 6, 7 };
        internal static readonly int[] Tanks = { 0, 1 };

        internal static void Add(SimTimeline timeline, U7bPreset fight, double[] hits, int tank, bool invulnerableTank = false)
        {
            timeline.At(Math.Max(0, hits[0] - 4), () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    fight.Move(slot, Position(slot), hits[0] - 0.12, hits[hits.Length - 1] + 0.1, urgent: true);
            }, "按职能集合准备魔击");

            for (var i = 0; i < hits.Length; i++)
            {
                var number = i + 1;
                var healer = Healers[fight.Random.Next(Healers.Length)];
                var damage = DamageDealers[fight.Random.Next(DamageDealers.Length)];
                timeline.At(hits[i] - 0.8, () => fight.BossEffect(ActionId.魔击_起手), "魔击起手");
                timeline.At(hits[i], () =>
                {
                    var first = fight.Arena.Party.IndexOf(fight.Arena.EntityManager.GetPartyEnmityOrder(fight.Boss).FirstOrDefault());
                    if (first < 0)
                        first = tank;
                    var solo = invulnerableTank && fight.Arena.Party[first].JudgementInvulnerable;
                    var tankGroup = solo ? new[] { first } : Tanks;
                    var snapshot = PartySnapshot.Capture(fight.Arena.Party);
                    fight.Resolve(new[]
                    {
                        fight.Targeted(snapshot, $"第 {number} 次魔击（坦克）", ActionId.魔击_坦克, 0, first, tankGroup, exact: !solo),
                        fight.Targeted(snapshot, $"第 {number} 次魔击（治疗）", ActionId.魔击_治疗, 1, healer, Healers),
                        fight.Targeted(snapshot, $"第 {number} 次魔击（输出）", ActionId.魔击_输出, 2, damage, DamageDealers)
                    });
                }, "三项职能分摊结算");
            }
        }

        internal static Vector2 Position(int slot)
        {
            var angle = slot < 2 ? 0 : slot < 4 ? 2 * Math.PI / 3 : 4 * Math.PI / 3;
            return U7bPreset.Center + U7bPreset.NorthVector(angle) * 8;
        }
    }
}
