using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6b.ActionDefs
{
    internal static partial class Actions
    {
        internal static readonly ActionDef 宇宙天箭_读条 = new ActionDef(31650, targeting: ActionTargeting.Single).Lock(8.1);
        internal static readonly ActionDef 宇宙天箭_首段 = new ActionDef(31651, packetByHitCount: true) { OmenDelay = 2 };
        internal static readonly ActionDef 宇宙天箭_预兆 = new ActionDef(32337, targeting: ActionTargeting.Single);

        internal static readonly ActionDef 宇宙天箭_后续 = new ActionDef(31652, packetByHitCount: true);
        internal static readonly ActionDef 宇宙龙炎_读条 = new ActionDef(31654, targeting: ActionTargeting.Single).Lock(9.1);

        internal static readonly ActionDef 宇宙龙炎_死刑 = MagicHit(31655);
        internal static readonly ActionDef 宇宙龙炎_分摊 = MagicHit(31656);
        internal static readonly ActionDef 波动炮_读条 = new ActionDef(31657, targeting: ActionTargeting.Single).Lock(0.2);

        internal static readonly ActionDef 波动炮_分散 = MagicHit(31659);
        internal static readonly ActionDef 波动炮_分摊 = new ActionDef(31658, packetByHitCount: true).Lock(4.1);

        private static ActionDef MagicHit(uint id)
            => new ActionDef(id, packetByHitCount: true)
            {
                HitStatus = Statuses.魔法受伤加重.Duration(2),
                KeepExistingHitStatus = true
            };
    }
}
