using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Content.U7a.Presets
{
    [PhaseSelectionOrder(2.0)]
    internal sealed class P2完整 : SimPresetBase
    {
        public override int TerritoryId => 1238;
        public override string Name => "P2 完整";
        public override string Author => "阿洛 / Akitokunnn";
        public override DateTime LastUpdated => new DateTime(2026, 12, 6);
        public override PhaseData Phase => U7a.P2;
        public override int Level => 100;
        public override Type SimLogicType => typeof(UsurperOfFrostLogic);
        public override WaymarkLayout Waymarks => U7a.Waymarks;
        public override string Description => "从四剑斩开始，连续练习钻石星尘、镜中奇遇和光之失控。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { U7aExerciseOptions.Player() };
    }

    internal sealed class UsurperOfFrostLogic : U7aP2ExerciseLogic
    {
        private const double DiamondDustAt = 15.651;
        private const double MirrorMirrorAt = DiamondDustAt + 64.070;
        private const double LightRampantAt = MirrorMirrorAt + 37.741;
        private const double AdvanceAt = LightRampantAt + 51.374;
        // 三把回放主坦都在神圣射线起读前后 0.5 秒内挑衅回仇，R2 第三把在四剑斩起读后 67.631 秒。
        private const double MainTankReturnAt = 67.631;
        private DiamondDustRound _dust;
        private MirrorMirrorRound _mirrors;
        private LightRampantRound _light;
        private float _returnHeading;

        [SimOption(Optional = true)] internal RedMirrorAssignment RedAssignment { get; set; } = RedMirrorAssignment.RangedLeft;
        [SimOption(Optional = true)] internal LightRampantStrategy Strategy { get; set; } = LightRampantStrategy.GreyNine;

        protected override float InitialBossHeading => 0;

        public UsurperOfFrostLogic(PluginHost host, SimPresetBase preset) : base(host, preset, 24)
        {
        }

        protected override void PreparePlan()
        {
            _dust = new DiamondDustRound(this, DiamondDustAt, Random);
            _mirrors = new MirrorMirrorRound(this, MirrorMirrorAt,
                new P22镜中奇遇Plan(Random, ExerciseDirection.Random, RedAssignment));
            _light = new LightRampantRound(this, LightRampantAt,
                new P23光之失控Plan(Random, Strategy), Random.Next(2) == 0);
        }

        protected override void ConfigureBossSpawn(NetworkNpcSpawnSpec spec)
        {
            if (PreparedByStage)
            {
                spec.EventId = _host.ZoneService.ContentDirectorId;
                spec.DisplayFlags = 0x6000B;
                spec.ModelAttributeFlags = 0xF0;
                spec.MaxHealthPoints = 25151231;
            }
        }

        protected override void OnStageBossPrepared() => Oracle.Entity.DisableDraw();

        protected override void BeforeStageBossTargetable()
            => ShowDialogue(3, BossNameId, Oracle);

        protected override void OnStageBossTargetable()
        {
            Scheduler.ScheduleAfter(0.086, () =>
            {
                Oracle.Entity.EnableDraw();
                Oracle.ActorControl(ActorControlCategory.PlayActionTimeline, 0x1E43);
            }, "希瓦登场动作");
            // 国服回放希瓦可选中约 1.1 秒后即选中主坦，开战前的空档已按一仇转向。
            EntityManager.EnsurePartyEnmity(Oracle, TankEnmity);
        }

        protected override SimPosition InitialPartyPosition(int slot) => _dust.Plan.OpeningArea(Center, slot);

        protected override void PrepareAdditionalActors(Action ready)
        {
            var actorReady = WhenAllActorsReady(2, ready);
            _dust.PrepareActors(actorReady);
            _mirrors.PrepareActors(actorReady);
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            AddOpener(timeline);
            timeline.At(DiamondDustAt + DiamondDustRound.SouthernJumpAt, _dust.StartSouthernJump, "冰巫女跳向南侧");
            timeline.At(DiamondDustAt + DiamondDustRound.SouthernLandingAt, _dust.FinishSouthernJump, "冰巫女在南侧落地");
            timeline.At(DiamondDustAt + DiamondDustRound.SouthernAutoAt, AutoAttack, "冰巫女普攻");
            _dust.AddTo(timeline);
            timeline.At(48.603, () => ShowDialogue(4, BossNameId, Oracle), "钻石星尘后希瓦台词"); // R2 #64337

            timeline.At(MainTankReturnAt, () =>
            {
                if (Self != 0 && TopEnmity() == Party[1])
                    EntityManager.UsePartyEnmityAction(Party[0], provoke: true, target: Oracle);
            }, "主坦挑衅回仇");
            timeline.At(MirrorMirrorAt, () =>
            {
                // 镜中奇遇按 MT 拉怪编排，开场死刑换仇在此收束。
                SetTankTarget(Oracle);
                _mirrors.HoldOpeningTank();
            }, "镜中奇遇由主坦准备拉怪");
            _mirrors.AddTo(timeline);
            timeline.At(IsStage ? AdvanceAt - 2.978 : MirrorMirrorAt + 35.2, _mirrors.RetireMirrors,
                IsStage ? "回收白镜和远红镜" : "回收三面镜子");

            timeline.At(LightRampantAt + LightRampantRound.ReturnJumpAt, () =>
            {
                _returnHeading = Heading(Center - Oracle.Pos);
                StartIceBossJump(Oracle, Center, _returnHeading);
            }, "冰巫女从红镜侧跳回场中");
            timeline.At(LightRampantAt + LightRampantRound.ReturnLandingAt,
                () => FinishIceBossJump(Oracle, Center, _returnHeading), "冰巫女回场落地");
            AddAutos(timeline, LightRampantAt + LightRampantRound.ReturnAutoAt);
            _light.AddTo(timeline);

            // 从光之波动前已有的普攻起延续约三秒间隔，直到推进。
            timeline.Repeat(LightRampantAt + 40.166, 3.030, 4, _ => AutoAttack(), "冰巫女普攻");
            if (IsStage)
            {
                timeline.At(AdvanceAt - 1.593, () => ShowDialogue(16, BossNameId, Oracle), "绝对零度起读前希瓦台词"); // R2 #78859
                PrewarmNextStage(AdvanceAt);
            }
            timeline.At(AdvanceAt, () =>
            {
                if (IsStage)
                    Signal(SimStageSignal.CombatEnded);
                else
                    Complete();
            }, "希瓦推进");
            return timeline;
        }

        private void AddOpener(SimTimeline timeline)
        {
            const double firstHitAt = 4.700;
            const float secondCastTime = 2.2f;
            const double secondHitAt = firstHitAt + 4.146;
            SimActor firstTarget = null;
            SimActor secondTarget = null;

            timeline.At(0, () =>
            {
                BeginIceBoss();
                firstTarget = TopEnmity() ?? Party[0];
                Oracle.Cast(ActionId.四剑斩_读条, target: firstTarget, castTime: (float)firstHitAt, executeOnFinish: false);
            }, "四剑斩起读");
            timeline.At(firstHitAt, () =>
            {
                Oracle.ExecuteActionEffect(ActionId.四剑斩_读条, firstTarget, null, new[] { firstTarget }, 1, 1.1f);
                RefreshStatus(Party.IndexOf(firstTarget), StatusId.物理受伤加重, 25, Oracle);
            }, "四剑斩第一击");
            timeline.At(5.600, () =>
            {
                if (Self != 1 && TopEnmity() == Party[0] && !Party[0].Entity.ReadInvulnerability())
                    EntityManager.UsePartyEnmityAction(Party[1], provoke: true, target: Oracle);
            }, "副坦接四剑斩第二击");
            timeline.At(secondHitAt - secondCastTime, () =>
            {
                secondTarget = TopEnmity() ?? Party[0];
                Oracle.Cast(ActionId.四剑斩_结算, target: secondTarget, castTime: secondCastTime, executeOnFinish: false);
            }, "四剑斩第二段起读");
            timeline.At(secondHitAt, () =>
            {
                Oracle.ExecuteActionEffect(ActionId.四剑斩_结算, secondTarget, null, new[] { secondTarget }, 1, 1.1f);
                var slot = Party.IndexOf(secondTarget);
                if (slot >= 2 || (!secondTarget.Entity.ReadInvulnerability() &&
                    secondTarget.Entity.TryGetStatus((ushort)StatusId.物理受伤加重, out _, Oracle.Entity)))
                    Report(MechanicError.Rule("四剑斩第二击", new[] { Self == 1 ? Self : slot },
                        "需要坦克换仇，或在仍有物理受伤加重时开启无敌。"));
            }, "四剑斩第二击");
            timeline.At(DiamondDustAt + DiamondDustRound.SouthernAutoAt - 3.030, AutoAttack, "冰巫女普攻");
        }

        protected override void OnStop()
        {
            try
            {
                _light?.CancelChains();
            }
            finally
            {
                base.OnStop();
            }
        }
    }
}
