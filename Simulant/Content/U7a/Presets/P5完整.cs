using Simulant.Content.U7a.EntityDefs;
using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Mechanics;
using Simulant.Content.U7a.StatusDefs;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;

namespace Simulant.Content.U7a.Presets
{
    [PhaseSelectionOrder(5.0)]
    internal class P5完整 : U7aPreset
    {
        public override PhaseData Phase => Scene.P5;

        public override string Name => "P5 完整";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 23);
        public override string Description => "连续练习 P5 的完整机制，包含三轮光尘之剑、两轮复乐园、两轮星灵之剑，以及潘多拉魔盒与失乐园。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            new LabelOption("沿用各阶段模拟中的可用选项。"),
            Role8Option(),
            new CheckBoxOption(nameof(ClearEnding), "播放过本收尾", true,
                "在失乐园演出中击败潘多拉。取消勾选时播放完整狂暴结算。")
        };

        private const double TargetableAfterStun = 0.223;
        private const double PullLeadIn = 5.315;
        private const uint Memories = 0x2F;
        private const uint TotemItemId = 44743;
        // 血量曲线以潘多拉可选中为零点，末点为击破前的剩余血量。
        private static readonly SimHpTrack HpTrack = new SimHpTrack(
            (0, Npcs.潘多拉.MaxHp), (10, 46661100), (20, 42925906), (30, 40614513),
            (40, 39321179), (50, 37930947), (60, 36530857), (70, 35022902),
            (80, 32823142), (90, 31289317), (100, 30259842), (110, 28805588),
            (120, 27692164), (130, 25434985), (140, 21876658), (150, 19506802),
            (160, 18052802), (170, 16840709), (180, 15583431), (190, 14141900),
            (200, 11975841), (210, 10572687), (220, 9144724), (230, 7719414),
            (240, 6588630), (250, 4419532), (260, 705151), (262.823, 74100));
        // 机制额外充能与血量曲线共用时间零点。
        private static readonly (double At, uint Units, uint Presentation)[] LimitBreakBonuses =
        {
            (38.299, 1800, 3), (112.301, 2400, 3), (124.394, 600, 3), (151.396, 1800, 3),
            (174.999, 300, 3), (177.966, 300, 3), (180.535, 600, 1), (215.300, 600, 3), (242.275, 1800, 3)
        };
        private bool _clearTransitionActive;

        public bool ClearEnding { get; set; } = true;
        // 开战时立即击倒全队，击倒解除后 0.223 秒潘多拉可选中。
        protected override double CombatLeadIn => 0;
        protected override double OpeningLeadIn => Statuses.击倒.Seconds + TargetableAfterStun;

        protected override int HelperCount => 32;

        protected override SimPosition InitialPartyPosition(int slot) => Spot(Center + new Vector2(0, 14), 0.5f);

        protected override SimActor PrepareBosses()
        {
            var pandora = Scene.PreparePandora(full: true);
            Scene.LockPandoraFacing();
            return pandora;
        }

        protected override void BeforeMainTimeline() => Scene.PreparePandoraParty(Self, openingStun: true);

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            timeline.At(0, StartFight, "潘多拉可选中并开始血量回放");
            timeline.AtEach(LimitBreakBonuses, bonus => bonus.At,
                bonus => Scene.EntityManager.GainLimitBreak(bonus.Units, bonus.Presentation), _ => "极限技槽额外充能");
            timeline.At(1.023, () => ShowDialogue(36, Scene.Pandora), "ShowDialogue 潘多拉·米特隆：我还可以从头再来，直到成功为止！");
            timeline.At(3.159, 潘多拉普攻.Build(Scene));

            var towers = P52复乐园.ConfiguredAssignment(_host.Configuration);
            var order = P53星灵之剑.ConfiguredOrder(_host.Configuration);
            timeline.At(PullLeadIn, 光尘之剑.Build(this, 1));
            timeline.At(PullLeadIn + 37.149, 复乐园.Build(this, 1, towers));
            timeline.At(PullLeadIn + 66.071, 星灵之剑.Build(this, 1, order));
            timeline.At(PullLeadIn + 94.969, PandorasBox());
            timeline.At(PullLeadIn + 113.150, 光尘之剑.Build(this, 2));
            timeline.At(PullLeadIn + 154.464, 复乐园.Build(this, 2, towers));
            timeline.At(PullLeadIn + 178.302, 星灵之剑.Build(this, 2, order));
            timeline.At(PullLeadIn + 203.974, 光尘之剑.Build(this, 3));
            timeline.At(PullLeadIn + 245.343, ParadiseLost());
            return timeline;
        }

        private void StartFight()
        {
            Scene.Pandora.SetTargetable(true);
            Scene.Pandora.FollowTopEnmity = EnmityFollowMode.FacingOnly;
            HpTrack.Play(Scene.Pandora, Origin);
        }

        private SimTimeline PandorasBox()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () =>
            {
                Scene.LockPandoraFacing();
                Scene.Pandora.BeginCast(Actions.潘多拉魔盒, Scene.PandoraHeading);
            }, "潘多拉魔盒读条");
            timeline.At(0.889, () => ShowDialogue(34, Scene.Pandora), "ShowDialogue 潘多拉·米特隆：吵死了……我的头都要裂开了！");
            timeline.At(4.446, () => Scene.SystemLogMessage(0x2975), "SystemLogMessage 系统：超越极限，跨越危机吧！");
            timeline.At(7.930, () => ShowDialogue(38, Scene.Pandora), "ShowDialogue 潘多拉·米特隆：你们两个，滚出我的记忆！");
            timeline.At(8.222, UseTankLimitBreakIfNeeded, "非坦克玩家由假坦克开启三级极限技");
            timeline.At(12.017, ResolveBox, "潘多拉魔盒全屏结算");
            timeline.At(13.960, () => Scene.PlayMapEffect(Memories, 0x10, 8), "场外回忆画面暗下");
            timeline.At(18.12, () => Scene.Pandora.FollowTopEnmity = EnmityFollowMode.FacingOnly, "魔盒演出后恢复一仇转向");
            timeline.At(19.072, () => Scene.PlayMapEffect(Memories, 0x20, 1), "场外回忆画面恢复");
            return timeline;

            void ResolveBox()
            {
                Scene.Pandora.Execute(Actions.潘多拉魔盒, heading: Scene.PandoraHeading);
                if (!Scene.EntityManager.TankLimitBreakActive)
                    throw new SimMechanicFailedException("潘多拉魔盒", "结算时需要坦克三级极限技减伤。");
            }
        }

        private void UseTankLimitBreakIfNeeded()
        {
            if (SimEntityManager.IsTankJob(Scene.Party[Self].Job))
                return;

            var tank = Scene.Party.FirstOrDefault(actor => actor.IsActive && actor.Entity.Hp != 0 && SimEntityManager.IsTankJob(actor.Job));
            if (tank != null)
                Scene.EntityManager.UsePartyLimitBreak(tank, 3);
        }

        protected SimTimeline ParadiseLost()
        {
            const double enrageAt = 21.5;
            var timeline = new SimTimeline();
            timeline.At(0, () => ShowDialogue(48, Scene.Pandora), "ShowDialogue 潘多拉·米特隆：那么，我将否定这里存在的一切！");
            timeline.At(0, StartEnrage, "失乐园本体与辅助施法者读条");
            timeline.At(5.429, () => ShowDialogue(49, Npcs.盖娅), "ShowDialogue 盖娅：你的感情太沉重了！");
            timeline.At(10.501, () => ShowDialogue(50, Npcs.琳), "ShowDialogue 琳：一定要获得胜利！");
            timeline.At(12.035, () => Scene.Pandora.Execute(Actions.失乐园_读条, heading: Scene.PandoraHeading), "失乐园本体演出");
            timeline.At(12.454, () => Scene.EntityManager.GainLimitBreak(30000, 5), "失乐园读条中补满极限技槽");
            if (ClearEnding)
            {
                const double defeatAt = enrageAt - 3;
                const double completeAt = defeatAt + 1.639;
                timeline.At(defeatAt, DefeatPandora, "潘多拉倒下");
                timeline.At(defeatAt + 0.048, BeginClearScene, "过本黑屏");
                timeline.At(defeatAt + 1.069, ShowClearScene, "隐藏潘多拉并切换过本天气和音乐");
                timeline.At(defeatAt + 1.473, Scene.SpawnClearActors, "北侧出现琳和盖娅");
                timeline.At(completeAt, () =>
                {
                    FinishClearTransition(30);
                    _clearTransitionActive = false;
                    Complete();
                }, "过本黑屏结束");
                timeline.At(completeAt + 1, () => Scene.Party[Self].ShowItemGain(TotemItemId, 1), "获得巫女图腾");
                timeline.At(defeatAt + 8.079, () => Scene.Pandora.ActorControl(ActorControlCategory.DeadFadeOut), "潘多拉死亡淡出");
                timeline.At(defeatAt + 9.917, () => Scene.Pandora.Despawn(), "回收潘多拉");
            }
            else
            {
                timeline.At(enrageAt, () => Scene.NextDummy(Center, Scene.PandoraHeading)
                    .Execute(Actions.失乐园_预兆, heading: Scene.PandoraHeading), "失乐园狂暴结算");
                timeline.At(enrageAt + 2.1, () => throw new SimMechanicFailedException("失乐园狂暴"), "狂暴结束");
            }
            return timeline;

            void StartEnrage()
            {
                Scene.LockPandoraFacing();
                Scene.NextDummy(Center, Scene.PandoraHeading).BeginCast(Actions.失乐园_预兆);
                Scene.Pandora.BeginCast(Actions.失乐园_读条, Scene.PandoraHeading);
            }
        }

        private void DefeatPandora()
        {
            Scene.DefeatBoss(Scene.Pandora, deathAnimation: 0xFFFF, resetTimeline: true);
            for (uint slot = 0x30; slot <= 0x35; slot++)
                Scene.PlayMapEffect(slot, 4, 4);
            Scene.PlayMapEffect(Memories, 8, 4);
        }

        private void BeginClearScene()
        {
            _clearTransitionActive = true;
            StartClearTransition();

            Scene.LogDutyComplete();
        }

        /// <summary>黑屏期间隐藏潘多拉，切换到通关场景的天气和音乐。</summary>
        private void ShowClearScene()
        {
            Scene.Pandora.ActorControl(ActorControlCategory.SetRenderVisibility, 0);
            Scene.Pandora.PlayTimeline(0x49);
            SetEnvironment(Scene.Complete);
        }

        protected virtual void StartClearTransition() => _host.EnvironmentService.FadeScreen(true, 30);
        protected virtual void FinishClearTransition(uint frames) => _host.EnvironmentService.FadeScreen(false, frames);

        protected override void OnStop()
        {
            try
            {
                if (_clearTransitionActive && IsCurrentWorld)
                    FinishClearTransition(0);
            }
            finally
            {
                base.OnStop();
            }
        }
    }
}
