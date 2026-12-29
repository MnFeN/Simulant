using Simulant.Simulation.Runtime;
using Simulant.Content.U7b.StatusDefs;

namespace Simulant.Content.U7b.ActionDefs
{
    internal static partial class Actions
    {
        /// <summary>用于 P1、P2、P4 的凯夫卡及 P3 的卡奥斯。</summary>
        internal static readonly ActionDef AutoAttack_通用 = new ActionDef(49746).Lock(0.1);

        internal static readonly ActionDef 真冰 = new ActionDef(47768) { ConeAngle = 90, HitStatus = Statuses.伤害降低.Delay(0.62) };
        internal static readonly ActionDef 假冰_预兆 = new ActionDef(47771) { ConeAngle = 90 };
        internal static readonly ActionDef 假冰_伤害 = new ActionDef(47774) { ConeAngle = 90, HitStatus = Statuses.伤害降低.Delay(0.62) };
        internal static readonly ActionDef 真雷 = new ActionDef(47775) { HitStatus = Statuses.伤害降低.Delay(0.62) };
        internal static readonly ActionDef 假雷_预兆 = new ActionDef(47776);
        internal static readonly ActionDef 假雷_伤害 = new ActionDef(47777) { HitStatus = Statuses.伤害降低.Delay(0.62) };
    }
}
