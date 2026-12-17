using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7a.StatusDefs
{
    internal static partial class Statuses
    {
        internal static readonly StatusDef 击倒 = new StatusDef(2408)
        {
            Seconds = 2
        };

        internal static readonly StatusDef 物理受伤加重 = new StatusDef(2940)
        {
            Seconds = 4,
            DelaySeconds = 0.8
        };

        internal static readonly StatusDef 光属性耐性大幅降低 = new StatusDef(4164)
        {
            Seconds = 16,
            DelaySeconds = 0.6
        };
    }
}
