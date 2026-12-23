using Simulant.Content.U7a.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7a.ActionDefs
{
    /// <summary>绝伊甸技能按首次出现的阶段登记。同一技能跨阶段共用一份定义。</summary>
    internal static partial class Actions
    {
        // P1-3 罪壤断
        internal static readonly ActionDef AutoAttack_P1 = new ActionDef(40116);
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
    }
}
