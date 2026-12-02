using System;
using System.Runtime.InteropServices;

namespace Simulant.Game
{
    // FFCS 未声明。国服/国际服 7.58。
    // 从 SharedGroupLayoutInstance.IsTimelinePlaying 沿 SchedulerObject 的播放状态查询跟入。
    // 查询函数通过引用对象的首指针取得实际播放实例。
    [StructLayout(LayoutKind.Explicit)]
    internal struct TimelinePlaybackReference
    {
        [FieldOffset(0x00)] internal IntPtr Instance;
    }

    // FFCS 未声明。国服/国际服 7.58。
    // 播放状态前缀。
    // 上述查询检查实例 +0x10 的 bit 5，再调用虚槽 4 判断是否结束。
    // 虚函数先检查 +0x11 的 bit 0，后续分支可能更新播放状态。
    [StructLayout(LayoutKind.Explicit, Size = 0x12)]
    internal struct TimelinePlaybackState
    {
        [FieldOffset(0x10)] private byte _flags;
        [FieldOffset(0x11)] private byte _completionFlags;

        internal bool IsPlaying => (_flags & 0x20) != 0 && (_completionFlags & 1) == 0;
    }
}
