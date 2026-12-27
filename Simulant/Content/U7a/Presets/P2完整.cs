using Simulant.Content.U7a.EntityDefs;
using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.StatusDefs;
using Simulant.Core.Environment;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System.Linq;
using System;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Presets
{
    [PhaseSelectionOrder(2.0)]
    internal sealed class P2完整 : U7aPreset
    {
        public override PhaseData Phase => Scene.P2;

        public override string Name => "P2 完整";
        public override string Author => "Akitokunnn";
        public override DateTime LastUpdated => new DateTime(2026, 12, 27);
        public override string Description =>
            "从希瓦登场开始，连续练习 P2 的完整机制，包含四剑斩、钻石星尘、镜中奇遇和光之失控，到绝对零度起读为止。\n\n" +
            "四剑斩第一击后由 ST 挑衅接第二击，神圣射线前由 MT 挑衅拿回。自己是坦克时需要自己挑衅，MT 也可以开无敌连吃两击。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            new LabelOption("沿用各阶段模拟中的可用选项。"),
            Role8Option()
        };

        // 以希瓦可选中为零点。
        private const double QuadrupleSlashAt = 6.224;
        private const double DiamondDustAt = QuadrupleSlashAt + 15.651;
        private const double MirrorMirrorAt = DiamondDustAt + 64.070;
        private const double LightRampantAt = MirrorMirrorAt + 37.741;
        private const double AdvanceAt = LightRampantAt + 51.374;

        private static readonly SimHpTrack HpTrack = new SimHpTrack(
            (0, Npcs.冰巫女_登场.MaxHp), (6.22, 24264878), (16.08, 22732672), (26.05, 20766482),
            (35.06, 19271879), (72.72, 19271879), (81.22, 18059195), (91.19, 16158379),
            (101.00, 12984709), (110.96, 10945060), (121.02, 9119469), (131.60, 7630320),
            (160.72, 7630320), (166.21, 6757999), (171.19, 5787480), (175.06, 5246400));

        private P23光之失控 _lightRampant;

        protected override int HelperCount => 40;

        protected override SimActor PrepareBosses() => Scene.PrepareIceMaidenEntrance();

        protected override void PrepareAdditionalActors()
        {
            Scene.PrepareMirrors();
            Scene.PrepareReflection();
        }

        protected override SimPosition InitialPartyPosition(int slot) => Spot(Center + PolarDir8(4, P2SpreadDir8[slot]), 2);

        protected override void OnStop() => _lightRampant?.CancelChains();

        protected override SimTimeline BuildExercise()
        {
            _lightRampant = CreateSubPreset<P23光之失控>();
            var timeline = new SimTimeline();
            timeline.At(0, () => HpTrack.Play(Boss, Origin), "开始回放希瓦血量");
            timeline.At(0, () => ShowDialogue(3, Boss), "ShowDialogue 希瓦·米特隆：竟然企图扰乱这份寂静……");
            timeline.At(0, () => Boss.SetTargetable(true), "希瓦可选中");
            timeline.At(0.086, () => Boss.PlayTimeline(7747), "希瓦登场");
            timeline.At(2.271, () => Boss.FollowTopEnmity = EnmityFollowMode.FacingOnly, "希瓦跟随一仇转向");
            timeline.At(QuadrupleSlashAt, BuildQuadrupleSlash());

            const double southernJumpAt = DiamondDustAt - P21钻石星尘.FirstCastAt;
            timeline.At(southernJumpAt, () => Boss.FollowTopEnmity = EnmityFollowMode.Disabled, "希瓦起跳后固定朝向");
            timeline.At(southernJumpAt, CreateSubPreset<P21钻石星尘>().BuildMechanic());
            timeline.At(QuadrupleSlashAt + 67.631, () => Provoke(0), "主坦挑衅拿回一仇");
            timeline.At(DiamondDustAt + 58.2, () => Boss.FollowTopEnmity = EnmityFollowMode.FacingOnly, "神圣射线后希瓦跟随一仇转向");

            timeline.At(MirrorMirrorAt, () => Scene.SetTankTarget(Boss), "镜中奇遇由主坦拉怪");
            timeline.At(MirrorMirrorAt, CreateSubPreset<P22镜中奇遇>().BuildMechanic());
            timeline.At(MirrorMirrorAt + 33.6, () => MoveAll(LightRampantOpening, (LightRampantAt - 2, LightRampantAt), LightRampantAt + 1),
                "放逐后回到场中准备光之失控");

            timeline.At(LightRampantAt - P23光之失控.FirstCastAt, _lightRampant.BuildMechanic());
            timeline.At(LightRampantAt, BuildAdvance());
            timeline.At(AdvanceAt, Complete, "P2 结束");
            return timeline;

            SimPosition LightRampantOpening(int slot)
                => _lightRampant.OpeningArea(Center, slot, P23光之失控.DefaultOpeningRadius);
        }

        private SimTimeline BuildQuadrupleSlash()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () =>
            {
                Boss.SetModelAttributes(Npcs.希瓦双剑部件);
                Icon(Scene.Party.IndexOf(TopEnmity), 0xDA);
                Boss.Cast(Actions.四剑斩_第一击, TopEnmity);
            }, "四剑斩读条");
            timeline.At(5.600, () =>
            {
                if (!TopEnmity.IsInvulnerable)
                    Provoke(1);
            }, "副坦挑衅接四剑斩第二击");
            timeline.At(5.758, () => Boss.SetModelState(Npcs.希瓦双剑蓄力), "四剑斩第二击蓄力姿态");
            timeline.At(6.650, () => Boss.Cast(Actions.四剑斩_第二击, TopEnmity).OnHit(CheckSecondHit), "四剑斩第二击读条");
            timeline.At(9.949, () => Boss.SetModelState(Npcs.冰巫女.ModelState), "四剑斩姿态恢复");
            timeline.At(12.222, () =>
            {
                Boss.SetModelAttributes(Npcs.希瓦冰面部件);
                Boss.SetModelState(Npcs.希瓦战斗姿态);
                AttackTopEnmity(Actions.AutoAttack_P2);
            }, "希瓦收起双剑并普攻");
            return timeline;

            void CheckSecondHit(ActionResult hit)
            {
                var target = hit.HitActors.Single();
                var slot = Scene.Party.IndexOf(target);
                if (slot >= 2 || (!target.IsInvulnerable && target.HasStatus(Statuses.物理受伤加重)))
                    Report(MechanicError.Rule("四剑斩第二击", new[] { Self == 1 ? Self : slot },
                        "需要坦克换仇，或在仍有物理受伤加重时开启无敌。"));
            }
        }

        private SimTimeline BuildAdvance()
        {
            var timeline = new SimTimeline();
            timeline.At(42.3, () => Boss.FollowTopEnmity = EnmityFollowMode.FacingOnly, "光之波动后希瓦跟随一仇转向");
            foreach (var time in new[] { 45.059, 48.085 })
                timeline.At(time, () => AttackTopEnmity(Actions.AutoAttack_P2), "希瓦普攻");
            timeline.At(48.396, () =>
            {
                foreach (var mirror in Scene.Mirrors)
                    mirror.Despawn();
            }, "回收镜子");
            timeline.At(48.450, () =>
            {
                Boss.FollowTopEnmity = EnmityFollowMode.Disabled;
                Boss.ExecuteAt(Actions.跳跃_光, Scene.Ground(Center), Boss.Heading);
            }, "希瓦跳回场中");
            timeline.At(49.151, () => Scene.FinishJump(Boss, Center, Boss.Heading), "希瓦落地");
            timeline.At(49.781, () => ShowDialogue(16, Boss), "ShowDialogue 希瓦·米特隆：既然还要抵抗……");
            timeline.At(49.991, () => Boss.ActorMove(Boss.Pos3D, 0, 90), "希瓦转向南侧");
            timeline.At(51.374, () => Boss.BeginCast(Actions.绝对零度), "绝对零度读条");
            return timeline;
        }

        private SimActor TopEnmity => Boss.GetPartyEnmityOrder()[0];

        private void Provoke(int slot)
        {
            if (slot != Self && TopEnmity == Scene.Party[slot ^ 1])
                Scene.Party[slot].Provoke(Boss);
        }
    }
}
