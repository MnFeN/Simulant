using System;

namespace Simulant.Game.FFCS.Client.Game
{
    // Client::Game::InventoryItem
    // 无基类，大小 0x48。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/InventoryItem.cs
    internal struct InventoryItem : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        // 仅用于测试。
        internal uint GetQuantity() => Ptr.CallVFunc<uint>(12);
    }
}
