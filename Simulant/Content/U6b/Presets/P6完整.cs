using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.EntityDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Content.U6b.StatusDefs;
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
using System.Numerics;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    /// <summary>从盲信击倒后的切歌开始，交替编排两次天箭和两次地火，最后接宇宙流星和魔数。</summary>
    [PhaseSelectionOrder(6.9)]
    internal sealed class P6完整 : U6bPreset
    {
        public override string Name => "P6 完整阶段";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 28);
        public override PhaseData Phase => Scene.P6;
        public override string Description =>
            "从开场前的 BGM 切换开始练习完整 P6。尚缺通关后的场景实录。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { Role8Option() };
        protected override int HelperCount => 32;
        protected override double StartDelay => 9.83;

        public override IReadOnlyList<ushort?> InitialMapEffects
        {
            get
            {
                var effects = Phase.MapEffectFlags.ToArray();
                effects[0] = 4; // 盲信期间电网关闭，起身时重新开启。
                return effects;
            }
        }

        private const double FirstArrowAt = 21.6;
        private const double FirstExaflareAt = 55.75;
        private const double SecondArrowAt = 98.45;
        private const double SecondExaflareAt = 132.3;
        private const double MeteorAt = 172.8;
        private const double DefeatAt = 252.55;
        private const uint TotemItemId = 38951;

        // 狂暴伤害前 2 秒击杀
        private static readonly SimHpTrack Hp = new SimHpTrack(
            (0, Npcs.欧米茄_P6.MaxHp), (19.66, 18643218), (28.68, 17750898), (43.71, 16742456),
            (55.67, 15786630), (70.67, 14826900), (82.70, 13968409), (93.97, 13152913),
            (109.62, 12153464), (121.69, 11351879), (134.35, 10013535), (148.66, 8369289),
            (163.68, 7068363), (175.68, 5955896), (190.10, 4850590), (199.65, 3992964),
            (208.71, 3224690), (223.70, 2290697), (238.73, 1317488), (DefeatAt, 0));

        protected override void PrepareBosses() => Scene.PrepareP6Omega(entrance: true);

        // 盲信将全队推到正南墙边，转场期间保留击退落点。
        internal override SimPosition InitialPartyPosition(int slot) => BlindFaithLanding;

        protected override void SetOpeningEnmity()
        {
            // 会话已经应用 P6 音乐。宝宝椅从切歌事件开始计时，约 9.83 秒后首领可选中。
            Scene.EntityManager.LogDirector(DirectorCommand.SetBaseBgm, Scene.P6.BGM);
            Scene.EntityManager.ShowLimitBreakGauge(Scene.Party[Self], 3, 30000);
            var source = Scene.NextDummy(Center);
            foreach (var actor in Scene.Party)
            {
                actor.SetStatus(Statuses.潜能量高涨, 3);
                actor.SetStatus(Statuses.击倒.Duration((float)StartDelay), 3783, source);
                actor.SuspendBehavior(StartDelay);
            }
        }

        private void Engage()
        {
            Scene.PlayMapEffect(0, 2);
            Scene.OmegaP6.SetTargetable(true);
            Scene.StartP6Combat();
            Scene.OmegaP6.FollowTopEnmity = EnmityFollowMode.FacingOnly;
        }

        internal override SimTimeline BuildExercise()
        {
            var boss = Scene.OmegaP6;
            var end = CreateSubPreset<P63核爆>();
            Scene.EntityManager.LimitBreakResolved += end.OnLimitBreak;
            var timeline = new SimTimeline();
            timeline.At(0, Engage, "全队起身，阿尔法欧米茄可选中");
            timeline.At(0, () => Hp.Play(boss, TimelineOrigin), "阿尔法欧米茄血量");
            timeline.At(0, () => boss.BattleTalk(35821, 6000), "阿尔法欧米茄登场");
            timeline.At(7.1, () => boss.BattleTalk(35828, 6000), "宇宙记忆对白");
            timeline.At(7.15, () => boss.Cast(Actions.宇宙记忆_P6).OnHit(ResolveMemory), "宇宙记忆");
            if (Self >= 2)
                timeline.At(7.65, () => end.UseLimitBreak(0), "MT 三级极限技");
            timeline.At(15.4, Scene.ApplyBrilliantLight, "潜能量高涨转为光芒");
            AddLimitBreakBonuses(timeline);

            AddAutoAttacks(timeline, 0, 17.3, FirstArrowAt, P6Occurrence.First);
            timeline.At(21.5, () => boss.BattleTalk(35829, 6000), "宇宙天箭对白");
            timeline.At(FirstArrowAt, CreateSubPreset<P61宇宙天箭>().BuildMechanic(P6Occurrence.First));
            timeline.At(36.65, () => boss.BattleTalk(35831, 6000), "宇宙龙炎对白");

            AddAutoAttacks(timeline, 45.2, 51.5, FirstExaflareAt, P6Occurrence.First);
            timeline.At(55.65, () => boss.BattleTalk(35830, 6000), "波动炮限制解除对白");
            timeline.At(FirstExaflareAt, CreateSubPreset<P62地火>().BuildMechanic(P6Occurrence.First));

            AddAutoAttacks(timeline, 90.4, 94.15, SecondArrowAt, P6Occurrence.Second);
            timeline.At(SecondArrowAt, CreateSubPreset<P61宇宙天箭>().BuildMechanic(P6Occurrence.Second));

            AddAutoAttacks(timeline, 124.2, 128.05, SecondExaflareAt, P6Occurrence.Second);
            timeline.At(SecondExaflareAt, CreateSubPreset<P62地火>().BuildMechanic(P6Occurrence.Second));
            timeline.At(155.55, () => end.UseLimitBreak(4, boss), "D1 近战三级极限技");
            // D1 从起读到回满需要 4.5 + 5.05 秒，留 0.7 秒接下一发。
            timeline.At(165.8, () => end.UseLimitBreak(5, boss), "D2 近战三级极限技");

            AddAutoAttacks(timeline, 158.8, 165.25, 169.4, next: null);
            timeline.At(165.2, () => boss.BattleTalk(35832, 6000), "宇宙流星前对白");
            timeline.At(169.4, () => MoveAll(SimPosition.Ellipse(Center, 1), 172.6, MeteorAt), "末次普攻后回中引导黄圈");
            timeline.At(MeteorAt, end.BuildMechanic());
            timeline.At(DefeatAt, () => Scene.DefeatBoss(boss), "击败阿尔法欧米茄");
            timeline.At(DefeatAt + 0.05, Scene.LogDutyComplete, "记录过本");
            const double completeAt = MeteorAt + P63核爆.EndAt;
            timeline.At(completeAt, Complete, "P6 结束");
            timeline.At(completeAt + 1, () => Scene.Party[Self].ShowItemGain(TotemItemId, 1), "获得欧米茄图腾");
            return timeline;
        }

        private void ResolveMemory(ActionResult hit)
        {
            if (Scene.EntityManager.TankLimitBreakActive)
                return;

            var tank = Self < 2 ? Self : 0;
            Fail(MechanicError.Rule("宇宙记忆", new[] { tank }, "结算时全队需要坦克三级极限技减伤。"));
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
        private void AddAutoAttacks(SimTimeline timeline, double moveAt, double firstAt, double until, P6Occurrence? next)
        {
            // 每组两发共用一名贴圈的假 DPS，与 ST 只差 0.2 米。
            var outerDps = MovementRandom.Shuffled(4, 5, 6, 7).First(slot => slot != Self);
            // 首轮从南墙起步，要在 MT 开极限技前离开电网并进入减伤范围。
            var opening = moveAt == 0;
            var arrival = opening ? (4.5, 6.5) : (moveAt + 2.5, firstAt);
            timeline.At(moveAt, () => MoveAll(Position, arrival, until, urgent: opening), "双坦普攻分散");
            timeline.At(firstAt, AutoAttackP6.Build(this));
            timeline.At(firstAt + 3.18, AutoAttackP6.Build(this));

            SimPosition Position(int slot)
            {
                if (next.HasValue)
                    return AutoAttackPosition(slot, outerDps, next.Value);

                // 第二次龙炎后 D1 仍在近战 LB 收招，三组沿各自落点方向调整。
                var heading = Center.HeadingTo(Scene.Party[slot].Pos);
                if (slot < 2)
                    return SimPosition.AnnularSector(Center, slot == 0 ? 6 : 13.1f, heading, slot == 0 ? 1 : 0, 8.Deg());
                return GroupPosition(heading, slot == outerDps);
            }
        }

        /// <summary>第一次天箭、地火前人群在西南，第二次均接在挡枪后，人群留在正南。</summary>
        internal static SimPosition AutoAttackPosition(int slot, int outerDps, P6Occurrence occurrence)
        {
            if (slot == 0)
                return SimPosition.Ellipse(Center - new Vector2(0, 6), 1.5f);
            if (slot == 1)
                return SimPosition.AnnularSector(Center, 13.1f, 67.5.Deg(), 0, 22.5.Deg());
            return GroupPosition(occurrence == P6Occurrence.First ? (-45).Deg() : 0, slot == outerDps);
        }

        private static SimPosition GroupPosition(double heading, bool outer)
            => outer
                ? SimPosition.AnnularSector(Center, 12.9f, heading, 0, 20.Deg())
                : SimPosition.AnnularSector(Center, 10.4f, heading, 2.5f, 20.Deg());
    }
}
