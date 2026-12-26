using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6b.ActionDefs
{
    internal static partial class Actions
    {
        internal static readonly ActionDef AutoAttack_P1 = new ActionDef(31741, targeting: ActionTargeting.Single).Lock(0.10);
        /// <summary>循环程序开场读条</summary>
        internal static readonly ActionDef 循环程序 = new ActionDef(31491, targeting: ActionTargeting.Single).Lock(2.10);
        /// <summary>记忆污染塔判定</summary>
        internal static readonly ActionDef 清除记忆污染 = new ActionDef(31492, packetByHitCount: true).Lock(1.10);
        /// <summary>记忆污染塔失误爆炸</summary>
        internal static readonly ActionDef 引爆记忆污染 = new ActionDef(31494, packetByHitCount: true)
        {
            HitStatus = Statuses.伤害降低.Delay(0.8)
        };
        internal static readonly ActionDef 冲击波_读条 = new ActionDef(31495, targeting: ActionTargeting.Single).Lock(0.20);
        internal static readonly ActionDef 冲击波 = new ActionDef(31496, targeting: ActionTargeting.Single).Lock(9.00);
        internal static readonly ActionDef 冲击波_末轮 = new ActionDef(31497, targeting: ActionTargeting.Single).Lock(3.10);
        internal static readonly ActionDef 冲击波_连线 = new ActionDef(31498, packetByHitCount: true)
        {
            HitStatus = Statuses.体力衰减
        }.Lock(1.10);


        /// <summary>全能之主开场读条</summary>
        internal static readonly ActionDef 全能之主 = new ActionDef(31499, targeting: ActionTargeting.Single).Lock(2.10);
        /// <summary>玩家脚下黄圈。</summary>
        internal static readonly ActionDef 导弹命中P_黄圈 = new ActionDef(31500, packetByHitCount: true)
        {
            HitStatus = Statuses.伤害降低
        };
        /// <summary>初始可见范围的扇形读条及判定。</summary>
        internal static readonly ActionDef 火炎放射_初始读条 = new ActionDef(31501, packetByHitCount: true)
        {
            HitStatus = Statuses.伤害降低
        };
        /// <summary>后续的旋转扇形，不含初始判定。</summary>
        internal static readonly ActionDef 火炎放射_后续旋转 = new ActionDef(32368, packetByHitCount: true)
        {
            OmenDelay = 2,
            HitStatus = Statuses.伤害降低
        };
        internal static readonly ActionDef 跟踪导弹P_分散圆形 = new ActionDef(31502, packetByHitCount: true)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(2.00f)
        };
        internal static readonly ActionDef 大功率波动炮P_分摊激光 = new ActionDef(31503, packetByHitCount: true)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(2.00f)
        };
        internal static readonly ActionDef 扩散波动炮P_扇形死刑 = new ActionDef(31504, packetByHitCount: true)
        {
            ConeAngle = 120,
            HitStatus = Statuses.魔法受伤加重.Duration(2.00f)
        };
        internal static readonly ActionDef 波动炮P_六人激光 = new ActionDef(31505, packetByHitCount: true)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(10.00f)
        };
        internal static readonly ActionDef 原子射线 = new ActionDef(31480).Lock(3.10);
    }
}
