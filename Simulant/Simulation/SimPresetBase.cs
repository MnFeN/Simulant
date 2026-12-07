using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Simulant.Simulation
{
    /// <summary> 模拟副本预设的元数据。</summary>
    public abstract class SimPresetBase
    {
        public abstract int TerritoryId
        {
            get;
        } // to-do：这个和 Preset 的 Attribute 重复了
        public abstract string Name { get; }
        public abstract string Author { get; }
        public abstract DateTime LastUpdated { get; }
        public abstract PhaseData Phase { get; }
        /// <summary>启动和停止模拟时应用的场地效果，默认取对应阶段；空槽位跳过。</summary>
        public virtual IReadOnlyList<ushort?> InitialMapEffects => Phase.MapEffectFlags;
        /// <summary>开始模拟时放置、停止时清除的本地场地标点；不需要标点时保持 null。</summary>
        public virtual WaymarkLayout Waymarks => null;
        public abstract string Description { get; }
        /// <summary>占位预设设为 false，保留展示信息但禁止创建模拟会话。</summary>
        public virtual bool IsImplemented => true;
        /// <summary>此预设支持团灭后自动重开。</summary>
        public virtual bool RestartOnWipe => false;

        internal virtual bool GenerateActLogs(PluginHost host, object snapshot) => host.Configuration.GenerateActLogs;

        /// <summary>在手动开始时保存供本串尝试使用的有效选项。</summary>
        internal virtual object CaptureOptions(PluginHost host) => null;

        /// <summary>解析本次尝试的起跑环境。</summary>
        internal virtual PhaseData GetInitialPhase(object snapshot) => Phase;

        /// <summary>解析本次尝试启动与恢复共用的场地全表。</summary>
        internal virtual IReadOnlyList<ushort?> GetInitialMapEffects(object snapshot) => InitialMapEffects;

        /// <summary> 全部 Option，包括纯 Label 这种仅用于显示 UI 的假 Option。</summary>
        public abstract List<SimOptionBase> Options { get; }
        /// <summary>开始模拟时应用到本机角色的等级。</summary>
        public abstract int Level { get; }
        public abstract Type SimLogicType { get; }

        public override string ToString() => $"[模拟] {Name}";

        public SimSession CreateSimSession(PluginHost host)
            => CreateSimSession(host, null);

        public SimSession CreateSimSession(PluginHost host, int? randomSeed)
            => CreateSimSession(host, randomSeed, CaptureOptions(host), 1);

        /// <summary>使用给定种子和快照创建一次尝试。</summary>
        internal SimSession CreateSimSession(PluginHost host, int? randomSeed, object snapshot, int attemptNumber)
        {
            if (!IsImplemented)
                throw new InvalidOperationException($"预设「{Name}」尚未实现，暂不能开始模拟。");

            return new SimSession(host, this, randomSeed, snapshot, attemptNumber);
        }

    }

}
