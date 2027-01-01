using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7b.StatusDefs
{
    internal static partial class Statuses
    {
        internal static readonly StatusDef 连环环陷阱 = new StatusDef(5078);

        // 两套状态均按北、西、南、东排列。转向时第二套箭头相对第一套顺时针转 90°。
        internal static readonly StatusDef[] 传送箭头 =
        {
            new StatusDef(4876), new StatusDef(4879), new StatusDef(4877), new StatusDef(4878)
        };
        internal static readonly StatusDef[] 转向箭头 =
        {
            new StatusDef(5079), new StatusDef(5082), new StatusDef(5080), new StatusDef(5081)
        };
        internal static readonly StatusDef 传送止步 = new StatusDef(2518).Duration(1);
        internal static readonly StatusDef 混乱 = new StatusDef(1283).Duration(6);
        internal static readonly StatusDef 睡眠 = new StatusDef(4894).Duration(6);
    }
}
