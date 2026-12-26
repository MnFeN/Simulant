using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6b.StatusDefs
{
    internal static partial class Statuses
    {
        internal static readonly StatusDef 欧米茄M = new StatusDef(1674);
        internal static readonly StatusDef 你好近处世界 = new StatusDef(3442);
        internal static readonly StatusDef 你好远处世界 = new StatusDef(3443);
        // 完整阶段在盲信击退后结束，省略后续剧情中的击倒时间。
        internal static readonly StatusDef 击倒 = new StatusDef(2408) { Seconds = 1.05f };
        internal static readonly StatusDef 潜能量高涨 = new StatusDef(3444);

        internal static readonly StatusDef 代码异味_远P5 = new StatusDef(3504).Duration(18);
        internal static readonly StatusDef 代码异味_近P5 = new StatusDef(3440).Duration(18);
        internal static readonly StatusDef 回归方程_远P5 = new StatusDef(1673).Duration(12);
        internal static readonly StatusDef 回归方程_近P5 = new StatusDef(1672).Duration(36);
    }
}
