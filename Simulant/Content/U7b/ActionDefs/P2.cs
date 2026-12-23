using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7b.ActionDefs
{
    internal static partial class Actions
    {
        // P2-2 遗弃末世
        internal static readonly ActionDef 遗弃末世 = new ActionDef(47804, targeting: ActionTargeting.Party).Lock(3.1);
        internal static readonly ActionDef 制裁之光 = new ActionDef(47805, targeting: ActionTargeting.Party).Lock(3.1);

        internal static readonly ActionDef 光之波动 = new ActionDef(47806, packetByHitCount: true);
        internal static readonly ActionDef 光之大波动 = new ActionDef(47807, packetByHitCount: true, targeting: ActionTargeting.Party);
        internal static readonly ActionDef 咏唱危机ꞏ驱动 = MagicHit(47808, 1.96f);
        internal static readonly ActionDef 咏唱危机ꞏ散碎 = MagicHit(47809, 1.96f);
        internal static readonly ActionDef 咏唱危机ꞏ波动 = MagicHit(47810, 1.96f, coneAngle: 90);

        internal static readonly ActionDef 未来终结_读条 = new ActionDef(47826).Lock(0.2);
        internal static readonly ActionDef 过去终结_读条 = new ActionDef(47827).Lock(0.2);

        internal static readonly ActionDef 未来终结_本体 = MagicHit(47830, 1.96f).Lock(6.0);
        internal static readonly ActionDef 过去终结_本体 = MagicHit(47831, 1.96f).Lock(6.0);
        internal static readonly ActionDef 未来终结_分身 = MagicHit(47832, 1.96f);
        internal static readonly ActionDef 过去终结_分身 = MagicHit(47833, 1.96f);
        internal static readonly ActionDef 消灭之脚_前方 = new ActionDef(47836, packetByHitCount: true)
        {
            ConeAngle = 180
        }.Lock(3.0);

        internal static readonly ActionDef 消灭之脚_后方 = new ActionDef(47837, packetByHitCount: true)
        {
            ConeAngle = 180
        }.Lock(3.0);
    }
}
