using Simulant.Content.U7b.Abilities;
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

namespace Simulant.Content.U7b.Presets
{
    /// <summary>为凯夫卡 P5练习准备小队和首领，在实体就绪后启动本段时间轴并处理结算反馈。</summary>
    internal abstract class U7bPreset : SimPresetBase
    {
        internal uint DirectorId => _host.ZoneService.ContentDirectorId;
        internal Scene Arena => (Scene)CurrentScene;
        internal override SimScene CreateScene(SimEntityManager entities) => new Scene(_host, entities);

        public override int TerritoryId => 1363;
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 27);
        public override PhaseData Phase => Scene.P5;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override int Level => 100;
        public override string Description =>
            "7.x 客户端需要在本次游戏运行中实际进入过绝妖星，才能解密本体模型和部分读条名称。";

        protected static ComboBoxOption<int> PlayerOption()
            => new ComboBoxOption<int>(nameof(PlayerSlot), "自身职能", 0, new Map<int>
            {
                [0] = "按当前职业",
                [1] = "MT",
                [2] = "ST",
                [3] = "H1",
                [4] = "H2",
                [5] = "D1",
                [6] = "D2",
                [7] = "D3",
                [8] = "D4"
            });

        internal static readonly Vector2 Center = new Vector2(100, 100);
        private static readonly string[] Roles = { "MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4" };
        protected static readonly int[] AllSlots = Enumerable.Range(0, 8).ToArray();
        private int _self;
        private bool _failed;

        [SimOption] public int PlayerSlot { get; set; }

        internal SimActor Boss => Arena.Kefka;
        internal SimActor[] Helpers { get; }
        protected double Origin { get; private set; }
        internal virtual bool Solo => false;
        protected virtual int InitialMainTank => 0;
        protected virtual Vector2 InitialPartyPosition(int slot) => 魔击.Position(slot);
        internal int LocalSlot => Solo ? 0 : _self;
        internal IEnumerable<int> Slots => Solo ? new[] { 0 } : AllSlots;

        protected U7bPreset(int helperCount)
        {
            Helpers = new SimActor[helperCount];
        }

        protected sealed override void BuildTimeline(SimTimeline timeline)
        {
            var player = _host.EntityProvider.GetMyself();
            if (player == null || !player.IsAlive)
                throw new InvalidOperationException("未找到可进入 P5 练习的本机角色。");

            var role = SimScene.RoleOf(player.Job);
            _self = PlayerSlot == 0 ? DefaultSlot(role) : PlayerSlot - 1;
            timeline.At(0, () =>
            {
                if (Solo)
                {
                    CurrentScene.PrepareSoloParty();
                    PrepareActors();
                }
                else
                    Arena.GeneratePartyMembers(_self + 1, PrepareActors);
            }, "准备绝妖星 P5 小队");
        }

        private static int DefaultSlot(JobRole role)
        {
            switch (role)
            {
                case JobRole.Tank:
                    return 0;
                case JobRole.Healer:
                    return 2;
                case JobRole.PhysicalRanged:
                    return 6;
                case JobRole.MagicalRanged:
                    return 7;
                default:
                    return 4;
            }
        }

        private void PrepareActors()
        {
            var ready = SimScene.WhenAllActorsReady(Helpers.Length + 1, () =>
                Scheduler.ScheduleAfter(2, BeginExercise, "凯夫卡与演出实体就绪"));
            Arena.PrepareKefka(ready);
            Arena.SpawnHelpers(Helpers, new Vector3(Center, 0), ready, Scene.BossNameId);
        }

        private void BeginExercise()
        {
            Arena.StartKefkaCombat(InitialMainTank);

            if (!Solo)
            {
                foreach (var slot in AllSlots)
                {
                    Arena.Party[slot].Pos = Spot(InitialPartyPosition(slot), 0.22f).Sample(Random);
                    Arena.Party[slot].Heading = Heading(Center - Arena.Party[slot].Pos);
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
                    VfxManager.ShowLockOn(Arena.Party[LocalSlot].Address, "m0489trg_a0c");
                _host.LogSim($"［绝妖星］{_preset.Name}练习完成。");
            }, "完成练习");
            timeline.At(at + 3, FinishTimeline, "回收绝妖星 P5 模拟实体与场地");
        }

        internal void Move(int slot, Vector2 position, double arrive, double hold, float tolerance = 0.24f, bool urgent = false)
        {
            if (!Solo && slot != _self)
                Arena.Party[slot].MoveForMechanic(Spot(position, tolerance), Origin + arrive, Origin + hold, urgent);
        }

        internal void MoveParty(Vector2 position, double arrive, double hold, float tolerance = 0.24f, bool urgent = false)
        {
            foreach (var slot in Slots)
                Move(slot, position, arrive, hold, tolerance, urgent);
        }

        private static SimPosition Spot(Vector2 center, float radius) => SimPosition.Ellipse(center, radius);
        internal static Vector2 NorthVector(double clockwise) => new Vector2((float)Math.Sin(clockwise), -(float)Math.Cos(clockwise));
        protected static float Heading(Vector2 direction) => (float)Math.Atan2(direction.X, direction.Y);

        internal SimActor Helper(int index, Vector2 position, float heading = 0)
        {
            var helper = Helpers[index];
            helper.ActorSetPos(new Vector3(position, 0), heading);
            return helper;
        }

        internal void CastBoss(ActionId action, float seconds)
            => Boss.Cast(action, target: Boss, castTime: seconds, executeOnFinish: false, omenHeading: Boss.Heading);

        internal void BossEffect(ActionId action, IEnumerable<SimActor> targets = null)
            => Boss.ExecuteActionEffect(action, Boss, hitTargets: targets, packetTargetCapacity: targets == null ? 1 : 8);

        internal void CastAt(int helper, ActionId action, Vector2 position, float heading, float seconds, Vector2? omenPosition = null)
        {
            var actor = Helper(helper, position, heading);
            actor.Cast(action, target: actor, omenPosition: new Vector3(omenPosition ?? position, 0), omenHeading: heading,
                castTime: seconds, executeOnFinish: false);
        }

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
                    var actor = Helper(helper, casterPosition ?? position, heading);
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
                        ? Helpers[helper] : Helper(helper, Center, Boss.Heading);
                    caster.ExecuteActionEffect(action, Arena.Party[target], hitTargets: result.HitActors, packetTargetCapacity: 8);
                    after?.Invoke(result);
                },
                Failed = result => Report(result.DescribeFailure(name, expected, target), result)
            };
        }

        internal void Resolve(IEnumerable<SimMechanic> mechanics)
            => Arena.EntityManager.RunMechanic(new MechanicGroup(mechanics) { Name = "绝妖星 P5" });

        internal void Report(MechanicError error, MechanicResult result = null)
        {
            _failed = true;
            var message = error.Format(LocalSlot, slot => Roles[Solo ? _self : slot]);
            _host.LogWarning(message);
            GameChat.SendEcho(message, playSound: true);
            foreach (var slot in error.Offenders)
            {
                if (Arena.Party[slot].IsActive)
                    VfxManager.ShowLockOn(Arena.Party[slot].Address, "m0489trg_b0c");
            }
            if (result != null)
                result.FailureReported = true;
        }

        protected override void OnStop() => VfxManager.Remove(this);
    }
}
