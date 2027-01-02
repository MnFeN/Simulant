using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7b.StatusDefs
{
    internal static partial class Statuses
    {
        // 暴风后只练到落地，省略重构前过场中的持续击倒。
        internal static readonly StatusDef 击倒 = new StatusDef(774).Param(0xEC7).Duration(0.75f);

        internal static readonly StatusDef 咏唱危机 = new StatusDef(5083);

        internal static readonly StatusDef 咏唱危机_分摊 = new StatusDef(5084);

        internal static readonly StatusDef 咏唱危机_圆形 = new StatusDef(5085);

        internal static readonly StatusDef 咏唱危机_扇形 = new StatusDef(5086);
    }
}
