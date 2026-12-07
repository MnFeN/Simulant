using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;
using ActionRow = Lumina.Excel.Sheets.Action;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimActor
    {
        private sealed class CastState
        {
            public uint ActionId;
            public double EndsAt;
            public bool Interruptible;
            public SimScheduledAction DisplayCompletion;
            public SimScheduledAction EffectCompletion;
            public SimActor Target;
            public Vector3? OmenPosition;
            public float? OmenHeading;
        }

        private readonly object _castGate = new object();
        private CastState _cast;
        private bool CanStartAction => Manager.CastsEnabled && IsActive;

        /// <summary>模拟实体咏唱的入口（技能枚举泛型）。让非本机的网络战斗角色读条并播放技能演出。</summary>
        /// <param name="omenDelay">预兆显示的延迟秒数，默认立即显示。是否有预兆由技能表决定。</param>
        /// <param name="omenPosition">可选的预兆落点（ACT 坐标），用于同帧移动包尚未更新实体的情况。</param>
        /// <param name="omenHeading">可选的预兆朝向，默认使用开始读条时的实体朝向。</param>
        /// <param name="castTime">可选的实际咏唱秒数，未指定时使用技能表时长减 0.3 秒。</param>
        /// <param name="effectDelay">读条结束至结算演出的秒数；默认 0.3 秒，瞬发默认 0。</param>
        /// <param name="executeOnFinish">是否自动播放结算；由机制判定节点显式执行时设为 false。</param>
        /// <param name="packetTargetCapacity">自动结算时用于生成日志的实战结算包目标容量。</param>
        /// <param name="interruptible">是否显示可打断的读条，并允许插言和伤头取消结算。</param>
        /// <param name="damageTargets">自动结算成功后提交的伤害目标。无伤害演出留空。</param>
        public void Cast<TActionEnum>(TActionEnum actionId, float omenDelay = 0, SimActor target = null,
            Vector3? omenPosition = null, float? omenHeading = null, float? castTime = null, float? effectDelay = null,
            bool executeOnFinish = true, int? packetTargetCapacity = null, bool interruptible = false,
            IEnumerable<SimActor> damageTargets = null)
            where TActionEnum : struct, Enum
            => Cast(Convert.ToUInt32(actionId), omenDelay, target, omenPosition, omenHeading, castTime, effectDelay,
                executeOnFinish, packetTargetCapacity, interruptible, damageTargets);

        /// <summary>模拟实体咏唱的入口。让非本机的网络战斗角色读条并播放技能演出。</summary>
        /// <param name="omenDelay">预兆显示的延迟秒数，默认立即显示。是否有预兆由技能表决定。</param>
        /// <param name="omenPosition">可选的预兆落点（ACT 坐标），用于同帧移动包尚未更新实体的情况。</param>
        /// <param name="omenHeading">可选的预兆朝向，默认使用开始读条时的实体朝向。</param>
        /// <param name="castTime">可选的实际咏唱秒数，未指定时使用技能表时长减 0.3 秒。</param>
        /// <param name="effectDelay">读条结束至结算演出的秒数；默认 0.3 秒，瞬发默认 0。</param>
        /// <param name="executeOnFinish">是否自动播放结算；由机制判定节点显式执行时设为 false。</param>
        /// <param name="packetTargetCapacity">自动结算时用于生成日志的实战结算包目标容量。</param>
        /// <param name="interruptible">是否显示可打断的读条，并允许插言和伤头取消结算。</param>
        /// <param name="damageTargets">自动结算成功后提交的伤害目标。无伤害演出留空。</param>

        // todo：支持更准确的参数
        public void Cast(uint actionId, float omenDelay = 0, SimActor target = null,
            Vector3? omenPosition = null, float? omenHeading = null, float? castTime = null, float? effectDelay = null,
            bool executeOnFinish = true, int? packetTargetCapacity = null, bool interruptible = false,
            IEnumerable<SimActor> damageTargets = null)
        {
            BehaviorController?.ManualAction(this);
            if (BossBehaviorController != null)
                _movement.StopEnmityPursuit(this);

            if (castTime.HasValue)
                SimTimeline.ValidateSeconds(castTime.Value, nameof(castTime));

            float duration;
            lock (_castGate)
            {
                if (!CanStartAction || !GameDataService.Instance.GetSheet<ActionRow>().TryGetRow(actionId, out var action))
                    return;

                duration = castTime ?? CastDuration(action.Cast100ms);
                var extraCastTime = action.ExtraCastTime100ms / 10f;
                var delayAfterCast = effectDelay ?? (duration > 0 ? 0.3f : 0);
                SimTimeline.ValidateSeconds(delayAfterCast, nameof(effectDelay));
                CancelCast();

                // 取消日志的回调可以停止会话或开始另一条读条。
                if (!CanStartAction || _cast != null)
                    return;

                var targetPos = omenPosition ?? Entity.Pos3D;
                var castHeading = omenHeading ?? Entity.Heading;
                Entity.ActorCast((ushort)actionId, ActionType.Action, omenDelay, actionId, duration,
                    target?.Id ?? 0xE0000000u, castHeading, interruptible, targetPos);

                var scheduler = Manager.Scheduler;
                var state = new CastState
                {
                    ActionId = actionId,
                    Interruptible = interruptible,
                    EndsAt = scheduler.ElapsedSeconds + duration,
                    Target = target,
                    OmenPosition = omenPosition,
                    OmenHeading = omenHeading
                };
                _cast = state;

                void ScheduleEffect()
                {
                    state.EffectCompletion = scheduler.ScheduleAfter(duration + delayAfterCast,
                        () => PlayCastEffect(state, action, packetTargetCapacity, damageTargets), "技能 " + actionId + " 结算演出");
                }

                try
                {
                    // 同时到期时，普通读条先结束，追加读条先播放结算。
                    if (executeOnFinish && extraCastTime > 0)
                        ScheduleEffect();
                    state.DisplayCompletion = scheduler.ScheduleAfter(duration + extraCastTime,
                        () => FinishCastDisplay(state), "技能 " + actionId + " 读条显示结束");
                    if (executeOnFinish && extraCastTime == 0)
                        ScheduleEffect();

                    if (duration > 0)
                        CombatLog?.Cast(Entity, action, target?.Entity, duration, omenPosition, omenHeading);
                }
                catch
                {
                    if (_cast == state)
                        CancelCast(finalizeDisplay: true);

                    throw;
                }
            }

            // 调度线程上首领跟随会读取读条状态，通知放在读条锁外。
            BossBehaviorController?.NoteBossAction(this, actionId, resolved: false, duration);
        }

        public void Execute<TActionEnum>(TActionEnum actionId, IEnumerable<SimActor> hitTargets = null,
            int? packetTargetCapacity = null)
            where TActionEnum : struct, Enum
            => Execute(Convert.ToUInt32(actionId), hitTargets, packetTargetCapacity);

        public void Execute(uint actionId, IEnumerable<SimActor> hitTargets = null, int? packetTargetCapacity = null)
        {
            BehaviorController?.ManualAction(this);
            ExecuteAction(actionId, hitTargets: hitTargets, packetTargetCapacity: packetTargetCapacity);
        }

        internal void ExecuteAction<TActionEnum>(TActionEnum actionId, SimActor target = null,
            IEnumerable<SimActor> hitTargets = null, int? packetTargetCapacity = null)
            where TActionEnum : struct, Enum
            => ExecuteAction(Convert.ToUInt32(actionId), target, hitTargets, packetTargetCapacity);

        internal void ExecuteAction(uint actionId, SimActor target = null, IEnumerable<SimActor> hitTargets = null,
            int? packetTargetCapacity = null)
        {
            lock (_castGate)
            {
                if (!CanStartAction || !GameDataService.Instance.GetSheet<ActionRow>().TryGetRow(actionId, out var action))
                    return;

                CancelCast();
                if (!CanStartAction || _cast != null)
                    return;

                if (!ExecuteCore(action, target, hitTargets: hitTargets, packetTargetCapacity: packetTargetCapacity))
                    return;
            }

            BossBehaviorController?.NoteBossAction(this, actionId, resolved: true, 0);
            if (hitTargets != null)
                Manager.ResolveDamageHits(hitTargets);
        }

        internal bool HasPendingAction
        {
            get
            {
                lock (_castGate)
                    return _cast != null;
            }
        }

        internal double RemainingCastTime
        {
            get
            {
                lock (_castGate)
                    return _cast == null ? 0 : Math.Max(0, _cast.EndsAt - Manager.Scheduler.ElapsedSeconds);
            }
        }

        /// <summary>自动战斗取消自己发起的带目标读条。</summary>
        internal void StopTargetedCast()
        {
            lock (_castGate)
                if (_cast?.Target != null && Manager.Scheduler.ElapsedSeconds < _cast.EndsAt)
                    CancelCast();
        }

        /// <summary>取消本角色当前的模拟读条及待播放的结算。</summary>
        public void StopCasting()
        {
            lock (_castGate)
                CancelCast();
        }

        internal bool StopActiveCast(bool interruptibleOnly = false)
        {
            lock (_castGate)
            {
                if (_cast == null || (interruptibleOnly && !_cast.Interruptible) ||
                    Manager.Scheduler.ElapsedSeconds >= _cast.EndsAt)
                    return false;

                CancelCast();
                return true;
            }
        }

        /// <summary>技能表包含结算前的 0.3 秒间隔；显式传入的网络咏唱时长不再扣除。</summary>
        internal static float CastDuration(ushort cast100ms) => Math.Max(0, cast100ms / 10f - 0.3f);

        private void FinishCastDisplay(CastState state)
        {
            lock (_castGate)
            {
                if (_cast != state)
                    return;

                state.DisplayCompletion = null;
                if (state.EffectCompletion == null)
                    _cast = null;

                try
                {
                    FinalizeCastDisplay(state);
                }
                catch
                {
                    if (_cast == state)
                    {
                        _cast = null;
                        state.EffectCompletion.Cancel();
                    }
                    throw;
                }
            }
        }

        private void PlayCastEffect(CastState state, ActionRow action, int? packetTargetCapacity, IEnumerable<SimActor> damageTargets)
        {
            lock (_castGate)
            {
                if (_cast != state)
                    return;

                state.EffectCompletion = null;
                if (state.DisplayCompletion == null)
                    _cast = null;

                if (!CanStartAction)
                    return;

                var currentActionId = Entity.CastingActionId;
                if (currentActionId != 0 && currentActionId != state.ActionId)
                    return;
                if (!ExecuteCore(action, state.Target, state.OmenPosition, state.OmenHeading, damageTargets, packetTargetCapacity))
                    return;
            }

            BossBehaviorController?.NoteBossAction(this, state.ActionId, resolved: true, 0);
            if (damageTargets != null)
                Manager.ResolveDamageHits(damageTargets);
        }

        private bool ExecuteCore(ActionRow action, SimActor target, Vector3? effectOrigin = null, float? effectHeading = null,
            IEnumerable<SimActor> hitTargets = null, int? packetTargetCapacity = null)
        {
            if (target != null)
            {
                if (!target.IsActive || !target.Entity.IsTargetable || target.Entity.HP == 0)
                    return false;

                Entity.ExecuteActionEffect(action.RowId, target.Entity);
                CombatLog?.Ability(Entity, action.RowId, target.Entity, effectOrigin, effectHeading, 0, hitTargets,
                    packetTargetCapacity);
                return true;
            }

            var timeline = unchecked((int)action.AnimationEnd.RowId);
            if (timeline >= 0)
            {
                Entity.ResetBaseTimeline();
                Entity.PlayBlendTimeline((ushort)timeline);
            }
            CombatLog?.Ability(Entity, action.RowId, null, effectOrigin, effectHeading, 0, hitTargets, packetTargetCapacity);
            return true;
        }

        private void CancelCast(bool finalizeDisplay = false)
        {
            var state = _cast;
            if (state == null)
                return;

            _cast = null;
            var interrupted = CanStartAction && Manager.Scheduler.ElapsedSeconds < state.EndsAt;
            state.EffectCompletion?.Cancel();
            state.DisplayCompletion?.Cancel();
            if (finalizeDisplay || state.DisplayCompletion != null)
                FinalizeCastDisplay(state);
            if (interrupted)
                CombatLog?.Cancel(Entity, state.ActionId);
        }

        private void FinalizeCastDisplay(CastState state)
        {
            if (Entity.IsAlive)
                Entity.FinalizeCast(state.ActionId);
        }
    }
}
