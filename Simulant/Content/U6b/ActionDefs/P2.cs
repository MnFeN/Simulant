using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6b.ActionDefs
{
    internal static partial class Actions
    {
        internal static readonly ActionDef 双子退场F = new ActionDef(31507, targeting: ActionTargeting.Single).Lock(2.1);

        internal static readonly ActionDef 双子合体F = new ActionDef(31561, targetCapacity: 8).Lock(1.1);
        internal static readonly ActionDef 双子合体M = new ActionDef(31562, targetCapacity: 8).Lock(1.1);
        internal static readonly ActionDef 双子融合 = new ActionDef(31563, targeting: ActionTargeting.Single).Lock(3.1);
        internal static readonly ActionDef 欧米茄登场 = new ActionDef(31564, targeting: ActionTargeting.Single).Lock(3.1);
        internal static readonly ActionDef 巨能爆散 = new ActionDef(31566, packetByHitCount: true) { HitStatus = Statuses.伤害降低 }.Lock(2.1);
        internal static readonly ActionDef 狙击式波动炮 = Sniper(31571);
        internal static readonly ActionDef 狙击式大功率波动炮 = Sniper(31572);

        private static ActionDef Sniper(uint id)
            => new ActionDef(id, packetByHitCount: true)
            {
                HitStatus = Statuses.魔法受伤加重.Duration(2),
                KeepExistingHitStatus = true
            };
    }
}
