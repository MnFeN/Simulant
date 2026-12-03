using System;

namespace Simulant.Game.FFCS.Client.Game
{
    // Client::Game::InventoryItem
    // 无基类，大小 0x48。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/InventoryItem.cs
    internal struct InventoryItem : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        /// <remarks> Only used if <c>IsSymbolic</c> is <c>false</c>. </remarks>
        internal MemoryField<uint> ItemId => Ptr.Field<uint>(0x10);
        internal MemoryField<ushort> SpiritbondOrCollectability => Ptr.Field<ushort>(0x18);
        internal MemoryField<ushort> Condition => Ptr.Field<ushort>(0x1A);
        internal MemoryField<byte> Flags => Ptr.Field<byte>(0x1C);
        internal MemoryField<ulong> CrafterContentId => Ptr.Field<ulong>(0x20);
        internal MemoryArray<ushort> _materia => Ptr.ArrayField<ushort>(0x28, 5);
        internal MemoryArray<byte> _materiaGrades => Ptr.ArrayField<byte>(0x32, 5);
        internal MemoryArray<byte> _stains => Ptr.ArrayField<byte>(0x37, 2);
        internal MemoryField<uint> GlamourId => Ptr.Field<uint>(0x3C);

        internal uint GetQuantity() => Ptr.CallVFunc<uint>(12);
    }
}
