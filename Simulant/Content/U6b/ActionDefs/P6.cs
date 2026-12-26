using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6b.ActionDefs
{
    internal static partial class Actions
    {
        internal static readonly ActionDef 宇宙记忆_P6 = new ActionDef(31649).Lock(4.1);
        internal static readonly ActionDef AutoAttack_P6 = new ActionDef(31747, targeting: ActionTargeting.Single).Lock(1.1);
        internal static readonly ActionDef AutoAttack_P6命中 = MagicHit(32223);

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

        // 双坦普攻、龙炎、波动炮分散和宇宙流星分散均在命中时附加 2 秒魔法受伤加重。
        private static ActionDef MagicHit(uint id)
            => new ActionDef(id, packetByHitCount: true)
            {
                HitStatus = Statuses.魔法受伤加重.Duration(2),
                KeepExistingHitStatus = true
            };

        internal static readonly ActionDef 波动炮_限制解除 = new ActionDef(31660, targeting: ActionTargeting.Single).Lock(5.1);
        internal static readonly ActionDef 波动炮_地火首段 = new ActionDef(31661, packetByHitCount: true) { OmenDelay = 4 };
        internal static readonly ActionDef 波动炮_地火后续 = new ActionDef(31662, packetByHitCount: true);
        internal static readonly ActionDef 波动炮_黄圈 = new ActionDef(31663);

        internal static readonly ActionDef 宇宙流星_读条 = new ActionDef(31664, targeting: ActionTargeting.Single).Lock(3.1);
        internal static readonly ActionDef 宇宙流星_结束 = new ActionDef(31665, targeting: ActionTargeting.Single).Lock(5.1);
        internal static readonly ActionDef 宇宙流星_黄圈 = new ActionDef(31666, packetByHitCount: true);
        internal static readonly ActionDef 宇宙流星_分散 = MagicHit(32699);
        internal static readonly ActionDef 宇宙流星_分摊 = new ActionDef(31667, packetByHitCount: true);
        internal static readonly ActionDef 宇宙流星_核爆 = new ActionDef(31668, packetByHitCount: true);
        internal static readonly ActionDef 宇宙流星_坠落 = new ActionDef(31669, packetByHitCount: true).Lock(1.1);
        internal static readonly ActionDef 魔数 = new ActionDef(31670, packetByHitCount: true).Lock(5.1);
        internal static readonly ActionDef 代码_潜能量 = new ActionDef(31648, packetByHitCount: true).Lock(16.1);
    }
}
