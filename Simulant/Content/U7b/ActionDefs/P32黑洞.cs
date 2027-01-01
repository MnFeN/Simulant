using Simulant.Content.U7b.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7b.ActionDefs
{
    internal static partial class Actions
    {
        internal static readonly ActionDef 黑洞 = new ActionDef(47867).Lock(3.1);
        internal static readonly ActionDef 无之波动 = new ActionDef(47868);
        internal static readonly ActionDef 暗黑火花 = new ActionDef(48333) { HitStatus = Statuses.伤害降低.Delay(0.167) };
    }
}
