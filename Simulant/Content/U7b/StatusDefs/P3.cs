using Simulant.Simulation.Runtime;
using Simulant.Simulation.Runtime.PlayerActions;

namespace Simulant.Content.U7b.StatusDefs
{
    internal static partial class Statuses
    {
        internal static readonly StatusDef 求战α = new StatusDef(4193);
        internal static readonly StatusDef 求战β = new StatusDef(4195);
        internal static readonly StatusDef 应战α = new StatusDef(4192)
            .OnOutgoingAbility(context => context.Target.HasStatus(求战β) ? PlayerAbilityResolution.Ineffective : PlayerAbilityResolution.Normal);
        internal static readonly StatusDef 应战β = new StatusDef(4194)
            .OnOutgoingAbility(context => context.Target.HasStatus(求战α) ? PlayerAbilityResolution.Ineffective : PlayerAbilityResolution.Normal);

        internal static readonly StatusDef 混沌之炎_P3 = new StatusDef(1600);
        internal static readonly StatusDef 混沌之水_P3 = new StatusDef(1601);
        internal static readonly StatusDef 混沌之风 = new StatusDef(1602).Duration(68.0f);
        internal static readonly StatusDef 混沌之逆风 = new StatusDef(1603).Duration(68.0f);
        internal static readonly StatusDef 风属性耐性大幅降低 = new StatusDef(1052).Duration(1.0f);
        internal static readonly StatusDef 幻化 = new StatusDef(2273);
        internal static readonly StatusDef 放大 = new StatusDef(2536).Param(0x1FA);
        internal static readonly StatusDef 冻结 = new StatusDef(3480).Duration(3);
        internal static readonly StatusDef 泥土 = new StatusDef(1604).Duration(14);
        internal static readonly StatusDef 混沌之土 = new StatusDef(5454);
        internal static readonly StatusDef 第一目标 = new StatusDef(3004);
        internal static readonly StatusDef 第二目标 = new StatusDef(3005);
        internal static readonly StatusDef 第三目标 = new StatusDef(3006);
        internal static readonly StatusDef 无之侵蚀 = new StatusDef(5452).Param(1);
        internal static readonly StatusDef 无之腐蚀 = new StatusDef(5453);
        internal static readonly StatusDef 土属性耐性大幅降低 = new StatusDef(3372).Duration(2);
    }
}
