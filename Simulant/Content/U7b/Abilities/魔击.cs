using Simulant.Content.U7b.Presets;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Timeline;
using System;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Abilities
{
    internal static class 魔击
    {
        private static readonly int[] Healers = { 2, 3 };
        private static readonly int[] DamageDealers = { 4, 5, 6, 7 };
        internal static readonly int[] Tanks = { 0, 1 };

        internal static void Add(SimTimeline timeline, U7bPreset preset, double[] hits, int tank, bool invulnerableTank = false)
        {
            var scene = preset.scene;
            timeline.At(Math.Max(0, hits[0] - 4), () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    preset.Move(slot, Position(slot), hits[0] - 0.12, hits[hits.Length - 1] + 0.1, urgent: true);
            }, "按职能集合准备魔击");

            for (var i = 0; i < hits.Length; i++)
            {
                var number = i + 1;
                var healer = Healers[preset.Random.Next(Healers.Length)];
                var damage = DamageDealers[preset.Random.Next(DamageDealers.Length)];
                timeline.At(hits[i] - 0.8, () => scene.PlayKefkaEffect(ActionId.魔击_本体), "魔击起手");
                timeline.At(hits[i], () =>
                {
                    var first = scene.Party.IndexOf(scene.Kefka.GetPartyEnmityOrder().FirstOrDefault());
                    if (first < 0)
                        first = tank;
                    var solo = invulnerableTank && scene.Party[first].JudgementInvulnerable;
                    var tankGroup = solo ? new[] { first } : Tanks;
                    var snapshot = PartySnapshot.Capture(scene.Party);
                    scene.Resolve(new[]
                    {
                        preset.Targeted(snapshot, $"第 {number} 次魔击（坦克）", ActionId.魔击_T, 0, first, tankGroup, exact: !solo),
                        preset.Targeted(snapshot, $"第 {number} 次魔击（治疗）", ActionId.魔击_H, 1, healer, Healers),
                        preset.Targeted(snapshot, $"第 {number} 次魔击（输出）", ActionId.魔击_D, 2, damage, DamageDealers)
                    });
                }, "三项职能分摊结算");
            }
        }

        internal static Vector2 Position(int slot)
            => U7bPreset.Center + PolarDir3(8, slot < 2 ? 0 : slot < 4 ? 2 : 1);
    }
}
