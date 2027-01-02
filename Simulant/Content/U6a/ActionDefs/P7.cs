using Simulant.Content.U6a.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6a.ActionDefs
{
    internal static partial class Actions
    {
        /// <summary>阿尔菲诺在龙眼阶段的第一击，双龙转场时也用此动作攻击左眼。</summary>
        internal static readonly ActionDef 阿尔菲诺_龙眼 = new ActionDef(25584);
        /// <summary>双龙转入龙威骑神时的范围伤害，命中附带出血。挡枪阶段另用枪实体的两种冲击波。</summary>
        internal static readonly ActionDef 冲击波 = new ActionDef(29156)
        {
            HitStatus = Statuses.出血
        };
        internal static readonly ActionDef 邪龙之眼吸收 = new ActionDef(25587);
        internal static readonly ActionDef 龙眼吸收_第一颗 = new ActionDef(29365);
        internal static readonly ActionDef 龙眼吸收_第二颗 = new ActionDef(25588);
        internal static readonly ActionDef 异史终结 = new ActionDef(29752);

        internal static readonly ActionDef 阿斯卡隆之焰 = new ActionDef(28049, packetByHitCount: true);
        internal static readonly ActionDef 阿斯卡隆之冰 = new ActionDef(28050, packetByHitCount: true)
        {
            InnerRadius = 8
        };

        internal static readonly ActionDef 三剑一体_起手 = new ActionDef(28062).Lock(1.1);
        internal static readonly ActionDef 三剑一体_一仇暗刀 = new ActionDef(28063, packetByHitCount: true);
        internal static readonly ActionDef 三剑一体_二仇光刀 = new ActionDef(28064, packetByHitCount: true);
        internal static readonly ActionDef 三剑一体_最近引导 = new ActionDef(28065, packetByHitCount: true);

        internal static readonly ActionDef 百京核爆剑_读条 = new ActionDef(28059).Lock(4.1);
        internal static readonly ActionDef 百京核爆剑_初始地火 = new ActionDef(28060);
        internal static readonly ActionDef 百京核爆剑_后续地火 = new ActionDef(28061);

        internal static readonly ActionDef 死亡轮回剑_读条 = new ActionDef(28051).Lock(2.1);
        internal static readonly ActionDef 死亡轮回剑_挥剑 = new ActionDef(28052).Lock(1.1);
        internal static readonly ActionDef 死亡轮回剑_最后一击 = new ActionDef(28053).Lock(2.1);
        internal static readonly ActionDef 死亡轮回剑_左右塔连击 = new ActionDef(28054, packetByHitCount: true);
        internal static readonly ActionDef 死亡轮回剑_后塔连击 = new ActionDef(28055, packetByHitCount: true);
        internal static readonly ActionDef 死亡轮回剑_漏塔 = new ActionDef(28056, packetByHitCount: true);
        internal static readonly ActionDef 死亡轮回剑_左塔 = new ActionDef(29453, packetByHitCount: true) { OmenDelay = 2 };
        internal static readonly ActionDef 死亡轮回剑_右塔 = new ActionDef(29452, packetByHitCount: true) { OmenDelay = 1 };
        internal static readonly ActionDef 死亡轮回剑_后塔 = new ActionDef(29454, packetByHitCount: true) { OmenDelay = 3 };

        internal static readonly ActionDef 十亿核爆剑_读条 = new ActionDef(28057).Lock(4.1);
        internal static readonly ActionDef 十亿核爆剑_第一击 = new ActionDef(28058) { OmenDelay = 1.8f };
        internal static readonly ActionDef 十亿核爆剑_第二击 = new ActionDef(28114) { OmenDelay = 3.6f };
        internal static readonly ActionDef 十亿核爆剑_第三击 = new ActionDef(28115) { OmenDelay = 5.4f };

        internal static readonly ActionDef 无尽顿悟剑_读条 = new ActionDef(28206).Lock(3.1);
        internal static readonly ActionDef 无尽顿悟剑_挥剑 = new ActionDef(28207).Lock(3.1);
        internal static readonly ActionDef 无尽顿悟剑_塔内攻击 = new ActionDef(28208, packetByHitCount: true);
        internal static readonly ActionDef 无尽顿悟剑_狂暴 = new ActionDef(28209);
        internal static readonly ActionDef 无尽顿悟剑_左塔 = new ActionDef(29456, packetByHitCount: true) { OmenDelay = 2 };
        internal static readonly ActionDef 无尽顿悟剑_右塔 = new ActionDef(29455, packetByHitCount: true) { OmenDelay = 1 };
        internal static readonly ActionDef 无尽顿悟剑_后塔 = new ActionDef(29457, packetByHitCount: true) { OmenDelay = 3 };
    }
}
