using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6b.StatusDefs
{
    internal static partial class Statuses
    {
        internal static readonly StatusDef 欧米茄M_P2 = new StatusDef(3454);
        internal static readonly StatusDef 猎物 = new StatusDef(562).Duration(8);
        internal static readonly StatusDef 物理受伤加重 = new StatusDef(2940).Duration(2);

        internal static readonly StatusDef 武装戍卫 = new StatusDef(2397);
        internal static readonly StatusDef 无敌_P2 = new StatusDef(671);

        internal static readonly StatusDef 狙击式波动炮 = new StatusDef(3425).Duration(19);
        internal static readonly StatusDef 狙击式大功率波动炮 = new StatusDef(3426).Duration(19);
    }
}
