using Simulant.Game.FFCS.Client.Network;
using System.Runtime.InteropServices;

namespace Simulant.Game.FFCS.Client.Game.Network
{
    // 原生 InventoryItemPacket，无基类，大小 0x3D。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Network/InventoryPackets.cs
    /// <remarks> Packet for <see cref="PacketDispatcher.HandleInventoryItemPacket"/> and <see cref="PacketDispatcher.HandleInventoryItemUpdatePacket"/> </remarks>
    [StructLayout(LayoutKind.Explicit, Size = 0x3D)]
    internal unsafe struct InventoryItemPacket
    {
        [FieldOffset(0x08)]
        internal ushort InventoryType;
        [FieldOffset(0x0A)]
        internal ushort Slot;
        [FieldOffset(0x0C)]
        internal uint Quantity;
        [FieldOffset(0x10)]
        internal uint ItemId;

        [FieldOffset(0x18)]
        internal ulong CrafterContentId;
        [FieldOffset(0x20)]
        internal byte ItemFlags;

        [FieldOffset(0x22)]
        internal ushort Condition;
        [FieldOffset(0x24)]
        internal ushort SpiritbondOrCollectability;
        [FieldOffset(0x28)]
        internal uint GlamourId;
        [FieldOffset(0x2C)]
        internal fixed ushort _materia[5];
        [FieldOffset(0x36)]
        internal fixed byte _materiaGrades[5];
        [FieldOffset(0x3B)]
        internal fixed byte _stains[2];
    }
}
