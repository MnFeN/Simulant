using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6b.StatusDefs
{
    internal static partial class Statuses
    {
        internal static readonly StatusDef 第一目标 = new StatusDef(3004);
        internal static readonly StatusDef 第二目标 = new StatusDef(3005);
        internal static readonly StatusDef 第三目标 = new StatusDef(3006);
        internal static readonly StatusDef 第四目标 = new StatusDef(3451);
        internal static readonly StatusDef[] 目标序号 = { 第一目标, 第二目标, 第三目标, 第四目标 };
        internal static readonly StatusDef 循环程序 = new StatusDef(3456);

        internal static readonly StatusDef 破灭之印_贰 = new StatusDef(2534)
        {
            Seconds = 11.00f
        };

        internal static readonly StatusDef 死亡宣告 = new StatusDef(2519)
        {
            Seconds = 3.00f
        };

        internal static readonly StatusDef 体力衰减 = new StatusDef(3401)
        {
            Seconds = 9.00f,
            DelaySeconds = 0.63
        };
    }
}
