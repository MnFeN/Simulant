using Simulant.Content.U7b.Abilities;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using static Simulant.Utils.Maths;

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
        private int SelectedSlot => (int)PlayerSlot - 1;
        private readonly int _helperCount;
        private bool _failed;

        [SimOption] public Role8 PlayerSlot { get; set; }

        protected double Origin { get; private set; }
        internal virtual bool Solo => false;
        protected virtual int InitialMainTank => 0;
        protected virtual Vector2 InitialPartyPosition(int slot) => 魔击.Position(slot);
        internal int LocalSlot => Solo ? 0 : SelectedSlot;
        internal IEnumerable<int> Slots => Solo ? new[] { 0 } : AllSlots;

        protected U7bPreset(int helperCount)
        {
            _helperCount = helperCount;
        }

        protected sealed override void BuildTimeline(SimTimeline timeline)
        {
            timeline.At(0, () =>
            {
                if (Solo)
                {
                    scene.PrepareSoloParty();
                    PrepareActors();
                }
                else
                    scene.GeneratePartyMembers((int)PlayerSlot, PrepareActors);
            }, "准备绝妖星 P5 小队");
        }

        private void PrepareActors()
        {
            var ready = SimScene.WhenAllActorsReady(_helperCount + 1, () =>
                Scheduler.ScheduleAfter(2, BeginExercise, "凯夫卡与演出实体就绪"));
            scene.PrepareKefka(ready);
            scene.SpawnHelpers(_helperCount, new Vector3(Center, 0), ready, Scene.BossNameId);
        }

        private void BeginExercise()
        {
            scene.StartKefkaCombat(InitialMainTank);

            if (!Solo)
            {
                foreach (var slot in AllSlots)
                {
                    scene.Party[slot].Pos = Spot(InitialPartyPosition(slot), 0.22f).Sample(Random);
                    scene.Party[slot].Heading = (float)scene.Party[slot].Pos.HeadingTo(Center);
                }
            }

            var timeline = BuildExercise();
            Origin = Scheduler.ElapsedSeconds;
            Scheduler.PlayAt(timeline, Origin, Origin);
        }

        protected abstract SimTimeline BuildExercise();

        protected void Finish(SimTimeline timeline, double at)
        {
            timeline.At(at, () =>
            {
                if (!_failed)
                    VfxManager.ShowLockOn(scene.Party[LocalSlot].Address, "m0489trg_a0c");
                _host.LogSim($"［绝妖星］{_preset.Name}练习完成。");
            }, "完成练习");
            timeline.At(at + 3, FinishTimeline, "回收绝妖星 P5 模拟实体与场地");
        }

        internal void Move(int slot, Vector2 position, double arrive, double hold, float tolerance = 0.24f, bool urgent = false)
        {
            if (!Solo && slot != SelectedSlot)
                scene.Party[slot].MoveForMechanic(Spot(position, tolerance), Origin + arrive, Origin + hold, urgent);
        }

        internal void MoveParty(Vector2 position, double arrive, double hold, float tolerance = 0.24f, bool urgent = false)
        {
            foreach (var slot in Slots)
                Move(slot, position, arrive, hold, tolerance, urgent);
        }

        private static SimPosition Spot(Vector2 center, float radius) => SimPosition.Ellipse(center, radius);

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
                    var actor = scene.PlaceHelper(helper, casterPosition ?? position, heading);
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
                        ? scene.Helpers[helper] : scene.PlaceHelper(helper, Center, scene.Kefka.Heading);
                    caster.ExecuteActionEffect(action, scene.Party[target], hitTargets: result.HitActors, packetTargetCapacity: 8);
                    after?.Invoke(result);
                },
                Failed = result => Report(result.DescribeFailure(name, expected, target), result)
            };
        }

        internal void Report(MechanicError error, MechanicResult result = null)
        {
            _failed = true;
            var message = error.Format(LocalSlot, slot => Roles[Solo ? SelectedSlot : slot]);
            _host.LogWarning(message);
            GameChat.SendEcho(message, playSound: true);
            foreach (var slot in error.Offenders)
            {
                if (scene.Party[slot].IsActive)
                    VfxManager.ShowLockOn(scene.Party[slot].Address, "m0489trg_b0c");
            }
            if (result != null)
                result.FailureReported = true;
        }

        protected override void OnStop() => VfxManager.Remove(this);
    }
}
