using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game.Data;
using Simulant.Simulation.Runtime.PlayerActions;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimEntityManager
    {
        // 缺少可用命中轨时沿用逐目标状态的旧间隔。
        private const double DefaultStatusTargetInterval = 4.0 / 30;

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
            IReadOnlyList<(Character Target, List<ActionEffect> Effects)> hits, double? playerJudgementAt = null,
            int casterModelId = 0)
        {
            var batch = CollectingActionStatuses;
            if (batch == null || !ReferenceEquals(batch.Request, request))
                return;

            _actionStatuses = null;
            var resolvedAt = playerJudgementAt ?? _scheduler.ElapsedSeconds;
            foreach (var status in batch.Statuses)
            {
                var delay = GeneralActions.TryGetActionStatusDelay(actionId, status.Id, out var configuredDelay) ||
                    TryGetTankLimitBreakStatusDelay(actionId, status.Id, out configuredDelay)
                    ? configuredDelay
                    : batch.JobActions?.GetActionStatusDelay(actionId, status.Id) ?? default(StatusDelayInfo);
                var (initDelay, targetInterval) = ResolveStatusTiming(actionId, delay, casterModelId);
                // 按原始包内槽位计算。单目标旧入口使用首槽。
                var targetIndex = Math.Max(0, FindActionStatusTargetIndex(status.HitEffects, hits));
                var applyAt = resolvedAt + initDelay + targetIndex * targetInterval;
                if (playerJudgementAt.HasValue && applyAt == resolvedAt && status.OnScheduled == null)
                {
                    ApplyActionStatus(status);
                    continue;
                }

                var scheduled = _scheduler.Schedule(applyAt, () => ApplyActionStatus(status), "施加技能状态");
                status.OnScheduled?.Invoke(scheduled);
            }
        }

        internal (double InitDelay, double TargetInterval) ResolveStatusTiming(uint actionId, StatusDelayInfo delay, int casterModelId = 0)
        {
            var timing = delay.InitDelay == null || delay.HasGap
                ? GameDataService.Instance.GetActionEffectTiming(actionId, casterModelId) : null;
            var initDelay = delay.InitDelay ?? timing?.FirstTargetDelay ?? StatusDelayInfo.DefaultInitDelay;
            var targetInterval = delay.HasGap ? timing?.TargetInterval ?? DefaultStatusTargetInterval : 0;
            return (initDelay, targetInterval);
        }

        private static int FindActionStatusTargetIndex(List<ActionEffect> effects,
            IReadOnlyList<(Character Target, List<ActionEffect> Effects)> hits)
        {
            if (hits != null)
                for (var index = 0; index < hits.Count; index++)
                    if (ReferenceEquals(hits[index].Effects, effects))
                        return index;

            return -1;
        }

        private void ApplyActionStatus(ActionStatus status)
        {
            lock (_gate)
            {
                if (!_acceptingEntities || !status.Source.IsActive || !status.Target.IsActive || status.Target.Entity.HP == 0)
                    return;

                ApplyStatus(status.Target, status.Id, status.Seconds, status.Param, status.Source,
                    breaksOnDamage: status.BreaksOnDamage);
                status.OnApply?.Invoke();
            }
        }
    }
}
