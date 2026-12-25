using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6b.StatusDefs
{
    internal static partial class Statuses
    {
        internal static readonly StatusDef 代码异味_同步 = new StatusDef(3436).Duration(3.0f);
        internal static readonly StatusDef 代码异味_上溢 = new StatusDef(3437).Duration(3.0f);
        internal static readonly StatusDef 代码异味_下溢 = new StatusDef(3438).Duration(3.0f);
        internal static readonly StatusDef 代码异味_性能 = new StatusDef(3439).Duration(3.0f);

        internal static readonly StatusDef 代码异味_近 = new StatusDef(3503);
        internal static readonly StatusDef 代码异味_远 = new StatusDef(3441);
        internal static readonly StatusDef 回归方程_近 = new StatusDef(3529).Duration(10.0f);
        internal static readonly StatusDef 回归方程_远 = new StatusDef(3530).Duration(10.0f);

        internal static readonly StatusDef 修复错误_同步 = new StatusDef(3430);
        internal static readonly StatusDef 修复错误_上溢 = new StatusDef(3431);
        internal static readonly StatusDef 修复错误_下溢 = new StatusDef(3432);
        internal static readonly StatusDef 修复错误_性能 = new StatusDef(3433);

        internal static readonly StatusDef 严重错误_同步 = new StatusDef(3524).Duration(21.0f);
        internal static readonly StatusDef 严重错误_上溢 = new StatusDef(3525).Duration(21.0f);

        // 红毒和蓝毒接触时传染，原持有者的倒计时不变，新持有者从 27 秒重新计时。
        internal static readonly StatusDef 严重错误_下溢 = new StatusDef(3526).Duration(27.0f)
            .Transfer(immunity: 修复错误_下溢, keepOriginal: true, keepExpiry: false);
        internal static readonly StatusDef 严重错误_性能 = new StatusDef(3429).Duration(27.0f)
            .Transfer(immunity: 修复错误_性能, keepOriginal: true, keepExpiry: false);

        internal static readonly StatusDef 潜在错误 = new StatusDef(3527).Duration(27.0f);
        internal static readonly StatusDef 潜在错误_同步 = new StatusDef(3434).Duration(69.0f);
        internal static readonly StatusDef 潜在错误_下溢 = new StatusDef(3528).Duration(10.0f).Delay(0.63);
        internal static readonly StatusDef 潜在错误_性能 = new StatusDef(3435).Duration(10.0f).Delay(0.63);

        internal static readonly StatusDef 魔法受伤加重_补丁 = new StatusDef(3516).Duration(1.0f);
        internal static readonly StatusDef 破灭之印_叁 = new StatusDef(2530).Duration(1.0f);

        internal static readonly StatusDef 探测式波动炮_右 = new StatusDef(3452);
        internal static readonly StatusDef 探测式波动炮_左 = new StatusDef(3453);
    }
}
