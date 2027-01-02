using Simulant.Simulation.Runtime;
using Simulant.Content.U7b.StatusDefs;

namespace Simulant.Content.U7b.ActionDefs
{
    internal static partial class Actions
    {
        internal static readonly ActionDef 众神之像 = new ActionDef(48370).Lock(2.1);
        internal static readonly ActionDef 呼啦啦爆炎_分散 = MagicHit(47778, 1);
        internal static readonly ActionDef 呼啦啦爆炎_分摊 = MagicHit(47779, 1);
        internal static readonly ActionDef 连环环陷阱 = MagicHit(47783, 1).Knockback(240, 0.633, fromTarget: true, ignoreImmunity: true);

        internal static readonly ActionDef 恶狠狠毁荡 = new ActionDef(50179) { ConeAngle = 120 }.Lock(3.1);
        internal static readonly ActionDef 恶狠狠毁荡_二段 = new ActionDef(50401) { ConeAngle = 120 }.Lock(3.1);
        internal static readonly ActionDef 制裁之光_P1 = new ActionDef(50722).Lock(3.1);
        internal static readonly ActionDef 超驱动 = new ActionDef(49739).Lock(2.1);

        // 魔神
        internal static readonly ActionDef 连环环陷阱_读条 = new ActionDef(47782).Lock(3.1);
        internal static readonly ActionDef 波动炮 = MagicHit(47784, 4);
        internal static readonly ActionDef 波动弹 = new ActionDef(47785).Knockback(72, ignoreImmunity: true);
        internal static readonly ActionDef 爆炸 = new ActionDef(47786, packetByHitCount: true);
        internal static readonly ActionDef 大爆炸 = new ActionDef(47787) { HitStatus = Statuses.伤害降低.Delay(0.63) };

        // 鬼神
        internal static readonly ActionDef 重力弹 = new ActionDef(47788);
        internal static readonly ActionDef 重力爆发 = new ActionDef(47789) { HitStatus = Statuses.伤害降低.Delay(0.63) };
        internal static readonly ActionDef 强重力 = new ActionDef(47791);
        internal static readonly ActionDef 岩石弹 = new ActionDef(47792);
        internal static readonly ActionDef 重力波 = new ActionDef(47793) { ConeAngle = 180, HitStatus = Statuses.伤害降低.Delay(0.63) };
        internal static readonly ActionDef 扑杀的神气 = new ActionDef(47794) { ConeAngle = 180, HitStatus = Statuses.伤害降低.Delay(0.63) };

        // 女神
        internal static readonly ActionDef 唰啦啦传送_读条 = new ActionDef(47801).Lock(3.1);
        internal static readonly ActionDef 唰啦啦传送 = new ActionDef(47802, packetByHitCount: true);
        internal static readonly ActionDef 圣母的神气 = new ActionDef(47797);
        internal static readonly ActionDef 睡魔的神气 = MagicHit(47798, 1);
        internal static readonly ActionDef 圣母颂 = new ActionDef(47795);
        internal static readonly ActionDef 懒惰的神气 = new ActionDef(47796);
    }
}
