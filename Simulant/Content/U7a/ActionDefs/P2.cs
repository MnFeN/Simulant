using Simulant.Content.U7a.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7a.ActionDefs
{
    internal static partial class Actions
    {
        internal static readonly ActionDef AutoAttack_P2 = new ActionDef(40176);
        internal static readonly ActionDef 四剑斩_第一击 = new ActionDef(40191, packetByHitCount: true)
        {
            HitStatus = Statuses.物理受伤加重_四剑斩
        }.Lock(1.6);

        internal static readonly ActionDef 四剑斩_第二击 = new ActionDef(40192, packetByHitCount: true).Lock(3.1);
        internal static readonly ActionDef 绝对零度 = new ActionDef(40224);

        // P2-1 钻石星尘
        internal static readonly ActionDef 镜中显影 = new ActionDef(40180).Lock(2.1);
        internal static readonly ActionDef 钻石星尘 = new ActionDef(40197).Lock(2.6);
        internal static readonly ActionDef 冰柱冲击 = new ActionDef(40198);
        internal static readonly ActionDef 阔斧回旋踢 = new ActionDef(40202);
        internal static readonly ActionDef 镰形回旋踢 = new ActionDef(40203)
        {
            InnerRadius = 4
        }.Lock(2.1);

        internal static readonly ActionDef 光之海啸_扇形 = new ActionDef(40206, targetCapacity: 1)
        {
            ConeAngle = 30,
            HitStatus = Statuses.魔法受伤加重.Duration(1.956f)
        };

        internal static readonly ActionDef 冰石 = new ActionDef(40199)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(1.956f)
        };

        internal static readonly ActionDef 跳跃_光 = new ActionDef(40175, targetCapacity: 8).Lock(1.1);
        internal static readonly ActionDef 冰针_圆形 = new ActionDef(40200);
        internal static readonly ActionDef 冰针_十字 = new ActionDef(40201);
        internal static readonly ActionDef 罪神圣_读条 = new ActionDef(40208);
        internal static readonly ActionDef 天降一击 = new ActionDef(40207).Lock(3.1).Knockback(156);
        internal static readonly ActionDef 罪神圣_分摊 = new ActionDef(40209)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(0.956f)
        };

        internal static readonly ActionDef 冰霜护甲 = new ActionDef(40184);
        internal static readonly ActionDef 闪光护甲 = new ActionDef(40185, targeting: ActionTargeting.Gaze);

        // 静寂先向前扫 270°，再向后扫 90°。闲寂的顺序相反。
        internal static readonly ActionDef 静寂的双剑技_读条270 = new ActionDef(40193)
        {
            ConeAngle = 270
        };

        internal static readonly ActionDef 闲寂的双剑技_读条90 = new ActionDef(40194)
        {
            ConeAngle = 90
        };

        internal static readonly ActionDef 静寂的双剑技_二段90 = new ActionDef(40196)
        {
            ConeAngle = 90
        };

        internal static readonly ActionDef 闲寂的双剑技_二段270 = new ActionDef(40195)
        {
            ConeAngle = 270
        };

        internal static readonly ActionDef 神圣射线_读条 = new ActionDef(40210).Lock(0.4);
        internal static readonly ActionDef 神圣射线_结算 = new ActionDef(40211).Lock(3.1);

        // P2-2 镜中奇遇
        internal static readonly ActionDef 镜中奇遇 = new ActionDef(40179).Lock(2.1);
        internal static readonly ActionDef 连锁反射镰形回旋踢_白镜 = new ActionDef(40204)
        {
            InnerRadius = 4
        };

        internal static readonly ActionDef 连锁反射镰形回旋踢_红镜 = new ActionDef(40205)
        {
            InnerRadius = 4
        };

        internal static readonly ActionDef 强放逐_分摊读条 = new ActionDef(40220).Lock(3.1);
        internal static readonly ActionDef 强放逐_分散读条 = new ActionDef(40221).Lock(3.1);
        internal static readonly ActionDef 强放逐_分摊 = new ActionDef(40222)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(1.956f)
        };

        internal static readonly ActionDef 分裂强放逐 = new ActionDef(40223)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(1.956f)
        };

        // P2-3 光之失控
        internal static readonly ActionDef 光之失控 = new ActionDef(40212).Lock(3.1);
        internal static readonly ActionDef 光流侵蚀 = new ActionDef(40218)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(0.956f)
        };

        internal static readonly ActionDef 光之束缚 = new ActionDef(40215);
        internal static readonly ActionDef 侵蚀光 = new ActionDef(40213);
        internal static readonly ActionDef 曝露光 = new ActionDef(40214);
        internal static readonly ActionDef 过量光 = new ActionDef(40216);
        internal static readonly ActionDef 爆炸_光球 = new ActionDef(40219);
        internal static readonly ActionDef 光爆 = new ActionDef(40217);
        internal static readonly ActionDef 光之海啸_读条 = new ActionDef(40189).Lock(3.1);
        internal static readonly ActionDef 光之海啸_失控扇形 = new ActionDef(40188, targetCapacity: 1)
        {
            ConeAngle = 30
        };
    }
}
