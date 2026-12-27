using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6b.ActionDefs
{
    internal static partial class Actions
    {
        internal static readonly ActionDef 光学射线F = new ActionDef(31521, packetByHitCount: true).Lock(1.1);
        internal static readonly ActionDef 盾连击S = new ActionDef(31527, targeting: ActionTargeting.Single).Lock(0.2);
        // 只有被波及者从主目标身边向外击退 50 米，约在命中后 0.5 秒开始位移。
        internal static readonly ActionDef 盾连击S_单体 = new ActionDef(31528, packetByHitCount: true)
            .Lock(3.1).Knockback(187, 0.5, fromTarget: true);
        internal static readonly ActionDef 能量投射 = new ActionDef(31529, packetByHitCount: true).Lock(3.1);

        internal static readonly ActionDef 盾连击G = new ActionDef(31525, packetByHitCount: true)
        {
            OmenDelay = 0.5f,
            InnerRadius = 10,
            HitStatus = Statuses.伤害降低.Delay(0.80)
        }.Lock(3.10);

        internal static readonly ActionDef 剑击 = new ActionDef(31526, packetByHitCount: true)
        {
            OmenDelay = 0.5f,
            HitStatus = Statuses.伤害降低.Delay(0.63)
        }.Lock(3.10);
        internal static readonly ActionDef 剑连击B = new ActionDef(31530, targeting: ActionTargeting.Single).Lock(3.1);
        internal static readonly ActionDef 剑连击B_左 = new ActionDef(31531, packetByHitCount: true)
        {
            OmenDelay = 0.5f,
            HitStatus = Statuses.伤害降低.Delay(0.18)
        };
        internal static readonly ActionDef 剑连击B_右 = new ActionDef(31532, packetByHitCount: true)
        {
            OmenDelay = 0.5f,
            HitStatus = Statuses.伤害降低.Delay(0.18)
        };
        internal static readonly ActionDef 欧米茄冰封 = new ActionDef(31533, packetByHitCount: true)
        {
            OmenDelay = 0.5f,
            HitStatus = Statuses.伤害降低.Delay(0.8)
        }.Lock(3.1);
        internal static readonly ActionDef 能量放出 = new ActionDef(31534).Lock(3.1).Knockback(72, ignoreImmunity: true);

        internal static readonly ActionDef 变形演出1 = new ActionDef(31508, targeting: ActionTargeting.Single).Lock(2.1);
        internal static readonly ActionDef 变形演出2 = new ActionDef(31510, targeting: ActionTargeting.Single).Lock(4.1);
        internal static readonly ActionDef 变形演出3 = new ActionDef(31509, targeting: ActionTargeting.Single).Lock(2.1);
        internal static readonly ActionDef 变形演出4 = new ActionDef(31520, targeting: ActionTargeting.Single).Lock(2.1);
        internal static readonly ActionDef 变形演出5 = new ActionDef(31511, targeting: ActionTargeting.Single).Lock(4.1);
        internal static readonly ActionDef 双子归位M = new ActionDef(31554, targetCapacity: 8).Lock(1.1);
        internal static readonly ActionDef 双子归位F = new ActionDef(31555, targetCapacity: 8).Lock(1.1);
        internal static readonly ActionDef 合成盾 = new ActionDef(32369, targeting: ActionTargeting.Single).Lock(5.1);

        internal static readonly ActionDef 速射式波动炮 = new ActionDef(31567) { HitStatus = Statuses.伤害降低 };
        internal static readonly ActionDef[] 速射式波动炮_环 =
        {
            new ActionDef(31568, packetByHitCount: true) { InnerRadius = 6, HitStatus = Statuses.伤害降低 },
            new ActionDef(31569, packetByHitCount: true) { InnerRadius = 12, HitStatus = Statuses.伤害降低 },
            new ActionDef(31570, packetByHitCount: true) { InnerRadius = 18, HitStatus = Statuses.伤害降低 }
        };
    }
}
