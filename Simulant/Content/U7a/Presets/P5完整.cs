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
        private const uint PandoraMaxHp = 48_541_857;
        private const uint TotemItemId = 44_743;
        // 血量曲线以潘多拉可选中为零点，末点为击破前的剩余血量。
        private static readonly SimHealthTrack HealthTrack = new SimHealthTrack(
            (0, PandoraMaxHp), (10, 46_661_100), (20, 42_925_906), (30, 40_614_513),
            (40, 39_321_179), (50, 37_930_947), (60, 36_530_857), (70, 35_022_902),
            (80, 32_823_142), (90, 31_289_317), (100, 30_259_842), (110, 28_805_588),
            (120, 27_692_164), (130, 25_434_985), (140, 21_876_658), (150, 19_506_802),
            (160, 18_052_802), (170, 16_840_709), (180, 15_583_431), (190, 14_141_900),
            (200, 11_975_841), (210, 10_572_687), (220, 9_144_724), (230, 7_719_414),
            (240, 6_588_630), (250, 4_419_532), (260, 705_151), (262.823, 74_100));
        // 机制额外充能与血量曲线共用时间零点。
        private static readonly (double At, uint Units, uint Presentation)[] LimitBreakBonuses =
        {
            (38.299, 1800, 3), (112.301, 2400, 3), (124.394, 600, 3), (151.396, 1800, 3),
            (174.999, 300, 3), (177.966, 300, 3), (180.535, 600, 1), (215.300, 600, 3), (242.275, 1800, 3)
        };
        private int? _clearSceneWorld;
        private bool _clearTransitionActive;

        public bool ClearEnding { get; set; } = true;
        protected override double OpeningLeadIn => Statuses.击倒.Seconds + TargetableAfterStun;

        public P5完整() : this(光尘之剑.HelperCount)
        {
        }

        protected P5完整(int helperCount) : base(helperCount)
        {
        }

        protected override SimPosition InitialPartyPosition(int slot) => Spot(Center + new Vector2(0, 14), 0.5f);

        protected override SimActor PrepareBosses()
        {
            var pandora = Scene.PreparePandora(heading: 0, maxHp: PandoraMaxHp, targetable: false);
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
            timeline.At(1.023, () => Scene.ShowDialogue(Self, 36, Scene.PandoraNameId), "潘多拉开场台词");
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
            HealthTrack.Play(Scene.Pandora, Origin);
        }

        private SimTimeline PandorasBox()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () =>
            {
                Scene.LockPandoraFacing();
                Scene.Pandora.BeginCast(Actions.潘多拉魔盒, Scene.PandoraHeading);
            }, "潘多拉魔盒读条");
            timeline.At(0.889, () => Scene.ShowDialogue(Self, 34, Scene.PandoraNameId), "潘多拉魔盒起手台词");
            timeline.At(7.930, () => Scene.ShowDialogue(Self, 38, Scene.PandoraNameId), "潘多拉魔盒结算前台词");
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

            var tank = Scene.Party.FirstOrDefault(actor => actor.IsActive && actor.Entity.HP != 0 && SimEntityManager.IsTankJob(actor.Job));
            if (tank != null)
                Scene.EntityManager.UsePartyLimitBreak(tank, 3);
        }

        protected SimTimeline ParadiseLost()
        {
            const double enrageAt = 21.5;
            SimActor caster = null;
            var timeline = new SimTimeline();
            timeline.At(0, () => Scene.ShowDialogue(Self, 48, Scene.PandoraNameId), "潘多拉的失乐园台词");
            timeline.At(0, StartEnrage, "失乐园本体与辅助施法者读条");
            timeline.At(5.429, () => Scene.ShowDialogue(Self, 49, Scene.GaiaNameId), "盖娅的失乐园台词");
            timeline.At(10.501, () => Scene.ShowDialogue(Self, 50, Scene.RyneNameId), "琳的失乐园台词");
            timeline.At(12.035, () => Scene.Pandora.Execute(Actions.失乐园_读条, heading: Scene.PandoraHeading), "失乐园本体演出");
            timeline.At(12.454, () => Scene.EntityManager.GainLimitBreak(30_000, 5), "失乐园读条中补满极限技槽");
            if (ClearEnding)
            {
                const double defeatAt = enrageAt - 3;
                const double completeAt = defeatAt + 1.639;
                timeline.At(defeatAt, () => DefeatPandora(caster), "潘多拉倒下");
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
                timeline.At(enrageAt, () => caster.Execute(Actions.失乐园_预兆, heading: Scene.PandoraHeading), "失乐园狂暴结算");
                timeline.At(enrageAt + 2.1, () => throw new SimMechanicFailedException("失乐园狂暴"), "狂暴结束");
            }
            return timeline;

            void StartEnrage()
            {
                Scene.LockPandoraFacing();
                caster = Scene.PlaceHelper(0, Center, Scene.PandoraHeading);
                caster.BeginCast(Actions.失乐园_预兆);
                Scene.Pandora.BeginCast(Actions.失乐园_读条, Scene.PandoraHeading);
            }
        }

        private void DefeatPandora(SimActor caster)
        {
            Scene.Pandora.StopCasting();
            caster.StopCasting();
            Scene.Pandora.Entity.SetNetworkVitals(0);
            Scene.Pandora.ActorControl(ActorControlCategory.ResetActionTimeline);
            Scene.Pandora.ActorControl(ActorControlCategory.DeathAnimation, 0xFFFF);
            Scene.Pandora.ActorControl(ActorControlCategory.SetStatus, 2);
            Scene.Pandora.SetTargetable(false);
            Scene.SetCombatTarget(null);
            for (uint slot = 0x30; slot <= 0x35; slot++)
                Scene.PlayMapEffect(slot, 4, 4);
            Scene.PlayMapEffect(Memories, 8, 4);
        }

        private void BeginClearScene()
        {
            _clearSceneWorld = _host.WorldGeneration;
            _clearTransitionActive = true;
            StartClearTransition();

            Scene.LogDirector(0x40000003);
            Scene.LogDirector(0x40000007);
            Scene.LogDirector(0x40000007, 1);
        }

        /// <summary>黑屏期间隐藏潘多拉，切换到通关场景的天气和音乐。</summary>
        private void ShowClearScene()
        {
            Scene.Pandora.ActorControl(ActorControlCategory.SetRenderVisibility, 0);
            Scene.Pandora.PlayTimeline(0x49);
            _host.EnvironmentService.SetWeather(Scene.Complete.Weather, 0);
            _host.EnvironmentService.SetBgm(Scene.Complete.BGM);
        }

        protected virtual void StartClearTransition() => _host.EnvironmentService.FadeScreen(true, 30);
        protected virtual void FinishClearTransition(uint frames) => _host.EnvironmentService.FadeScreen(false, frames);

        protected override void OnStop()
        {
            try
            {
                if (_clearSceneWorld == _host.WorldGeneration)
                {
                    if (_clearTransitionActive)
                        FinishClearTransition(0);
                    _host.EnvironmentService.SetBgm(Scene.P5.BGM);
                    _host.EnvironmentService.SetWeather(Scene.P5.Weather);
                }
            }
            finally
            {
                _clearSceneWorld = null;
                _clearTransitionActive = false;
                base.OnStop();
            }
        }
    }
}
