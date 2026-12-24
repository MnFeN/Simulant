using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6b.ActionDefs
{
    internal static partial class Actions
    {
        internal static readonly ActionDef AutoAttack_P1 = new ActionDef(31741, targeting: ActionTargeting.Single).Lock(0.10);
        internal static readonly ActionDef 循环程序 = new ActionDef(31491, targeting: ActionTargeting.Single).Lock(2.10);
        internal static readonly ActionDef 清除记忆污染 = new ActionDef(31492, packetByHitCount: true).Lock(1.10);
        internal static readonly ActionDef 引爆记忆污染 = new ActionDef(31494, packetByHitCount: true, targeting: ActionTargeting.Party);
        internal static readonly ActionDef 冲击波_读条 = new ActionDef(31495, targeting: ActionTargeting.Single).Lock(0.20);
        internal static readonly ActionDef 冲击波 = new ActionDef(31496, targeting: ActionTargeting.Single).Lock(9.00);
        internal static readonly ActionDef 冲击波_末轮 = new ActionDef(31497, targeting: ActionTargeting.Single).Lock(3.10);
        internal static readonly ActionDef 冲击波_连线 = new ActionDef(31498, packetByHitCount: true)
        {
            HitStatus = Statuses.体力衰减
        }.Lock(1.10);
    }
}
