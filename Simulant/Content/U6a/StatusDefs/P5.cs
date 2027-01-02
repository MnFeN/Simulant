using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6a.StatusDefs
{
    internal static partial class Statuses
    {
        internal static readonly StatusDef 圣剑的加护 = new StatusDef(943).Param(1).Delay(0.8);
        internal static readonly StatusDef 雷翼 = new StatusDef(2833).Duration(15).Delay(29.0 / 30, 4.0 / 30);
        internal static readonly StatusDef 死亡宣告 = new StatusDef(2976).Duration(26).Delay(0.8, 4.0 / 30);
    }
}
