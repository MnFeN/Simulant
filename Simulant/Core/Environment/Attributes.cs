using System;

namespace Simulant.Core.Environment
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public sealed class SimTerritoryAttribute : Attribute
    {
        public int TerritoryId { get; }

        public SimTerritoryAttribute(int territoryId)
        {
            TerritoryId = territoryId;
        }
    }

    /// <summary>在阶段选择列表中隐藏标记的阶段字段或预设类。预设仍可作为子预设使用。</summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public sealed class IgnoreAttribute : Attribute
    {
    }

    /// <summary>在选择阶段的界面中指定“阶段”或“模拟”的显示顺序。</summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public sealed class PhaseSelectionOrderAttribute : Attribute
    {
        public double SortIndex { get; }

        public PhaseSelectionOrderAttribute(double sortIndex)
        {
            SortIndex = sortIndex;
        }
    }
}
