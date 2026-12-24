using System.Numerics;
using System.Runtime.InteropServices;

namespace Simulant.Game.NetworkC2S
{
    // FFCS 未声明。国服/国际服 7.58。
    // 从 GameMain.ExecuteCommand 和 ExecuteLocationCommand 核对正文。
    // 取消状态和宠物指令的参数分别沿 StatusManager.ExecuteStatusOff 与 ActionManager.UseAction 核对。
    /// <summary>目标命令和坐标命令的正文布局。</summary>
    [StructLayout(LayoutKind.Explicit, Size = Size)]
    internal struct ExecuteCommandBody
    {
        /// <summary>命令请求的正文字节数。</summary>
        internal const int Size = 0x20;

        /// <summary>命令编号。</summary>
        [FieldOffset(0x00)] internal uint Id;
        /// <summary>状态编号或 PetAction 行号。</summary>
        [FieldOffset(0x04)] internal uint Param1;
        /// <summary>取消状态时的来源编号。</summary>
        [FieldOffset(0x0C)] internal uint Param3;
        /// <summary>坐标命令的原生落点。</summary>
        [FieldOffset(0x14)] internal Vector3 Position;
        /// <summary>目标命令的完整目标身份。</summary>
        [FieldOffset(0x18)] internal ulong TargetId;
    }
}
