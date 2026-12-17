using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6a.ActionDefs
{
    internal static partial class Actions
    {
        internal static readonly ActionDef 异史终结 = new ActionDef(29752, targeting: ActionTargeting.Party);

        internal static readonly ActionDef 阿斯卡隆之焰 = new ActionDef(28049);
        internal static readonly ActionDef 阿斯卡隆之冰 = new ActionDef(28050)
        {
            InnerRadius = 8
        };

        internal static readonly ActionDef 三剑一体_起手 = new ActionDef(28062);
        internal static readonly ActionDef 三剑一体_一仇暗刀 = new ActionDef(28063);
        internal static readonly ActionDef 三剑一体_二仇光刀 = new ActionDef(28064);
        internal static readonly ActionDef 三剑一体_最近引导 = new ActionDef(28065);

        internal static readonly ActionDef 百京核爆剑_读条 = new ActionDef(28059);
        internal static readonly ActionDef 百京核爆剑_初始地火 = new ActionDef(28060);
        internal static readonly ActionDef 百京核爆剑_后续地火 = new ActionDef(28061);

        internal static readonly ActionDef 死亡轮回剑_读条 = new ActionDef(28051);
        internal static readonly ActionDef 死亡轮回剑_挥剑 = new ActionDef(28052);
        internal static readonly ActionDef 死亡轮回剑_最后一击 = new ActionDef(28053);
        internal static readonly ActionDef 死亡轮回剑_红塔连击 = new ActionDef(28054);
        internal static readonly ActionDef 死亡轮回剑_蓝塔连击 = new ActionDef(28055);
        internal static readonly ActionDef 死亡轮回剑_漏塔 = new ActionDef(28056, targeting: ActionTargeting.Party);
        internal static readonly ActionDef 死亡轮回剑_左红塔 = new ActionDef(29453);
        internal static readonly ActionDef 死亡轮回剑_右红塔 = new ActionDef(29452);
        internal static readonly ActionDef 死亡轮回剑_蓝塔 = new ActionDef(29454);

        internal static readonly ActionDef 十亿核爆剑_读条 = new ActionDef(28057);
        internal static readonly ActionDef 十亿核爆剑_第一击 = new ActionDef(28058, targeting: ActionTargeting.Party);
        internal static readonly ActionDef 十亿核爆剑_第二击 = new ActionDef(28114, targeting: ActionTargeting.Party);
        internal static readonly ActionDef 十亿核爆剑_第三击 = new ActionDef(28115, targeting: ActionTargeting.Party);

        internal static readonly ActionDef 无尽顿悟剑_读条 = new ActionDef(28206);
        internal static readonly ActionDef 无尽顿悟剑_挥剑 = new ActionDef(28207);
        internal static readonly ActionDef 无尽顿悟剑_塔内攻击 = new ActionDef(28208);
        internal static readonly ActionDef 无尽顿悟剑_狂暴 = new ActionDef(28209, targeting: ActionTargeting.Party);
        internal static readonly ActionDef 无尽顿悟剑_左塔 = new ActionDef(29456);
        internal static readonly ActionDef 无尽顿悟剑_右塔 = new ActionDef(29455);
        internal static readonly ActionDef 无尽顿悟剑_后塔 = new ActionDef(29457);
    }
}
