using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7b.ActionDefs
{
    internal static partial class Actions
    {
        // P2-2 遗弃末世
        internal static readonly ActionDef 遗弃末世 = new ActionDef(47804, targeting: ActionTargeting.Party);
        internal static readonly ActionDef 制裁之光 = new ActionDef(47805, targeting: ActionTargeting.Party);

        internal static readonly ActionDef 光之波动 = new ActionDef(47806, packetByHitCount: true);
        internal static readonly ActionDef 光之大波动 = new ActionDef(47807, packetByHitCount: true, targeting: ActionTargeting.Party);
        internal static readonly ActionDef 咏唱危机ꞏ驱动 = new ActionDef(47808, packetByHitCount: true);
        internal static readonly ActionDef 咏唱危机ꞏ散碎 = new ActionDef(47809, packetByHitCount: true);
        internal static readonly ActionDef 咏唱危机ꞏ波动 = new ActionDef(47810, packetByHitCount: true)
        {
            ConeAngle = 90
        };

        internal static readonly ActionDef 未来终结_读条 = new ActionDef(47826);
        internal static readonly ActionDef 过去终结_读条 = new ActionDef(47827);

        internal static readonly ActionDef 未来终结_本体 = new ActionDef(47830, packetByHitCount: true);
        internal static readonly ActionDef 过去终结_本体 = new ActionDef(47831, packetByHitCount: true);
        internal static readonly ActionDef 未来终结_分身 = new ActionDef(47832, packetByHitCount: true);
        internal static readonly ActionDef 过去终结_分身 = new ActionDef(47833, packetByHitCount: true);
        internal static readonly ActionDef 消灭之脚_前方 = new ActionDef(47836, packetByHitCount: true)
        {
            ConeAngle = 180
        };

        internal static readonly ActionDef 消灭之脚_后方 = new ActionDef(47837, packetByHitCount: true)
        {
            ConeAngle = 180
        };
    }
}
