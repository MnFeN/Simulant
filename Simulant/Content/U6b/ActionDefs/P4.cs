using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6b.ActionDefs
{
    internal static partial class Actions
    {
        internal static readonly ActionDef 系统关闭 = new ActionDef(31559, targeting: ActionTargeting.Single).Lock(7.1);
        internal static readonly ActionDef 强制重启 = new ActionDef(31610, targeting: ActionTargeting.Single).Lock(8.1);
        internal static readonly ActionDef 调整面向 = new ActionDef(31558, targetCapacity: 8).Lock(1.1);
        internal static readonly ActionDef 波动炮_P4读条 = new ActionDef(31617, targeting: ActionTargeting.Single).Lock(5.1);
        internal static readonly ActionDef 波动炮_连续发射 = new ActionDef(32534, targeting: ActionTargeting.Single).Lock(5.1);
        internal static readonly ActionDef 波动炮_强化 = new ActionDef(31618, targeting: ActionTargeting.Single).Lock(5.1);
        internal static readonly ActionDef 波动炮_超负荷 = new ActionDef(31619, targeting: ActionTargeting.Single).Lock(5.1);
        internal static readonly ActionDef 波动炮_崩溃 = new ActionDef(31620, targeting: ActionTargeting.Single).Lock(5.1);
        internal static readonly ActionDef 蓝屏_读条 = new ActionDef(31611, targeting: ActionTargeting.Single).Lock(2.1);
        internal static readonly ActionDef 蓝屏 = new ActionDef(31612);

        internal static readonly ActionDef 波动炮_点名 = new ActionDef(22393, targeting: ActionTargeting.Single);
        internal static readonly ActionDef 波动炮_P4分散 = new ActionDef(31614, packetByHitCount: true)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(2),
            KeepExistingHitStatus = true
        };
        internal static readonly ActionDef 波动炮_P4分摊 = new ActionDef(31615, packetByHitCount: true)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(2),
            KeepExistingHitStatus = true
        };
        internal static readonly ActionDef 波动炮_追击 = new ActionDef(31616)
        {
            OmenDelay = 4.3f,
            HitStatus = Statuses.伤害降低
        };

        internal static readonly ActionDef 速射式波动炮 = new ActionDef(31567) { HitStatus = Statuses.伤害降低 };
        internal static readonly ActionDef[] 速射式波动炮_环 =
        {
            new ActionDef(31568) { InnerRadius = 6, HitStatus = Statuses.伤害降低 },
            new ActionDef(31569) { InnerRadius = 12, HitStatus = Statuses.伤害降低 },
            new ActionDef(31570) { InnerRadius = 18, HitStatus = Statuses.伤害降低 }
        };
    }
}
