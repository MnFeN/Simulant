using Simulant.Content.U7a.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7a.ActionDefs
{
    internal static partial class Actions
    {
        // P5 普攻
        internal static readonly ActionDef AutoAttack_P5动作 = new ActionDef(40114);
        internal static readonly ActionDef AutoAttack_P5伤害 = new ActionDef(40115);

        // P5-1 光尘之剑
        internal static readonly ActionDef 光尘之剑 = new ActionDef(40306, targeting: ActionTargeting.Party).Lock(3.1);

        // 地火线由 Mechanics.地火线 组合，下面四个是其中的单个技能。
        internal static readonly ActionDef 光之波动_首段 = new ActionDef(40307);
        internal static readonly ActionDef 暗之波动_首段 = new ActionDef(40118);
        internal static readonly ActionDef 光之波动_推进 = new ActionDef(40308);
        internal static readonly ActionDef 暗之波动_推进 = new ActionDef(40309);

        internal static readonly ActionDef 死亡轮回_潘多拉读条 = new ActionDef(40310).Lock(3.1);

        internal static readonly ActionDef 死亡轮回_分摊1 = new ActionDef(40311)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(1)
        };

        internal static readonly ActionDef 死亡轮回_分摊2 = new ActionDef(40312)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(1)
        };

        // P5-2 复乐园
        internal static readonly ActionDef 复乐园 = new ActionDef(40319).Lock(3.1);
        internal static readonly ActionDef 光与暗的孤翼_暗读条 = new ActionDef(40233).Lock(0.2);
        internal static readonly ActionDef 光与暗的孤翼_光读条 = new ActionDef(40313).Lock(0.2);

        internal static readonly ActionDef 光与暗的孤翼_暗扇形 = new ActionDef(40315, packetByHitCount: true)
        {
            ConeAngle = 225,
            HitStatus = Statuses.物理受伤加重
        }.Lock(3.6);

        internal static readonly ActionDef 光与暗的孤翼_光扇形 = new ActionDef(40314, packetByHitCount: true)
        {
            ConeAngle = 225,
            HitStatus = Statuses.物理受伤加重
        }.Lock(3.6);

        internal static readonly ActionDef 光与暗的孤翼_近连线 = new ActionDef(39880, packetByHitCount: true)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(4).Delay(0.48)
        };

        internal static readonly ActionDef 光与暗的孤翼_远连线 = new ActionDef(39879, packetByHitCount: true)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(4).Delay(0.48)
        };

        internal static readonly ActionDef 爆炸_塔 = new ActionDef(40320)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(7).Delay(0.60)
        };

        internal static readonly ActionDef 大爆炸 = new ActionDef(40321, targeting: ActionTargeting.Party);

        // P5-3 星灵之剑
        internal static readonly ActionDef 星灵之剑_首轮 = new ActionDef(40316).Lock(2.1);
        internal static readonly ActionDef 星灵之剑_后续 = new ActionDef(40234).Lock(2.1);

        internal static readonly ActionDef 光之波涛_直线 = new ActionDef(40317)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(1)
        };

        internal static readonly ActionDef 暗之波涛_直线 = new ActionDef(40318)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(1)
        };

        internal static readonly ActionDef 光之波涛_余波 = new ActionDef(40119);
        internal static readonly ActionDef 暗之波涛_余波 = new ActionDef(40120);

        // 潘多拉魔盒、失乐园
        internal static readonly ActionDef 潘多拉魔盒 = new ActionDef(40326, targeting: ActionTargeting.Party).Lock(6.1);
        internal static readonly ActionDef 失乐园_读条 = new ActionDef(40327, targeting: ActionTargeting.None).Lock(13.8);
        internal static readonly ActionDef 失乐园_预兆 = new ActionDef(40328, targeting: ActionTargeting.Party);
    }
}
