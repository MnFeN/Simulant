using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.EntityDefs;
using Simulant.Content.U7b.Mechanics;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(2.9)]
    internal sealed class P2完整 : U7bPreset
    {
        public override string Name => "P2 完整阶段";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2027, 1, 2);
        public override PhaseData Phase => Scene.P1_2;
        public override string Description =>
            "从众神之像结束后凯夫卡上天开始，到疼飕飕暴风击退落地为止。\n\n" +
            "沿用遗弃末世、异三角单练的攻略选项，点名随机。两次终末双腕默认双 T 分摊，也可开无敌单吃。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option()
        };

        protected override int HelperCount => 11;
        protected override string FormatFailure(MechanicError error) => TimedFailure("P2", error);

        private SimActor Boss => Scene.ForsakenCasters[0];

        protected override void OnStart()
        {
            var previous = Scene.EntityManager.PrepareNpc(Npcs.凯夫卡_众神之像.At(Center, πf, hp: 1, targetable: false));
            var statue = Scene.SpawnEObj(new EventObjectSpawnSpec
            {
                Index = 0,
                BaseId = StatueObjects.Parts[0].BaseId,
                Pos = new Vector3(Center, 0),
                SharedTimelineState = 0x40
            });
            PositionParty(slot => SimPosition.Ellipse(Center + new Vector2(0, slot < 2 ? -6 : 3), 2), Center);
            StartCombat(() => BeginExercise(previous, statue));
        }

        private void BeginExercise(SimActor previous, EventObject statue)
        {
            BeginTimeline();
            var timeline = new SimTimeline();
            var forsaken = CreateSubPreset<P21遗弃末世>();
            var trine = CreateSubPreset<P22异三角>();

            timeline.At(0, () => previous.PlayTimeline(0x1E39), "凯夫卡上天");
            timeline.At(2.19, () =>
            {
                previous.Despawn();
                SetBgm(Scene.P2_1.BGM);
            }, "切换战斗音乐");
            timeline.At(2.51, Scene.SpawnForsakenCasters, "生成凯夫卡和三只分身");
            timeline.At(3.21, () =>
            {
                Scene.PlayEObjAnimation(statue, 4, 0x200);
                Scene.PlayMapEffect(0, 0x100, 0x40);
                SetWeather(Scene.P2_1.Weather, 2);
            }, "众神之像退场");
            timeline.At(6.18, () => Scene.PlayMapEffect(0, 0x80), "金色场地展开");
            timeline.At(7.24, () => Boss.PlayTimeline(0x11D5), "凯夫卡登场");
            timeline.At(9.15, () => ShowDialogue(0x0E, Boss), "凯夫卡登场对白");
            timeline.At(10.16, () =>
            {
                Boss.SetTargetable(true);
                Scene.StartForsakenCombat();
                new SimHpTrack((10.16, Boss.Entity.MaxHp), (178.30, 1)).Play(Boss, Origin);
                MoveAll(slot => slot < 2 ? SimPosition.Ellipse(Center + new Vector2(0, -6), 1)
                    : SimPosition.Ellipse(Center + new Vector2(0, 3), 2), (12, 16), 22.6);
            }, "凯夫卡可选中，双 T 在北侧集合");
            timeline.At(15.53, () => Boss.FollowTopEnmity = EnmityFollowMode.FacingOnly, "转向一仇");
            timeline.At(17.39, () => 终末双腕.Cast(this, Boss), "第一次终末双腕");
            timeline.At(22.30, () => ShowDialogue(0x0F, Boss), "终末双腕对白");
            timeline.At(22.60, () => MoveAll(forsaken.InitialPosition, (25, 29.5), 39.22), "遗弃末世预站位");
            timeline.At(30.52, forsaken.BuildMechanic());
            timeline.At(51.70, () => Boss.FollowTopEnmity = EnmityFollowMode.Disabled, "停止追仇，按跳跃和半场刀引导转向");

            timeline.At(134.70, () =>
            {
                Boss.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
                MoveAll(trine.InitialPosition, (137, 140), 157.74);
            }, "最后一次半场刀后双 T 回北，其他人回目标圈内");
            timeline.At(144.10, () => SetWeather(Scene.P2_2.Weather, 0), "制裁之光后恢复天气");
            timeline.At(145.11, () => Scene.PlayMapEffect(0x13, 8), "遗弃末世场地退场");
            timeline.At(151.54, () => Play(trine.BuildMechanic()), "异三角与第二次终末双腕");

            // 异三角期间的三次普攻随子轴播放。上天后至消失前，旧本体仍有最后一击。
            foreach (var time in new[] { 15.30, 23.30, 26.30, 29.28, 39.31, 42.35, 45.44, 48.45, 51.51,
                137.34, 145.34, 148.34, 151.33, 180.36, 183.13 })
                timeline.At(time, () => Boss.Execute(Actions.AutoAttack_通用, Boss.GetPartyEnmityOrder()[0]), "凯夫卡普攻");

            AddGust(timeline, statue);
            PlayFromOrigin(timeline);
        }

        private void AddGust(SimTimeline timeline, EventObject statue)
        {
            timeline.At(179.10, () => MoveAll(SimPosition.Ellipse(Center, 4), (181, 184.9), 189.2),
                "双腕后回场中等待击退");
            timeline.At(181.99, () =>
            {
                Scene.RemoveEObj(statue);
                foreach (var clone in Scene.ForsakenCasters.Skip(1))
                    clone.Despawn();
            }, "回收神像和分身");
            timeline.At(182.06, () =>
            {
                Boss.FollowTopEnmity = EnmityFollowMode.Disabled;
                Boss.PlayTimeline(0x1E39);
            }, "凯夫卡上天");
            timeline.At(182.39, () =>
            {
                var spec = Npcs.凯夫卡_重构.At(Center);
                spec.DisplayFlags = 0x6000B;
                Scene.EntityManager.SpawnNetworkBNpc(spec, CastGust);
            }, "生成重构前的凯夫卡");
            timeline.At(183.20, () =>
            {
                Scene.SetCombatTarget(null);
                Boss.Despawn();
            }, "旧本体退场");

            void CastGust(SimActor kefka)
            {
                ScheduleAtOrNow(183.02, () => kefka.ActorSetPos(new Vector3(Center, 0), 0), "凯夫卡在场中落位");
                ScheduleAtOrNow(183.07, () => kefka.PlayTimeline(0x1E43), "凯夫卡现身");
                ScheduleAtOrNow(185.20, () => kefka.Cast(Actions.疼飕飕暴风.OnForcedMovement(Knockback))
                    .OnHit(_ => SetBgm(1)), "疼飕飕暴风");
            }

            void Knockback()
            {
                Scene.PlayMapEffect(0, 0x400);
                SetWeather(Scene.P34.Weather, 0);
                Scheduler.ScheduleAfter(0.75, Complete, "暴风击退落地");
            }
        }
    }
}
