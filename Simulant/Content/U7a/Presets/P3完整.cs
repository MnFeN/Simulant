using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7a.Presets
{
    [PhaseSelectionOrder(3)]
    internal sealed class P3完整 : SimPresetBase
    {
        public override int TerritoryId => 1238;
        public override string Name => "P3 完整";
        public override string Author => "阿洛 / Akitokunnn";
        public override DateTime LastUpdated => new DateTime(2026, 12, 6);
        public override PhaseData Phase => U7a.P3;
        public override int Level => 100;
        public override Type SimLogicType => typeof(P3Logic);
        public override WaymarkLayout Waymarks => U7a.Waymarks;
        public override string Description => "从地狱审判开始，连续练习时间压缩·绝和启示。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { U7aExerciseOptions.Player() };
    }

    internal sealed class P3Logic : U7aP3ExerciseLogic
    {
        // 国服 7.59 R2 第三把，以地狱审判起读为零。
        private const float HellJudgmentCast = 3.7f;
        private const double HellJudgmentHitAt = 3.982, HellJudgmentJumpAt = 7.138, HellJudgmentLandingAt = 7.723;
        private const double RelativityAt = 8.268, RelativityWeatherLead = 0.095;
        private const double ReplayPulseAt = RelativityAt + 61.187, PracticePulseAt = RelativityAt + 61.272;
        private const double ReplayRestoreAt = 69.367, ReplayHourglassesDespawnAt = 69.720, PulseHitDelay = 4.968;
        private const double BlackHaloDelay = 8.140, BlackHaloHitDelay = 5.045;
        private const double SpellInWaitingDelay = 20.384;
        private const float SpellInWaitingCast = 1.7f, SpellInWaitingEffectDelay = 0.27f;
        private const uint PulseVoice = 0x7D3505, SpellInWaitingVoice = 0x7D3504;
        private const double ApocalypseDelay = 25.530, EndDelay = 52.792;
        private static readonly ActionArea BlackHaloArea = ActionArea.Cone(60, 90);
        private double PulseAt => IsStage ? ReplayPulseAt : PracticePulseAt;
        private double ApocalypseAt => PulseAt + ApocalypseDelay;

        private RelativityRound _relativity;
        private ApocalypseRound _apocalypse;

        [SimOption(Optional = true)] internal RelativitySolution RelativityStrategy { get; set; } = RelativitySolution.CN;
        [SimOption(Optional = true)] internal ApocalypseSolution ApocalypseStrategy { get; set; } = ApocalypseSolution.SingleReverseD;
        [SimOption(Optional = true)] internal bool SwapMeleeSpread { get; set; }
        [SimOption(Optional = true)] internal bool SwapRangedSpread { get; set; }
        [SimOption(Optional = true)] internal ApocalypseReference HalfReference { get; set; } = ApocalypseReference.GroupSafe;
        [SimOption(Optional = true)] internal ApocalypseHalf Half { get; set; } = ApocalypseHalf.NorthToSouthwest;
        [SimOption(Optional = true)] internal BaitTank BaitTank { get; set; } = BaitTank.MT;

        protected override Vector2 InitialBossPosition => Center + new Vector2(0, 10);

        protected override void ConfigureBossSpawn(NetworkNpcSpawnSpec spec)
        {
            if (IsStage)
            {
                // R2 #78741：暗之巫女使用 3057 和专用身体、武器数据。
                spec.ModelCharaId = 3057;
                spec.Battalion = 4;
                spec.MainhandWeaponModel = 0x100041F53;
                spec.Equipment = new uint[] { 0, 0x10001, 0, 0, 0, 0, 0, 0, 0, 0 };
            }
            if (PreparedByStage)
            {
                spec.DisplayFlags = 0x6000B;
                spec.EventId = _host.ZoneService.ContentDirectorId;
                spec.MaxHealthPoints = 30909445;
            }
        }

        protected override void OnStageBossPrepared() => Oracle.Entity.DisableDraw();

        public P3Logic(PluginHost host, SimPresetBase preset) : base(host, preset)
        {
        }

        protected override void PreparePlan()
        {
            _relativity = new RelativityRound(this,
                new P31时间压缩绝Plan(Self, RelativityDebuff.Random, RelativityStrategy, ExerciseDirection.Random, Random),
                RelativityAt, fastOpening: false);
            _apocalypse = new ApocalypseRound(this, new P32启示Plan(Self, ApocalypseDebuff.Random,
                ApocalypseStrategy, HalfReference, Half,
                ExerciseDirection.Random, ExerciseTurn.Random, Random,
                GameDataService.Instance.GetSheet<Lumina.Excel.Sheets.Action>().GetRow(40289).EffectRange,
                BaitTank, SwapMeleeSpread, SwapRangedSpread, equalGroups: false),
                ApocalypseAt);
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () => Oracle.Cast(ActionId.地狱审判, target: Oracle, castTime: HellJudgmentCast, executeOnFinish: false), "地狱审判读条");
            if (PreparedByStage)
                timeline.At(3.584, () => ShowDialogue(27, BossNameId, Oracle), "地狱审判台词");
            timeline.At(HellJudgmentHitAt, HellJudgment, "地狱审判结算");
            timeline.At(HellJudgmentJumpAt, () => Oracle.ExecuteActionEffectAt(ActionId.跳跃_暗, new Vector3(Center, 0), (float)Math.PI), "地狱审判跳跃演出");
            timeline.At(HellJudgmentLandingAt, () => Oracle.ActorMove(new Vector3(Center, 0), (float)Math.PI, 90), "地狱审判跳跃落点");
            timeline.At(RelativityAt - RelativityWeatherLead, () =>
            {
                Map(0x28, 0x20, 0x10);
                SetPhaseWeather(106, 0);
            }, "时间压缩前天气");
            _relativity.AddTo(timeline);
            timeline.At(8.173, () => ShowDialogue(12, BossNameId, Oracle), "时间压缩前巫女台词"); // R2 #86492
            timeline.At(13.206, () => ShowDialogue(13, BossNameId, Oracle), "时间压缩中巫女台词"); // R2 #86976

            timeline.At(ReplayRestoreAt, () =>
            {
                _relativity.RetireHourglasses();
                Map(0x28, 0x40, 1);
                SetPhaseWeather(105, 0);
                Oracle.ActorControl(ActorControlCategory.PlayVoiceLine, PulseVoice);
            }, "脉冲星震波前地板与语音");
            if (IsStage)
                timeline.At(ReplayHourglassesDespawnAt, _relativity.DespawnHourglasses, "回收时间压缩沙漏");
            timeline.At(PulseAt, () => Oracle.Cast(ActionId.脉冲星震波, target: Oracle, castTime: 4.7f, executeOnFinish: false), "中段脉冲星震波读条");
            timeline.At(PulseAt + PulseHitDelay, () => Oracle.ExecuteActionEffect(ActionId.脉冲星震波, Oracle, hitTargets: Party), "中段脉冲星震波结算");
            var blackHaloAt = PulseAt + BlackHaloDelay;
            if (IsStage)
                timeline.At(PulseAt + PulseHitDelay + 0.1, () => MoveAll(BlackHaloPosition, blackHaloAt - 0.2,
                    blackHaloAt + BlackHaloHitDelay + 0.1, urgent: true), "黑色光环前让开 A 点");
            SimActor tank = null;
            var blackHaloHeading = 0f;
            timeline.At(blackHaloAt, () =>
            {
                tank = EntityManager.GetPartyEnmityOrder(Oracle).FirstOrDefault();
                blackHaloHeading = tank == null ? Oracle.Heading : Heading(tank.JudgementPosition - Oracle.Pos);
                Oracle.Cast(ActionId.黑色光环, target: tank, castTime: 4.7f,
                    omenHeading: IsStage ? blackHaloHeading : (float?)null, executeOnFinish: false);
            }, "黑色光环读条");
            timeline.At(blackHaloAt + BlackHaloHitDelay, () =>
            {
                if (tank == null)
                    return;
                if (IsStage)
                {
                    var hits = PartySnapshot.Capture(Party).Members.Where(member => member.Actor.Entity.HP > 0 &&
                        BlackHaloArea.Contains(member.Position, Oracle.Pos, blackHaloHeading)).Select(member => member.Actor).ToArray();
                    Oracle.ExecuteActionEffect(ActionId.黑色光环, Oracle, blackHaloHeading, hits, 8);
                }
                else
                    Oracle.ExecuteActionEffect(ActionId.黑色光环, tank, hitTargets: new[] { tank });
            }, "黑色光环结算");
            timeline.At(PulseAt + SpellInWaitingDelay, () =>
            {
                Oracle.Cast(ActionId.延迟咏唱_递进, target: Oracle, castTime: SpellInWaitingCast, effectDelay: SpellInWaitingEffectDelay);
                Oracle.ActorControl(ActorControlCategory.PlayVoiceLine, SpellInWaitingVoice);
            }, "延迟咏唱·递进读条");
            timeline.At(ApocalypseAt - 6, () => MoveAll(_apocalypse.Preposition, ApocalypseAt - 0.15, ApocalypseAt, true), "启示前分组站位");
            _apocalypse.AddTo(timeline);
            timeline.At(103.035, () => ShowDialogue(11, BossNameId, Oracle), "启示中的巫女台词"); // R2 #96871
            timeline.At(139.021, () => Oracle.ActorControl(ActorControlCategory.PlayVoiceLine, 0x7D3506),
                "P3 尾段巫女语音"); // R2 #101840

            var endAt = ApocalypseAt + EndDelay;
            if (IsStage)
            {
                PrewarmNextStage(endAt);
                timeline.At(endAt, () => Signal(SimStageSignal.CombatEnded), "P3推进");
            }
            else
                timeline.At(endAt, Complete, "完成P3练习");
            return timeline;
        }

        private static SimPosition BlackHaloPosition(int slot)
        {
            var north = U7a.Waymarks["A"].Value;
            if (slot < 2)
                return Spot(new Vector2(north.X, north.Y), 0.3f);

            return Spot(Center + new Vector2(slot % 2 == 0 ? -6 : 6, 4), 0.5f);
        }

        private void HellJudgment()
        {
            Oracle.ExecuteActionEffect(ActionId.地狱审判, Oracle, null, Party, null, 0, damageHits: false);
            foreach (var actor in Party)
                if (actor.Entity.HP > 1)
                    actor.SetHp(1);
        }
    }
}
