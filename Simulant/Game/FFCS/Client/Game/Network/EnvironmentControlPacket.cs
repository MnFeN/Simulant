using System.Runtime.InteropServices;

namespace Simulant.Game.FFCS.Client.Game.Network
{
    // 国服 2026.11.03.0000.0000：按 EnvironmentControl 收包分支（RVA 0xB82670）的读取位置核对。
    // ACT 257 行的旗标 “00020001” 即 HighFlags = 0x0002、LowFlags = 0x0001。
    [StructLayout(LayoutKind.Explicit, Size = 0x10)]
    public struct EnvironmentControlPacket
    {
        /// <summary>必须等于当前 ContentDirector 的编号，否则原生直接丢弃。</summary>
        [FieldOffset(0x00)]
        public uint DirectorId;
        /// <summary>写入槽位的状态；HighFlags 播放失败时也会尝试播放此掩码。</summary>
        [FieldOffset(0x04)]
        public ushort LowFlags;
        /// <summary>优先播放的时间轴掩码；为 0 时只记录状态，不播放。</summary>
        [FieldOffset(0x06)]
        public ushort HighFlags;
        /// <summary>MapEffects 槽位。</summary>
        [FieldOffset(0x08)]
        public byte Index;
        [FieldOffset(0x09)]
        public byte Unknown09;
        [FieldOffset(0x0A)]
        public ushort Unknown0A;
        [FieldOffset(0x0C)]
        public uint Unknown0C;
    }
}
