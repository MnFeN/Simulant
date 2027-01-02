using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6a.StatusDefs
{
    internal static partial class Statuses
    {
        internal static readonly StatusDef 奥尔什方投影 = new StatusDef(2930).Param(50);
        internal static readonly StatusDef 伊塞勒投影 = new StatusDef(2931).Param(50);
        internal static readonly StatusDef 盟友的思念 = new StatusDef(2748).Duration(90);
        internal static readonly StatusDef 巫女的思念 = new StatusDef(2749).Duration(90);

        /// <summary>红爪。持有者受击时削减左眼的生命值，也是幻象冲的点名对象。</summary>
        internal static readonly StatusDef 邪龙之爪 = new StatusDef(2775);
        /// <summary>蓝牙。持有者受击时为右眼恢复生命值。</summary>
        internal static readonly StatusDef 邪龙之牙 = new StatusDef(2776);
        /// <summary>异色队员接触并交换爪牙后，双方在 3 秒内无法再次交换。</summary>
        internal static readonly StatusDef 爪牙不变 = new StatusDef(2777).Duration(3);
        internal static readonly StatusDef 突刺耐性降低 = new StatusDef(3131).Duration(13);
    }
}
