using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Simulation.Runtime
{
    public enum EnmityFollowMode
    {
        Disabled,
        FacingOnly,
        MoveAndFace
    }

    internal sealed partial class SimActorBehaviorController
    {
        private sealed class BossState
        {
            internal EnmityFollowMode Mode;
            internal SimActor[] EnmityOrder = Array.Empty<SimActor>();
            internal SimActor Target;
            internal double SuspendedUntil;
        }

        private const byte BossRunSpeed = 90;
        private const float BossStopOffset = 2.5f;
        private readonly Dictionary<SimActor, BossState> _bossStates = new Dictionary<SimActor, BossState>();

        private BossState GetBossState(SimActor boss)
        {
            if (!_bossStates.TryGetValue(boss, out var state))
            {
                state = new BossState();
                _bossStates.Add(boss, state);
            }

            return state;
        }

        internal EnmityFollowMode GetEnmityFollowMode(SimActor boss)
        {
            lock (_gate)
                return _bossStates.TryGetValue(boss, out var state) ? state.Mode : EnmityFollowMode.Disabled;
        }

        internal void SetEnmityFollowMode(SimActor boss, EnmityFollowMode mode)
        {
            if (!Enum.IsDefined(typeof(EnmityFollowMode), mode))
                throw new ArgumentOutOfRangeException(nameof(mode));

            lock (_gate)
            {
                if (_disposed)
                    return;

                var state = GetBossState(boss);
                if (state.Mode == mode)
                    return;

                if (mode != EnmityFollowMode.MoveAndFace)
                    _movement.StopEnmityPursuit(boss);

                state.Mode = mode;
                if (mode != EnmityFollowMode.Disabled)
                    QueueTick(immediate: true);
            }
        }

        internal void StopEnmityFollow()
        {
            lock (_gate)
            {
                foreach (var boss in _bossStates.Keys)
                    _movement.StopEnmityPursuit(boss);
                _bossStates.Clear();
            }
        }

        internal void SetBossEnmity(SimActor boss, SimActor[] enmityOrder)
        {
            lock (_gate)
            {
                if (_disposed)
                    return;

                var state = GetBossState(boss);
                state.EnmityOrder = enmityOrder;
                // 挑衅、退避的日志发出前，触发器就应能读到新一仇。
                UpdateBossTarget(boss, state);
                QueueTick(immediate: state.Mode != EnmityFollowMode.Disabled);
            }
        }

        internal void RemoveBoss(SimActor boss)
        {
            lock (_gate)
                _bossStates.Remove(boss);
        }

        internal void SuspendBoss(SimActor boss, double seconds)
        {
            lock (_gate)
                if (_bossStates.TryGetValue(boss, out var state))
                    state.SuspendedUntil = Math.Max(state.SuspendedUntil, _scheduler.ElapsedSeconds + seconds);
        }

        private static void UpdateBossTarget(SimActor boss, BossState state)
        {
            var target = state.EnmityOrder.FirstOrDefault(actor => actor.IsActive && actor.Entity.Hp > 0);
            if (state.Target != target)
            {
                boss.Entity.SetNetworkTarget(target?.Entity);
                state.Target = target;
            }
        }

        private void UpdateBossFollow(SimActor boss, BossState state, double now)
        {
            if (!boss.IsActive)
                return;

            // 一仇死亡或复活也会改变当前目标。跟随模式和读条只限制追击与转向。
            UpdateBossTarget(boss, state);
            if (state.Mode == EnmityFollowMode.Disabled)
                return;

            var target = state.Target;
            if (target == null || boss.MovementLocked || now < state.SuspendedUntil || boss.Entity.Hp == 0 ||
                boss.Entity.CastingActionId != 0 || !boss.Entity.IsTargetable || !_movement.CanPursueEnmity(boss))
            {
                _movement.StopEnmityPursuit(boss);
                return;
            }

            var position = boss.Pos;
            var direction = target.Pos - position;
            var distance = direction.Length();
            var stopDistance = boss.Entity.HitboxRadius + BossStopOffset;
            if (state.Mode == EnmityFollowMode.MoveAndFace && distance > stopDistance + SimMovementController.NetworkArrivalTolerance)
            {
                var destination = position + direction * ((distance - stopDistance) / distance);
                // 网络位置回修可能向后，首领面向仍由一仇的实际位置决定。
                _movement.PursueEnmity(boss, destination, BossRunSpeed, (float)direction.Heading());
                return;
            }

            _movement.StopEnmityPursuit(boss);
            FaceDirection(boss, direction, BossRunSpeed);
        }
    }
}
