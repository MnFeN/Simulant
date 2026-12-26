using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.EntityDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;
using static Simulant.Content.U6b.Scene;

namespace Simulant.Content.U6b.Presets
{
    /// <summary>双子登场至盲信。三次运动会共用一具变形的首领和全队实际取得的潜能量。</summary>
    [Ignore]
    [PhaseSelectionOrder(5.9)]
    internal sealed class P5完整 : U6bPreset
    {
        public override PhaseData Phase => Scene.P5;
        public override string Name => "P5 完整阶段";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 26);
        public override string Description =>
            "从双子登场开始，依次练习德尔塔、西格玛、欧米茄，至盲信击退结束。太阳射线由坦克在北侧单吃。\n" +
            "沿用宝宝椅分工和二运分散设置。关闭自动标点后按客户端头标走位，头标不全时沿用默认分工。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            new CheckBoxOption(nameof(AutoMark), "自动标点", true, "关闭后只读取外部头顶标记，不打标或清标。")
        };

        internal bool AutoMark { get; set; } = true;
        public override IReadOnlyList<ushort?> InitialMapEffects => Scene.P4.MapEffectFlags;
        protected override int HelperCount => 12;

        private static readonly SimHpTrack Hp = new SimHpTrack(
            (16.55, Npcs.欧米茄M.MaxHp), (27.06, 12936574), (36, 12271668), (43.12, 11763411),
            (92.3, 11763411), (96, 11430227), (111.07, 9904155), (117.05, 9245513), (124.16, 8564210),
            (126, 8402979), (187.18, 8402979), (198.06, 7575866), (207.06, 6759214), (225.05, 5314326),
            (237, 4284189), (270, 4214334), (285.07, 3109375), (294, 2411641), (301.23, 2014002));

        protected override void PrepareBosses() => Scene.PrepareP5Twins();

        internal override SimPosition InitialPartyPosition(int slot) => SimPosition.Ellipse(Center, 6);

        protected override void SetOpeningEnmity()
        {
            SetEnvironment(Scene.P4);
            MoveAll(slot => Scene.Party[slot].Pos, Now, Now + StartDelay);
        }

        internal override SimTimeline BuildExercise()
        {
            var delta = CreateSubPreset<P51一运>();
            var sigma = CreateSubPreset<P52二运>();
            var omega = CreateSubPreset<P53三运>();
            delta.AutoMark = sigma.AutoMark = omega.AutoMark = AutoMark;

            var timeline = new SimTimeline();
            AddOpening(timeline);
            AddSolarRays(timeline, false, 16.57, 19.67, 30.82, 34.93);
            timeline.At(36.14, delta.BuildMechanic());
            AddSolarRays(timeline, false, 98.5, 101.38, 113.63, 116.8);
            timeline.At(118.01, sigma.BuildMechanic());
            AddSolarRays(timeline, true, 186.7, 190.8, 201.93, 206.14);
            timeline.At(207.46, omega.BuildMechanic());
            AddSolarRays(timeline, true, 272.46, 273.96, 285.2, 289.95);
            AddBlindFaith(timeline);
            timeline.At(303.7, Complete, "P5 结束");
            return timeline;
        }

        /// <summary>先由 F 释放 7B86 初始化一运。M 在双子隐去后回到场中，恢复可选中时才建立仇恨。</summary>
        private void AddOpening(SimTimeline timeline)
        {
            var male = Scene.OmegaM;
            var female = Scene.OmegaF;
            timeline.At(0, () => Hp.Play(male, TimelineOrigin), "欧米茄血量");
            timeline.At(2.03, ChangeArena, "切换 P5 场地");
            timeline.At(7.18, () => female.Execute(Actions.P5登场F), "欧米茄 F 登场");
            timeline.At(7.18, () => male.Execute(Actions.P5登场M), "欧米茄 M 登场");
            timeline.At(9.7, () => Scene.EntityManager.BattleTalk(7634, 35816, 6000), "欧米茄 F 对白");
            timeline.At(13.3, () => female.PlayTimeline(7737), "欧米茄 F 隐去");
            timeline.At(13.3, () => male.PlayTimeline(7737), "欧米茄 M 隐去");
            timeline.At(15.4, () => male.ActorSetPos(new Vector3(Center, 0), 0), "欧米茄 M 回中");
            timeline.At(15.48, () => male.PlayTimeline(7747), "欧米茄 M 出现");
            timeline.At(15.57, () => female.Despawn(), "欧米茄 F 退场");
            timeline.At(16.57, Engage, "欧米茄 M 可选中");

            void ChangeArena()
            {
                Scene.EntityManager.BattleTalk(7636, 35815, 5000);
                Scene.PlayMapEffect(0x14, 4, 8);
                SetWeather(Scene.P5.Weather, 0);
            }

            void Engage()
            {
                SetBgm(Scene.P5.BGM);
                Scene.EntityManager.LogDirector(DirectorCommand.SetBaseBgm, Scene.P5.BGM);
                male.SetStatus(Statuses.欧米茄M);
                male.SetTargetable(true);
                male.SetPartyEnmity(100, 90, 30, 30, 50, 50, 50, 50);
                male.FollowTopEnmity = EnmityFollowMode.FacingOnly;
            }
        }

        /// <summary>每次太阳射线后都有两次普攻，再原地归位。直到下次起读才转向技能方向。</summary>
        private void AddSolarRays(SimTimeline timeline, bool female, double moveAt, double castAt, double attackAt, double returnAt)
        {
            var boss = Scene.OmegaM;
            var attack = female ? Actions.AutoAttack_P5F : Actions.AutoAttack_P5M;
            var jump = female ? Actions.双子归位F : Actions.双子归位M;
            timeline.At(moveAt, () => MoveAll(Spread, (castAt + 0.5, castAt + 4.5), castAt + 8.35), "双坦分开引导太阳射线");
            timeline.At(castAt, OmegaMF.BuildSolarRay(this, female));
            timeline.At(castAt + 8.4, () => MoveAll(SimPosition.Ellipse(Center, 5), (returnAt - 5, returnAt), returnAt + 1.2), "太阳射线后回中");
            timeline.Repeat(attackAt, 3.05, 2, _ => AutoAttackTwin(boss, attack), "双子普攻");
            timeline.At(returnAt, Return, "双子归位");

            SimPosition Spread(int slot)
                => slot < 2 ? SimPosition.Ellipse(Center + new Vector2(slot == 0 ? -5 : 5, -8), 1)
                    : SimPosition.Ellipse(Center, 3);

            void Return()
            {
                boss.FollowTopEnmity = EnmityFollowMode.Disabled;
                var heading = boss.Heading;
                var landing = new Vector3(Center, 0);
                boss.ExecuteAt(jump, landing, heading, hits: new[] { boss });
                Scheduler.ScheduleRelativeToNode(0.78, () => boss.ActorMove(landing, heading, 0), "双子落地");
            }
        }

        private void AddBlindFaith(SimTimeline timeline)
        {
            var boss = Scene.OmegaM;
            timeline.At(291.18, () => boss.BattleTalk(35820, 6000), "盲信对白");
            timeline.At(291.25, () => boss.Cast(Actions.盲信_读条, heading: 0), "盲信读条");
            timeline.At(301.23, () => boss.SetTargetable(false), "欧米茄 F 不可选中");
            timeline.At(301.36, () => Scene.NextDummy(Center, 0).Cast(Actions.盲信).OnHit(KnockDown), "盲信击退");
        }

        /// <summary>盲信沿施法者面向向南推。本机由场地碰撞截停，网络队员按同一速度到南侧场边。</summary>
        private void KnockDown(ActionResult result)
        {
            var effect = KnockbackEffect.DirectionalFromRow(0, 79);
            var (distance, duration) = effect.GetMovement();
            foreach (var actor in result.HitActors)
            {
                actor.SetStatus(Statuses.击倒, 3783, result.Caster);
                var movement = effect;
                if (Scene.Party.IndexOf(actor) != Self)
                {
                    var travel = Center.Y + 22.48f - actor.Pos.Y;
                    movement = KnockbackEffect.Directional(0, travel, travel / distance * duration);
                }
                SimKnockback.Resolve(Scheduler, new[] { actor }, movement, ignoreImmunity: true, suspendFor: duration);
            }
        }
    }
}
