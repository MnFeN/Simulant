using System;
using System.Runtime.InteropServices;

namespace Simulant.Game.FFCS.Client.Game.Network
{
    // 原生 ZoneInitPacket，无基类，大小 0x88。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Network/ZoneInitPacket.cs
    [StructLayout(LayoutKind.Explicit, Size = 0x88)]
    internal struct ZoneInitPacket
    {
        [FieldOffset(0x02)]
        internal ushort TerritoryTypeId;

        [FieldOffset(0x12)]
        internal ZoneInitFlags Flags;

        // Used for camera and streaming layout
        [FieldOffset(0x68)]
        internal float PositionX;
        [FieldOffset(0x6C)]
        internal float PositionY;
        [FieldOffset(0x70)]
        internal float PositionZ;
    }

    [Flags]
    public enum ZoneInitFlags : ushort
    {
        None = 0,
        IsInitialLogin = 1 << 0,
        Unknown1 = 1 << 1,
        Unknown2 = 1 << 2,
        IsCrossWorld = 1 << 3,
        IsFlyingEnabled = 1 << 4,
        Unknown5 = 1 << 5,
        Unknown6 = 1 << 6,
        IsInstancedArea = 1 << 7,
        Unknown8 = 1 << 8,
        Unknown9 = 1 << 9,
    }
}
