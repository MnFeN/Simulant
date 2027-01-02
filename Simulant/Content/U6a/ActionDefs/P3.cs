using Simulant.Content.U6a.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6a.ActionDefs
{
    internal static partial class Actions
    {
        internal static readonly ActionDef 场外攻击_近战 = new ActionDef(870);
        /// <summary>龙人形态的普通攻击沿当前朝向覆盖长 60 米、宽 3 米的矩形，可能波及其他队员。</summary>
        internal static readonly ActionDef 尼德霍格攻击 = new ActionDef(26416, packetByHitCount: true).Lock(1.1);
        internal static readonly ActionDef 灭绝之诗_本体 = new ActionDef(26376).Lock(5.1);
        internal static readonly ActionDef 灭绝之诗_伤害 = new ActionDef(26377);
        internal static readonly ActionDef 腾龙枪_本体 = new ActionDef(26379).Lock(2.1);
        internal static readonly ActionDef 腾龙枪_扇形 = new ActionDef(26380) { OmenDelay = 2.5f };
        /// <summary>起读时分配麻将组号，读完后再分配各组的跳跃类型。</summary>
        internal static readonly ActionDef 堕天龙炎冲 = new ActionDef(26381);

        // 跳跃与塔都附加 12 秒火耐降低，物理受伤加重另按跳跃 3 秒、塔 7 秒处理。
        /// <summary>分身跳向点名者，随后在原地放塔。</summary>
        internal static readonly ActionDef 黑暗高跳 = new ActionDef(26382, packetByHitCount: true)
        {
            HitStatus = Statuses.火属性耐性大幅降低.Duration(12)
        };
        /// <summary>分身跳向点名者，随后沿点名者锁定时的朝向往前 14 米放塔。</summary>
        internal static readonly ActionDef 黑暗破碎冲 = new ActionDef(26383, packetByHitCount: true)
        {
            HitStatus = Statuses.火属性耐性大幅降低.Duration(12)
        }.Knockback(111, fromTarget: true);
        /// <summary>分身跳向点名者，随后沿点名者锁定时的朝向往后 14 米放塔。</summary>
        internal static readonly ActionDef 黑暗回避跳跃 = new ActionDef(26384, packetByHitCount: true)
        {
            HitStatus = Statuses.火属性耐性大幅降低.Duration(12)
        };
        /// <summary>麻将跳跃后的单人塔，读条 2.2 秒。</summary>
        internal static readonly ActionDef 黑暗龙炎冲_麻将塔 = new ActionDef(26385, packetByHitCount: true)
        {
            HitStatus = Statuses.火属性耐性大幅降低.Duration(12)
        };
        /// <summary>分身在塔位起读时锁定朝向，沿该方向判定长 62 米、宽 8 米的直线。</summary>
        internal static readonly ActionDef 武神枪 = new ActionDef(26378, packetByHitCount: true)
        {
            OmenDelay = 3.5f,
            HitStatus = Statuses.伤害降低.Delay(26.0 / 30)
        };

        /// <summary>先锐牙大回旋（圆形），后邪尾大回旋（月环）。</summary>
        internal static readonly ActionDef 牙尾连旋 = new ActionDef(26386);
        /// <summary>先邪尾大回旋（月环），后锐牙大回旋（圆形）。</summary>
        internal static readonly ActionDef 尾牙连旋 = new ActionDef(26387);
        /// <summary>连旋期间以一名队员为中心结算半径 6 米的分摊。</summary>
        internal static readonly ActionDef 暴君之瞳 = new ActionDef(26388, packetByHitCount: true);
        internal static readonly ActionDef 锐牙大回旋 = new ActionDef(26389, packetByHitCount: true)
        {
            HitStatus = Statuses.伤害降低.Delay(26.0 / 30)
        }.Lock(3.1).Knockback(1);
        internal static readonly ActionDef 邪尾大回旋 = new ActionDef(26390, packetByHitCount: true)
        {
            InnerRadius = 8,
            HitStatus = Statuses.伤害降低.Delay(26.0 / 30)
        }.Lock(3.1).Knockback(1);

        /// <summary>四塔阶段的单人塔，读条 4.7 秒，与麻将塔共用预兆。</summary>
        internal static readonly ActionDef 黑暗龙炎冲_一人塔 = new ActionDef(26391, packetByHitCount: true)
        {
            HitStatus = Statuses.火属性耐性大幅降低.Duration(12)
        };
        internal static readonly ActionDef 黑暗龙炎冲_二人塔 = new ActionDef(26392, packetByHitCount: true)
        {
            HitStatus = Statuses.火属性耐性大幅降低.Duration(12)
        };
        internal static readonly ActionDef 黑暗龙炎冲_三人塔 = new ActionDef(26393, packetByHitCount: true)
        {
            HitStatus = Statuses.火属性耐性大幅降低.Duration(12)
        };
        internal static readonly ActionDef 黑暗龙炎冲_四人塔 = new ActionDef(26394, packetByHitCount: true)
        {
            HitStatus = Statuses.火属性耐性大幅降低.Duration(12)
        };
        /// <summary>由木人以漏塔位置为中心追加半径 100 米的范围攻击。</summary>
        internal static readonly ActionDef 黑暗龙炎冲_漏塔 = new ActionDef(26395, packetByHitCount: true)
        {
            HitStatus = Statuses.伤害降低.Delay(19.0 / 30, 0.0444)
        };
        /// <summary>本体与一名分身各自追踪一条线，分别以最终接线者为中心结算半径 5 米的圆。</summary>
        internal static readonly ActionDef 追魂炮 = new ActionDef(26396, packetByHitCount: true);
        internal static readonly ActionDef 绝命怒嚎_龙人 = new ActionDef(29750);
    }
}
