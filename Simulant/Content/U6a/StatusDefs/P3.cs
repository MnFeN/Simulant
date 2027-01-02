using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6a.StatusDefs
{
    internal static partial class Statuses
    {
        internal static readonly StatusDef 龙人形态 = new StatusDef(2746);

        /// <summary>第一批起跳的三人，起跳前移除组号。对应的跳跃标记持续 9 秒。</summary>
        internal static readonly StatusDef 第一目标 = new StatusDef(3004);
        /// <summary>第二批起跳的两人，起跳前移除组号。对应的跳跃标记持续 19 秒。</summary>
        internal static readonly StatusDef 第二目标 = new StatusDef(3005);
        /// <summary>第三批起跳的三人，起跳前移除组号。对应的跳跃标记持续 30 秒。</summary>
        internal static readonly StatusDef 第三目标 = new StatusDef(3006);
        internal static readonly StatusDef 选定目标黑暗高跳 = new StatusDef(2755).Duration(9);
        internal static readonly StatusDef 选定目标黑暗破碎冲 = new StatusDef(2756).Duration(9);
        internal static readonly StatusDef 选定目标黑暗回避跳跃 = new StatusDef(2757).Duration(9);
    }
}
