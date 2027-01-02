using Simulant.Content.U6a.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6a.ActionDefs
{
    internal static partial class Actions
    {
        // 双骑的普通攻击没有固定的追仇锁时长。
        internal static readonly ActionDef 阿代尔斐尔攻击 = new ActionDef(28531);
        internal static readonly ActionDef 格里诺攻击 = new ActionDef(28532);
        /// <summary>格里诺先倒下时，由仍在场的阿代尔斐尔起读。</summary>
        internal static readonly ActionDef 光辉剑的决意 = new ActionDef(25292);
        /// <summary>阿代尔斐尔先倒下时，由仍在场的格里诺起读。</summary>
        internal static readonly ActionDef 战争狂的决意 = new ActionDef(25293);
        /// <summary>阿代尔斐尔以自身为中心施放半径 80 米的范围攻击。</summary>
        internal static readonly ActionDef 至圣 = new ActionDef(25300).Lock(2.1);
        /// <summary>阿代尔斐尔以格里诺为目标的可打断治疗。</summary>
        internal static readonly ActionDef 至圣祥光 = new ActionDef(25296, interruptible: true);
        /// <summary>沙里贝尔以读条目标为中心施放半径 4 米的分摊，目标与圣盾猛击连线分别选取。</summary>
        internal static readonly ActionDef 苍穹炽焰 = new ActionDef(25309);

        /// <summary>骑士向最终接线者冲锋，沿途判定击倒。教皇厅和雷枪共用。</summary>
        internal static readonly ActionDef 圣盾猛击_突进 = new ActionDef(25297, packetByHitCount: true)
        {
            HitStatus = Statuses.击倒,
            KeepExistingHitStatus = true
        };
        /// <summary>突进后由木人播放的追加演出，击倒只在突进时结算。</summary>
        internal static readonly ActionDef 圣盾猛击_演出 = new ActionDef(25579, targeting: ActionTargeting.None);
        internal static readonly ActionDef 圣光剑舞_起手 = new ActionDef(25298).Lock(5.1);
        /// <summary>每次起手后连续六刀，分别按当时站位判定扇形命中。</summary>
        internal static readonly ActionDef 圣光剑舞_扇形 = new ActionDef(25299, packetByHitCount: true) { ConeAngle = 90 };
        /// <summary>阿代尔斐尔连续四次冲锋，沿途生成光明晶球。</summary>
        internal static readonly ActionDef 光芒剑_教皇厅 = new ActionDef(25294)
        {
            HitStatus = Statuses.伤害降低.Delay(11.0 / 30)
        };
        /// <summary>教皇厅和圣杖共用。每颗光明晶球独立读条，在自身周围 9 米内爆炸。</summary>
        internal static readonly ActionDef 明光散裂 = new ActionDef(25295, packetByHitCount: true)
        {
            HitStatus = Statuses.伤害降低.Delay(10.0 / 30)
        };
        /// <summary>在阿代尔斐尔的落点结算，只有首名承伤者以外的波及者受到 111 号击退。</summary>
        internal static readonly ActionDef 处刑 = new ActionDef(25301).Lock(2.1);

        internal static readonly ActionDef 格里诺回中 = new ActionDef(25321);
        internal static readonly ActionDef 多维空间斩_起读 = new ActionDef(25302).Lock(3.1);
        /// <summary>每轮从场中朝四名标记者各发一道直线，在射线与场地边界的交点生成次元裂缝。</summary>
        internal static readonly ActionDef 多维空间斩_直线 = new ActionDef(25303, packetByHitCount: true)
        {
            HitStatus = Statuses.魔法受伤加重,
            KeepExistingHitStatus = true
        };
        /// <summary>第二轮交换分散与分摊组，格里诺瞬发，随后仍有四道直线和一道扇形。</summary>
        internal static readonly ActionDef 多维空间斩_本体后续 = new ActionDef(25365).Lock(3.1);
        /// <summary>每轮朝未被直线点名的一组施放一次扇形分摊。</summary>
        internal static readonly ActionDef 多维空间斩_扇形 = new ActionDef(25582, packetByHitCount: true)
        {
            ConeAngle = 120,
            HitStatus = Statuses.魔法受伤加重,
            KeepExistingHitStatus = true
        };
        /// <summary>次元裂缝对自身连线的目标发动的单体攻击。</summary>
        internal static readonly ActionDef 次元波 = new ActionDef(25304)
        {
            HitStatus = Statuses.伤害降低.Delay(5.0 / 30)
        };
        /// <summary>次元裂缝以自身为中心爆炸，伤害半径为 70 米。</summary>
        internal static readonly ActionDef 次元引爆 = new ActionDef(25305, packetByHitCount: true)
        {
            HitStatus = Statuses.伤害降低.Delay(19.0 / 30)
        };
        /// <summary>格里诺周围 6 米内安全。命中者除加重外还要附加伤害降低。</summary>
        internal static readonly ActionDef 无维空间 = new ActionDef(25306, packetByHitCount: true)
        {
            OmenDelay = 4,
            HitStatus = Statuses.加重.Delay(34.0 / 30)
        }.Lock(3.1);
        /// <summary>格里诺周围 6 米内受击。命中者除加重外还要附加伤害降低。</summary>
        internal static readonly ActionDef 全维空间 = new ActionDef(25307, packetByHitCount: true)
        {
            OmenDelay = 4,
            HitStatus = Statuses.加重.Delay(34.0 / 30)
        }.Lock(3.1);
        /// <summary>格里诺从自身位置向外击退 16 米，教皇厅、圣杖和死刻共用。</summary>
        internal static readonly ActionDef 坚定信仰 = new ActionDef(25308).Lock(2.1).Knockback(169);

        internal static readonly ActionDef 天火_起读 = new ActionDef(25310);
        /// <summary>教皇厅和死刻共用。木人分别以每名队员为中心结算半径 10 米的圆。</summary>
        internal static readonly ActionDef 天火_分散 = new ActionDef(25311, packetByHitCount: true)
        {
            HitStatus = Statuses.火属性耐性大幅降低,
            KeepExistingHitStatus = true
        };
        /// <summary>每对未拉断的连线单独结算，用 <c>hits</c> 指定仍相连的两人。</summary>
        internal static readonly ActionDef 圣锁 = new ActionDef(25312, targeting: ActionTargeting.None)
        {
            HitStatus = Statuses.伤害降低.Delay(0.8, 0.17)
        };
    }
}
