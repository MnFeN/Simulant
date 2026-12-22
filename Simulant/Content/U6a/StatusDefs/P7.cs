using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6a.StatusDefs
{
    internal static partial class Statuses
    {
        internal static readonly StatusDef 出血 = new StatusDef(2951)
        {
            Seconds = 9,
            DelaySeconds = 0.184
        };

        internal static readonly StatusDef 冰火武器特效 = new StatusDef(2056);

        internal static readonly StatusDef 物理受伤加重 = new StatusDef(2940)
        {
            Seconds = 60
        };

        internal static readonly StatusDef 暗属性耐性降低 = new StatusDef(3136)
        {
            Seconds = 37
        };

        internal static readonly StatusDef 光属性耐性降低 = new StatusDef(3135)
        {
            Seconds = 37
        };
    }
}
