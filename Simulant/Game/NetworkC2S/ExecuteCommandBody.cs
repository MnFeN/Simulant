using System.Numerics;
using System.Runtime.InteropServices;

namespace Simulant.Game.NetworkC2S
{
    // FFCS 未声明。国服/国际服 7.58。
    // 沿 GameMain.ExecuteCommand 和 ExecuteLocationCommand 核对发送前的正文写入，
    // 再从 ActionManager.UseAction 的宠物指令分支对照目标和坐标两种布局。
    /// <summary>ExecuteCommand 系列请求共用的 0x20 字节正文。</summary>
    /// <remarks>
    /// 起始 5 个 uint 依次为命令类别和 a1–a4，参数含义见 <see cref="ExecuteCommandCategory"/> 对应枚举项。<br />
    /// 普通和目标命令共用网络 opcode，按类别区分。坐标命令使用独立 opcode。<br />
    /// Position 与 TargetId 的存储区域重叠，只读取当前分支对应的字段。
    /// </remarks>
    [StructLayout(LayoutKind.Explicit, Size = Size)]
    internal struct ExecuteCommandBody
    {
        /// <summary>命令请求的正文字节数。</summary>
        internal const int Size = 0x20;

        [FieldOffset(0x00)] internal ExecuteCommandCategory Category;
        [FieldOffset(0x04)] internal uint Param1;
        [FieldOffset(0x08)] internal uint Param2;
        [FieldOffset(0x0C)] internal uint Param3;
        [FieldOffset(0x10)] internal uint Param4;

        /// <summary>坐标命令的客户端坐标 X、Y、Z，Y 为高度。</summary>
        [FieldOffset(0x14)] internal Vector3 Position;
        /// <summary>目标命令的 64 位目标值，具体含义取决于命令类别。</summary>
        [FieldOffset(0x18)] internal ulong TargetId;
    }
}
