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
using System.Numerics;

namespace Simulant.Content.U7a.Presets
{
    [PhaseSelectionOrder(1)]
    internal sealed class P1完整 : SimPresetBase
    {
        public override int TerritoryId => 1238;
        public override string Name => "P1 完整";
        public override string Author => "阿洛 / Akitokunnn";
        public override DateTime LastUpdated => new DateTime(2026, 12, 7);
        public override PhaseData Phase => U7a.P1;
        public override int Level => 100;
        public override Type SimLogicType => typeof(P1FullLogic);
        public override WaymarkLayout Waymarks => U7a.Waymarks;
        public override string Description => "按国服回放复刻的绝命战士全段：暴风破、连锁爆印、乐园绝技、幻影暴风破、光轮召唤、罪壤断与爆炸塔，"
            + "首领在固定时刻倒下。点名与分组全随机，队友按回放提炼的站位处理。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            U7aExerciseOptions.Player()
        };
    }

    internal sealed partial class P1FullLogic : U7aP1ExerciseLogic
    {
        // 0–7 号承载分散、分摊和爆印，8–15 号承载扇形、塔和雾龙读条，16、17 号承载光轮的长读条地面技能。
        private const int HelperCount = 18;
        private const int ConeHelper = 8;
        private const int LongCastHelper = 16;
        private static readonly double AdvanceAt = At(BossDeath);
        private readonly SimActor[] _images = new SimActor[8];
        private P1Plan _plan;

        public P1FullLogic(PluginHost host, SimPresetBase preset) : base(host, preset, At(FallOfFaithCast), HelperCount)
        {
        }

        protected override Vector2 InitialBossPosition => new Vector2(100, 90);
        protected override float InitialBossHeading => 0;
        protected override SimPosition InitialPartyPosition(int slot) => Spot(PullPositions[slot], 0.3f);

        protected override void ConfigureBossSpawn(NetworkNpcSpawnSpec spec)
        {
            spec.EventId = _host.ZoneService.ContentDirectorId;
            if (!IsStage)
                return;

            spec.DisplayFlags = 0x40000;
            spec.MaxHealthPoints = 22289071;
        }

        protected override void PreparePlan()
        {
            base.PreparePlan();
            _plan = P1Plan.Draw(Random);
        }

        protected override void PrepareAdditionalActors(Action ready)
            => base.PrepareAdditionalActors(() =>
            {
                var actorReady = WhenAllActorsReady(_images.Length, ready);
                for (var i = 0; i < _images.Length; i++)
                {
                    var index = i;
                    SpawnMechanicActor(17820, 9708, 3021, 0xA55BF5, Center + new Vector2(0, -30), 0, actor =>
                    {
                        _images[index] = actor;
                        actorReady();
                    });
                }
            });

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline()
                .At(0, () => SetTankTarget(Oracle), "绝命战士仇恨")
                .At(At(BossWalkIn), () => Oracle.MoveTo(new Vector2(99.93f, 100.24f), 9), "绝命战士走向场中")
                .At(0, () => MoveAll(slot => Spot(OpeningPositions[slot], 0.3f), 3.0, 6.5), "开场站位");
            foreach (var time in AutoAttacks)
                timeline.At(At(time), AutoAttack, "绝命战士普攻");

            new CycloneRound(this, BossCyclone, _plan.CyclonePairs).AddTo(timeline, Oracle);
            timeline.At(At(BossCyclone.Cones[3]) + 0.2, () => MoveAll(slot => Spot(AfterCyclonePositions[slot], 0.3f), 23.5, 35.0),
                "暴风破后回到首领身边");
            AddTrail(timeline, 0, TrailCast, TrailEffect, TrailStatus, TrailBurn);
            timeline
                .At(At(FirstTankSwap), () => SwapTank(1), "连锁爆印副坦接仇恨")
                .At(At(TrailEffect) + 0.6, () => Oracle.Entity.SetNetworkTarget(Party[1].Entity))
                .At(At(Teleport), () => TeleportToCenter(0.06f), "绝命战士回到场中");

            new UtopianRound(this).AddTo(timeline);
            new CycloneRound(this, ImageCyclone, _plan.ImagePairs).AddTo(timeline, _images[UtopianRound.ImageIndex(_plan)]);
            new HeavensRound(this).AddTo(timeline);
            timeline
                .At(At(BossReturn), () =>
                {
                    Oracle.ActorSetPos(new Vector3(Center, 0), (float)Math.PI);
                    Oracle.SetTargetable(true);
                    Play(Oracle, 7747);
                }, "绝命战士恢复选中")
                .At(At(BossReturn), () => MoveAll(slot => Spot(AfterGloryPositions[slot], 0.3f), 88.0, 95.0), "分摊后回到首领身边");
            AddGlory(timeline, GloryCast);

            AddFallOfFaith(timeline);
            timeline.At(At(SecondGloryCast) - 2, () => MoveAll(slot => Spot(AfterFaithPositions[slot], 0.3f), At(SecondGloryCast) + 4, 136.0),
                "罪壤断后回到首领身边");
            AddGlory(timeline, SecondGloryCast);
            AddTrail(timeline, 1, SecondTrailCast, SecondTrailEffect, SecondTrailStatus, SecondTrailBurn);
            timeline
                .At(At(SecondTankSwap), () => SwapTank(0), "连锁爆印主坦接仇恨")
                .At(At(SecondTrailCast) + 5.6, () => Oracle.Entity.SetNetworkTarget(Party[0].Entity))
                .At(At(SecondTeleport), () => TeleportToCenter(-3.12f), "绝命战士回到场中");

            new TowerRound(this).AddTo(timeline);
            timeline.At(At(AdvanceCast), () => CastFrom(Oracle, ActionId.光焰圆光_推进, 9.7f), "推进光焰圆光起读");

            // 国服 7.59 R2 第三把。导演台词和动作语音是独立包。
            timeline.At(At(555735), () => ShowDialogue(0, BossNameId, Oracle), "绝命战士开场台词"); // #41534
            timeline.At(At(CycloneCastEffect), () => Voice(Oracle, 0x7D28A0), "暴风破语音"); // #43238
            timeline.At(At(TrailEffect), () => Voice(Oracle, 0x7D28A1), "第一轮连锁爆印语音"); // #45006
            timeline.At(At(586664), () => ShowDialogue(1, BossNameId, Oracle), "乐园绝技台词"); // #45670
            timeline.At(At(SecondTrailEffect), () => Voice(Oracle, 0x7D28A1), "第二轮连锁爆印语音"); // #56094
            timeline.At(At(697613), () => Voice(Oracle, 0x7D289D), "燃烧击语音"); // #57212
            timeline.At(At(706697), () => ShowDialogue(2, BossNameId, Oracle), "推进光焰圆光台词"); // #58211

            if (IsStage)
            {
                PrewarmNextStage(AdvanceAt);
                timeline.At(AdvanceAt, AdvanceStage, "P1 推进");
            }
            else
                timeline.At(AdvanceAt, FinishPractice, "P1 单练结束");

            return timeline;
        }

        private void AutoAttack() => AttackTopEnmity(ActionId.攻击_绝命战士);

        private void SwapTank(int slot)
        {
            if (Self != slot && TopEnmity() == Party[slot ^ 1])
                EntityManager.UsePartyEnmityAction(Party[slot], provoke: true, target: Oracle);
        }

        private void TeleportToCenter(float heading)
        {
            Oracle.ExecuteActionEffectAt(ActionId.绝命战士瞬移, new Vector3(Center, 0), heading);
            Oracle.ActorMove(new Vector3(Center, 0), heading);
        }

        private void AddGlory(SimTimeline timeline, int cast)
        {
            var effect = cast + (GloryEffect - GloryCast);
            timeline
                .At(At(cast), () => CastFrom(Oracle, ActionId.光焰圆光, 4.7f), "光焰圆光起读")
                .At(At(effect), () => Oracle.ExecuteActionEffect(ActionId.光焰圆光, Oracle, null, Party, 8, 2.1f), "光焰圆光结算")
                .At(At(effect + (GloryBleed - GloryEffect)), () =>
                {
                    foreach (var player in Party)
                        player.SetStatus(StatusId.出血, 15, 0, Oracle);
                }, "光焰圆光出血");
        }

        private void AddTrail(SimTimeline timeline, int target, int cast, int effect, int status, int burn)
        {
            timeline
                .At(At(cast), () =>
                {
                    Oracle.Cast(ActionId.连锁爆印铭刻, target: Party[target], castTime: 4.7f, executeOnFinish: false);
                    Icon(target, TrailMarker);
                }, "连锁爆印铭刻起读")
                .At(At(effect), () => Oracle.ExecuteActionEffect(ActionId.连锁爆印铭刻, Party[target], null, new[] { Party[target] }, 1, 2.1f),
                    "连锁爆印铭刻结算")
                .At(At(status), () =>
                {
                    Party[target].SetStatus(StatusId.连锁爆印, 15.24f, 0, Oracle);
                    Party[target].SetStatus(StatusId.物理受伤加重, 14, 0, Oracle);
                }, "连锁爆印附加")
                .At(At(burn), () => BurnMark(target), "爆印结算");
        }

        /// <summary>连锁爆印的主目标与离他最近的另一人各受一道 10 米圆形，应由另一名坦克接下。</summary>
        private void BurnMark(int target)
        {
            var snapshot = PartySnapshot.Capture(Party);
            var nearest = Nearest(snapshot, snapshot.Get(target).Position, 1, slot => slot != target)[0];
            ClearStatus(target, StatusId.连锁爆印);
            Run(new[] { target, nearest }.Select((slot, i) =>
            {
                var position = snapshot.Get(slot).Position;
                var hit = HitArea("爆印", ActionArea.Circle(10), position, 0,
                    result => Helper(i, position).ExecuteActionEffect(ActionId.爆印, Party[slot], null, result.HitActors, 1, 2.1f),
                    new[] { i == 0 ? target : target ^ 1 });
                hit.LockedSnapshot = snapshot;
                return (SimMechanic)hit;
            }));
        }

        /// <summary>以玩家为中心的分散或分摊；名单之外的人进入、名单之内的人缺席都算失误。</summary>
        private AreaMechanic OnPlayer(string name, int target, float radius, int[] expected, ActionId action, int helper, float vulnerability)
            => new AreaMechanic(name, ActionArea.Circle(radius), target)
            {
                RequiredPlayers = expected.Length,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Check = players => AreaMechanic.CheckPartyAssignment(players, expected),
                Visual = result =>
                {
                    TargetEffect(helper, action, target, result.HitActors);
                    Vulnerability(result, Helpers[helper], vulnerability);
                },
                Failed = result => Report(result.DescribeFailure(name, expected, target)
                    .WithAttribution(expected.Except(result.Participants.Select(p => p.Slot))
                        .Concat(result.Participants.Select(p => p.Slot).Except(expected))), result)
            };

        /// <summary>不应有人进入的地面范围，命中即按死亡处理。</summary>
        private AreaMechanic Danger(string name, ActionArea area, Vector2 origin, float heading, Action<MechanicResult> visual)
            => new AreaMechanic(name, area, origin)
            {
                Heading = heading,
                MaxPlayers = 0,
                Visual = visual,
                Failed = result => Report(MechanicError.Fixed(name, Array.Empty<int>(), result.Participants.Select(p => p.Slot))
                    .WithAttribution(result.Participants.Select(p => p.Slot)), result)
            };

        private void Knockback(IEnumerable<int> slots, Vector2 lineOrigin, float lineHeading, double movementAt, Action afterMovement, string name)
        {
            var across = new Vector2((float)Math.Cos(lineHeading), -(float)Math.Sin(lineHeading));
            var sides = slots.GroupBy(slot => Vector2.Dot(Party[slot].Pos - lineOrigin, across) >= 0).ToArray();
            for (var i = 0; i < sides.Length; i++)
            {
                var side = sides[i];
                SimKnockback.Resolve(Scheduler, side.Select(slot => Party[slot]),
                    KnockbackEffect.Directional(Heading(across * (side.Key ? 1 : -1)), 15, 0.5f),
                    movementAt: Origin + movementAt, afterMovement: i == sides.Length - 1 ? afterMovement : null, name: name);
            }
        }

        private void SetFog(bool fog)
            => SetPhaseWeather(fog ? U7a.P1_Fog.Weather : U7a.P1.Weather, 3);

        private void AdvanceStage()
        {
            Oracle.StopCasting();
            Oracle.ActorControl(ActorControlCategory.DeathAnimation);
            Oracle.ActorControl(ActorControlCategory.SetStatus, 2);
            Oracle.SetScriptedDefeat();
            Signal(SimStageSignal.CombatEnded);
        }

        private void FinishPractice()
        {
            Oracle.StopCasting();
            Oracle.SetScriptedDefeat();
            Oracle.ActorControl(ActorControlCategory.ResetActionTimeline);
            Oracle.ActorControl(ActorControlCategory.DeathAnimation, 0xFFFF);
            Oracle.ActorControl(ActorControlCategory.SetStatus, 2);
            Oracle.SetTargetable(false);
            EntityManager.SetCombatTarget(null);
            Complete();
        }
    }
}
