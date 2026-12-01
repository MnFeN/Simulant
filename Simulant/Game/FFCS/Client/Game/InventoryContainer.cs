using System;

namespace Simulant.Game.FFCS.Client.Game
{
    // Client::Game::InventoryContainer
    // 无基类，大小 0x20。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/InventoryContainer.cs
    internal struct InventoryContainer : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        internal MemoryField<InventoryType> Type => Ptr.Field<InventoryType>(0x10);
        internal MemoryField<bool> IsLoaded => Ptr.Field<bool>(0x18);

        internal InventoryItem GetInventorySlot(int index)
            => Ptr.CallVFunc<IntPtr>(5, index).As<InventoryItem>();
    }
}
