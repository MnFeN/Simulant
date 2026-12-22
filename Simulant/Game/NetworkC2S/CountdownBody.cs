using System.Runtime.InteropServices;

namespace Simulant.Game.NetworkC2S
{
    // FFCS 未声明。国服/国际服 7.59。
    // 从 AgentCountDownSettingDialog 的开始分支核对构包写入，再对照 /countdown 和记录准备确认的调用参数。
    // 两种请求都在正文开头写入 PlayerState.EntityId，取消包只读取这个字段。
    [StructLayout(LayoutKind.Explicit, Size = Size)]
    internal struct CountdownBody
    {
        internal const int Size = 0x28;

        [FieldOffset(0x00)] internal uint InitiatorId;
        [FieldOffset(0x04)] internal ushort Seconds;
        [FieldOffset(0x06)] internal byte FromTextCommand;
        [FieldOffset(0x07)] internal byte RecordReadyCheck;
    }
}
