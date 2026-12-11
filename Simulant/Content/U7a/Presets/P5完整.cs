using Simulant.Content.U7a.Abilities;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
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
            RoleOption<Role8>(nameof(PlayerSlot)),
            new CheckBoxOption(nameof(ClearEnding), "播放过本收尾", true,
                "在失乐园演出中击败潘多拉。取消勾选时播放完整狂暴结算。")
        };

        private const float OpeningStunSeconds = 2;
        private const double TargetableAfterStun = 0.223;
        private const StatusId OpeningStun = StatusId.击倒;
        private const ushort OpeningStunParam = 3783;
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
        private (ParadiseTowerRule Rule, ParadiseTowerGroups Groups) _towerAssignment;
        private PolarizingOrder _polarizingOrder;
        private int? _clearSceneWorld;
        private bool _clearTransitionActive;

        [SimOption(Optional = true)] public bool ClearEnding { get; set; } = true;
        protected override double OpeningLeadIn => OpeningStunSeconds + TargetableAfterStun;

        public P5完整() : this(P51光尘之剑.HelperCount)
        {
        }

        protected P5完整(int helperCount) : base(helperCount, 9707)
        {
        }

        protected override void PrepareExercise()
        {
            _towerAssignment = P52复乐园.ConfiguredAssignment(_host.Configuration);
            _polarizingOrder = P53星灵之剑.ConfiguredOrder(_host.Configuration);
        }

        protected override SimPosition InitialPartyPosition(int slot) => Spot(Center + new Vector2(0, 14), 0.5f);

        protected override void PrepareBosses(Action<SimActor> ready)
            => scene.PreparePandora(actor =>
            {
                scene.LockPandoraFacing();
                ready(actor);
            }, heading: 0, maxHp: PandoraMaxHp, targetable: false);

        protected override void SchedulePrelude()
        {
            // 开场由辅助施法者给全队施加击倒，解除后潘多拉才可选中。
            foreach (var actor in scene.Party)
                actor.SetStatus(OpeningStun, OpeningStunSeconds, OpeningStunParam, scene.Helpers[0]);
            scene.EntityManager.ShowLimitBreakGauge(scene.Party[Self], 3, 30_000);

            Scheduler.ScheduleAfter(OpeningStunSeconds,
                () => scene.EntityManager.CombatLog?.Director(_host.ZoneService.ContentDirectorId, 0x8000001B, 1, 0, 0, 0), "全队击倒解除");
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () =>
            {
                scene.Pandora.SetTargetable(true);
                scene.Pandora.FollowTopEnmity = EnmityFollowMode.FacingOnly;
                HealthTrack.Play(scene.Pandora, Scheduler, Origin);
            }, "潘多拉可选中并开始血量回放");
            timeline.AtEach(LimitBreakBonuses, bonus => bonus.At,
                bonus => scene.EntityManager.GainLimitBreak(bonus.Units, bonus.Presentation), _ => "极限技槽额外充能");
            timeline.At(1.023, () => scene.ShowDialogue(Self, 36, Scene.PandoraNameId), "潘多拉开场台词");
            PandoraAutoAttack.Add(timeline, scene, 3.159, 3.835);

            FulgentBlade(0, 1);
            ParadiseRegained(37.149, 1);
            PolarizingStrikes(66.071, 1);
            timeline.At(PullLeadIn + 94.969, PandorasBox());
            FulgentBlade(113.150, 2);
            ParadiseRegained(154.464, 2);
            PolarizingStrikes(178.302, 2);
            FulgentBlade(203.974, 3);
            timeline.At(PullLeadIn + 245.343, ParadiseLost());
            return timeline;

            void FulgentBlade(double start, int occurrence)
            {
                var offset = PullLeadIn + start;
                timeline.At(offset, new P51光尘之剑.Round(this, offset, occurrence,
                    Dir4.Random.ResolveRandom(Random), Dir4.Random.ResolveRandom(Random),
                    ExerciseTurn.Random.ResolveRandom(Random)).Build());
            }

            void ParadiseRegained(double start, int occurrence)
            {
                var offset = PullLeadIn + start;
                timeline.At(offset, new P52复乐园.Round(this, offset, occurrence,
                    ParadiseTower.Random.ResolveRandom(Random), ExerciseTurn.Random.ResolveRandom(Random),
                    ParadiseWings.Random.ResolveRandom(Random), _towerAssignment.Rule, _towerAssignment.Groups).Build());
            }

            void PolarizingStrikes(double start, int occurrence)
            {
                var offset = PullLeadIn + start;
                timeline.At(offset, new P53星灵之剑.Round(this, offset, occurrence, _polarizingOrder).Build());
            }
        }

        private SimTimeline PandorasBox()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () =>
            {
                scene.LockPandoraFacing();
                CastFrom(scene.Pandora, ActionId.潘多拉魔盒, 11.7f, scene.PandoraHeading);
            }, "潘多拉魔盒读条");
            timeline.At(0.889, () => scene.ShowDialogue(Self, 34, Scene.PandoraNameId), "潘多拉魔盒起手台词");
            timeline.At(7.930, () => scene.ShowDialogue(Self, 38, Scene.PandoraNameId), "潘多拉魔盒结算前台词");
            timeline.At(8.222, UseTankLimitBreakIfNeeded, "非坦克玩家由假坦克开启三级极限技");
            timeline.At(12.017, () =>
            {
                scene.Pandora.ExecuteActionEffect(ActionId.潘多拉魔盒, scene.Pandora, scene.PandoraHeading, scene.Party, 8, 6.1f);
                if (!scene.EntityManager.TankLimitBreakActive)
                    throw new SimMechanicFailedException("潘多拉魔盒", "结算时需要坦克三级极限技减伤。");
            }, "潘多拉魔盒全屏结算");
            timeline.At(13.960, () => scene.PlayMapEffect(Memories, 0x10, 8), "场外回忆画面暗下");
            timeline.At(18.12, () => scene.Pandora.FollowTopEnmity = EnmityFollowMode.FacingOnly, "魔盒演出后恢复一仇转向");
            timeline.At(19.072, () => scene.PlayMapEffect(Memories, 0x20, 1), "场外回忆画面恢复");
            return timeline;
        }

        private void UseTankLimitBreakIfNeeded()
        {
            if (SimEntityManager.IsTankJob(scene.Party[Self].Job))
                return;

            var tank = scene.Party.FirstOrDefault(actor => actor.IsActive && actor.Entity.HP != 0 && SimEntityManager.IsTankJob(actor.Job));
            if (tank != null)
                scene.EntityManager.UsePartyLimitBreak(tank, 3);
        }

        protected SimTimeline ParadiseLost()
        {
            const double enrageAt = 21.5;
            var timeline = new SimTimeline();
            timeline.At(0, () => scene.ShowDialogue(Self, 48, Scene.PandoraNameId), "潘多拉的失乐园台词");
            timeline.At(0, () =>
            {
                scene.LockPandoraFacing();
                scene.PlaceHelper(0, Center, scene.PandoraHeading).Cast(ActionId.失乐园_预兆, target: scene.Helpers[0], castTime: 21.2f, executeOnFinish: false);
                CastFrom(scene.Pandora, ActionId.失乐园_读条, 11.7f, scene.PandoraHeading);
            }, "失乐园本体与辅助施法者读条");
            timeline.At(5.429, () => scene.ShowDialogue(Self, 49, Scene.GaiaNameId), "盖娅的失乐园台词");
            timeline.At(10.501, () => scene.ShowDialogue(Self, 50, Scene.RyneNameId), "琳的失乐园台词");
            timeline.At(12.035, () => scene.Pandora.ExecuteActionEffect(ActionId.失乐园_读条, scene.Pandora, scene.PandoraHeading, null, 1, 13.8f), "失乐园本体演出");
            timeline.At(12.454, () => scene.EntityManager.GainLimitBreak(30_000, 5), "失乐园读条中补满极限技槽");
            if (ClearEnding)
            {
                const double defeatAt = enrageAt - 3;
                const double completeAt = defeatAt + 1.639;
                timeline.At(defeatAt, DefeatPandora, "潘多拉倒下");
                timeline.At(defeatAt + 0.048, BeginClearScene, "过本黑屏");
                timeline.At(defeatAt + 1.069, () =>
                {
                    scene.Pandora.ActorControl(ActorControlCategory.SetRenderVisibility, 0);
                    scene.Pandora.ActorControl(ActorControlCategory.PlayActionTimeline, 0x49);
                    _host.EnvironmentService.SetWeather(Scene.Complete.Weather, 0);
                    _host.EnvironmentService.SetBgm(Scene.Complete.BGM);
                }, "隐藏潘多拉并切换过本天气和音乐");
                timeline.At(defeatAt + 1.473, SpawnClearActors, "北侧出现琳和盖娅");
                timeline.At(completeAt, () =>
                {
                    FinishClearTransition(30);
                    _clearTransitionActive = false;
                    Complete();
                }, "过本黑屏结束");
                timeline.At(completeAt + 1, () => scene.Party[Self].ShowItemGain(TotemItemId, 1), "获得巫女图腾");
                timeline.At(defeatAt + 8.079, () => scene.Pandora.ActorControl(ActorControlCategory.DeadFadeOut), "潘多拉死亡淡出");
                timeline.At(defeatAt + 9.917, () => scene.EntityManager.Delete(scene.Pandora), "回收潘多拉");
            }
            else
            {
                timeline.At(enrageAt, () =>
                {
                    scene.Helpers[0].ExecuteActionEffect(ActionId.失乐园_预兆, scene.Helpers[0], scene.PandoraHeading, scene.Party, 8, 2.1f);
                }, "失乐园狂暴结算");
                timeline.At(enrageAt + 2.1, () => throw new SimMechanicFailedException("失乐园狂暴"), "狂暴结束");
            }
            return timeline;
        }

        private void DefeatPandora()
        {
            scene.Pandora.StopCasting();
            scene.Helpers[0].StopCasting();
            scene.Pandora.Entity.SetNetworkVitals(0);
            scene.Pandora.ActorControl(ActorControlCategory.ResetActionTimeline);
            scene.Pandora.ActorControl(ActorControlCategory.DeathAnimation, 0xFFFF);
            scene.Pandora.ActorControl(ActorControlCategory.SetStatus, 2);
            scene.Pandora.SetTargetable(false);
            scene.EntityManager.SetCombatTarget(null);
            for (uint slot = 0x30; slot <= 0x35; slot++)
                scene.PlayMapEffect(slot, 4, 4);
            scene.PlayMapEffect(Memories, 8, 4);
        }

        private void BeginClearScene()
        {
            _clearSceneWorld = _host.WorldGeneration;
            _clearTransitionActive = true;
            StartClearTransition();

            var director = _host.ZoneService.ContentDirectorId;
            scene.EntityManager.CombatLog?.Director(director, 0x40000003, 0, 0, 0, 0);
            scene.EntityManager.CombatLog?.Director(director, 0x40000007, 0, 0, 0, 0);
            scene.EntityManager.CombatLog?.Director(director, 0x40000007, 1, 0, 0, 0);
        }

        protected virtual void StartClearTransition() => _host.EnvironmentService.FadeScreen(true, 30);
        protected virtual void FinishClearTransition(uint frames) => _host.EnvironmentService.FadeScreen(false, frames);

        /// <summary> 生成过本场地中的琳和盖娅。</summary>
        private void SpawnClearActors()
        {
            Spawn(17830, Scene.GaiaNameId, 99, 0.83f,
                new uint[] { 0x10001, 0x10001, 0x10001, 0x10001, 0x10001, 0, 0, 0, 0, 0 });
            Spawn(10069, Scene.RyneNameId, 101, 0.84f,
                new uint[] { 0, 0x123C8, 0x126AF, 0x123C8, 0x123C8, 0, 0, 0, 0, 0 });

            void Spawn(uint baseId, uint nameId, float x, float scale, uint[] equipment)
            {
                var spec = new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = baseId,
                    BNpcNameId = nameId,
                    Pos = new Vector3(x, 92.5f, 0),
                    Equipment = equipment,
                    DisplayFlags = 0x40008,
                    CharacterDataFlags = 0,
                    Targetable = false,
                    EnemyListVisibility = false
                };

                scene.EntityManager.SpawnNetworkBNpc(spec, actor => actor.Entity.Scale = scale);
            }
        }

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
