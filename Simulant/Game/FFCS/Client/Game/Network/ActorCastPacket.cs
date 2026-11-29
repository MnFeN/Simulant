using System.Runtime.InteropServices;

namespace Simulant.Game.FFCS.Client.Game.Network
{
    // 国服 2026.11.03.0000.0000：按 ActorCast 收包分支（RVA 0xB37D70）的读取位置核对。
    // 坐标与朝向使用 PacketCodec 的 UInt16 压缩格式；位置为客户端 X、Y、Z（Y 为高度）。
    [StructLayout(LayoutKind.Explicit, Size = 0x20)]
    public struct ActorCastPacket
    {
        /// <summary>用于查 Action 表的技能编号。</summary>
        [FieldOffset(0x00)]
        public ushort ActionIdShort;
        [FieldOffset(0x02)]
        public byte ActionType;
        /// <summary>原生除以 10 后写入预兆淡入相关字段，实测包通常为 0。</summary>
        [FieldOffset(0x03)]
        public byte Unknown03;
        /// <summary>完整技能编号，读条栏与 CastInfo 使用此值。</summary>
        [FieldOffset(0x04)]
        public uint ActionId;
        /// <summary>咏唱时长（秒），与服务端一致，不含技能表的 0.3 秒结算间隔。</summary>
        [FieldOffset(0x08)]
        public float CastTime;
        /// <summary>读条目标；无目标为 0xE0000000。</summary>
        [FieldOffset(0x0C)]
        public uint TargetId;
        [FieldOffset(0x10)]
        public ushort Rotation;
        /// <summary>1 表示可打断（读条栏闪烁）。</summary>
        [FieldOffset(0x12)]
        public ushort Interruptible;
        [FieldOffset(0x14)]
        public uint Unknown14;
        [FieldOffset(0x18)]
        public ushort PositionX;
        [FieldOffset(0x1A)]
        public ushort PositionY;
        [FieldOffset(0x1C)]
        public ushort PositionZ;
        [FieldOffset(0x1E)]
        public ushort Unknown1E;
    }
}
