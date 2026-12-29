using Simulant.Content.U7b.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7b.ActionDefs
{
    internal static partial class Actions
    {
        internal static readonly ActionDef 终末双腕 = new ActionDef(49740).Lock(3.1);

        // P2-1 遗弃末世
        internal static readonly ActionDef 遗弃末世 = new ActionDef(47804).Lock(3.1);
        internal static readonly ActionDef 制裁之光 = new ActionDef(47805).Lock(3.1);

        internal static readonly ActionDef 光之波动 = new ActionDef(47806, packetByHitCount: true);
        internal static readonly ActionDef 光之大波动 = new ActionDef(47807, packetByHitCount: true);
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

        // P2-2 异三角
        internal static readonly ActionDef AutoAttack_P2 = new ActionDef(49746).Lock(0.1);
        internal static readonly ActionDef 异三角_读条 = new ActionDef(47839).Lock(3.1);
        internal static readonly ActionDef 异三角_爆炸 = new ActionDef(47840)
        {
            HitStatus = Statuses.伤害降低
        };
        internal static readonly ActionDef 破坏之翼_左 = new ActionDef(47821)
        {
            HitStatus = Statuses.伤害降低
        }.Lock(3.1);
        internal static readonly ActionDef 破坏之翼_右 = new ActionDef(47822)
        {
            HitStatus = Statuses.伤害降低
        }.Lock(3.1);
        internal static readonly ActionDef 破坏之翼_双翼 = new ActionDef(50311).Lock(2.1);
        internal static readonly ActionDef 破坏之翼_远近 = MagicHit(47823, 0.96f);
    }
}
