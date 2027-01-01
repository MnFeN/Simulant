using Simulant.Content.U7b.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7b.ActionDefs
{
    internal static partial class Actions
    {
        internal static readonly ActionDef 轰隆隆跺脚 = new ActionDef(47855);
        internal static readonly ActionDef 轰隆隆跺脚_塔 = new ActionDef(47856);
        internal static readonly ActionDef 大冲击 = new ActionDef(47857) { HitStatus = Statuses.伤害降低.Delay(0.63, 0.0444) };
        internal static readonly ActionDef 轰击 = new ActionDef(47874).Lock(3.1);
        internal static readonly ActionDef 轰击_分摊 = new ActionDef(47875);
        internal static readonly ActionDef 顶起 = new ActionDef(47877).Lock(3.1);
        internal static readonly ActionDef 顶起_判定 = new ActionDef(47878) { HitStatus = Statuses.伤害降低.Delay(0.47) };
        internal static readonly ActionDef 冰封_黄圈 = new ActionDef(47885) { HitStatus = Statuses.伤害降低.Delay(0.63) };
        internal static readonly ActionDef 冰封_放圈 = new ActionDef(47887).Lock(3.1);
        internal static readonly ActionDef 冰封_移动 = new ActionDef(47889).Lock(4.1);
    }
}
