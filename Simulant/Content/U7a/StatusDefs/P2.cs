using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7a.StatusDefs
{
    internal static partial class Statuses
    {
        internal static readonly StatusDef 武器状态 = new StatusDef(2273);

        internal static readonly StatusDef 物理受伤加重_四剑斩 = new StatusDef(4162)
        {
            Seconds = 15
        };

        internal static readonly StatusDef 冰面 = new StatusDef(911)
        {
            Seconds = 12
        };

        internal static readonly StatusDef 无尽光之锁 = new StatusDef(4157)
        {
            Seconds = 10
        };

        internal static readonly StatusDef 强光之兆 = new StatusDef(4159)
        {
            Seconds = 16
        };

        internal static readonly StatusDef 无尽光之束缚 = new StatusDef(4158)
        {
            Seconds = 9
        };
    }
}
