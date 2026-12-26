using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6b.ActionDefs
{
    internal static partial class Actions
    {
        internal static readonly ActionDef 速射式波动炮 = new ActionDef(31567) { HitStatus = Statuses.伤害降低 };
        internal static readonly ActionDef[] 速射式波动炮_环 =
        {
            new ActionDef(31568, packetByHitCount: true) { InnerRadius = 6, HitStatus = Statuses.伤害降低 },
            new ActionDef(31569, packetByHitCount: true) { InnerRadius = 12, HitStatus = Statuses.伤害降低 },
            new ActionDef(31570, packetByHitCount: true) { InnerRadius = 18, HitStatus = Statuses.伤害降低 }
        };
    }
}
