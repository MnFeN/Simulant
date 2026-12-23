using Simulant.Simulation.Runtime;

namespace Simulant.Content.U5a.ActionDefs
{
    internal static partial class Actions
    {
        internal static readonly ActionDef 神圣大审判_读条 = new ActionDef(18574).Lock(3.1);
        internal static readonly ActionDef 神圣大审判_预兆 = new ActionDef(18575, targeting: ActionTargeting.None);

        internal static readonly ActionDef 神圣大审判_结算 = new ActionDef(18576, packetByHitCount: true);
        internal static readonly ActionDef 株连 = new ActionDef(18580).Lock(3.1);
    }
}
