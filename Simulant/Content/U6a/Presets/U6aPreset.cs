using Simulant.Content.U6a.Abilities;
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
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6a.Presets
{
    internal enum TrinityOrder
    {
        MeleeRangedHealers,
        HealersMeleeRanged,
        MeleeRanged
    }

    /// <summary>为龙威骑神练习准备小队和首领，在实体就绪后启动本段时间轴并处理结算反馈。</summary>
    internal abstract class U6aPreset : SimPresetBase
    {
        internal Scene Arena => (Scene)CurrentScene;
        internal override SimScene CreateScene(SimEntityManager entities) => new Scene(_host, entities);

        public override int TerritoryId => 968;
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 27);
        public override PhaseData Phase => Scene.P7;
        public override int Level => 90;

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

        protected static ComboBoxOption<TrinityOrder> BaitOrderOption()
            => new ComboBoxOption<TrinityOrder>(nameof(BaitOrder), "三剑一体接刀顺序",
                TrinityOrder.MeleeRangedHealers, new Map<TrinityOrder>
                {
                    [TrinityOrder.MeleeRangedHealers] = "轮流：D12 - D34 - H12",
                    [TrinityOrder.HealersMeleeRanged] = "轮流：H12 - D12 - D34",
                    [TrinityOrder.MeleeRanged] = "轮流：D12 - D34"
                });

        internal static readonly Vector2 Center = new Vector2(100, 100);
        private static readonly Vector2 North = new Vector2(0, -1);
        private static readonly string[] Roles = { "MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4" };
        internal static readonly int[] Slots = Enumerable.Range(0, 8).ToArray();
        protected readonly 三剑一体 Trinity;
        internal int PlayerIndex { get; private set; }

        [SimOption] public int PlayerSlot { get; set; }
        [SimOption] public TrinityOrder BaitOrder { get; set; }

        internal SimActor Boss => Arena.Thordan;
        internal SimActor[] Helpers { get; }
        protected double Origin { get; private set; }
        protected virtual Vector2 InitialBossPosition => Center;
        protected virtual bool InitialBossTargetable => true;

        protected U6aPreset(int helperCount)
        {
            Trinity = new 三剑一体(this);
            Helpers = new SimActor[helperCount];
        }

        protected sealed override void BuildTimeline(SimTimeline timeline)
        {
            var me = _host.EntityProvider.GetMyself();
            if (me == null || !me.IsAlive)
                throw new InvalidOperationException("未找到可参与绝龙诗 P7 练习的本机角色。");

            var jobRole = SimScene.RoleOf(me.Job);
            PlayerIndex = PlayerSlot != 0 ? PlayerSlot - 1 : DefaultSlot(jobRole);
            timeline.At(0, () => Arena.GeneratePartyMembers(PlayerIndex + 1, PrepareEnemies), "准备绝龙诗 P7 小队");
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

        private void PrepareEnemies()
        {
            var ready = SimScene.WhenAllActorsReady(Helpers.Length + 1, () =>
                Scheduler.ScheduleAfter(2, Begin, "龙威骑神与演出实体就绪"));
            var heading = InitialBossPosition == Center ? π : InitialBossPosition.HeadingTo(Center);
            Arena.PrepareThordan(InitialBossPosition, (float)heading, InitialBossTargetable, ready);
            Arena.SpawnHelpers(Helpers, new Vector3(Center, 0), ready, Scene.BossName);
        }

        private void Begin()
        {
            Arena.StartThordanCombat();
            for (var slot = 0; slot < Arena.Party.Count; slot++)
            {
                Arena.Party[slot].Pos = SimPosition.Ellipse(三剑一体.Position(North, slot, -1), 0.3f).Sample(Random);
                Arena.Party[slot].Heading = (float)Arena.Party[slot].Pos.HeadingTo(Center);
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
                VfxManager.ShowLockOn(Arena.Party[PlayerIndex].Address, "m0489trg_a0c");
                _host.LogSim($"［绝龙诗］{_preset.Name}练习完成。");
            }, "完成练习");
            timeline.At(at + 3, FinishTimeline, "回收绝龙诗 P7 模拟实体");
        }

        internal Vector2 MainTankDirection
        {
            get
            {
                var center = Boss.Pos;
                var tank = Arena.EntityManager.GetPartyEnmityOrder(Boss).FirstOrDefault();
                var direction = (tank?.Pos ?? center) - center;
                return direction.LengthSquared() < 0.01f ? UnitVector(Boss.Heading) : Vector2.Normalize(direction);
            }
        }
        internal static Vector2 Relative(Vector2 front, float right, float forward)
            => Center + front.RotateDir(-1, 4) * right + front * forward;

        /// <summary>以首领正面为相对北，依次取左前、右前、后方三剑的单位方向。</summary>
        protected static Vector2[] P7SwordDirections(Vector2 front)
        {
            var rotation = North.RelAngleTo(front);
            Vector2 Direction(int dirN3) => PolarDirN3(1, dirN3).Rotate(rotation);
            return new[] { Direction(0), Direction(2), Direction(1) };
        }

        /// <summary>取得地火和塔共用的八米落点。</summary>
        protected static Vector2 SwordCenter(Vector2 direction) => Center + 8 * direction;

        internal void Move(int slot, Vector2 position, double arrive, double hold, float tolerance = 0.22f, bool urgent = false)
        {
            if (slot != PlayerIndex)
                Arena.Party[slot].MoveForMechanic(SimPosition.Ellipse(position, tolerance), Origin + arrive, Origin + hold, urgent);
        }

        internal void CastBoss(ActionId action, float duration, Vector2 front)
            => Boss.Cast(action, target: Boss, castTime: duration, omenHeading: (float)front.Heading(), executeOnFinish: false);

        internal SimActor Helper(int index, Vector2 position, float heading = 0)
        {
            var actor = Helpers[index];
            actor.ActorSetPos(new Vector3(position, 0), heading);
            return actor;
        }

        internal void CastAt(int helper, ActionId action, Vector2 point, float heading, float seconds)
        {
            var actor = Helper(helper, point, heading);
            actor.Cast(action, target: actor, omenPosition: new Vector3(point, 0), omenHeading: heading,
                castTime: seconds, executeOnFinish: false);
        }

        internal void PointEffect(int helper, ActionId action, Vector2 point, IEnumerable<SimActor> actors, float heading = 0)
        {
            var source = Helper(helper, point, heading);
            source.ExecuteActionEffect(action, source, heading, actors, 8);
        }

        internal void BossEffect(ActionId action, Vector2? castDirection = null)
            => Boss.ExecuteActionEffect(action, Boss, castDirection.HasValue ? (float)castDirection.Value.Heading() : (float?)null);

        internal AreaMechanic Avoid(string name, ActionArea area, Vector2 center, Action<MechanicResult> visual)
            => new AreaMechanic(name, area, center)
            {
                MaxPlayers = 0,
                Visual = visual,
                Failed = result => Report(result.DescribeFailure(name, Array.Empty<int>()).WithAttribution(
                    result.Participants.Select(member => member.Slot)), result)
            };

        internal void Resolve(IEnumerable<SimMechanic> group)
            => Arena.EntityManager.RunMechanic(new MechanicGroup(group) { Name = "绝龙诗 P7" });

        internal void Report(MechanicError error, MechanicResult result = null)
        {
            var message = error.Format(PlayerIndex, slot => Roles[slot]);
            _host.LogWarning(message);
            GameChat.SendEcho(message, playSound: true);
            foreach (var offender in error.Offenders)
                if (Arena.Party[offender].IsActive)
                    VfxManager.ShowLockOn(Arena.Party[offender].Address, "m0489trg_b0c");
            if (result != null)
                result.FailureReported = true;
        }
    }
}
