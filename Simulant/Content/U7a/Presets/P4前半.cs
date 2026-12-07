using Simulant.Content.U7a.Entities;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7a.Presets
{
    [PhaseSelectionOrder(4.0)]
    internal sealed class P4前半 : SimPresetBase
    {
        public override int TerritoryId => 1238;
        public override string Name => "P4 前半";
        public override string Author => "阿洛 / Akitokunnn";
        public override DateTime LastUpdated => new DateTime(2026, 12, 6);
        public override PhaseData Phase => U7a.P4;
        public override IReadOnlyList<ushort?> InitialMapEffects => U7a.P4Opening.MapEffectFlags;
        public override int Level => 100;
        public override Type SimLogicType => typeof(P4FrontLogic);
        public override WaymarkLayout Waymarks => U7a.Waymarks;
        public override string Description => "从赋形开始，练习光与暗的龙诗，直到时间结晶前。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            U7aExerciseOptions.Player()
        };
    }

    internal sealed class P4FrontLogic : DarklitExerciseLogic
    {
        // 国服 7.59 R2 第三把，以赋形起读为零。
        private const double CrystalMapDelay = 6.074;
        private const double DarklitAt = 23.853, DarklitCrystalOffset = 29.348;
        private const double CrystallizeAt = DarklitAt + 56.483;
        private const double MornAfahAt = DarklitAt + 44.906, MornAfahHitDelay = 6.888;
        private const double AkhMornAt = DarklitAt + 36.722;
        private const double AkhRhaiCastAt = 14.197, AkhRhaiFirstHitAt = 16.653;
        private const double OracleTargetableAt = 20.190, OracleAppearanceDelay = 0.083;
        private const double ArmorFormAt = 9.110, ArmorEffectAt = 14.208;
        private const uint AkhRhaiDamage = 30_000;
        private const float FormCastTime = 2.7f, FormEffectDelay = 0.288f;
        private const float AkhMornCastTime = 3.7f, AkhMornEffectDelay = 0.278f;
        private const float MornAfahCastTime = 5.7f, MornAfahEffectDelay = 0.295f;
        private const float CrystalCastTime = 4.7f, CrystalEffectDelay = 0.26f;

        private static readonly double[] AkhRhaiHits =
        {
            16.747, 17.328, 17.914, 18.495, 19.076, 19.652, 20.231, 20.821, 21.398, 21.982
        };
        private static readonly double[] AkhMornHits = { 4.868, 5.945, 7.019, 8.089 };
        private static readonly ActionArea AkhRhaiArea = ActionArea.Circle(4);

        private static readonly (double Lead, Vector2 Dark, Vector2 Light, double DarkDelay, double LightDelay, double WyrmDelay)
            DarklitJump = (1.427, new Vector2(0, 5), Vector2.Zero, 0.578, 0.711, 0.846),
            AkhMornJump = (1.253, new Vector2(3.54f, 0), new Vector2(-3.54f, 0), 0.586, 0.718, 0.987),
            CrystallizeJump = (1.245, Vector2.Zero, new Vector2(0, 5), 0.584, 0.712, 0.852);

        private P41光与暗的龙诗Plan _plan;

        protected override bool InitialBossTargetable => false;
        protected override Vector2 InitialBossPosition => Center + new Vector2(3.535f, 0);
        protected override float InitialBossHeading => (float)(Math.PI / 4);
        protected override double OpeningCrystalMapDelay => CrystalMapDelay;
        protected override bool ReplayP4Entrance => true;

        public P4FrontLogic(PluginHost host, SimPresetBase preset) : base(host, preset)
        {
        }

        [SimOption(Optional = true)] internal DarklitSolution DarklitStrategy { get; set; } = DarklitSolution.RopeTHMR;
        [SimOption(Optional = true)] internal DiagonalSwap HourglassSwap { get; set; } = DiagonalSwap.Anti;
        [SimOption(Optional = true)] internal SideSwap SquareSwap { get; set; } = SideSwap.Left;
        [SimOption(Optional = true)] internal SomberDanceBait TankBait { get; set; } = SomberDanceBait.MTInvulnerable;

        protected override void PreparePlan() => _plan = new P41光与暗的龙诗Plan(Self, DarklitDebuff.Random,
            DarklitStrategy, HourglassSwap, SquareSwap, TankBait, WingSide.Random, Random);

        protected override void OnStageBossTargetable()
            => Scheduler.ScheduleAfter(0.084, () => Shiva.ActorControl(ActorControlCategory.PlayActionTimeline, 0x1E43), "希瓦登场动作");

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            AddOpening(timeline);
            new DarklitRound(this, _plan, DarklitAt).AddTo(timeline);
            AddInterlude(timeline);
            timeline.At(31.814, () => ShowDialogue(7, 9830, GaiaPhantom), "龙诗中的盖娅台词"); // R2 #108531
            timeline.At(36.832, () => ShowDialogue(8, 9829, RynePhantom), "龙诗中的琳台词"); // R2 #109183
            timeline.At(42.822, () => ShowDialogue(9, 9830, GaiaPhantom), "龙诗后盖娅台词"); // R2 #110140
            timeline.At(60.486, () => ShowDialogue(53, 13700, Shiva), "死亡轮回希瓦台词"); // R2 #112639
            timeline.At(60.575, () => Shiva.ActorControl(ActorControlCategory.PlayVoiceLine, 0x7D34D9),
                "死亡轮回希瓦语音"); // R2 #112645
            if (IsStage)
            {
                timeline.At(ArmorEffectAt, () => PrepareCrystallize(P4Scene, CrystallizeAt), "安排时间结晶预备");
                timeline.At(CrystallizeAt - 0.2, () => HandOffCrystallize(P4Scene, CrystallizeAt), "P4 前半交接时间结晶");
            }
            else
                timeline.At(CrystallizeAt, Complete, "完成 P4 前半练习");
            return timeline;
        }

        private void ProvokeShiva(int slot)
        {
            if (Self != slot && EntityManager.GetPartyEnmityOrder(Shiva).FirstOrDefault() != Party[slot])
                EntityManager.UsePartyEnmityAction(Party[slot], provoke: true, target: Shiva);
        }

        private void AddOpening(SimTimeline timeline)
        {
            var akhRhaiPositions = new Vector2[Party.Count];
            timeline.At(0, () => Shiva.Cast(ActionId.赋形, target: Shiva, castTime: FormCastTime, effectDelay: FormEffectDelay), "赋形读条");
            // R2 第三把副坦在赋形前 3.3 秒挑衅希瓦，主坦 +26.450 秒拿回，副坦随后去接巫女；R1 主坦全程拿希瓦。
            timeline.At(0, () => ProvokeShiva(1), "副坦挑衅希瓦");
            timeline.At(26.450, () => ProvokeShiva(0), "主坦挑衅回希瓦");
            timeline.At(0, () => MoveAll(slot => AkhRhaiSide(slot, 7, 93), IsStage ? 4 : AkhRhaiCastAt - 1,
                    AkhRhaiCastAt + 0.45, urgent: IsStage),
                "天光轮回在希瓦两侧引导");
            timeline.At(6.380, () =>
            {
                if (ReplayP4Stage)
                {
                    var spec = 未来的碎片.CrystalSpawnSpec(201481);
                    spec.EventId = _host.ZoneService.ContentDirectorId;
                    EntityManager.SpawnNetworkBNpc(spec,
                        actor => Crystal = new 未来的碎片(actor, (slot, animation) => Map(slot, animation)));
                    return;
                }
                Crystal.Actor.Entity.EnableDraw();
                Crystal.Actor.SetTargetable(true);
            }, "未来的碎片显现");
            timeline.At(7.105, () => Shiva.ActorMove(new Vector3(100.298f, 92.973f, 0), 0.106f, 90), "希瓦向场中移动");
            timeline.At(7.186, () =>
            {
                RynePhantom.ActorControl(ActorControlCategory.PlayActionTimeline, 0x1E46);
                GaiaPhantom.ActorControl(ActorControlCategory.PlayActionTimeline, 0x1E46);
            }, "琳与盖娅的幻影演出");
            timeline.At(7.729, () => Shiva.ActorMove(new Vector3(100.393f, 95.715f, 0.02f), 0, 90), "希瓦走到变身位置");
            timeline.At(ArmorFormAt, () =>
            {
                ShowShivaDialogue(5);
                Shiva.ActorControl(ActorControlCategory.StanceChange, 45);
                Shiva.ActorControl(ActorControlCategory.GainEffect, (uint)StatusId.武器状态, 547);
                Shiva.ActorControl(ActorControlCategory.SetModelState, 4);
            }, "希瓦护甲形态");
            timeline.At(9.197, () =>
            {
                var position = new Vector3(100.393f, 95.715f, 0.02f);
                if (ReplayP4Stage)
                {
                    EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
                    {
                        BNpcBaseId = 17834, BNpcNameId = 9324, ModelCharaId = 2751,
                        Pos = position, Heading = PacketCodec.DecodeUShortHeading(0x9A63),
                        Level = 100, MaxHealthPoints = 188300, OwnerId = 0,
                        Targetable = false, EnemyListVisibility = false
                    }, actor =>
                    {
                        Wyrm = actor;
                        Shiva.ActorControl(ActorControlCategory.SetNpcPartState, 0, 1, Wyrm.Id);
                    });
                    return;
                }
                Wyrm.ActorSetPos(position, 0.648f);
                Wyrm.Entity.EnableDraw();
                Shiva.ActorControl(ActorControlCategory.SetNpcPartState, 0, 1, Wyrm.Id);
            }, "圣龙现身");
            timeline.At(AkhRhaiCastAt, () =>
            {
                for (var slot = 0; slot < Party.Count; slot++)
                {
                    var position = Party[slot].JudgementPosition;
                    akhRhaiPositions[slot] = position;
                    var caster = Helper(slot, position);
                    caster.Cast(ActionId.天光轮回_读条, omenPosition: new Vector3(position, 0),
                        castTime: 2.2f, executeOnFinish: false);
                }
            }, "天光轮回八处读条");
            timeline.At(AkhRhaiCastAt + 0.45, () => MoveAll(slot => AkhRhaiSide(slot, 1.8f, 102), AkhRhaiFirstHitAt - 0.15, DarklitAt, urgent: true),
                "天光轮回引导后撤离");
            timeline.At(ArmorEffectAt, () =>
            {
                var caster = Helper(8, Wyrm.Pos);
                caster.ExecuteActionEffect(ActionId.圣龙护甲, caster);
            }, "圣龙护甲演出");
            timeline.At(AkhRhaiFirstHitAt, () => PlayAkhRhai(ActionId.天光轮回_读条, akhRhaiPositions), "天光轮回初段演出");
            for (var pulse = 0; pulse < AkhRhaiHits.Length; pulse++)
                timeline.At(AkhRhaiHits[pulse], () => PlayAkhRhai(ActionId.天光轮回_结算, akhRhaiPositions), $"天光轮回第 {pulse + 1} 波演出");
            timeline.At(AkhRhaiCastAt, CastCrystal, "开场的忘却的此岸读条");
            timeline.At(OracleTargetableAt, () =>
            {
                Oracle.SetTargetable(true);
                EntityManager.SetEnemyListVisibility(Oracle, true);
                EntityManager.SetSecondaryBossEnmity(Oracle);
            }, "暗之巫女可选中");
            timeline.At(OracleTargetableAt + OracleAppearanceDelay, () => Oracle.ActorControl(ActorControlCategory.PlayActionTimeline, 0x11D4), "暗之巫女现身");
            AddBossJump(timeline, DarklitAt, DarklitJump, finishTimelineMove: true);
            timeline.At(DarklitAt - 0.095, () => ShowShivaDialogue(6), "光与暗的龙诗前台词");
            timeline.At(DarklitAt + 2.019, () =>
            {
                RynePhantom.ActorControl(ActorControlCategory.PlayActionTimeline, 11415);
                GaiaPhantom.ActorControl(ActorControlCategory.PlayActionTimeline, 3207);
            }, "幻影冻结动作");
            timeline.At(DarklitAt + 3.092, () =>
            {
                RynePhantom.ActorControl(ActorControlCategory.SetModelState, 5);
                GaiaPhantom.ActorControl(ActorControlCategory.SetModelState, 31);
            }, "冻结水晶内的幻影");
        }

        private void ShowShivaDialogue(uint text)
            => ShowDialogue(text, 12809, Shiva);

        private static SimPosition AkhRhaiSide(int slot, float distance, float y)
            => Spot(new Vector2(Center.X + (P42时间结晶Plan.LeftParty.Contains(slot) ? -distance : distance), y), 0.35f);

        private void PlayAkhRhai(ActionId action, Vector2[] positions)
        {
            var circles = positions.Select((position, slot) => new AreaMechanic("天光轮回", AkhRhaiArea, position)
            {
                MaxPlayers = 0,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Visual = result => Helpers[slot].ExecuteDamagingActionAt(action, new Vector3(position, 0),
                    result.HitActors, AkhRhaiDamage)
            });
            Run(new MechanicGroup(circles)
            {
                Failed = result =>
                {
                    var hitSlots = result.Participants.Select(member => member.Slot);
                    Report(MechanicError.Fixed("天光轮回", Array.Empty<int>(), hitSlots).WithAttribution(hitSlots), result);
                }
            });
        }

        private void AddInterlude(SimTimeline timeline)
        {
            timeline.At(DarklitAt + DarklitCrystalOffset, CastCrystal, "龙诗期间的忘却的此岸读条");
            AddBossJump(timeline, AkhMornAt, AkhMornJump);
            timeline.At(AkhMornAt - 2.918, () => MoveAll(P42时间结晶Plan.AkhMorn, AkhMornAt + 3.782, MornAfahAt),
                "死亡轮回前左右分组");
            timeline.At(AkhMornAt, () =>
            {
                Shiva.Cast(ActionId.死亡轮回_光读条, target: Party[0], castTime: AkhMornCastTime, executeOnFinish: false);
                Oracle.Cast(ActionId.死亡轮回_暗读条, target: Party[1], castTime: AkhMornCastTime, executeOnFinish: false);
            }, "死亡轮回双读条");
            timeline.At(AkhMornAt + AkhMornCastTime + AkhMornEffectDelay, () =>
            {
                Shiva.ExecuteActionEffect(ActionId.死亡轮回_光读条, Shiva);
                Oracle.ExecuteActionEffect(ActionId.死亡轮回_暗读条, Oracle);
            }, "死亡轮回首领读条结算");
            for (var hit = 0; hit < AkhMornHits.Length; hit++)
                timeline.At(AkhMornAt + AkhMornHits[hit], () =>
                {
                    var snapshot = PartySnapshot.Capture(Party);
                    PlayStackHit(ActionId.死亡轮回_光结算, 0, snapshot);
                    PlayStackHit(ActionId.死亡轮回_暗结算, 1, snapshot);
                }, $"死亡轮回第 {hit + 1} 次演出");

            timeline.At(MornAfahAt, () =>
            {
                Shiva.Cast(ActionId.无尽顿悟_光读条, target: Party[0], castTime: MornAfahCastTime, executeOnFinish: false);
                Oracle.Cast(ActionId.无尽顿悟_暗读条, target: Party[0], castTime: MornAfahCastTime, executeOnFinish: false);
                MoveAll(_ => P42时间结晶Plan.MornAfah, MornAfahAt + 4.382, MornAfahAt + 7.582);
            }, "无尽顿悟双读条");
            timeline.At(MornAfahAt + MornAfahCastTime + MornAfahEffectDelay, () =>
            {
                Shiva.ExecuteActionEffect(ActionId.无尽顿悟_光读条, Shiva);
                Oracle.ExecuteActionEffect(ActionId.无尽顿悟_暗读条, Oracle);
            }, "无尽顿悟首领读条结算");
            timeline.At(MornAfahAt + MornAfahHitDelay, () => PlayStackHit(ActionId.无尽顿悟_光结算, 0, PartySnapshot.Capture(Party)),
                "无尽顿悟演出");
            AddBossJump(timeline, CrystallizeAt, CrystallizeJump);
        }

        private void AddBossJump(SimTimeline timeline, double castAt,
            (double Lead, Vector2 Dark, Vector2 Light, double DarkDelay, double LightDelay, double WyrmDelay) jump, bool finishTimelineMove = false)
        {
            var at = castAt - jump.Lead;
            var darkLanding = Center + jump.Dark;
            var lightLanding = Center + jump.Light;
            var darkHeading = 0f;
            var lightHeading = 0f;
            timeline.At(at, () =>
            {
                darkHeading = Heading(darkLanding - Oracle.Pos);
                lightHeading = Heading(lightLanding - Shiva.Pos);
                Oracle.ExecuteActionEffectAt(ActionId.跳跃_暗, new Vector3(darkLanding, 0), darkHeading);
                Shiva.ExecuteActionEffectAt(ActionId.跳跃_光, new Vector3(lightLanding, 0), lightHeading);
            }, "暗之巫女与希瓦跳跃演出");
            timeline.At(at + jump.DarkDelay, () =>
            {
                if (finishTimelineMove)
                    Oracle.ActorControl(ActorControlCategory.FinishTimelineMoveAtServerPosition);
                Oracle.ActorMove(new Vector3(darkLanding, 0), darkHeading, 90);
            }, "暗之巫女跳跃落点");
            timeline.At(at + jump.LightDelay, () =>
            {
                if (finishTimelineMove)
                    Shiva.ActorControl(ActorControlCategory.FinishTimelineMoveAtServerPosition);
                Shiva.ActorMove(new Vector3(lightLanding, 0), lightHeading, 90);
            }, "希瓦跳跃落点");
            timeline.At(at + jump.WyrmDelay, () => Wyrm.ActorMove(new Vector3(lightLanding, 0), lightHeading, 60), "圣龙跟随希瓦落点");
        }

        private void PlayStackHit(ActionId action, int target, PartySnapshot snapshot)
        {
            var hits = snapshot.InArea(ActionArea.FromAction(action), snapshot.Get(target).Position).Select(member => member.Actor);
            TargetEffect(target, action, target, hits);
        }

        private void CastCrystal() => Crystal.Actor.Cast(ActionId.忘却的此岸, target: Crystal.Actor, castTime: CrystalCastTime,
            effectDelay: CrystalEffectDelay, damageTargets: Party);
    }
}
