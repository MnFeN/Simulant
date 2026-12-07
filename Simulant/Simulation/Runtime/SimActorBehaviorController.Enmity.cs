using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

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
            internal BossFacingRules Rules;
            internal bool Engaged, AiFollowing;
            internal double AiResumeAt;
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
                if (mode == EnmityFollowMode.Disabled)
                    state.Target = null;
                else
                    QueueTick(immediate: true);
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

                if (state.Mode != EnmityFollowMode.Disabled)
                    QueueTick(immediate: true);
            }
        }

        /// <summary>按回放规则让首领在 AI 循环里面向一仇；脚本显式设定的跟随模式优先。</summary>
        internal void SetFacingRules(SimActor boss, BossFacingRules rules)
        {
            lock (_gate)
            {
                if (_disposed)
                    return;

                if (rules == null)
                {
                    if (_bossStates.TryGetValue(boss, out var retired))
                    {
                        retired.Rules = null;
                        retired.AiFollowing = false;
                    }
                    return;
                }

                var state = GetBossState(boss);
                state.Rules = rules;
                state.Engaged = false;
                state.AiFollowing = false;
                if (boss.IsActive && boss.Entity.IsTargetable)
                    Engage(state);
            }
        }

        /// <summary>首次可选中即开战，覆盖倒计时开放、交界开放和直接以可选中生成三种入口。</summary>
        internal void NoteBossTargetable(SimActor boss)
        {
            lock (_gate)
                if (_bossStates.TryGetValue(boss, out var state) && state.Rules != null)
                    Engage(state);
        }

        private void Engage(BossState state)
        {
            if (state.Engaged)
                return;

            state.Engaged = true;
            if (state.Rules.FollowOnEngage)
                ResumeAi(state, state.Rules.ResumeDelay);
        }

        /// <summary>首领开始读条或打出技能。AI 循环外的技能结束循环，循环内的技能只在动作期间保持朝向。</summary>
        /// <param name="animationLock">读条时为咏唱秒数，结算时为动画锁秒数。</param>
        internal void NoteBossAction(SimActor boss, uint actionId, bool resolved, float animationLock)
        {
            lock (_gate)
            {
                if (!_bossStates.TryGetValue(boss, out var state) || state.Rules == null || state.Rules.IsAutoAttack(actionId))
                    return;

                if (!state.Rules.ContinuesDuring(actionId))
                    state.AiFollowing = false;
                else if (!resolved)
                    // 读条显示结束到结算包之间仍不转向，结算后再按回放间隔恢复。
                    state.AiResumeAt = Math.Max(state.AiResumeAt,
                        _scheduler.ElapsedSeconds + animationLock + state.Rules.ResumeDelay);
                else if (state.AiFollowing || state.Rules.ResumesAfter(actionId))
                    ResumeAi(state, Math.Max(animationLock, state.Rules.ResumeDelay));
            }
        }

        /// <summary>脚本直接写首领朝向、瞬移或禁选，朝向归脚本所有，直到下一次 AI 动作。</summary>
        internal void NoteScriptFacing(SimActor boss)
        {
            lock (_gate)
                if (_bossStates.TryGetValue(boss, out var state) && state.Rules != null)
                    state.AiFollowing = false;
        }

        /// <summary>脚本按回放位移首领；AI 循环不变，按动作结束重新计算恢复时刻。</summary>
        internal void NoteScriptDisplacement(SimActor boss)
        {
            lock (_gate)
                if (_bossStates.TryGetValue(boss, out var state) && state.Rules != null && state.AiFollowing)
                    ResumeAi(state, state.Rules.ResumeDelay);
        }

        private void ResumeAi(BossState state, double delay)
        {
            state.AiFollowing = true;
            state.AiResumeAt = _scheduler.ElapsedSeconds + delay;
            QueueTick();
        }

        private static EnmityFollowMode EffectiveMode(BossState state, double now)
            => state.Mode != EnmityFollowMode.Disabled ? state.Mode :
                state.AiFollowing && now >= state.AiResumeAt ? EnmityFollowMode.FacingOnly : EnmityFollowMode.Disabled;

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

        private void UpdateBossFollow(SimActor boss, BossState state, double now)
        {
            var mode = EffectiveMode(state, now);
            if (mode == EnmityFollowMode.Disabled || !boss.IsActive)
                return;

            if (boss.MovementLocked || now < state.SuspendedUntil || boss.Entity.HP == 0 ||
                boss.Entity.CastingActionId != 0 || (state.Rules != null && boss.HasPendingAction) ||
                !boss.Entity.IsTargetable || !_movement.CanPursueEnmity(boss))
            {
                _movement.StopEnmityPursuit(boss);
                return;
            }

            var target = state.EnmityOrder.FirstOrDefault(actor => actor.IsActive && actor.Entity.HP > 0);
            if (state.Target != target)
            {
                boss.Entity.SetNetworkTarget(target?.Entity);
                state.Target = target;
            }

            if (target == null)
            {
                _movement.StopEnmityPursuit(boss);
                return;
            }

            var position = boss.Pos;
            var direction = target.Pos - position;
            var distance = direction.Length();
            var stopDistance = boss.Entity.HitboxRadius + BossStopOffset;
            if (mode == EnmityFollowMode.MoveAndFace && distance > stopDistance + SimMovementController.NetworkArrivalTolerance)
            {
                var destination = position + direction * ((distance - stopDistance) / distance);
                // 网络位置回修可能向后，首领面向仍由一仇的实际位置决定。
                _movement.PursueEnmity(boss, destination, BossRunSpeed, (float)Math.Atan2(direction.X, direction.Y));
                return;
            }

            _movement.StopEnmityPursuit(boss);
            FaceDirection(boss, direction, BossRunSpeed);
        }
    }
}
