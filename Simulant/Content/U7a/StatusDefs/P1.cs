using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7a.StatusDefs
{
    internal static partial class Statuses
    {
        internal static readonly StatusDef 连锁爆印 = new StatusDef(4166)
        {
            Seconds = 15.24f,
            DelaySeconds = 0.8
        };

        internal static readonly StatusDef 出血 = new StatusDef(2951)
        {
            Seconds = 15,
            DelaySeconds = 0.8
        };

        internal static readonly StatusDef 浮游拘束 = new StatusDef(2304)
        {
            Seconds = 3.956f
        };
    }
}
