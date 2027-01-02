using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Simulation.Timeline;
using Simulant.Utils;
using System;
using System.Numerics;
using ActionRow = Lumina.Excel.Sheets.Action;

namespace Simulant.Simulation.Runtime
{
    /// <summary>一次施法独有的读条和结算。取消读条时一并撤销尚未执行的效果和回调。</summary>
    public sealed class SimCast
    {
        internal double EndsAt;
        internal SimScheduledAction DisplayCompletion;
        internal SimScheduledAction EffectCompletion;
        internal Vector3? OmenPosition;
        internal float? OmenHeading;
        private Action<ActionResult> _onHit;

        internal SimCast(ActionDef action, SimActor target)
        {
            Action = action;
            Target = target;
        }

        public ActionDef Action { get; }
        public SimActor Target { get; }
        /// <summary>只有实际结算后才有结果。未起读、已取消和仍在读条时均为空。</summary>
        public ActionResult Result { get; private set; }

        /// <summary>在技能实际结算后处理命中名单，包括打空的情况。</summary>
        public SimCast OnHit(Action<ActionResult> onHit)
        {
            SimTimeline.ValidateAction(onHit, nameof(onHit));
            _onHit += onHit;
            return this;
        }

        internal void Complete(ActionResult result)
        {
            Result = result;
            _onHit?.Invoke(result);
        }
    }

    public sealed partial class SimActor
    {
        private readonly object _castGate = new object();
        private volatile SimCast _cast;

        // 模拟读条按技能定义暂停追仇，外部读条按原生状态判断。
        internal bool CastLocksEnmity => _cast?.Action.LockDuringCast ?? Entity.CastingActionId != 0;

        private bool CanStartAction => Manager.CastsEnabled && IsActive;

        /// <summary>
        /// 读条结束后自动结算。省略 target 或传 null 时以自身为主目标，单体技能默认命中自身。
        /// heading 和 omenPosition 同时用于读条与自动结算。指定落点仍保留主目标，冲锋未指定落点时跟随目标至结算。
        /// castHeading 和 castPosition 只覆盖读条包的方向和位置，不改变实体面向或结算取点。
        /// 无主目标时用 <see cref="CastUntargeted"/>。
        /// 通过返回值读取结果或登记命中回调。
        /// </summary>
        public SimCast Cast(ActionDef action, SimActor target = null, float? heading = null,
            Vector3? omenPosition = null, float? omenDelay = null, float? castHeading = null, Vector3? castPosition = null)
            => StartCast(action, target ?? this, omenPosition, heading, true, omenDelay, castHeading, castPosition);

        /// <summary>无主目标读条，到期自动结算。单体技能无人命中，范围技能仍按落点筛选受击者。castHeading 和 castPosition 只覆盖读条。</summary>
        public SimCast CastUntargeted(ActionDef action, Vector3? omenPosition = null, float? heading = null,
            float? omenDelay = null, float? castHeading = null, Vector3? castPosition = null)
            => StartCast(action, null, omenPosition, heading, true, omenDelay, castHeading, castPosition);

        /// <summary>只显示读条，省略 target 或传 null 时以自身为主目标。由独立时间轴节点另行结算。</summary>
        public void BeginCast(ActionDef action, SimActor target = null, float? heading = null,
            Vector3? omenPosition = null, float? omenDelay = null)
            => StartCast(action, target ?? this, omenPosition, heading, false, omenDelay);

        /// <summary>只显示无主目标读条及预兆，由机制另行结算。</summary>
        public void BeginCastUntargeted(ActionDef action, Vector3? omenPosition = null, float? heading = null,
            float? omenDelay = null)
            => StartCast(action, null, omenPosition, heading, false, omenDelay);

        private SimCast StartCast(ActionDef definition, SimActor target, Vector3? omenPosition, float? omenHeading,
            bool automatic, float? omenDelay, float? castHeading = null, Vector3? castPosition = null)
        {
            var state = new SimCast(definition, target)
            {
                OmenPosition = omenPosition,
                OmenHeading = omenHeading
            };
            var actionId = definition.Id;
            var castTime = definition.CastTimeOverride;

            BehaviorController?.ManualAction(this);

            if (castTime.HasValue)
                SimTimeline.ValidateSeconds(castTime.Value, nameof(castTime));

            lock (_castGate)
            {
                if (!CanStartAction || !GameDataService.Instance.GetSheet<ActionRow>().TryGetRow(actionId, out var action))
                    return state;

                var duration = castTime ?? CastDuration(action.Cast100ms);
                var extraCastTime = action.ExtraCastTime100ms / 10f;
                var delayAfterCast = duration > 0 ? 0.3f : 0;
                CancelCast();

                // 取消日志的回调可以停止会话或开始另一条读条。
                if (!CanStartAction || _cast != null)
                    return state;

                if (BossBehaviorController != null && definition.LockDuringCast)
                    _movement.StopEnmityPursuit(this);

                // 读条包和 ACT 263 共用起读时的值，覆盖值不写回自动结算。
                var charge = definition.IsCharge(action);
                var position = castPosition ?? omenPosition ?? (charge && target != null ? target.Pos3D : Entity.Pos3D);
                var heading = castHeading ?? omenHeading ?? (charge
                    ? (float)Pos.HeadingTo(new Vector2(position.X, position.Y))
                    : Entity.Heading);
                Entity.ActorCast((ushort)actionId, ActionType.Action, omenDelay ?? definition.OmenDelay, actionId, duration,
                    target?.Id ?? 0xE0000000u, heading, definition.Interruptible, position);

                var scheduler = Manager.Scheduler;
                state.EndsAt = scheduler.ElapsedSeconds + duration;
                _cast = state;

                void ScheduleEffect()
                {
                    state.EffectCompletion = scheduler.ScheduleAfter(duration + delayAfterCast,
                        () => PlayCastEffect(state), "技能 " + actionId + " 结算演出");
                }

                try
                {
                    // 同时到期时，普通读条先结束，追加读条先播放结算。
                    if (automatic && extraCastTime > 0)
                        ScheduleEffect();
                    state.DisplayCompletion = scheduler.ScheduleAfter(duration + extraCastTime,
                        () => FinishCastDisplay(state, duration), "技能 " + actionId + " 读条显示结束");
                    if (automatic && extraCastTime == 0)
                        ScheduleEffect();

                    if (duration > 0)
                        CombatLog?.Cast(Entity, action, target?.Entity, duration, position, heading);
                }
                catch
                {
                    if (_cast == state)
                        CancelCast(finalizeDisplay: true);

                    throw;
                }
                return state;
            }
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
                if (_cast == null || (interruptibleOnly && !_cast.Action.Interruptible) ||
                    Manager.Scheduler.ElapsedSeconds >= _cast.EndsAt)
                    return false;

                CancelCast();
                return true;
            }
        }

        /// <summary>技能表包含结算前的 0.3 秒间隔；显式传入的网络咏唱时长不再扣除。</summary>
        internal static float CastDuration(ushort cast100ms) => Math.Max(0, cast100ms / 10f - 0.3f);

        private void FinishCastDisplay(SimCast state, float duration)
        {
            lock (_castGate)
            {
                if (_cast != state)
                    return;

                // 正常读完后继续锁住追仇，覆盖独立结算前的空档。取消读条不经过这里。
                if (duration > 0 && state.Action.LockDuringCast)
                    BossBehaviorController?.SuspendBoss(this, 0.4);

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

        private void PlayCastEffect(SimCast state)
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
                if (currentActionId != 0 && currentActionId != state.Action.Id)
                    return;

                var target = state.Target;
                if (target != null && target != this && (!target.IsActive || !target.Entity.IsTargetable || target.Entity.Hp == 0))
                    return;

                state.Complete(ResolveAction(state.Action, target, state.OmenPosition, state.OmenHeading));
            }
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
                CombatLog?.Cancel(Entity, state.Action.Id);
        }

        private void FinalizeCastDisplay(SimCast state)
        {
            if (Entity.IsAlive)
                Entity.FinalizeCast(state.Action.Id);
        }
    }
}
