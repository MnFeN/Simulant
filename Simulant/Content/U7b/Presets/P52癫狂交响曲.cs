using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.Mechanics;
using Simulant.Content.U7b.StatusDefs;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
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
        public override string Description => "神圣坦接一仇，须开无敌覆盖最后的混沌神圣和核爆扩散。魔击可由双坦分摊或一仇坦开无敌单吃。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(Spread), "八方站位", OrchestraSpread.Eden,
                (OrchestraSpread.Eden, "同绝伊甸 P1 雾龙站位（正八方）"),
                (OrchestraSpread.Omega, "同绝欧米茄 P1 分散站位（斜八方）")),
            Choice(nameof(InvulnerableTank), "本轮无敌者（初始二仇）", Role8.MT,
                (Role8.MT, "MT"),
                (Role8.ST, "ST"))
        };

        public OrchestraSpread Spread { get; set; }
        public Role8 InvulnerableTank { get; set; } = Role8.ST;

        protected override double StartDelay => 4;
        protected override int InitialMainTank => InvulnerableTank == Role8.MT ? 1 : 0;
        protected override SimPosition InitialPartyPosition(int slot) => SimPosition.Ellipse(Center, 10);

        protected override int HelperCount => 5;

        protected override SimTimeline BuildExercise()
        {
            var tank = (int)InvulnerableTank - 1;
            var timeline = Build(this, Spread, tank);
            timeline.At(22, Complete, "癫狂交响曲结束");
            return timeline;
        }

        private static readonly int[] EdenDirs16 = { 0, 14, 4, 8, 6, 10, 2, 12 };
        private static readonly int[] OmegaDirs16 = { 1, 15, 5, 11, 7, 9, 3, 13 };

        internal static SimTimeline Build(U7bPreset preset, OrchestraSpread spread, int invulnerableTank,
            bool secondOrchestra = false, double magicAt = 13.16)
        {
            var scene = preset.Scene;
            var timeline = new SimTimeline();
            var firstHoly = AllSlots.Skip(2).OrderBy(_ => preset.Random.Next()).Take(3).ToArray();
            var secondHoly = AllSlots.Skip(2).Except(firstHoly).ToArray();
            var holy = invulnerableTank;
            var flare = 1 - holy;
            timeline.At(0, () =>
            {
                scene.Kefka.Cast(Actions.癫狂交响曲_读条);
                if (!secondOrchestra)
                {
                    scene.Kefka.NpcYell(19496);
                    scene.Kefka.PlayVoice(8206501);
                }

                preset.MoveAll(slot => SpreadArea(spread, slot, slot < 2 ? 9 : 8.5),
                    Actions.癫狂交响曲_读条.CastTime - 2, 5.95, urgent: true);
            }, "癫狂交响曲读条与八方分散");
            timeline.At(5.89, ResolveFirstHoly, "核爆与三人神圣分散结算");
            timeline.At(6.04, MoveForSecondHoly, "双坦集合，首轮神圣后退，另一组三人引导");
            timeline.At(6.49, () =>
            {
                scene.Party[flare].SetStatus(Statuses.顺手加个核爆);
                scene.Party[holy].SetStatus(Statuses.顺手加个神圣);
            }, "施加顺手加个核爆与神圣");
            timeline.At(8.16, () => scene.Kefka.Execute(Actions.癫狂交响曲_起手), "癫狂交响曲追加演出");
            timeline.At(9.06, ResolveSecondHoly, "混沌核爆与最近三人神圣结算");
            timeline.At(9.15, SwapTanks, "核爆坦去场边，神圣坦接仇恨，大团远离核爆");
            timeline.At(11.25, () =>
            {
                if (holy != preset.Self)
                    scene.Party[holy].UseInvulnerability();
            }, "模拟神圣坦开无敌");
            timeline.At(12.56, ResolveTankMarkers, "核爆扩散与神圣分摊");
            // 核爆坦由第一轮点名时的仇恨确定，魔击就位时再取实际槽位。
            timeline.At(magicAt, secondOrchestra
                ? 魔击.Build(preset, () => flare, 4.00, 7.13, 10.26)
                : 魔击.Build(preset, () => flare, 4.00, 7.13));
            return timeline;

            void ResolveFirstHoly()
            {
                var enmity = scene.Kefka.GetPartyEnmityOrder();
                if (enmity.Length >= 2)
                {
                    flare = scene.Party.IndexOf(enmity[0]);
                    holy = scene.Party.IndexOf(enmity[1]);
                }
                foreach (var slot in new[] { flare, holy }.Concat(firstHoly))
                {
                    var name = slot < 2 ? "癫狂交响曲／核爆点名" : "癫狂交响曲／第一轮神圣";
                    var action = slot == flare || slot == holy ? Actions.核爆 : Actions.神圣;
                    scene.Run(preset.Targeted(name, action, slot));
                }
            }

            void MoveForSecondHoly()
            {
                // 引导点距场中 8 米，相邻两人各浮动 0.5 米后仍相距超过 5 米。
                foreach (var slot in 魔击.Tanks)
                    preset.Move(slot, SimPosition.Ellipse(Center + PolarDir4(9.5, 0), 0.5f), 8.88, 9.12, urgent: true);
                foreach (var slot in secondHoly)
                    preset.Move(slot, SpreadArea(spread, slot, 8), 8.88, 9.12, urgent: true);
                foreach (var slot in firstHoly)
                {
                    // 正八方 D3 退到正西引导点外侧。
                    var area = spread == OrchestraSpread.Eden && slot == (int)Role8.D3 - 1
                        ? SimPosition.Ellipse(Center + PolarDir4(14.5, 1), 0.5f) : SpreadArea(spread, slot, 14.5);
                    preset.Move(slot, area, 8.88, 9.12, urgent: true);
                }
            }

            void ResolveSecondHoly()
            {
                var closest = scene.Snapshot().Nearest(scene.Kefka.Pos, 3).Select(member => member.Slot).ToArray();
                scene.Run(preset.Targeted("癫狂交响曲／混沌核爆", Actions.混沌核爆_分摊, flare, 魔击.Tanks));
                foreach (var slot in closest)
                    scene.Run(preset.Targeted("癫狂交响曲／第二轮神圣", Actions.神圣, slot));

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
                preset.Move(flare, SimPosition.Ellipse(Center + PolarDir4(18.7, 0), 0.5f), 12.20, 12.7, urgent: true);
                preset.Move(holy, SimPosition.Ellipse(Center + PolarDir4(8, 0), 0.5f), 12.20, 12.7, urgent: true);
                var south = SimPosition.AnnularSector(Center, scene.Kefka.Entity.HitboxRadius + 1.5f, 2.Dir4ToRad(), 1.5f, 15.Deg());
                for (var slot = 2; slot < 8; slot++)
                    preset.Move(slot, south, 12.20, 12.7, urgent: true);
            }

            void ResolveTankMarkers()
            {
                // 神圣坦可以被核爆扩散波及，单吃混沌神圣时必须有无敌覆盖这次结算。
                var solo = new[] { holy };
                scene.Run(preset.Targeted("癫狂交响曲／核爆扩散", Actions.核爆扩散, flare, optional: solo));
                var holyCheck = preset.Targeted("癫狂交响曲／混沌神圣", Actions.混沌神圣_分摊, holy, solo);
                var invulnerable = false;
                holyCheck.Rule = CheckHoly;
                holyCheck.Failed = ReportHoly;
                scene.Run(holyCheck);
                scene.Party[flare].RemoveStatus(Statuses.顺手加个核爆);
                scene.Party[holy].RemoveStatus(Statuses.顺手加个神圣);

                string CheckHoly(IReadOnlyList<PartyMemberSnapshot> players)
                {
                    invulnerable = scene.Party[holy].JudgementInvulnerable;
                    return invulnerable ? AreaCheck.CheckPartyAssignment(players, solo)
                        : $"{Roles[holy]} 的无敌未覆盖混沌神圣，神圣坦应开无敌单吃。";
                }

                void ReportHoly(CheckResult result)
                {
                    var error = result.DescribeFailure(holyCheck.Name, solo, holy);
                    if (!invulnerable)
                        error.WithAttribution(solo, "自身无敌未覆盖混沌神圣");
                    preset.Report(error, result);
                }
            }
        }

        private static SimPosition SpreadArea(OrchestraSpread spread, int slot, double radius)
        {
            var dir16 = (spread == OrchestraSpread.Eden ? EdenDirs16 : OmegaDirs16)[slot];
            return SimPosition.Ellipse(Center + PolarDir16(radius, dir16), 0.5f);
        }
    }

    internal enum OrchestraSpread
    {
        Eden,
        Omega
    }
}
