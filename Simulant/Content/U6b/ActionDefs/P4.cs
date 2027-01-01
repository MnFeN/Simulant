using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6b.ActionDefs
{
    internal static partial class Actions
    {
        internal static readonly ActionDef 系统关闭 = new ActionDef(31559).Lock(7.1);
        internal static readonly ActionDef 强制重启 = new ActionDef(31610).Lock(8.1);
        internal static readonly ActionDef 调整面向 = new ActionDef(31558, targetCapacity: 8).Lock(1.1);
        internal static readonly ActionDef 波动炮_P4读条 = new ActionDef(31617).Lock(5.1);
        internal static readonly ActionDef 波动炮_连续发射 = new ActionDef(32534).Lock(5.1);
        internal static readonly ActionDef 波动炮_强化 = new ActionDef(31618).Lock(5.1);
        internal static readonly ActionDef 波动炮_超负荷 = new ActionDef(31619).Lock(5.1);
        internal static readonly ActionDef 波动炮_崩溃 = new ActionDef(31620).Lock(5.1);
        internal static readonly ActionDef 蓝屏_读条 = new ActionDef(31611).Lock(2.1);
        internal static readonly ActionDef 蓝屏 = new ActionDef(31612);

        internal static readonly ActionDef 波动炮_点名 = new ActionDef(22393);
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
            HitStatus = Statuses.伤害降低.Delay(0.625)
        };
    }
}
