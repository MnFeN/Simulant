using Simulant.Simulation.Runtime;
using Simulant.Simulation.Runtime.PlayerActions;

namespace Simulant.Content.U6b.StatusDefs
{
    internal static partial class Statuses
    {
        internal static readonly StatusDef 欧米茄M_P2 = new StatusDef(3454);

        // 防护程序按双子当前形态使攻击无效，一运变形后随之交换。挑衅仍然生效。
        internal static readonly StatusDef 防护程序M = new StatusDef(3499)
            .OnOutgoingAbility(context => context.Target.HasStatus(欧米茄M_P2)
                ? PlayerAbilityResolution.Ineffective : PlayerAbilityResolution.Normal);
        internal static readonly StatusDef 防护程序F = new StatusDef(3500)
            .OnOutgoingAbility(context => context.Target.HasStatus(欧米茄F)
                ? PlayerAbilityResolution.Ineffective : PlayerAbilityResolution.Normal);

        internal static readonly StatusDef 猎物 = new StatusDef(562).Duration(8);
        internal static readonly StatusDef 物理受伤加重 = new StatusDef(2940).Duration(2);

        internal static readonly StatusDef 武装戍卫 = new StatusDef(2397);
        // 武装戍卫保护 F 期间直伤归零，蛊毒法等独立状态仍能施加。
        internal static readonly StatusDef 无敌_P2 = new StatusDef(671)
            .OnIncomingAbility(_ => PlayerAbilityResolution.ZeroDamage);

        internal static readonly StatusDef 狙击式波动炮 = new StatusDef(3425).Duration(19);
        internal static readonly StatusDef 狙击式大功率波动炮 = new StatusDef(3426).Duration(19);
    }
}
