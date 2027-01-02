using Simulant.Content.U6a.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6a.ActionDefs
{
    internal static partial class Actions
    {
        /// <summary>埃斯蒂尼安以自身为中心发动的范围攻击，命中附带 6 秒出血。</summary>
        internal static readonly ActionDef 苦闷怒嚎 = new ActionDef(26810)
        {
            HitStatus = Statuses.出血.Duration(6).Delay(38.0 / 30, 0.0444)
        };
        internal static readonly ActionDef 龙眼攻击 = new ActionDef(26811);
        internal static readonly ActionDef 龙眼就位 = new ActionDef(29050);
        /// <summary>阿尔菲诺攻击龙眼的第二个读条，第一击与双龙转场共用。</summary>
        internal static readonly ActionDef 阿尔菲诺_龙眼第二击 = new ActionDef(25585);
        internal static readonly ActionDef 阿尔菲诺_龙眼追击 = new ActionDef(25586);
        /// <summary>以奥尔什方连线的队员为中心，给 5 米内的队员和阿尔菲诺施加状态。</summary>
        internal static readonly ActionDef 盟友的思念 = new ActionDef(26821)
        {
            HitStatus = Statuses.盟友的思念
        };
        /// <summary>以伊塞勒连线的阿尔菲诺为中心，给他和 5 米内的队员施加状态。</summary>
        internal static readonly ActionDef 巫女的思念 = new ActionDef(26822)
        {
            HitStatus = Statuses.巫女的思念
        };

        /// <summary>两眼各自读条，结束后全队统一分配四名红爪和四名蓝牙。</summary>
        internal static readonly ActionDef 邪龙爪牙 = new ActionDef(26814).Lock(3.1);
        /// <summary>苍穹之珠（蓝球）被碰触后，以球心为中心结算半径 6 米的伤害。接触距离另行判定。</summary>
        internal static readonly ActionDef 耀星_接触 = new ActionDef(26815, packetByHitCount: true)
        {
            HitStatus = Statuses.火属性耐性大幅降低.Duration(12)
        };
        /// <summary>蓝球漏接时以球心为中心爆炸，半径 65 米。命中者另有火耐降低，保留已有火耐降低。</summary>
        internal static readonly ActionDef 耀星_失败 = new ActionDef(26816)
        {
            HitStatus = Statuses.伤害降低.Delay(0.8, 0.0444)
        };
        /// <summary>黄金之珠（黄球）被碰触后，以球心为中心结算半径 6 米的伤害。接触距离另行判定。</summary>
        internal static readonly ActionDef 核爆灾祸_接触 = new ActionDef(26817, packetByHitCount: true)
        {
            HitStatus = Statuses.火属性耐性大幅降低.Duration(12)
        };
        /// <summary>黄球漏接时以球心为中心爆炸，半径 65 米。命中者另有火耐降低，保留已有火耐降低。</summary>
        internal static readonly ActionDef 核爆灾祸_失败 = new ActionDef(26818)
        {
            HitStatus = Statuses.伤害降低.Delay(0.8, 0.0444)
        };
        /// <summary>双眼读条后，由两名分身连续发动四轮俯冲。</summary>
        internal static readonly ActionDef 幻象冲_起手 = new ActionDef(26819).Lock(3.1);
        /// <summary>每轮选两名不同的红爪，两个分身分别以各自的目标为中心结算半径 4 米的圆。</summary>
        internal static readonly ActionDef 幻象冲_俯冲 = new ActionDef(26820, packetByHitCount: true)
        {
            HitStatus = Statuses.突刺耐性降低
        };

        /// <summary>幻象冲结束后，仍可行动的眼各自读条，击破一只眼只会中断该眼的读条。</summary>
        internal static readonly ActionDef 愤怒波动 = new ActionDef(26813).Lock(3.1);
        /// <summary>量谱蓄满后，两眼分别以埃斯蒂尼安为目标施放。</summary>
        internal static readonly ActionDef 暗影侵蚀 = new ActionDef(26823);
        /// <summary>龙眼阶段量谱蓄满后，由恢复龙形的尼德霍格起读。</summary>
        internal static readonly ActionDef 绝命怒嚎_龙形 = new ActionDef(26402);
    }
}
