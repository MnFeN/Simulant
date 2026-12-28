using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6b.ActionDefs
{
    internal static partial class Actions
    {
        internal static readonly ActionDef AutoAttack_P3 = new ActionDef(31744, targeting: ActionTargeting.Single).Lock(0.1);
        internal static readonly ActionDef 你好世界 = new ActionDef(31573).Lock(3.1);
        internal static readonly ActionDef 潜在错误 = new ActionDef(31599, targeting: ActionTargeting.Single).Lock(4.1);

        internal static readonly ActionDef 严重错误_同步 = new ActionDef(31574, packetByHitCount: true)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(1.0f)
        };
        internal static readonly ActionDef 严重错误_上溢 = new ActionDef(31575, packetByHitCount: true)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(1.0f)
        };

        internal static readonly ActionDef 潜在错误_同步 = new ActionDef(31576, targeting: ActionTargeting.Single);
        internal static readonly ActionDef 潜在错误_单体 = new ActionDef(31577, targeting: ActionTargeting.Single);
        internal static readonly ActionDef 严重错误_下溢 = new ActionDef(31578, packetByHitCount: true);
        internal static readonly ActionDef 严重错误_性能 = new ActionDef(31579, packetByHitCount: true);
        // 暂用同名的 100 米圆形技能模拟红蓝毒互撞，实际触发条件尚未确认。
        internal static readonly ActionDef 严重错误_性能_双毒 = new ActionDef(31580);
        internal static readonly ActionDef 潜在错误_下溢 = new ActionDef(31581);
        internal static readonly ActionDef 潜在错误_性能 = new ActionDef(31582);
        internal static readonly ActionDef 潜在错误_下溢塔 = new ActionDef(31583, packetByHitCount: true);
        internal static readonly ActionDef 潜在错误_性能塔 = new ActionDef(31584, packetByHitCount: true);
        internal static readonly ActionDef 潜在错误_下溢漏塔 = new ActionDef(31585);
        internal static readonly ActionDef 潜在错误_性能漏塔 = new ActionDef(31586);

        internal static readonly ActionDef 补丁 = new ActionDef(31587);
        internal static readonly ActionDef 补丁_超时 = new ActionDef(32505);
        internal static readonly ActionDef 严重错误 = new ActionDef(31588)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(1.0f)
        }.Lock(3.1);

        internal static readonly ActionDef 探测式波动炮_右 = new ActionDef(31595, targeting: ActionTargeting.Single).Lock(3.1);
        internal static readonly ActionDef 探测式波动炮_左 = new ActionDef(31596, targeting: ActionTargeting.Single).Lock(3.1);
        internal static readonly ActionDef 探测式波动炮 = new ActionDef(31597, packetByHitCount: true)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(5),
            KeepExistingHitStatus = true
        }.Lock(1.1);
    }
}
