using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.Mechanics;
using Simulant.Content.U7b.StatusDefs;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(5.2)]
    internal sealed class P52癫狂交响曲 : U7bPreset
    {
        public override string Name => "P5-2 癫狂交响曲";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(Spread), "八方站位", OrchestraSpread.Eden,
                (OrchestraSpread.Eden, "绝伊甸 P1 雾龙站位（正八方）"),
                (OrchestraSpread.Omega, "绝欧米茄 P1 分散站位（斜八方）")),
            new CheckBoxOption(nameof(SecondOrchestra), "练习第二次癫狂（MT 开无敌）", false)
        };

        public OrchestraSpread Spread { get; set; }
        public bool SecondOrchestra { get; set; }

        protected override int InitialMainTank => SecondOrchestra ? 1 : 0;
        protected override Vector2 InitialPartyPosition(int slot) => Position(Spread, slot);

        protected override int HelperCount => 5;

        protected override SimTimeline BuildExercise()
        {
            var timeline = Build(this, Spread, SecondOrchestra);
            var hits = SecondOrchestra ? new[] { 4.00, 7.13, 10.26 } : new[] { 4.00, 7.13 };
            timeline.At(13.16, 魔击.Build(this, hits, 1 - InitialMainTank, invulnerableTank: true));
            timeline.At(SecondOrchestra ? 25 : 22, Complete, "癫狂交响曲结束");
            return timeline;
        }

        private static readonly int[] EdenDirs16 = { 0, 14, 4, 8, 6, 10, 2, 12 };
        private static readonly int[] OmegaDirs16 = { 1, 15, 5, 11, 7, 9, 3, 13 };

        internal static SimTimeline Build(U7bPreset preset, OrchestraSpread spread, bool secondOrchestra)
        {
            var scene = preset.Scene;
            var timeline = new SimTimeline();
            var firstHoly = AllSlots.Skip(2).OrderBy(_ => preset.Random.Next()).Take(3).ToArray();
            var secondHoly = AllSlots.Skip(2).Except(firstHoly).ToArray();
            var flare = secondOrchestra ? 1 : 0;
            var holy = 1 - flare;
            var tankSide = Vector2.Normalize(SpreadOffset(spread, 0, 1) + SpreadOffset(spread, 1, 1));
            var tankStack = Center + tankSide * 11.5f;
            var edge = Center + tankSide * 18.7f;
            var crowd = Center - tankSide * 12.0f;
            timeline.At(0, () =>
            {
                scene.Kefka.BeginCast(Actions.癫狂交响曲_读条);
                if (!secondOrchestra)
                {
                    scene.Kefka.NpcYell(19496);
                    scene.Kefka.PlayVoice(8206501);
                }

                for (var slot = 0; slot < 8; slot++)
                    preset.Move(slot, Position(spread, slot), 5.55, 5.95);
            }, "癫狂交响曲读条与八方分散");
            timeline.At(4.99, () => scene.Kefka.Execute(Actions.癫狂交响曲_读条), "癫狂交响曲起手");
            timeline.At(5.89, ResolveFirstHoly, "核爆与三人神圣分散结算");
            timeline.At(6.04, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                {
                    // 相邻引导者相差 45 度，两人的取样区都必须避开对方半径 5 米的神圣。
                    var point = slot < 2 ? tankStack : Center + SpreadOffset(spread, slot, firstHoly.Contains(slot) ? 14.5 : 7.5);
                    preset.Move(slot, point, 8.88, 9.12, urgent: true);
                }
            }, "双坦集合，首轮神圣后退，另一组三人引导");
            timeline.At(6.49, () =>
            {
                scene.Party[flare].SetStatus(Statuses.顺手加个核爆, source: scene.Kefka);
                scene.Party[holy].SetStatus(Statuses.顺手加个神圣, source: scene.Kefka);
            }, "施加顺手加个核爆与神圣");
            timeline.At(8.16, () => scene.Kefka.Execute(Actions.癫狂交响曲_起手), "癫狂交响曲追加演出");
            timeline.At(9.06, ResolveSecondHoly, "混沌核爆与最近三人神圣结算");
            timeline.At(9.15, SwapTanks, "核爆坦去场边，神圣坦接仇恨，大团远离核爆");
            timeline.At(11.25, () =>
            {
                if (holy != preset.Self)
                    scene.Party[holy].UseInvulnerability();
            }, "模拟神圣坦开无敌");
            timeline.At(12.56, ResolveTankMarkers, "核爆扩散、神圣分摊与一仇检查");
            return timeline;

            void ResolveFirstHoly()
            {
                var enmity = scene.Kefka.GetPartyEnmityOrder();
                if (enmity.Length >= 2)
                {
                    flare = scene.Party.IndexOf(enmity[0]);
                    holy = scene.Party.IndexOf(enmity[1]);
                }
                var checks = new List<SimCheck>();
                foreach (var slot in new[] { flare, holy }.Concat(firstHoly))
                {
                    var name = slot < 2 ? "癫狂交响曲／核爆点名" : "癫狂交响曲／第一轮神圣";
                    var action = slot == flare || slot == holy ? Actions.核爆 : Actions.神圣;
                    checks.Add(preset.Targeted(name, action, slot));
                }
                scene.Run(checks);
            }

            void ResolveSecondHoly()
            {
                var snapshot = scene.Snapshot();
                var closest = snapshot.Nearest(scene.Kefka.Pos, 3).Select(member => member.Slot).ToArray();
                var checks = new List<AreaCheck>
                {
                    preset.Targeted("癫狂交响曲／混沌核爆", Actions.混沌核爆_分摊, flare, 魔击.Tanks)
                };
                foreach (var slot in closest)
                    checks.Add(preset.Targeted("癫狂交响曲／第二轮神圣", Actions.神圣, slot));
                scene.Run(snapshot, checks);
                if (!closest.OrderBy(slot => slot).SequenceEqual(secondHoly.OrderBy(slot => slot)))
                {
                    preset.Fail(MechanicError.Fixed("癫狂交响曲／第二轮神圣引导", secondHoly, closest,
                        "实际目标是离凯夫卡最近的三人，首轮吃过神圣的队员应后退。"));
                }
            }

            void SwapTanks()
            {
                // 神圣坦接一仇并开无敌单吃神圣，核爆坦独自去场边。
                if (holy != preset.Self)
                    scene.Party[holy].Provoke(scene.Kefka);
                preset.Move(flare, edge, 12.20, 12.7, urgent: true);
                preset.Move(holy, tankStack - tankSide * 3.5f, 12.20, 12.7, urgent: true);
                for (var slot = 2; slot < 8; slot++)
                    preset.Move(slot, crowd, 12.20, 12.7, 0.4f, urgent: true);
            }

            void ResolveTankMarkers()
            {
                var protectedTank = scene.Party[holy].JudgementInvulnerable;
                var holyExpected = protectedTank ? new[] { holy } : firstHoly.Concat(new[] { holy }).ToArray();
                scene.Run(new[]
                {
                    preset.Targeted("癫狂交响曲／核爆扩散", Actions.核爆扩散, flare,
                        optional: protectedTank ? new[] { holy } : null),
                    preset.Targeted("癫狂交响曲／混沌神圣", Actions.混沌神圣_分摊, holy, holyExpected)
                });
                scene.Party[flare].RemoveStatus(Statuses.顺手加个核爆);
                scene.Party[holy].RemoveStatus(Statuses.顺手加个神圣);

                var top = scene.Kefka.GetPartyEnmityOrder().FirstOrDefault();
                if (top != scene.Party[holy])
                {
                    var actual = scene.Party.IndexOf(top);
                    preset.Fail(MechanicError.Bait("癫狂交响曲／交换一仇", new[] { holy }, actual < 0 ? Array.Empty<int>() : new[] { actual },
                        holy, actual < 0 ? (int?)null : actual, reason: "神圣坦应在核爆扩散前接走一仇。"));
                }
            }
        }

        private static Vector2 SpreadOffset(OrchestraSpread spread, int slot, double radius)
            => PolarDir16(radius, (spread == OrchestraSpread.Eden ? EdenDirs16 : OmegaDirs16)[slot]);

        private static Vector2 Position(OrchestraSpread spread, int slot)
            => Center + SpreadOffset(spread, slot, slot < 2 ? 9 : 8.5);
    }

    internal enum OrchestraSpread
    {
        Eden,
        Omega
    }
}
