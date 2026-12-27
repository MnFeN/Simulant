using Simulant.Content.U7a.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7a.ActionDefs
{
    /// <summary>绝伊甸技能按首次出现的阶段登记。同一技能跨阶段共用一份定义。</summary>
    internal static partial class Actions
    {
        internal static readonly ActionDef AutoAttack_P1 = new ActionDef(40116);
        internal static readonly ActionDef 瞬移_P1 = new ActionDef(40173, targeting: ActionTargeting.None).Lock(2.44);
        internal static readonly ActionDef 光焰圆光 = new ActionDef(40170)
        {
            HitStatus = Statuses.出血
        }.Lock(2.44);

        internal static readonly ActionDef 光焰圆光_狂暴 = new ActionDef(40128);

        internal static readonly ActionDef 连锁爆印铭刻 = new ActionDef(40168).LockedWhenCasting(false).Lock(2.44);
        internal static readonly ActionDef 爆印 = new ActionDef(40169, targetCapacity: 1);

        // P1-1 暴风破
        internal static readonly ActionDef 暴风破_分摊读条 = new ActionDef(40144).Lock(3.44);
        internal static readonly ActionDef 暴风破_分散读条 = new ActionDef(40148).Lock(3.44);
        internal static readonly ActionDef 暴风破_首段 = new ActionDef(40145, targetCapacity: 1)
        {
            ConeAngle = 23,
            HitStatus = Statuses.物理受伤加重.Duration(1.956f)
        };

        internal static readonly ActionDef 暴风破_后续 = new ActionDef(40146)
        {
            ConeAngle = 23
        };

        internal static readonly ActionDef 罪炎_暴风破 = new ActionDef(40147)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(1.956f)
        };

        internal static readonly ActionDef 罪雷_暴风破 = new ActionDef(40149, targetCapacity: 1)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(1.956f)
        };

        // P1-2 乐园绝技
        internal static readonly ActionDef 乐园绝技_分摊读条 = new ActionDef(40154).Lock(3.1);
        internal static readonly ActionDef 乐园绝技_分散读条 = new ActionDef(40155).Lock(3.1);
        internal static readonly ActionDef 爆破领域_读条 = new ActionDef(40158);
        internal static readonly ActionDef 爆破领域 = new ActionDef(40157).Lock(2.44);
        internal static readonly ActionDef 罪爆炎 = new ActionDef(40159)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(1.956f)
        };

        internal static readonly ActionDef 罪暴雷 = new ActionDef(40160, targetCapacity: 1)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(1.956f)
        };

        internal static readonly ActionDef 暴风破_分身分摊读条 = new ActionDef(40329).Lock(3.44);
        internal static readonly ActionDef 暴风破_分身分散读条 = new ActionDef(40330).Lock(3.44);
        internal static readonly ActionDef 光轮召唤_火 = new ActionDef(40150).Lock(2.44);
        internal static readonly ActionDef 光轮召唤_雷 = new ActionDef(40151).Lock(2.44);
        internal static readonly ActionDef 燃烧击_光轮雷 = new ActionDef(40163).Lock(4.1);
        internal static readonly ActionDef 雷燃爆_光轮 = new ActionDef(40164);
        internal static readonly ActionDef 燃烧击_光轮火 = new ActionDef(40161).Lock(4.1);
        internal static readonly ActionDef 火燃爆_光轮 = new ActionDef(40162);
        internal static readonly ActionDef 光炎_小 = new ActionDef(40152).Lock(2.1);
        internal static readonly ActionDef 光炎_大 = new ActionDef(40153).Lock(2.1);
        internal static readonly ActionDef 罪壤刺 = new ActionDef(40165).Lock(0.6);
        internal static readonly ActionDef 急冲刺_光轮 = new ActionDef(40166).Lock(3.1);
        internal static readonly ActionDef 罪炎_光轮 = new ActionDef(40167)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(1.956f)
        };

        // P1-3 罪壤断
        internal static readonly ActionDef 罪壤断_火读条 = new ActionDef(40137).Lock(0.6);
        internal static readonly ActionDef 罪壤断_雷读条 = new ActionDef(40140).Lock(0.6);
        internal static readonly ActionDef 浮游拘束 = new ActionDef(40171).Lock(2.1);
        internal static readonly ActionDef 浮游拘束_追加 = new ActionDef(40172);
        internal static readonly ActionDef 急冲刺_火 = new ActionDef(40138).Lock(3.1);
        internal static readonly ActionDef 急冲刺_雷 = new ActionDef(40141).Lock(3.1);

        internal static readonly ActionDef 罪烈焰 = new ActionDef(40156)
        {
            ConeAngle = 90,
            HitStatus = Statuses.魔法受伤加重.Duration(3.955f)
        };

        internal static readonly ActionDef 罪雷 = new ActionDef(40142)
        {
            HitStatus = Statuses.魔法受伤加重.Duration(3.955f)
        };

        internal static readonly ActionDef 弓形冲波 = new ActionDef(40143, targetCapacity: 1)
        {
            ConeAngle = 120,
            HitStatus = Statuses.魔法受伤加重.Duration(3.955f)
        };

        // P1-4 爆炸塔
        internal static readonly ActionDef 燃烧击_火 = new ActionDef(40129).Lock(4.1);
        internal static readonly ActionDef 燃烧击_雷 = new ActionDef(40133).Lock(4.1);
        internal static readonly ActionDef 火燃爆_塔 = new ActionDef(40130);
        internal static readonly ActionDef 雷燃爆_塔 = new ActionDef(40134);

        // 按踩塔人数从一人到四人排列。
        internal static readonly ActionDef[] 爆炸_火塔 =
        {
            new ActionDef(40131, targetCapacity: 1), new ActionDef(40122), new ActionDef(40123), new ActionDef(40124)
        };

        internal static readonly ActionDef[] 爆炸_雷塔 =
        {
            new ActionDef(40135, targetCapacity: 1), new ActionDef(40125), new ActionDef(40126), new ActionDef(40127)
        };
    }
}
