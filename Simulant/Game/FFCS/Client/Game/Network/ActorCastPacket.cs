using System.Runtime.InteropServices;

namespace Simulant.Game.FFCS.Client.Game.Network
{
    // ActorCastPacket，无基类。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Network/ActorCastPacket.cs
    // 国服 2026.11.03.0000.0000：从 PacketDispatcher.HandleActorCastPacket 的查表、读条和预兆调用核对字段。
    [StructLayout(LayoutKind.Explicit, Size = 0x20)]
    public struct ActorCastPacket
    {
        /// <summary>用于查 Action 表的技能编号。</summary>
        [FieldOffset(0x00)]
        public ushort SpellId;

        [FieldOffset(0x02)]
        public byte ActionType;

        /// <summary>秒数的 10 倍，用于延迟显示 Omen。</summary>
        [FieldOffset(0x03)]
        public byte OmenDelay;

        /// <summary>完整技能编号，读条栏与 CastInfo 使用此值。</summary>
        [FieldOffset(0x04)]
        public uint ActionId;

        /// <summary>包内咏唱时长，单位为秒。客户端另加技能表的 ExtraCastTime。</summary>
        [FieldOffset(0x08)]
        public float CastTime;

        /// <summary>读条目标；无目标为 0xE0000000。</summary>
        [FieldOffset(0x0C)]
        public uint TargetEntityId;

        [FieldOffset(0x10)]
        public ushort RotationInt; // Quantized Rotation

        /// <summary>读条可被打断时为 true。</summary>
        [FieldOffset(0x12)]
        public bool Interruptible;

        // FFCS: [FieldOffset(0x18)] internal fixed ushort _positionInt[3];
        // 此处简化，拆为三个字段，均为按网络包规则编码为 ushort 的 float。
        [FieldOffset(0x18)]
        public ushort PosX;
        [FieldOffset(0x1A)]
        public ushort PosY;
        [FieldOffset(0x1C)]
        public ushort PosZ;
    }
}
