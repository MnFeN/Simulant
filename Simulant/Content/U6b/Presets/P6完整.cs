using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.EntityDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;
using static Simulant.Content.U6b.Scene;

namespace Simulant.Content.U6b.Presets
{
    /// <summary>从阿尔法欧米茄可选中开始，交替编排两次天箭和两次地火，最后接宇宙流星和魔数。</summary>
    [Ignore]
    [PhaseSelectionOrder(6.9)]
    internal sealed class P6完整 : U6bPreset
    {
        public override string Name => "P6 完整阶段";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 26);
        public override PhaseData Phase => Scene.P6;
        public override string Description =>
            "从阿尔法欧米茄可选中开始。宇宙记忆由 MT 开三级极限技，普攻由一、二仇分开单吃。\n" +
            "第二次地火接龙炎前后由 D1、D2 依次使用近战 LB3，核爆由 D4、D3 依次处理陨石。\n" +
            "两次魔数依次由 MT、H1 和 ST、H2 负责。请使用与练习位置相符的职业。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { Role8Option() };
        protected override int HelperCount => 32;

        private const double FirstArrowAt = 21.6;
        private const double FirstExaflareAt = 55.75;
        private const double SecondArrowAt = 98.45;
        private const double SecondExaflareAt = 132.3;
        private const double MeteorAt = 172.8;

        private static readonly SimHpTrack Hp = new SimHpTrack(
            (0, Npcs.欧米茄_P6.MaxHp), (19.66, 18705442), (28.68, 17842535), (43.71, 16867334),
            (55.67, 15943014), (70.67, 15014919), (82.70, 14184726), (93.97, 13396111),
            (109.62, 12429606), (121.69, 11654443), (134.35, 10360215), (148.66, 8770167),
            (163.68, 7512123), (175.68, 6436325), (190.10, 5367453), (199.65, 4538096),
            (208.71, 3795146), (223.70, 2891940), (238.73, 1950810), (254.65, 483152));

        protected override void PrepareBosses() => Scene.PrepareP6Omega();

        internal override SimPosition InitialPartyPosition(int slot) => SimPosition.Ellipse(Center, 8);

        protected override void SetOpeningEnmity()
        {
            Scene.StartP6Combat();
            Scene.OmegaP6.FollowTopEnmity = EnmityFollowMode.FacingOnly;
            Scene.EntityManager.ShowLimitBreakGauge(Scene.Party[Self], 3, 30000);
            foreach (var actor in Scene.Party)
                actor.SetStatus(Statuses.潜能量高涨, 3);
        }

        internal override SimTimeline BuildExercise()
        {
            var boss = Scene.OmegaP6;
            var end = CreateSubPreset<P63核爆>();
            Scene.EntityManager.LimitBreakResolved += end.OnLimitBreak;
            var timeline = new SimTimeline();
            timeline.At(0, () => Hp.Play(boss, TimelineOrigin), "阿尔法欧米茄血量");
            timeline.At(0, () => boss.BattleTalk(35821, 6000), "阿尔法欧米茄登场");
            timeline.At(7.1, () => boss.BattleTalk(35828, 6000), "宇宙记忆对白");
            timeline.At(7.15, () => boss.Cast(Actions.宇宙记忆_P6).OnHit(ResolveMemory), "宇宙记忆");
            timeline.At(7.65, () => end.UseLimitBreak(0), "MT 三级极限技");
            timeline.At(15.4, Scene.ApplyBrilliantLight, "潜能量高涨转为光芒");
            AddLimitBreakBonuses(timeline);

            AddAutoAttacks(timeline, 10, 17.3, FirstArrowAt);
            timeline.At(21.5, () => boss.BattleTalk(35829, 6000), "宇宙天箭对白");
            timeline.At(FirstArrowAt, CreateSubPreset<P61宇宙天箭>().BuildMechanic(P6Occurrence.First));
            timeline.At(36.65, () => boss.BattleTalk(35831, 6000), "宇宙龙炎对白");

            AddAutoAttacks(timeline, 45.2, 51.5, FirstExaflareAt);
            timeline.At(55.65, () => boss.BattleTalk(35830, 6000), "波动炮限制解除对白");
            timeline.At(FirstExaflareAt, CreateSubPreset<P62地火>().BuildMechanic(P6Occurrence.First));

            AddAutoAttacks(timeline, 90.4, 94.15, SecondArrowAt);
            timeline.At(SecondArrowAt, CreateSubPreset<P61宇宙天箭>().BuildMechanic(P6Occurrence.Second));

            AddAutoAttacks(timeline, 124.2, 128.05, SecondExaflareAt);
            timeline.At(SecondExaflareAt, CreateSubPreset<P62地火>().BuildMechanic(P6Occurrence.Second));
            timeline.At(155.55, () => end.UseLimitBreak(4, boss), "D1 近战三级极限技");
            // D1 从起读到回满需要 4.5 + 5.05 秒，留 0.7 秒接下一发。
            timeline.At(165.8, () => end.UseLimitBreak(5, boss), "D2 近战三级极限技");

            AddAutoAttacks(timeline, 158.8, 165.25, MeteorAt);
            timeline.At(165.2, () => boss.BattleTalk(35832, 6000), "宇宙流星前对白");
            timeline.At(MeteorAt, end.BuildMechanic());
            timeline.At(MeteorAt + P63核爆.EndAt, Complete, "P6 结束");
            return timeline;
        }

        private void ResolveMemory(ActionResult hit)
        {
            if (!Scene.EntityManager.TankLimitBreakActive)
                Fail(MechanicError.Rule("宇宙记忆", new[] { 0 }, "结算时全队需要坦克三级极限技减伤。"));
        }

        /// <summary>极限技槽每 3 秒自然充能，受击奖励与潜能量转换另计。每次按同批奖励总量更新。</summary>
        private void AddLimitBreakBonuses(SimTimeline timeline)
        {
            var manager = Scene.EntityManager;
            timeline.At(13.15, () => manager.GainLimitBreak(2400, 3), "宇宙记忆充能");
            timeline.At(15.4, () => manager.GainLimitBreak(9000, 5), "光芒充能");
            timeline.At(44.8, () => manager.GainLimitBreak(900, 3), "宇宙龙炎充能");
            foreach (var at in new[] { 78.85, 112.6 })
            {
                timeline.At(at + 3, () => manager.GainLimitBreak(600, 3), "第一组波动炮充能");
                timeline.At(at + 5, () => manager.GainLimitBreak(1200, 3), "第二组波动炮充能");
                timeline.At(at + 11.2, () => manager.GainLimitBreak(2100, 3), "波动炮分摊充能");
            }
        }

        /// <summary>两次普攻间隔约 3.18 秒。坦克各自离开人群，维持到下一次读条。</summary>
        private void AddAutoAttacks(SimTimeline timeline, double moveAt, double firstAt, double until)
        {
            timeline.At(moveAt, () => MoveAll(AutoAttackPosition, (moveAt + 2.5, firstAt), until), "双坦普攻分散");
            timeline.At(firstAt, AutoAttackP6.Build(this));
            timeline.At(firstAt + 3.18, AutoAttackP6.Build(this));
        }

        private static SimPosition AutoAttackPosition(int slot)
        {
            if (slot == 0)
                return SimPosition.Ellipse(Center - new Vector2(0, 8), 1.5f);
            if (slot == 1)
                return SimPosition.Ellipse(Center + new Vector2(8, 0), 1.5f);
            return SimPosition.Ellipse(Center + new Vector2(-4, 6), 3);
        }
    }
}
