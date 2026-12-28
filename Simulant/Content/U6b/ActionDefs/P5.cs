using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6b.ActionDefs
{
    internal static partial class Actions
    {
        internal static readonly ActionDef P5登场M = new ActionDef(31621, targeting: ActionTargeting.Single).Lock(2.1);
        internal static readonly ActionDef P5登场F = new ActionDef(31622, targeting: ActionTargeting.Single).Lock(2.1);
        internal static readonly ActionDef AutoAttack_P5M = new ActionDef(31745, targeting: ActionTargeting.Single).Lock(0.1);
        internal static readonly ActionDef AutoAttack_P5F = new ActionDef(31746, targeting: ActionTargeting.Single).Lock(0.1);

        internal static readonly ActionDef[] 潜能量 =
        {
            new ActionDef(31624).Lock(3.1),
            new ActionDef(32788).Lock(3.1),
            new ActionDef(32789).Lock(3.1)
        };

        internal static readonly ActionDef 你好近处世界 = World(31625);
        internal static readonly ActionDef 近处世界传递 = World(31626);
        internal static readonly ActionDef 你好远处世界 = World(33040);
        internal static readonly ActionDef 远处世界传递 = World(33041);

        private static ActionDef World(uint id) => new ActionDef(id, packetByHitCount: true)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(5),
            KeepExistingHitStatus = true
        };

        // 首发和 P2 一样附加 4 秒魔法受伤加重，追击只造成伤害。
        internal static readonly ActionDef 太阳射线_P5M咏唱 = SolarRay(33196);
        internal static readonly ActionDef 太阳射线_P5F咏唱 = SolarRay(33197);
        internal static readonly ActionDef 太阳射线_P5M二段 = new ActionDef(31489, packetByHitCount: true).Lock(3.1);
        internal static readonly ActionDef 太阳射线_P5F二段 = new ActionDef(31490, packetByHitCount: true).Lock(3.1);

        internal static readonly ActionDef 探测式波动炮_P5右 = new ActionDef(31638, targeting: ActionTargeting.Single).Lock(3.1);
        internal static readonly ActionDef 探测式波动炮_P5左 = new ActionDef(31639, targeting: ActionTargeting.Single).Lock(3.1);

        internal static readonly ActionDef 盲信_读条 = new ActionDef(31623, targeting: ActionTargeting.Single).Lock(2.1);
        // 命中后立即向南推。假队友没有场地碰撞，直接以南墙汇聚点为终点。
        internal static readonly ActionDef 盲信 = new ActionDef(32626, packetByHitCount: true).Lock(1.1)
            .Knockback(79, delay: 0, ignoreImmunity: true, networkDestination: Scene.BlindFaithLanding);

        #region 一运
        internal static readonly ActionDef 生成外设 = new ActionDef(31628, targeting: ActionTargeting.Single).Lock(3.1);
        internal static readonly ActionDef 手臂归档 = new ActionDef(32630, targeting: ActionTargeting.Single).Lock(3.1);
        internal static readonly ActionDef 飞拳爆炸 = new ActionDef(31482).Lock(2.1);
        internal static readonly ActionDef 飞拳大爆炸 = new ActionDef(31483).Lock(2.1);
        internal static readonly ActionDef 超能脉冲_转转手 = new ActionDef(31600).Lock(0.6);
        internal static readonly ActionDef 超能脉冲_追击 = new ActionDef(31601).Lock(0.6);
        internal static readonly ActionDef 回旋式波动炮_右 = new ActionDef(31636) { OmenDelay = 8, ConeAngle = 210 }.Lock(3.1);
        internal static readonly ActionDef 回旋式波动炮_左 = new ActionDef(31637) { OmenDelay = 8, ConeAngle = 210 }.Lock(3.1);
        #endregion

        #region 二运
        internal static readonly ActionDef 西格玛波动炮读条 = new ActionDef(31603, targeting: ActionTargeting.Single).Lock(3.1);
        internal static readonly ActionDef 变形F = new ActionDef(32559, targeting: ActionTargeting.Single).Lock(2.1);
        internal static readonly ActionDef 西格玛液态变形 = new ActionDef(32560, targeting: ActionTargeting.Single).Lock(4.1);
        internal static readonly ActionDef 西格玛循环程序 = new ActionDef(31640, targeting: ActionTargeting.Single).Lock(3.1);
        internal static readonly ActionDef 西格玛波动炮 = new ActionDef(31604, packetByHitCount: true)
        {
            ConeAngle = 75,
            HitStatus = Statuses.魔法受伤加重.Duration(2),
            KeepExistingHitStatus = true
        };
        internal static readonly ActionDef 超能脉冲 = new ActionDef(31602, packetByHitCount: true)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(5),
            KeepExistingHitStatus = true
        }.Lock(2.1);
        internal static readonly ActionDef 清除记忆污染_双人 = new ActionDef(31493, packetByHitCount: true);
        internal static readonly ActionDef 背环激光 = new ActionDef(31631) { HitStatus = Statuses.伤害降低 }.Lock(0.6);
        internal static readonly ActionDef 背环激光_旋转 = new ActionDef(31632) { HitStatus = Statuses.伤害降低.Delay(0.49) }.Lock(0.6);
        #endregion

        #region 三运
        // 本体预告并演出两次相互垂直的扩散波动炮，伤害由每次两名木人各自判定。
        internal static readonly ActionDef 扩散波动炮_先前后 = new ActionDef(31643, targeting: ActionTargeting.Single).Lock(4.10);
        internal static readonly ActionDef 扩散波动炮_先左右 = new ActionDef(31644, targeting: ActionTargeting.Single).Lock(4.10);
        internal static readonly ActionDef 扩散波动炮_后前后 = new ActionDef(31607, targeting: ActionTargeting.Single).Lock(3.10);
        internal static readonly ActionDef 扩散波动炮_后左右 = new ActionDef(31608, targeting: ActionTargeting.Single).Lock(3.10);
        internal static readonly ActionDef 扩散波动炮_实际扇形 = new ActionDef(31609, packetByHitCount: true)
        {
            ConeAngle = 120,
            HitStatus = Statuses.伤害降低.Delay(0.18)
        };

        internal static readonly ActionDef 冲击波_四传读条 = new ActionDef(32374, targeting: ActionTargeting.Single).Lock(0.20);
        internal static readonly ActionDef 冲击波_四传 = new ActionDef(31641, targeting: ActionTargeting.Single).Lock(3.10);
        internal static readonly ActionDef 冲击波_四传连线 = new ActionDef(32373, packetByHitCount: true)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(5),
            KeepExistingHitStatus = true
        };
        #endregion
    }
}
