using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7b.StatusDefs
{
    internal static partial class Statuses
    {
        internal static readonly StatusDef 魔法受伤加重 = new StatusDef(2941);

        internal static readonly StatusDef 伤害降低 = new StatusDef(2911).Duration(180);
    }
}
