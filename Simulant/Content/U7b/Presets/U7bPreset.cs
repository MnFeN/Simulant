using Simulant.Content.U7b.Abilities;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Linq;
using System.Numerics;
using System;

namespace Simulant.Content.U7b.Presets
{
    /// <summary>为凯夫卡 P5练习准备小队和首领，在实体就绪后启动本段时间轴并处理结算反馈。</summary>
    internal abstract class U7bPreset : SimPresetBase<Scene>
    {
        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);

        public override int TerritoryId => 1363;
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 27);
        public override PhaseData Phase => Scene.P5;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override int Level => 100;
        public override string Description =>
            "7.x 客户端需要在本次游戏运行中实际进入过绝妖星，才能解密本体模型和部分读条名称。";

        internal static readonly Vector2 Center = new Vector2(100, 100);
        protected static readonly int[] AllSlots = Enumerable.Range(0, 8).ToArray();
        private readonly int _helperCount;
        private bool _failed;

        protected virtual int InitialMainTank => 0;
        protected virtual Vector2 InitialPartyPosition(int slot) => 魔击.Position(slot);

        protected U7bPreset(int helperCount)
        {
            _helperCount = helperCount;
        }

        protected sealed override void BuildTimeline(SimTimeline timeline)
            => timeline.At(0, () => PrepareParty(PrepareActors), "准备绝妖星 P5 小队");

        private void PrepareActors()
        {
            var ready = WhenActorsReady(_helperCount + 1, 2, BeginExercise, "凯夫卡与演出实体就绪");
            Scene.PrepareKefka(ready);
            Scene.SpawnHelpers(_helperCount, new Vector3(Center, 0), ready, Scene.BossNameId);
        }

        private void BeginExercise()
        {
            Scene.StartKefkaCombat(InitialMainTank);

            PlaceParty(slot => SimPosition.Ellipse(InitialPartyPosition(slot), 0.22f), Center);

            var timeline = BuildExercise();
            BeginTimeline();
            PlayFromOrigin(timeline);
        }

        protected abstract SimTimeline BuildExercise();

        protected void Finish(SimTimeline timeline, double at)
        {
            timeline.At(at, () =>
            {
                if (!_failed)
                    VfxManager.ShowLockOn(Scene.Party[Self].Address, "m0489trg_a0c");
                _host.LogSim($"［绝妖星］{_preset.Name}练习完成。");
            }, "完成练习");
            timeline.At(at + 3, FinishTimeline, "回收绝妖星 P5 模拟实体与场地");
        }

        internal void Move(int slot, Vector2 position, double arrive, double hold, float tolerance = 0.24f, bool urgent = false)
            => base.Move(slot, SimPosition.Ellipse(position, tolerance), arrive, hold, urgent);

        internal void MoveParty(Vector2 position, double arrive, double hold, float tolerance = 0.24f, bool urgent = false)
            => MoveAll(_ => SimPosition.Ellipse(position, tolerance), arrive, hold, urgent);

        internal AreaMechanic Ground(string name, ActionId action, int helper, Vector2 position, float heading = 0,
            ActionArea? area = null, MechanicFailureSeverity severity = MechanicFailureSeverity.Fatal, Vector2? casterPosition = null)
        {
            return new AreaMechanic(name, area ?? ActionArea.FromAction(action), position)
            {
                Heading = heading,
                MaxPlayers = 0,
                FailureSeverity = severity,
                Visual = result =>
                {
                    var actor = Scene.PlaceHelper(helper, casterPosition ?? position, heading);
                    actor.ExecuteActionEffect(action, actor, heading, result.HitActors, 8);
                },
                Failed = result => Report(result.DescribeFailure(name, Array.Empty<int>())
                    .WithAttribution(result.Participants.Select(hit => hit.Slot)), result)
            };
        }

        internal AreaMechanic Targeted(PartySnapshot snapshot, string name, ActionId action, int helper, int target,
            int[] expected, bool exact = true, Action<MechanicResult> after = null)
        {
            var position = snapshot.Get(target).Position;
            return new AreaMechanic(name, ActionArea.FromAction(action), position)
            {
                LockedSnapshot = snapshot,
                Check = players => exact ? AreaMechanic.CheckPartyAssignment(players, expected)
                    : expected.All(slot => players.Any(player => player.Slot == slot)) ? null : "必要的分摊成员未在范围内。",
                Visual = result =>
                {
                    var caster = action == ActionId.混沌涡旋_分散 || action == ActionId.遗弃末狱
                        ? Scene.Helpers[helper] : Scene.PlaceHelper(helper, Center, Scene.Kefka.Heading);
                    caster.ExecuteActionEffect(action, Scene.Party[target], hitTargets: result.HitActors, packetTargetCapacity: 8);
                    after?.Invoke(result);
                },
                Failed = result => Report(result.DescribeFailure(name, expected, target), result)
            };
        }

        internal void Report(MechanicError error, MechanicResult result = null)
        {
            _failed = true;
            var message = error.Format(Self, slot => Roles[IsSolo ? (int)PlayerSlot - 1 : slot]);
            _host.LogWarning(message);
            GameChat.SendEcho(message, playSound: true);
            foreach (var slot in error.Offenders)
            {
                if (Scene.Party[slot].IsActive)
                    VfxManager.ShowLockOn(Scene.Party[slot].Address, "m0489trg_b0c");
            }
            if (result != null)
                result.FailureReported = true;
        }

        protected override void OnStop() => VfxManager.Remove(this);
    }
}
