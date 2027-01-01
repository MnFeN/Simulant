using Simulant.Content.U7b.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7b.ActionDefs
{
    internal static partial class Actions
    {
        internal static readonly ActionDef 响亮亮耳光_分摊 = new ActionDef(47846);
        internal static readonly ActionDef 响亮亮耳光_职能 = new ActionDef(47847);
        internal static readonly ActionDef 响亮亮耳光_侧面 = new ActionDef(47848) { HitStatus = Statuses.伤害降低.Delay(0.167) };
        internal static readonly ActionDef 响亮亮耳光_场中 = new ActionDef(47849) { HitStatus = Statuses.伤害降低.Delay(0.167) };
        internal static readonly ActionDef 重冲击 = new ActionDef(47850) { ConeAngle = 60, HitStatus = Statuses.魔法受伤加重.Duration(2) };
        internal static readonly ActionDef 冲击波_职能 = new ActionDef(47851) { ConeAngle = 60, HitStatus = Statuses.魔法受伤加重.Duration(2) };
        internal static readonly ActionDef 本色出演的我_第一次 = new ActionDef(47852);
        internal static readonly ActionDef 本色出演的我_第二次 = new ActionDef(47853);
        internal static readonly ActionDef 本色出演的我_直条 = new ActionDef(47854) { OmenDelay = 4, HitStatus = Statuses.伤害降低.Delay(0.167) };
        internal static readonly ActionDef 本色出演的我_第一次收尾 = new ActionDef(50362);
        internal static readonly ActionDef 本色出演的我_第二次收尾 = new ActionDef(50483);
        internal static readonly ActionDef 诅咒敕令 = new ActionDef(47873) { OmenDelay = 4 }.Lock(3.1);
        internal static readonly ActionDef 白洞 = new ActionDef(48486).Lock(3.1);
    }
}
