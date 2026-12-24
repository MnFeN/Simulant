using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;

namespace Simulant.Simulation.Runtime.PlayerActions
{
    /// <summary>本机玩家的职业技能结算及其模拟生命周期。</summary>
    internal abstract class JobActionsBase
    {
        /// <summary>
        /// 获取所有职业泛型子类的信息。
        /// </summary>
        private static readonly Dictionary<Job, (Type Type, DevState State)> JobTypes = typeof(JobActionsBase).Assembly.GetTypes()
            .Where(type => type.BaseType?.IsGenericType == true && type.BaseType.GetGenericTypeDefinition() == typeof(JobActionsBase<,,,>))
            .Select(type => (Type: type, Attribute: GetDevStateAttribute(type)))
            .ToDictionary(entry => entry.Attribute.Job, entry => (entry.Type, entry.Attribute.State));

        /// <summary> 各职业子类实例，全局唯一。 </summary>
        private static readonly Dictionary<Job, JobActionsBase> Instances = JobTypes.ToDictionary(entry => entry.Key,
            entry => (JobActionsBase)Activator.CreateInstance(entry.Value.Type, nonPublic: true));

        protected static DevStateAttribute GetDevStateAttribute(Type type)
            => type.GetCustomAttribute<DevStateAttribute>()
                ?? throw new InvalidOperationException($"职业类 {type.Name} 缺少 {nameof(DevStateAttribute)} 特性。");

        internal static JobActionsBase For(Job job) => Instances.TryGetValue(job, out var actions) ? actions : null;

        internal static DevState GetDevState(Job job)
            => JobTypes.TryGetValue(job, out var entry) ? entry.State : DevState.NotImplemented;

        /// <summary>汇总各职业定义的特殊动画锁，供公共结算按实际技能编号查询。</summary>
        internal static IReadOnlyDictionary<uint, float> InitializeSpecialAnimationLocks()
        {
            var animationLocks = new Dictionary<uint, float>();
            foreach (var actions in Instances.Values)
                actions.RegisterSpecialAnimationLocks(animationLocks);
            return animationLocks;
        }

        /// <summary>向公共索引登记本职业的特殊动画锁。</summary>
        protected abstract void RegisterSpecialAnimationLocks(Dictionary<uint, float> animationLocks);

        internal abstract StatusDelayInfo? GetActionStatusDelay(uint actionId, ushort statusId);

        /// <summary>由公共入口为职业准备主包，职业分支确认成功后统一提交。</summary>
        internal virtual bool TryHandleAction(Character player, ActionRequest request)
        {
            var packets = new ActionEffectPackets(player, request);
            var result = BuildAction(packets.Add(0), packets);
            if (result == true)
                PlayerActionRules.Entities.ResolveActionEffects(packets, this);
            return result.HasValue;
        }

        /// <summary>填写结算包。返回空值表示未处理，返回 false 表示已拒绝本次请求。</summary>
        protected virtual bool? BuildAction(ActionEffects main, ActionEffectPackets packets) => null;

        /// <summary>开始模拟时，清除本机角色身上需要重置的职业状态。</summary>
        internal abstract void ClearStatusesOnSimStart(SimEntityManager entities, Character player);

        /// <summary>开始模拟时，当前职业的重置，如某些职业满量谱。</summary>
        internal virtual void OnSimStart()
        {
        }

        /// <summary>本机技能服务结束时清理职业状态，包括停止模拟、换图和断线。</summary>
        /// <param name="canWritePlayerState">是否仍可写入本次模拟玩家的客户端状态。</param>
        internal virtual void OnSimEnd(bool canWritePlayerState)
        {
        }

        /// <summary>玩家主动回收召唤兽后，清理职业的召唤状态。</summary>
        internal virtual void OnPetDismissed()
        {
        }

        /// <summary>在本机动作调度器上检查由客户端推进的职业状态。</summary>
        internal virtual void OnUpdate(Character player)
        {
        }

        internal virtual double GetAutoAttackInterval(Character player, double interval) => interval;

        internal virtual void OnAutoAttack()
        {
        }
    }

    /// <summary>为每个职业实现提供量谱访问和开战状态清理。</summary>
    internal abstract class JobActionsBase<TJob, TGauge, TAction, TStatus> : JobActionsBase
        where TJob : JobActionsBase<TJob, TGauge, TAction, TStatus>
        where TGauge : struct, IMemoryObject
        where TAction : struct, Enum
        where TStatus : struct, Enum
    {
        private static readonly HashSet<ushort> StatusesToClear = new HashSet<ushort>(typeof(TStatus)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => !field.IsDefined(typeof(KeepOnSimStartAttribute), inherit: false))
            .Select(field => Convert.ToUInt16(field.GetRawConstantValue())));

        internal static Job ClassJob { get; } = GetDevStateAttribute(typeof(TJob)).Job;

        /// <summary>本职业按实际结算技能定义的特殊动画锁，单位为秒。</summary>
        protected virtual IReadOnlyDictionary<TAction, float> SpecialAnimationLocks { get; }
            = new Dictionary<TAction, float>();

        protected sealed override void RegisterSpecialAnimationLocks(Dictionary<uint, float> animationLocks)
        {
            foreach (var entry in SpecialAnimationLocks)
                animationLocks.Add(Convert.ToUInt32(entry.Key), entry.Value);
        }

        /// <summary>按技能和状态覆盖生效时序。</summary>
        protected virtual IReadOnlyDictionary<(TAction, TStatus), StatusDelayInfo> ActionStatusDelays { get; }
            = new Dictionary<(TAction, TStatus), StatusDelayInfo>();

        internal sealed override StatusDelayInfo? GetActionStatusDelay(uint actionId, ushort statusId)
        {
            var action = (TAction)Enum.ToObject(typeof(TAction), actionId);
            var status = (TStatus)Enum.ToObject(typeof(TStatus), statusId);
            return ActionStatusDelays.TryGetValue((action, status), out var delay) ? delay : (StatusDelayInfo?)null;
        }

        protected TGauge GetGauge() => PlayerActionRules.GetGauge<TGauge>(ClassJob);

        internal sealed override void ClearStatusesOnSimStart(SimEntityManager entities, Character player)
            => entities.ClearPlayerStatuses(player, StatusesToClear);
    }

    internal enum DevState
    {
        /// <summary> 已验证无明显问题。</summary>
        Checked,
        /// <summary> 已实现，但缺乏完整验证。</summary>
        Unchecked,
        /// <summary> 未实现，或实现未完成。</summary>
        NotImplemented
    }

    /// <summary>声明职业编号和开发进度，供职业注册和悬浮窗配色使用。</summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    internal sealed class DevStateAttribute : Attribute
    {
        internal Job Job { get; }
        internal DevState State { get; }

        public DevStateAttribute(Job job, DevState state)
        {
            Job = job;
            State = state;
        }
    }

    /// <summary>开始模拟时保留此职业状态。</summary>
    [AttributeUsage(AttributeTargets.Field)]
    internal sealed class KeepOnSimStartAttribute : Attribute
    {
    }
}
