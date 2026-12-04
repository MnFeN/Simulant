using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Simulation.Runtime.PlayerActions;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimEntityManager
    {
        /// <summary>
        /// <see cref="StatusDelayInfo.HasGap"/> 为 true 时应用此时长，所有带生效间隔的技能均为此固定值。
        /// </summary>
        private const double ActionStatusTargetInterval = 0.133;

        /// <summary>
        /// 保存技能待施加到单个目标的状态，包括来源、状态编号、持续时间和参数。
        /// 关联的效果块用于确定目标顺序，回调用于取得调度节点或在状态生效后继续处理。
        /// </summary>
        private sealed class ActionStatus
        {
            internal SimActor Source;
            internal SimActor Target;
            internal ushort Id;
            internal float Seconds;
            internal ushort Param;
            internal bool BreaksOnDamage;
            internal List<ActionEffect> HitEffects;
            internal Action OnApply;
            internal Action<SimScheduledAction> OnScheduled;
        }

        /// <summary>
        /// 收集一次本机或宠物技能结算中的所有 <see cref="ActionStatus"/>。
        /// 批次关联当前请求和职业规则，供成功结算时按实际技能编号和状态编号查表调度。
        /// </summary>
        private sealed class ActionStatusBatch
        {
            internal readonly ActionRequest Request;
            internal readonly JobActionsBase JobActions;
            internal readonly List<ActionStatus> Statuses = new List<ActionStatus>();

            internal ActionStatusBatch(ActionRequest request, JobActionsBase jobActions)
            {
                Request = request;
                JobActions = jobActions;
            }
        }

        private ActionStatusBatch _actionStatuses;
        private ActionStatusBatch CollectingActionStatuses
            => _actionStatuses != null && _scheduler.IsSchedulerThread ? _actionStatuses : null;

        /// <summary>收集本机或宠物技能的状态效果，结算成功后才安排生效。</summary>
        internal void CollectActionStatuses(ActionRequest request, JobActionsBase jobActions, Action resolve)
        {
            var previous = _actionStatuses;
            _actionStatuses = new ActionStatusBatch(request, jobActions);
            try
            {
                resolve();
            }
            finally
            {
                _actionStatuses = previous;
            }
        }

        /// <summary>状态表保留完整的 16 位参数，结算效果的 Param2 携带其低字节。</summary>
        internal ActionEffect SetActionStatus<TStatusEnum>(SimActor source, SimActor target, TStatusEnum status,
            float seconds, ushort param, ushort effectParam = 0, bool breaksOnDamage = false, bool atSource = false,
            List<ActionEffect> hitEffects = null, Action onApply = null, Action<SimScheduledAction> onScheduled = null)
            where TStatusEnum : struct, Enum
            => SetActionStatus(source, target, Convert.ToUInt16(status), seconds, param, effectParam, breaksOnDamage,
                atSource, hitEffects, onApply, onScheduled);

        internal ActionEffect SetActionStatus(SimActor source, SimActor target, ushort status, float seconds,
            ushort param, ushort effectParam = 0, bool breaksOnDamage = false, bool atSource = false,
            List<ActionEffect> hitEffects = null, Action onApply = null, Action<SimScheduledAction> onScheduled = null)
        {
            var batch = CollectingActionStatuses;
            if (batch == null)
            {
                ApplyStatus(target, status, seconds, param, source, breaksOnDamage: breaksOnDamage);
                onApply?.Invoke();
            }
            else
            {
                batch.Statuses.Add(new ActionStatus
                {
                    Source = source,
                    Target = target,
                    Id = status,
                    Seconds = seconds,
                    Param = param,
                    BreaksOnDamage = breaksOnDamage,
                    HitEffects = hitEffects,
                    OnApply = onApply,
                    OnScheduled = onScheduled
                });
            }
            return PlayerActionRules.CreateStatusEffect(status, param, effectParam, atSource);
        }

        private void ScheduleActionStatuses(ActionRequest request, uint actionId,
            IReadOnlyList<(Character Target, List<ActionEffect> Effects)> hits)
        {
            var batch = CollectingActionStatuses;
            if (batch == null || !ReferenceEquals(batch.Request, request))
                return;

            _actionStatuses = null;
            var resolvedAt = _scheduler.ElapsedSeconds;
            foreach (var group in batch.Statuses.GroupBy(status => status.Id))
            {
                var delay = GeneralActions.TryGetActionStatusDelay(actionId, group.Key, out var generalDelay)
                    ? generalDelay
                    : batch.JobActions?.GetActionStatusDelay(actionId, group.Key) ?? StatusDelayInfo.DefaultInitDelay;
                if (!delay.HasGap)
                {
                    ScheduleStatusesAt(resolvedAt + delay.InitDelay, group);
                    continue;
                }

                var targets = group.GroupBy(status => status.Target.Entity.Identity)
                    .OrderBy(target => target.Min(status => GetActionStatusTargetIndex(status.HitEffects, hits)));
                ScheduleActionStatusTargets(resolvedAt, delay, targets, ScheduleStatusesAt);
            }
        }

        private static void ScheduleActionStatusTargets<TTarget>(double resolvedAt, StatusDelayInfo delay,
            IEnumerable<TTarget> targets, Action<double, TTarget> scheduleAt)
        {
            var applyAt = resolvedAt + delay.InitDelay;
            var interval = delay.HasGap ? ActionStatusTargetInterval : 0;
            foreach (var target in targets)
            {
                scheduleAt(applyAt, target);
                applyAt += interval;
            }
        }

        private void ScheduleStatusesAt(double applyAt, IEnumerable<ActionStatus> statuses)
        {
            // 持续技的待生效节点可单独取消。
            foreach (var group in statuses.GroupBy(status => status.OnScheduled))
            {
                var scheduled = _scheduler.Schedule(applyAt, () => ApplyActionStatuses(group), "施加技能状态");
                group.Key?.Invoke(scheduled);
            }
        }

        private static int GetActionStatusTargetIndex(List<ActionEffect> effects,
            IReadOnlyList<(Character Target, List<ActionEffect> Effects)> hits)
        {
            if (hits != null)
                for (var index = 0; index < hits.Count; index++)
                    if (ReferenceEquals(hits[index].Effects, effects))
                        return index;

            // 单目标结算与没有范围受击块的自身状态使用首个生效时刻。
            return 0;
        }

        private void ApplyActionStatuses(IEnumerable<ActionStatus> statuses)
        {
            lock (_gate)
            {
                if (!_acceptingEntities)
                    return;

                foreach (var status in statuses)
                {
                    if (!status.Source.IsActive || !status.Target.IsActive || status.Target.Entity.HP == 0)
                        continue;

                    ApplyStatus(status.Target, status.Id, status.Seconds, status.Param, status.Source,
                        breaksOnDamage: status.BreaksOnDamage);
                    status.OnApply?.Invoke();
                }
            }
        }
    }
}
