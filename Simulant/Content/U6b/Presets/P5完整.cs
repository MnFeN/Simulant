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
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    /// <summary>双子登场至盲信。三次运动会共用一具变形的首领和全队实际取得的潜能量。</summary>
    [PhaseSelectionOrder(5.9)]
    internal sealed class P5完整 : U6bPreset
    {
        internal enum SolarRayOrder
        {
            MTMT = 0b11,
            STST = 0b00,
            MTST = 0b10,
            STMT = 0b01
        }

        public override PhaseData Phase => Scene.P5;
        public override string Name => "P5 完整阶段";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 27);
        public override string Description =>
            "P5 完整阶段的练习。关闭自动标点后需自行标全队，假队友走位按客户端头标。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            new CheckBoxOption(nameof(AutoMark), "自动标点", true, "关闭后只读取外部头顶标记，不打标或清标。"),
            SolarRayOption(nameof(SolarRay1), 1, SolarRayOrder.STST),
            SolarRayOption(nameof(SolarRay2), 2, SolarRayOrder.STMT),
            SolarRayOption(nameof(SolarRay3), 3, SolarRayOrder.MTMT),
            SolarRayOption(nameof(SolarRay4), 4, SolarRayOrder.MTST)
        };

        internal bool AutoMark { get; set; } = true;
        internal SolarRayOrder SolarRay1 { get; set; }
        internal SolarRayOrder SolarRay2 { get; set; }
        internal SolarRayOrder SolarRay3 { get; set; }
        internal SolarRayOrder SolarRay4 { get; set; }
        public override IReadOnlyList<ushort?> InitialMapEffects => Scene.P4.MapEffectFlags;
        protected override int HelperCount => 12;

        private static ComboBoxOption<SolarRayOrder> SolarRayOption(string property, int round, SolarRayOrder order)
            => Choice(property, $"第 {round} 轮太阳射线", order,
                (SolarRayOrder.MTMT, "MT 无敌"),
                (SolarRayOrder.STST, "ST 无敌"),
                (SolarRayOrder.MTST, "MT → ST"),
                (SolarRayOrder.STMT, "ST → MT"));

        private static (int First, int Second) SolarRayTankSlots(SolarRayOrder order)
        {
            int Slot(int mask) => order.HasFlag((SolarRayOrder)mask) ? 0 : 1;
            return (Slot(0b10), Slot(0b01));
        }

        private static readonly SimHpTrack Hp = new SimHpTrack(
            (16.55, Npcs.欧米茄M.MaxHp), (27.06, 12936574), (36, 12271668), (43.12, 11763411),
            (92.3, 11763411), (96, 11430227), (111.07, 9904155), (117.05, 9245513), (124.16, 8564210),
            (126, 8402979), (187.18, 8402979), (198.06, 7575866), (207.06, 6759214), (225.05, 5314326),
            (237, 4284189), (270, 4214334), (285.07, 3109375), (294, 2411641), (301.23, 2014002));

        protected override void PrepareBosses() => Scene.PrepareP5Twins();

        internal override SimPosition InitialPartyPosition(int slot) => SimPosition.Ellipse(Center, 8);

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

            var tanks = new[]
            {
                SolarRayTankSlots(SolarRay1), SolarRayTankSlots(SolarRay2),
                SolarRayTankSlots(SolarRay3), SolarRayTankSlots(SolarRay4)
            };
            var timeline = new SimTimeline();
            AddOpening(timeline, tanks[0].First);
            AddSolarRays(timeline, tanks, 1, 16.57, 19.67, 30.82, 34.93);
            timeline.At(36.14, delta.BuildMechanic());
            // 一运等近方程到期（36.14 + 62.05），二、三运在 F 恢复可选中后接管回中走位。
            AddSolarRays(timeline, tanks, 2, 98.19, 101.38, 113.63, 116.8);
            timeline.At(118.01, sigma.BuildMechanic());
            AddSolarRays(timeline, tanks, 3, 186.7, 190.8, 201.93, 206.14);
            timeline.At(207.46, omega.BuildMechanic());
            AddSolarRays(timeline, tanks, 4, 269.81, 273.96, 285.2, 289.95);
            AddBlindFaith(timeline);
            timeline.At(303.7, Complete, "P5 结束");
            return timeline;
        }

        /// <summary>先由 F 释放 7B86 初始化一运。M 在双子隐去后回到场中，恢复可选中时才建立仇恨。</summary>
        private void AddOpening(SimTimeline timeline, int firstTankSlot)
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
            timeline.At(17.57, () => Provoke(firstTankSlot), "首轮首发坦克挑衅");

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
                // 开场由另一名坦克持有一仇，首发坦克必须在第一次读条前接手。
                male.SetPartyEnmity(firstTankSlot == 0 ? 90 : 100, firstTankSlot == 0 ? 100 : 90, 30, 30, 50, 50, 50, 50);
                male.FollowTopEnmity = EnmityFollowMode.FacingOnly;
            }
        }

        private void Provoke(int slot)
        {
            if (slot != Self)
                Scene.Party[slot].Provoke(Scene.OmegaM);
        }

        /// <summary>前两轮由 M 释放，后两轮由 F 释放。双子变形和运动会期间保留仇恨。</summary>
        private void AddSolarRays(SimTimeline timeline, (int First, int Second)[] tanks, int round,
            double moveAt, double castAt, double attackAt, double returnAt)
        {
            var (first, second) = tanks[round - 1];
            var female = round >= 3;
            var followUpAt = castAt + OmegaMF.SolarRayFollowUp;
            var boss = Scene.OmegaM;
            var attack = female ? Actions.AutoAttack_P5F : Actions.AutoAttack_P5M;
            var jump = female ? Actions.双子归位F : Actions.双子归位M;
            timeline.At(moveAt, () => PositionForSolarRay(first, castAt), "双坦分开，其他人到背后等待太阳射线");
            timeline.At(castAt, OmegaMF.BuildSolarRay(this, female, round, first, second));
            if (first != second)
                timeline.At(castAt + 2, () => Provoke(second), "首发锁定后挑衅接追击");
            else
                timeline.At(castAt + 4, UseInvulnerability, "坦克开无敌连吃两发太阳射线");

            timeline.At(followUpAt + 0.2, () => MoveAll(SimPosition.Ellipse(Center, 6), (returnAt - 5, returnAt), returnAt + 1.2), "太阳射线后回中");
            if (round < tanks.Length && second != tanks[round].First)
                timeline.At(followUpAt + 2, () => Provoke(tanks[round].First), "下一轮首发坦克提前挑衅");
            timeline.Repeat(attackAt, 3.05, 2, _ => AutoAttackTwin(boss, attack), "双子普攻");
            timeline.At(returnAt, Return, "双子归位");

            void UseInvulnerability()
            {
                if (first != Self)
                    Scene.Party[first].UseInvulnerability();
            }

            void Return()
            {
                boss.FollowTopEnmity = EnmityFollowMode.Disabled;
                var heading = boss.Heading;
                var landing = new Vector3(Center, 0);
                boss.ExecuteAt(jump, landing, heading, hits: new[] { boss });
                Scheduler.ScheduleRelativeToNode(0.78, () => boss.ActorMove(landing, heading, 0), "双子落地");
            }
        }

        /// <summary>按首发坦克此刻所在方向一次定站位。此后即使本机拉动面向或换坦，全队也保持原位到追击结束。</summary>
        private void PositionForSolarRay(int first, double castAt)
        {
            var front = Center.HeadingTo(Scene.Party[first].Pos);
            var side = front + (MovementRandom.Next(2) == 0 ? π / 3 : -π / 3);
            var arrive = (castAt - 1.5, castAt - 0.4);
            var hold = castAt + OmegaMF.SolarRayFollowUp + 0.15;
            Move(first, Center + Polar(7, front), castAt - 0.3, hold, urgent: true);
            Move(1 - first, Center + Polar(7, side), arrive, hold);

            // 首领追仇时忽略 0.05 弧度以内的转向。背后 120 度扇环两边各留 3 度。
            var rear = SimPosition.AnnularSector(Center, 5, front + π, 2, 57.Deg());
            for (var slot = 2; slot < 8; slot++)
                Move(slot, rear, arrive, hold);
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
