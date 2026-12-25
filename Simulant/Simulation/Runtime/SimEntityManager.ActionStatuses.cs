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
    /// <summary>
    /// 保存技能待施加到单个目标的状态，包括来源、状态编号、持续时间和参数。
    /// 关联的效果块用于确定目标顺序，回调用于取得施加状态的调度节点。
    /// </summary>
    internal sealed class ActionStatus
    {
        internal SimActor Source;
        internal SimActor Target;
        internal ushort Id;
        internal float Seconds;
        internal ushort Param;
        internal bool BreaksOnDamage;
        internal uint PeriodicAmount;
        internal bool PeriodicHealing;
        internal double TickInterval;
        internal List<ActionEffect> HitEffects;
        internal Action<SimScheduledAction> OnScheduled;

        /// <summary>随本次施放保存的数值，如治疗量，状态事件经钩子参数读出。</summary>
        internal uint Value;

        /// <summary>状态实际施加时执行一次，在状态生效事件之后。</summary>
        internal Action OnApply;
    }

    public sealed partial class SimEntityManager
    {
        // 缺少可用命中轨时沿用逐目标状态的旧间隔。
        private const double DefaultStatusTargetInterval = 4.0 / 30;

        /// <summary>
        /// 按实际技能编号和状态编号查延迟，从结算时刻起依目标槽顺序安排状态。
        /// 延迟为零且无需取得调度节点的状态同步施加。
        /// </summary>
        private void ScheduleActionStatuses(IReadOnlyList<ActionStatus> statuses, JobActionsBase job, uint actionId,
            IReadOnlyList<(Character Target, List<ActionEffect> Effects)> hits, double resolvedAt, int casterModelId)
        {
            foreach (var status in statuses)
            {
                var delay = GeneralActions.TryGetActionStatusDelay(actionId, status.Id, out var configuredDelay) ||
                    TryGetTankLimitBreakStatusDelay(actionId, status.Id, out configuredDelay)
                    ? configuredDelay
                    : job?.GetActionStatusDelay(actionId, status.Id) ?? default(StatusDelayInfo);
                var (initDelay, targetInterval) = ResolveStatusTiming(actionId, delay, casterModelId);
                // 按原始包内槽位计算。没有关联目标槽的状态使用首槽。
                var targetIndex = Math.Max(0, FindActionStatusTargetIndex(status.HitEffects, hits));
                var applyAt = resolvedAt + initDelay + targetIndex * targetInterval;
                if (applyAt == resolvedAt && status.OnScheduled == null)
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
                if (!_acceptingEntities || !status.Source.IsActive || !status.Target.IsActive || status.Target.Entity.Hp == 0)
                    return;

                ApplyActionStatusCore(status);
            }
        }

        /// <summary>立即施加状态，并为本机来源分发状态生效事件。</summary>
        private void ApplyActionStatusCore(ActionStatus status)
        {
            ApplyStatus(status.Target, new StatusDef(status.Id).Duration(status.Seconds), status.Param, status.Source,
                breaksOnDamage: status.BreaksOnDamage, periodicAmount: status.PeriodicAmount,
                periodicHealing: status.PeriodicHealing, tickInterval: status.TickInterval, value: status.Value);
            if (status.Source.Entity.Identity.Slot == 0)
                JobActionsBase.DispatchStatusEvent(StatusEvent.Applied, status.Source.Entity, status.Target.Entity, status.Id,
                    default(PlayerActionResult), 0, status.Value);
            status.OnApply?.Invoke();
        }
    }
}
