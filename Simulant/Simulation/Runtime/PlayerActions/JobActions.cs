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
    internal abstract class JobActions
    {
        // 遍历 JobActions<,,> 泛型的职业子类，构造字典
        private static readonly Dictionary<Job, JobActions> ByJob = typeof(JobActions).Assembly.GetTypes()
            .Where(type => type.BaseType?.IsGenericType == true
                && type.BaseType.GetGenericTypeDefinition() == typeof(JobActions<,,>))
            .Select(type => (JobActions)type.GetProperty("Instance", 
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy).GetValue(null))
            .ToDictionary(jobActions => jobActions.ClassJob);

        protected Job ClassJob { get; }

        protected JobActions(Job job) => ClassJob = job;

        internal static JobActions For(Job job) => ByJob.TryGetValue(job, out var actions) ? actions : null;

        /// <summary>处理职业技能请求。未实现的技能返回 false。</summary>
        internal abstract bool TryHandleAction(ActionRequest request);

        /// <summary>开始模拟时，清除本机角色身上需要重置的职业状态。</summary>
        internal abstract void ClearStatusesOnSimStart(SimEntityManager entities, Character player);

        /// <summary>开始模拟时，当前职业的重置，如某些职业满量谱。</summary>
        internal abstract void OnSimStart();

        /// <summary>本机技能服务结束时清理职业状态，包括停止模拟、换图和断线。</summary>
        /// <param name="canWritePlayerState">是否仍可写入本次模拟玩家的客户端状态。</param>
        internal abstract void OnSimEnd(bool canWritePlayerState);

        /// <summary>玩家主动回收召唤兽后，清理职业的召唤状态。</summary>
        internal virtual void OnPetDismissed()
        {
        }

        /// <summary>在本机动作调度器上检查由客户端推进的职业状态。</summary>
        internal virtual void OnUpdate(Character player)
        {
        }

        internal virtual void OnAutoAttack()
        {
        }
    }

    /// <summary>为每个职业实现提供单例、量谱和开战状态清理。</summary>
    internal abstract class JobActions<TJob, TGauge, TStatus> : JobActions
        where TJob : JobActions<TJob, TGauge, TStatus>
        where TGauge : struct, IMemoryObject
        where TStatus : struct, Enum
    {
        private static readonly HashSet<ushort> StatusesToClear = new HashSet<ushort>(typeof(TStatus)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => !field.IsDefined(typeof(KeepOnSimStartAttribute), inherit: false))
            .Select(field => Convert.ToUInt16(field.GetRawConstantValue())));

        /// <summary>由泛型类型初始化时调用职业类的私有无参构造函数，只创建一次。</summary>
        internal static TJob Instance { get; } = (TJob)Activator.CreateInstance(typeof(TJob), nonPublic: true);

        protected JobActions(Job job) : base(job)
        {
        }

        protected TGauge GetGauge() => PlayerActionRules.GetGauge<TGauge>(ClassJob);

        internal sealed override void ClearStatusesOnSimStart(SimEntityManager entities, Character player)
            => entities.ClearPlayerStatuses(player, StatusesToClear);
    }

    /// <summary>开始模拟时保留此职业状态。</summary>
    [AttributeUsage(AttributeTargets.Field)]
    internal sealed class KeepOnSimStartAttribute : Attribute
    {
    }
}
