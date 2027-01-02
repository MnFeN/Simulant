using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.StatusDefs;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(5.2)]
    internal sealed class P52癫狂交响曲 : U7bPreset
    {
        public override string Name => "P5-2 癫狂交响曲";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 23);
        public override PhaseData Phase => Scene.P5;
        public override string Description => "神圣坦接一仇，须开无敌覆盖最后的混沌神圣和核爆扩散。魔击可由双坦分摊或一仇坦开无敌单吃。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(Spread八方), "八方站位", OrchestraSpread.正八方,
                (OrchestraSpread.正八方, "正八方：同绝伊甸 P1 雾龙站位"),
                (OrchestraSpread.斜八方, "斜八方：同绝欧米茄 P1 分散站位")),
            Choice(nameof(InvulnerableTank), "本轮无敌者（初始二仇）", Role8.MT,
                (Role8.MT, "MT"),
                (Role8.ST, "ST"))
        };

        public OrchestraSpread Spread八方 { get; set; }
        public Role8 InvulnerableTank { get; set; } = Role8.ST;

        protected override double StartDelay => 4;
        protected override SimPosition P5InitialPosition(int slot) => SimPosition.Ellipse(Center, 10);

        protected override int HelperCount => 5;

        protected override void LoadSubPresetOptions(PresetConfiguration options)
            => Spread八方 = options.Read(nameof(Spread八方), OrchestraSpread.正八方);

        protected override void OnStart() => StartP5(BuildExercise, InvulnerableTank == Role8.MT ? 1 : 0);

        private SimTimeline BuildExercise()
        {
            var tank = (int)InvulnerableTank - 1;
            var timeline = BuildMechanic(tank);
            timeline.At(22, Complete, "癫狂交响曲结束");
            return timeline;
        }

        private static readonly int[] 正八方Dir16s = { 0, 14, 4, 8, 6, 10, 2, 12 };
        private static readonly int[] 斜八方Dir16s = { 1, 15, 5, 11, 7, 9, 3, 13 };

        internal SimTimeline BuildMechanic(int invulnerableTank, bool secondOrchestra = false, double magicAt = 13.16)
        {
            var timeline = new SimTimeline();
            var firstHoly = AllSlots.Skip(2).OrderBy(_ => Random.Next()).Take(3).ToArray();
            var secondHoly = AllSlots.Skip(2).Except(firstHoly).ToArray();
            var holy = invulnerableTank;
            var flare = 1 - holy;
            timeline.At(0, () =>
            {
                Scene.KefkaP5.Cast(Actions.癫狂交响曲_读条);
                if (!secondOrchestra)
                {
                    Scene.KefkaP5.NpcYell(19496);
                    Scene.KefkaP5.PlayVoice(8206501);
                }

                MoveAll(slot => SpreadArea(slot, slot < 2 ? 9 : 8.5),
                    Actions.癫狂交响曲_读条.CastTime - 2, 5.95, urgent: true);
            }, "癫狂交响曲读条与八方分散");
            timeline.At(5.89, ResolveFirstHoly, "核爆与三人神圣分散结算");
            timeline.At(6.04, MoveForSecondHoly, "双坦集合，首轮神圣后退，另一组三人引导");
            timeline.At(6.49, () =>
            {
                Scene.Party[flare].SetStatus(Statuses.顺手加个核爆.OnExpire(ResolveFlare));
                Scene.Party[holy].SetStatus(Statuses.顺手加个神圣.OnExpire(ResolveHoly));
            }, "施加顺手加个核爆与神圣");
            timeline.At(8.16, () => Scene.KefkaP5.Execute(Actions.癫狂交响曲_起手), "癫狂交响曲追加演出");
            timeline.At(9.06, ResolveSecondHoly, "混沌核爆与最近三人神圣结算");
            timeline.At(9.15, SwapTanks, "核爆坦去场边，神圣坦接仇恨，大团远离核爆");
            timeline.At(11.25, () =>
            {
                if (holy != Self)
                    Scene.Party[holy].UseInvulnerability();
            }, "模拟神圣坦开无敌");

            var hits = secondOrchestra ? new[] { 4.00, 7.13, 10.26 } : new[] { 4.00, 7.13 };
            var magic = BuildMagic(MagicStart, hits);
            if (secondOrchestra)
                magic.At(hits[1] + 0.10, () => Move(flare, MagicPosition(flare), hits[2] - 0.12, hits[2] + 0.10, urgent: true),
                    "核爆坦回正北分摊第三次魔击");
            timeline.At(magicAt, magic);
            return timeline;

            // 第一轮点名时才按仇恨确定核爆坦。前两击由神圣坦开无敌单吃，核爆坦在西北（MT）或东北（ST）等候。
            SimPosition MagicStart(int slot)
                => slot == flare ? SimPosition.Ellipse(Center + PolarDir8(9, slot == 0 ? 1 : -1), 1.5f) : MagicPosition(slot);

            void ResolveFirstHoly()
            {
                var enmity = Scene.KefkaP5.GetPartyEnmityOrder();
                if (enmity.Length >= 2)
                {
                    flare = Scene.Party.IndexOf(enmity[0]);
                    holy = Scene.Party.IndexOf(enmity[1]);
                }
                foreach (var slot in new[] { flare, holy }.Concat(firstHoly))
                {
                    var name = slot < 2 ? "癫狂交响曲／核爆点名" : "癫狂交响曲／第一轮神圣";
                    var action = slot == flare || slot == holy ? Actions.核爆 : Actions.神圣;
                    Scene.Run(Targeted(name, action, slot));
                }
            }

            void MoveForSecondHoly()
            {
                // 引导点距场中 8 米，相邻两人各浮动 0.5 米后仍相距超过 5 米。
                var arrival = (7.5, 8.6);
                foreach (var slot in Tanks)
                    Move(slot, SimPosition.Ellipse(Center + PolarDir4(9.5, 0), 0.5f), arrival, 9.12);
                foreach (var slot in secondHoly)
                    Move(slot, SpreadArea(slot, 8), arrival, 9.12);
                foreach (var slot in firstHoly)
                {
                    // 正八方 D3 退到正西引导点外侧。
                    var area = Spread八方 == OrchestraSpread.正八方 && slot == (int)Role8.D3 - 1
                        ? SimPosition.Ellipse(Center + PolarDir4(14.5, 1), 0.5f) : SpreadArea(slot, 14.5);
                    Move(slot, area, arrival, 9.12);
                }
            }

            void ResolveSecondHoly()
            {
                var closest = Scene.Snapshot().Alive().Nearest(Scene.KefkaP5.Pos, 3).Select(member => member.Slot).ToArray();
                Scene.Run(Targeted("癫狂交响曲／混沌核爆", Actions.混沌核爆_分摊, flare, Tanks));
                foreach (var slot in closest)
                    Scene.Run(Targeted("癫狂交响曲／第二轮神圣", Actions.神圣, slot));

                if (!closest.OrderBy(slot => slot).SequenceEqual(secondHoly.OrderBy(slot => slot)))
                {
                    Fail(MechanicError.Fixed("癫狂交响曲／第二轮神圣引导", secondHoly, closest,
                        "实际目标是离凯夫卡最近的三人，首轮吃过神圣的队员应后退。"));
                }
            }

            void SwapTanks()
            {
                // 神圣坦接一仇并开无敌单吃神圣，核爆坦独自去场边。
                if (holy != Self)
                    Scene.Party[holy].Provoke(Scene.KefkaP5);
                Move(flare, SimPosition.Ellipse(Center + PolarDir4(18.7, 0), 0.5f), 12.20, 12.7, urgent: true);
                Move(holy, SimPosition.Ellipse(Center + PolarDir4(8, 0), 0.5f), 12.20, 12.7, urgent: true);
                var south = SimPosition.AnnularSector(Center, Scene.KefkaP5.Entity.HitboxRadius + 1.5f, 2.Dir4ToRad(), 1.5f, 15.Deg());
                for (var slot = 2; slot < 8; slot++)
                    Move(slot, south, (10.7, 12.0), 12.7);
            }

            void ResolveFlare(SimActor holder)
            {
                // 神圣坦可以被核爆扩散波及。
                Scene.Run(Targeted("癫狂交响曲／核爆扩散", Actions.核爆扩散, Scene.Party.IndexOf(holder), optional: new[] { holy }));
            }

            void ResolveHoly(SimActor holder)
            {
                var slot = Scene.Party.IndexOf(holder);
                var solo = new[] { slot };
                var holyCheck = Targeted("癫狂交响曲／混沌神圣", Actions.混沌神圣_分摊, slot, solo);
                var invulnerable = false;
                holyCheck.Rule = CheckHoly;
                holyCheck.Failed = ReportHoly;
                Scene.Run(holyCheck);

                string CheckHoly(IReadOnlyList<PartyMemberSnapshot> players)
                {
                    invulnerable = holder.JudgementInvulnerable;
                    return invulnerable ? AreaCheck.CheckPartyAssignment(players, solo)
                        : $"{Roles[slot]} 的无敌未覆盖混沌神圣，神圣坦应开无敌单吃。";
                }

                void ReportHoly(CheckResult result)
                {
                    var error = result.DescribeFailure(holyCheck.Name, solo, slot);
                    if (!invulnerable)
                        error.WithAttribution(solo, "自身无敌未覆盖混沌神圣");
                    Report(error, result);
                }
            }
        }

        private SimPosition SpreadArea(int slot, double radius)
        {
            var dir16 = (Spread八方 == OrchestraSpread.正八方 ? 正八方Dir16s : 斜八方Dir16s)[slot];
            return SimPosition.Ellipse(Center + PolarDir16(radius, dir16), 0.5f);
        }
    }

    internal enum OrchestraSpread
    {
        正八方,
        斜八方
    }
}
