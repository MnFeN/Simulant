using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6b.ActionDefs
{
    internal static partial class Actions
    {
        internal static readonly ActionDef 防御程序M = new ActionDef(31552).Lock(2.1);
        internal static readonly ActionDef 防御程序F = new ActionDef(31553).Lock(2.1);
        internal static readonly ActionDef 太阳射线M = SolarRay(32362);
        internal static readonly ActionDef 太阳射线F = SolarRay(32363);
        internal static readonly ActionDef AutoAttack_P2M = new ActionDef(31742, targeting: ActionTargeting.Single).Lock(0.1);
        internal static readonly ActionDef AutoAttack_P2F = new ActionDef(31743, targeting: ActionTargeting.Single).Lock(0.1);

        internal static readonly ActionDef 协作程序PT_M = new ActionDef(31550, targeting: ActionTargeting.Single).Lock(3.1);
        internal static readonly ActionDef 协作程序PT_F = new ActionDef(31551, targeting: ActionTargeting.Single).Lock(3.1);

        internal static readonly ActionDef 变形M2F = new ActionDef(31515, targeting: ActionTargeting.Single).Lock(2.1);
        internal static readonly ActionDef 变形F2M = new ActionDef(31516, targeting: ActionTargeting.Single).Lock(2.1);
        internal static readonly ActionDef 液态变形F2M = new ActionDef(31517, targeting: ActionTargeting.Single).Lock(4.1);
        internal static readonly ActionDef 液态变形M2F = new ActionDef(31518, targeting: ActionTargeting.Single).Lock(4.1);
        internal static readonly ActionDef 变形演出6 = new ActionDef(31519, targeting: ActionTargeting.Single).Lock(2.1);

        internal static readonly ActionDef 欧米茄烈炎 = new ActionDef(31535, packetByHitCount: true)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(2),
            KeepExistingHitStatus = true
        };

        internal static readonly ActionDef 聚光灯 = new ActionDef(31536, packetByHitCount: true)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(2),
            KeepExistingHitStatus = true
        };

        internal static readonly ActionDef 协作程序LB_M = new ActionDef(31544, targeting: ActionTargeting.Single).Lock(3.1);
        internal static readonly ActionDef 协作程序LB_F = new ActionDef(31545, targeting: ActionTargeting.Single).Lock(3.1);
        internal static readonly ActionDef 欧米茄刀光剑舞_读条M = new ActionDef(31540, targeting: ActionTargeting.Single).Lock(0.2);
        internal static readonly ActionDef 欧米茄刀光剑舞_读条F = new ActionDef(31541, targeting: ActionTargeting.Single).Lock(0.2);
        internal static readonly ActionDef 欧米茄刀光剑舞_演出M = new ActionDef(31542, targeting: ActionTargeting.None).Lock(5.1);
        internal static readonly ActionDef 欧米茄刀光剑舞_演出F = new ActionDef(31543, targeting: ActionTargeting.None).Lock(5.1);
        internal static readonly ActionDef 欧米茄刀光剑舞 = new ActionDef(32629, packetByHitCount: true)
        {
            ConeAngle = 90,
            HitStatus = Statuses.物理受伤加重
        };
        internal static readonly ActionDef 欧米茄射手天箭 = new ActionDef(31539, packetByHitCount: true)
        {
            OmenDelay = 5,
            HitStatus = Statuses.伤害降低
        }.Lock(5.1);

        internal static readonly ActionDef 欧米茄陨石流星_读条 = new ActionDef(31537, targeting: ActionTargeting.Single).Lock(5.1);
        internal static readonly ActionDef 欧米茄陨石流星 = new ActionDef(31538, packetByHitCount: true);
        internal static readonly ActionDef 宇宙记忆_M = new ActionDef(31522, targeting: ActionTargeting.Single).Lock(3.1);
        internal static readonly ActionDef 宇宙记忆_F = new ActionDef(31523, targeting: ActionTargeting.Single).Lock(3.1);
        internal static readonly ActionDef 宇宙记忆 = new ActionDef(31524).Lock(1.1);

        internal static readonly ActionDef 欧米茄武装戍卫 = new ActionDef(31556, targeting: ActionTargeting.Single).Lock(2.1);
        internal static readonly ActionDef 激光骤雨 = new ActionDef(31557);
        internal static readonly ActionDef 双子退场M = new ActionDef(31506, targeting: ActionTargeting.Single).Lock(2.1);
        internal static readonly ActionDef 双子退场F = new ActionDef(31507, targeting: ActionTargeting.Single).Lock(2.1);

        internal static readonly ActionDef 双子合体F = new ActionDef(31561, targetCapacity: 8).Lock(1.1);
        internal static readonly ActionDef 双子合体M = new ActionDef(31562, targetCapacity: 8).Lock(1.1);
        internal static readonly ActionDef 双子融合 = new ActionDef(31563, targeting: ActionTargeting.Single).Lock(3.1);
        internal static readonly ActionDef 欧米茄登场 = new ActionDef(31564, targeting: ActionTargeting.Single).Lock(3.1);
        internal static readonly ActionDef 巨能爆散 = new ActionDef(31566, packetByHitCount: true) { HitStatus = Statuses.伤害降低 }.Lock(2.1);
        internal static readonly ActionDef 狙击式波动炮 = Sniper(31571);
        internal static readonly ActionDef 狙击式大功率波动炮 = Sniper(31572);

        private static ActionDef SolarRay(uint id) => new ActionDef(id, packetByHitCount: true)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(4),
            KeepExistingHitStatus = true
        }.Lock(3.1);

        private static ActionDef Sniper(uint id)
            => new ActionDef(id, packetByHitCount: true)
            {
                HitStatus = Statuses.魔法受伤加重.Duration(2),
                KeepExistingHitStatus = true
            };
    }
}
