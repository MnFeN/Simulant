using Simulant.Content.U7a.StatusDefs;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7a.ActionDefs
{
    internal static partial class Actions
    {
        internal static readonly ActionDef AutoAttack_P3 = new ActionDef(40264);
        internal static readonly ActionDef 地狱审判 = new ActionDef(40265).Lock(3.1);
        internal static readonly ActionDef 黑色光环 = new ActionDef(40290, packetByHitCount: true)
        {
            ConeAngle = 90
        }.Lock(3.1);

        internal static readonly ActionDef 延迟咏唱_递进 = new ActionDef(40269, targeting: ActionTargeting.Single)
        {
            HitStatus = Statuses.延迟咏唱_递进
        }.Lock(3.1);

        internal static readonly ActionDef 记忆终结 = new ActionDef(40300, targeting: ActionTargeting.Single).Lock(3.6);
        internal static readonly ActionDef 记忆终结_结算 = new ActionDef(40335);

        // P3-1 时间压缩·绝
        internal static readonly ActionDef 时间压缩ꞏ绝 = new ActionDef(40266).Lock(4.1);
        internal static readonly ActionDef 限速 = new ActionDef(40293).Lock(3.1);
        internal static readonly ActionDef 神速 = new ActionDef(40294);
        internal static readonly ActionDef 减速 = new ActionDef(40295);

        internal static readonly ActionDef 黑暗爆炎 = new ActionDef(40276, packetByHitCount: true);
        internal static readonly ActionDef 黑暗冰封 = new ActionDef(40279, packetByHitCount: true)
        {
            InnerRadius = 3
        };

        internal static readonly ActionDef 黑暗神圣 = new ActionDef(40277, packetByHitCount: true);
        internal static readonly ActionDef 罪熔毁_读条 = new ActionDef(40291);

        internal static readonly ActionDef 罪熔毁_初始 = new ActionDef(40235, packetByHitCount: true);
        internal static readonly ActionDef 罪熔毁_旋转 = new ActionDef(40292, packetByHitCount: true);
        internal static readonly ActionDef 暗影之眼 = new ActionDef(40278, packetByHitCount: true, targeting: ActionTargeting.Gaze)
        {
            Area = ActionArea.Circle(100)
        };

        internal static readonly ActionDef 黑暗狂水_分摊 = new ActionDef(40271, packetByHitCount: true);
        internal static readonly ActionDef 暗炎喷发_结算 = new ActionDef(40274, packetByHitCount: true);
        internal static readonly ActionDef 破盾一击_读条 = new ActionDef(40286).Lock(0.2);

        internal static readonly ActionDef 破盾一击_结算 = new ActionDef(40287, packetByHitCount: true).Lock(3.1);

        // P3-2 启示
        internal static readonly ActionDef 黑暗狂水_读条 = new ActionDef(40270, targeting: ActionTargeting.Single).Lock(3.1);
        internal static readonly ActionDef 黑暗狂水_点名 = new ActionDef(40272);
        internal static readonly ActionDef 启示_读条 = new ActionDef(40296).Lock(2.1);
        internal static readonly ActionDef 碎灵一击_读条 = new ActionDef(40288).Lock(0.2);
        internal static readonly ActionDef 碎灵一击_结算 = new ActionDef(40289).Lock(2.8).Knockback(173, 0.98, fromTarget: true);
        internal static readonly ActionDef 跳跃_暗 = new ActionDef(40117).Lock(1.1);
        internal static readonly ActionDef 暗炎喷发_读条 = new ActionDef(40273).Lock(3.1);

        internal static readonly ActionDef 启示_地火 = new ActionDef(40297, packetByHitCount: true);
        internal static readonly ActionDef 暗夜舞蹈_读条 = new ActionDef(40181).Lock(0.2);

        internal static readonly ActionDef 暗夜舞蹈_死刑 = new ActionDef(40182, packetByHitCount: true).Lock(2.8);
        internal static readonly ActionDef 暗夜舞蹈_跳跃 = new ActionDef(40183).Lock(3.3).Knockback(201);
        internal static readonly ActionDef 脉冲星震波 = new ActionDef(40282).Lock(3.1);
    }
}
