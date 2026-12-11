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

        /// <summary>向职能技能和来源职业分发本机玩家施加的状态事件。</summary>
        internal static void DispatchStatusEvent(StatusEvent kind, Character source, Character holder, ushort statusId,
            PlayerActionResult result, uint lostHp, uint value)
        {
            GeneralActions.HandleStatusEvent(kind, source, holder, (GeneralActions.StatusId)statusId, result);
            For(source.Job)?.HandleStatusEvent(kind, source, holder, statusId, result, lostHp, value);
        }

        internal abstract void HandleStatusEvent(StatusEvent kind, Character source, Character holder,
            ushort statusId, PlayerActionResult result, uint lostHp, uint value);
    }

    /// <summary>本机玩家施加的状态在会话中经历的事件。</summary>
    internal enum StatusEvent
    {
        /// <summary>技能结算施加的状态实际生效。</summary>
        Applied,
        /// <summary>状态随公共三秒刻度或自身间隔结算一次。</summary>
        Tick,
        /// <summary>状态持续时间结束。</summary>
        Expired,
        /// <summary>护盾被伤害击破。</summary>
        Broken,
        /// <summary>状态持有者受到伤害。</summary>
        HolderDamaged,
        /// <summary>状态来源成功结算一次本机技能或自动攻击。</summary>
        SourceAction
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

        internal sealed override void HandleStatusEvent(StatusEvent kind, Character source, Character holder,
            ushort statusId, PlayerActionResult result, uint lostHp, uint value)
        {
            var status = (TStatus)Enum.ToObject(typeof(TStatus), statusId);
            switch (kind)
            {
                case StatusEvent.Applied:
                    OnStatusApplied(source, holder, status);
                    break;
                case StatusEvent.Tick:
                    OnStatusTick(source, holder, status);
                    break;
                case StatusEvent.Expired:
                    OnStatusExpired(source, holder, status, value);
                    break;
                case StatusEvent.Broken:
                    OnStatusBroken(source, holder, status);
                    break;
                case StatusEvent.HolderDamaged:
                    OnHolderDamaged(source, holder, status, value, lostHp);
                    break;
                case StatusEvent.SourceAction:
                    OnSourceAction(source, holder, status, result);
                    break;
            }
        }

        /// <summary>技能结算施加的状态实际生效后执行。</summary>
        protected virtual void OnStatusApplied(Character player, Character holder, TStatus status)
        {
        }

        /// <summary>状态有效期间随公共三秒刻度执行。自行计时的状态按其间隔执行。</summary>
        protected virtual void OnStatusTick(Character player, Character holder, TStatus status)
        {
        }

        /// <summary>状态到期移除后执行。</summary>
        /// <param name="value">施加时随本次施放保存的数值。</param>
        protected virtual void OnStatusExpired(Character player, Character holder, TStatus status, uint value)
        {
        }

        /// <summary>护盾被伤害击破并移除后执行。</summary>
        protected virtual void OnStatusBroken(Character player, Character holder, TStatus status)
        {
        }

        /// <summary>状态持有者受伤后执行。护盾已先按本次伤害击破。</summary>
        /// <param name="value">施加时随本次施放保存的数值。</param>
        /// <param name="lostHp">本次实际损失的生命值。</param>
        protected virtual void OnHolderDamaged(Character player, Character holder, TStatus status, uint value, uint lostHp)
        {
        }

        /// <summary>状态有效期间，本机玩家每成功结算一次技能或自动攻击，对每个状态执行一次。</summary>
        protected virtual void OnSourceAction(Character player, Character holder, TStatus status, PlayerActionResult result)
        {
        }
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
