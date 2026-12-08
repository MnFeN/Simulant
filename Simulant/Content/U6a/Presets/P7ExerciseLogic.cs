using Simulant.Core;
using Simulant.Core.Entity;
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

namespace Simulant.Content.U6a.Presets
{
    internal abstract partial class P7ExerciseLogic : SimLogicBase
    {
        protected static readonly Vector2 Center = new Vector2(100, 100);
        private static readonly Vector2 North = new Vector2(0, -1);
        private static readonly string[] Roles = { "MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4" };
        protected static readonly int[] Slots = Enumerable.Range(0, 8).ToArray();
        private const uint BossName = 11319;
        protected const uint BossMaxHp = 12_178_508;
        private int _self;

        [SimOption] public int PlayerSlot { get; set; }
        [SimOption] public TrinityOrder BaitOrder { get; set; }

        protected SimActor Boss { get; private set; }
        protected SimActor[] Helpers { get; }
        protected double Origin { get; private set; }
        protected virtual Vector2 InitialBossPosition => Center;
        protected virtual bool InitialBossTargetable => true;

        protected P7ExerciseLogic(PluginHost host, SimPresetBase preset, int helperCount) : base(host, preset)
        {
            Helpers = new SimActor[helperCount];
        }

        protected sealed override void BuildTimeline(SimTimeline timeline)
        {
            var me = _host.EntityProvider.GetMyself();
            if (me == null || !me.IsAlive)
                throw new InvalidOperationException("未找到可参与绝龙诗 P7 练习的本机角色。");

            var jobRole = JobsByRole.FirstOrDefault(entry => entry.Value.Contains(me.Job)).Key;
            _self = PlayerSlot != 0 ? PlayerSlot - 1 : DefaultSlot(jobRole);
            timeline.At(0, () => GeneratePartyMembers(_self + 1, PrepareEnemies), "准备绝龙诗 P7 小队");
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
            var ready = WhenAllActorsReady(Helpers.Length + 1, () =>
                Scheduler.ScheduleAfter(2, Begin, "龙威骑神与演出实体就绪"));
            EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 12616,
                BNpcNameId = BossName,
                Level = 90,
                MaxHealthPoints = BossMaxHp,
                Pos = new Vector3(InitialBossPosition, 0),
                Heading = Heading(InitialBossPosition == Center ? North : Center - InitialBossPosition),
                Targetable = InitialBossTargetable
            }, actor =>
            {
                Boss = actor;
                Boss.FollowTopEnmity = EnmityFollowMode.FacingOnly;
                ready();
            });
            SpawnHelpers(Helpers, new Vector3(Center, 0), ready, BossName);
        }

        private void Begin()
        {
            EntityManager.SetPartyEnmity(Boss, 100, 92, 3, 3, 5, 5, 4, 4);
            EntityManager.SetCombatTarget(Boss);
            for (var slot = 0; slot < Party.Count; slot++)
            {
                Party[slot].Pos = SimPosition.Ellipse(TrinityPoint(North, slot, -1), 0.3f).Sample(Random);
                Party[slot].Heading = Heading(Center - Party[slot].Pos);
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
                VfxManager.ShowLockOn(Party[_self].Address, "m0489trg_a0c");
                _host.LogSim($"［绝龙诗］{_preset.Name}练习完成。");
            }, "完成练习");
            timeline.At(at + 3, FinishTimeline, "回收绝龙诗 P7 模拟实体");
        }

        protected Vector2 MainTankDirection
        {
            get
            {
                var center = Boss.Pos;
                var tank = EntityManager.GetPartyEnmityOrder(Boss).FirstOrDefault();
                var direction = (tank?.Pos ?? center) - center;
                return direction.LengthSquared() < 0.01f ? Direction(Boss.Heading) : Vector2.Normalize(direction);
            }
        }
        private static Vector2 Direction(double angle) => new Vector2((float)Math.Sin(angle), (float)Math.Cos(angle));
        private static float Heading(Vector2 direction) => (float)Math.Atan2(direction.X, direction.Y);
        private static Vector2 Relative(Vector2 front, float right, float forward)
            => Center + new Vector2(-front.Y, front.X) * right + front * forward;

        protected void Move(int slot, Vector2 position, double arrive, double hold, float tolerance = 0.22f, bool urgent = false)
        {
            if (slot != _self)
                Party[slot].MoveForMechanic(SimPosition.Ellipse(position, tolerance), Origin + arrive, Origin + hold, urgent);
        }

        private bool Ice() => Random.Next(2) == 0;

        protected void CastBoss(ActionId action, float duration, Vector2 front)
            => Boss.Cast(action, target: Boss, castTime: duration, omenHeading: Heading(front), executeOnFinish: false);

        private void InOut(SimTimeline timeline, double at, double hit, bool ice, Vector2 front, string name)
        {
            var action = ice ? ActionId.阿斯卡隆之冰 : ActionId.阿斯卡隆之焰;
            var heading = Heading(front);
            timeline.At(at, () => Boss.SetStatus(StatusId.冰火武器特效, 0, ice ? (ushort)0x12B : (ushort)0x12A, Boss),
                "龙威骑神武器亮起冰火特效");
            timeline.At(hit - 0.04, () => Boss.RemoveStatus(StatusId.冰火武器特效), "移除武器冰火特效");
            timeline.At(hit, () => Resolve(new[]
            {
                Avoid(name + (ice ? "／阿斯卡隆之冰（月环）" : "／阿斯卡隆之焰（钢铁）"),
                    ActionArea.FromAction(action, innerRadius: ice ? 8 : (float?)null), Center,
                    result => PointEffect(3, action, Center, result.HitActors, heading))
            }), "钢铁或月环结算");
        }

        private SimActor Helper(int index, Vector2 position, float heading = 0)
        {
            var actor = Helpers[index];
            actor.ActorSetPos(new Vector3(position, 0), heading);
            return actor;
        }

        protected void CastAt(int helper, ActionId action, Vector2 point, float heading, float seconds)
        {
            var actor = Helper(helper, point, heading);
            actor.Cast(action, target: actor, omenPosition: new Vector3(point, 0), omenHeading: heading,
                castTime: seconds, executeOnFinish: false);
        }

        protected void PointEffect(int helper, ActionId action, Vector2 point, IEnumerable<SimActor> actors, float heading = 0)
        {
            var source = Helper(helper, point, heading);
            source.ExecuteActionEffect(action, source, heading, actors, 8);
        }

        protected void BossEffect(ActionId action, Vector2? castDirection = null)
            => Boss.ExecuteActionEffect(action, Boss, castDirection.HasValue ? Heading(castDirection.Value) : (float?)null);

        private AreaMechanic Avoid(string name, ActionArea area, Vector2 center, Action<MechanicResult> visual)
            => new AreaMechanic(name, area, center)
            {
                MaxPlayers = 0,
                Visual = visual,
                Failed = result => Report(result.DescribeFailure(name, Array.Empty<int>()).WithAttribution(
                    result.Participants.Select(member => member.Slot)), result)
            };

        private void Resolve(IEnumerable<SimMechanic> group)
            => EntityManager.RunMechanic(new MechanicGroup(group) { Name = "绝龙诗 P7" });

        private void Report(MechanicError error, MechanicResult result = null)
        {
            var message = error.Format(_self, slot => Roles[slot]);
            _host.LogWarning(message);
            GameChat.SendEcho(message, playSound: true);
            foreach (var offender in error.Offenders)
                if (Party[offender].IsActive)
                    VfxManager.ShowLockOn(Party[offender].Address, "m0489trg_b0c");
            if (result != null)
                result.FailureReported = true;
        }
    }
}
