using Simulant.Content.U7b.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7b.ActionDefs
{
    internal static partial class Actions
    {
        private static ActionDef MagicHit(uint id, float seconds, float? coneAngle = null)
            => new ActionDef(id, packetByHitCount: true)
            {
                ConeAngle = coneAngle,
                HitStatus = Statuses.魔法受伤加重.Duration(seconds),
                KeepExistingHitStatus = true
            };

        // P5 连续究极与魔击
        internal static readonly ActionDef 连续究极_读条 = new ActionDef(47936).Lock(4.1);
        internal static readonly ActionDef 连续究极_结算 = new ActionDef(47937, targeting: ActionTargeting.Party);
        internal static readonly ActionDef 魔击_本体 = new ActionDef(50770).Lock(1.1);
        internal static readonly ActionDef 魔击_T = MagicHit(50771, 1);
        internal static readonly ActionDef 魔击_H = MagicHit(50772, 1);
        internal static readonly ActionDef 魔击_D = MagicHit(50773, 1);

        // P5-1 洪水
        internal static readonly ActionDef 洪水_读条 = new ActionDef(49471).Lock(3.1);
        internal static readonly ActionDef 洪水_水波预兆 = new ActionDef(49539, targeting: ActionTargeting.None);
        internal static readonly ActionDef 洪水_水波 = new ActionDef(49769);
        internal static readonly ActionDef 混沌洪水_分摊 = new ActionDef(47951);

        // P5-2 癫狂交响曲
        internal static readonly ActionDef 癫狂交响曲_读条 = new ActionDef(47952).Lock(3.1);
        internal static readonly ActionDef 癫狂交响曲_起手 = new ActionDef(47953).Lock(3.1);
        internal static readonly ActionDef 核爆 = MagicHit(47954, 1);
        internal static readonly ActionDef 混沌核爆_分摊 = MagicHit(47955, 1);
        internal static readonly ActionDef 神圣 = MagicHit(47956, 4);
        internal static readonly ActionDef 核爆扩散 = MagicHit(47957, 1);
        internal static readonly ActionDef 混沌神圣_分摊 = MagicHit(47958, 1);

        // P5-3 三星
        internal static readonly ActionDef 三星_读条 = new ActionDef(47938).Lock(3.1);
        internal static readonly ActionDef 爆炎 = new ActionDef(47939);
        internal static readonly ActionDef 冰封 = new ActionDef(47940);
        internal static readonly ActionDef 暴雷 = new ActionDef(47941);
        internal static readonly ActionDef 三星_漏火塔 = new ActionDef(47942, targeting: ActionTargeting.Party);
        internal static readonly ActionDef 三星_漏冰塔 = new ActionDef(47943, targeting: ActionTargeting.Party);
        internal static readonly ActionDef 三星_漏雷塔 = new ActionDef(47944, targeting: ActionTargeting.Party);
        internal static readonly ActionDef 二选一的灾祟_地震读条 = new ActionDef(49742).Lock(3.8);
        internal static readonly ActionDef 二选一的灾祟_龙卷读条 = new ActionDef(49743).Lock(3.8);
        internal static readonly ActionDef 地震 = new ActionDef(47946);

        internal static readonly ActionDef 龙卷 = new ActionDef(47947)
        {
            InnerRadius = 10
        };

        // P5-4 混沌末世
        internal static readonly ActionDef 混沌末世_读条 = new ActionDef(47931).Lock(3.1);
        internal static readonly ActionDef 混沌末世_地火预兆 = new ActionDef(47932);
        internal static readonly ActionDef 混沌末世_地火 = new ActionDef(47933);
        internal static readonly ActionDef 混沌涡旋_读条 = new ActionDef(47934).Lock(3.1);
        internal static readonly ActionDef 混沌涡旋_分散 = MagicHit(47935, 2);

        // P5-5 遗弃末世
        internal static readonly ActionDef 遗弃末世_读条 = new ActionDef(47925, targeting: ActionTargeting.Party).Lock(3.1);
        internal static readonly ActionDef 遗弃末世_追加全屏 = new ActionDef(47926, targeting: ActionTargeting.Party).Lock(3.1);
        internal static readonly ActionDef 遗弃末地 = new ActionDef(47927);
        internal static readonly ActionDef 遗弃末世_橙圈 = new ActionDef(47928);
        internal static readonly ActionDef 遗弃末狱 = new ActionDef(47929);
        internal static readonly ActionDef 遗弃末点 = new ActionDef(47930, targeting: ActionTargeting.Party);
    }
}
