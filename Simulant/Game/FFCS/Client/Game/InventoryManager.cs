using System;

namespace Simulant.Game.FFCS.Client.Game
{
    // Client::Game::InventoryManager
    // 无基类，大小 0x3730。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/InventoryManager.cs
    internal struct InventoryManager : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        [SigPattern("48 8D 0D * * * * 81 C2")]
        internal static IntPtr InstancePtr { get; set; }

        internal static InventoryManager Instance() => InstancePtr.As<InventoryManager>();

        /// <remarks>
        /// Used to calculate the average item level or to get equipped items in various places,
        /// for example in the agents MiragePrismMiragePlate, Status or TryOn.<br/>
        /// Can be EquippedItems or RetainerEquippedItems.
        /// </remarks>
        internal MemoryField<InventoryType> EquippedItemsInventoryType => Ptr.Field<InventoryType>(0x1E10);

        // FFCS 未声明。国服/国际服 7.58。
        // 从 ActionManager.GetActionRange 的武器射程分支追到缓存查询，可见它按装备槽位测试此掩码。
        // 国服实测主手更新后的帧重建中，位 0 置位后读到新射程。
        // 仅用于测试。
        internal MemoryField<uint> EquippedItemCacheValidMask => Ptr.Field<uint>(0x2D50);

        // FFCS 未声明。国服/国际服 7.58。
        // SetInventoryContainerLoaded 将容器标记就绪时，从这里读出待处理容器树的头结点，并以容器类型查找需要移除的记录。
        // 仅用于测试。
        internal MemoryField<IntPtr> PendingInventoryLoadHead => Ptr.Field<IntPtr>(0x3720);

        [SigPattern("E8 * * * * 88 58 18")]
        internal static IntPtr GetInventoryContainerFuncPtr { get; set; }

        internal InventoryContainer GetInventoryContainer(InventoryType inventoryType)
            => GetInventoryContainerFuncPtr.Call<IntPtr>(Ptr, inventoryType).As<InventoryContainer>();

        [SigPattern("E8 * * * * 85 C0 7F 66")]
        internal static IntPtr GetEquippedItemIdForSlotFuncPtr { get; set; }

        internal uint GetEquippedItemIdForSlot(int slotId)
            => GetEquippedItemIdForSlotFuncPtr.Call<uint>(Ptr, slotId);

        // FFCS 未声明。国服/国际服 7.58。
        // 从 GetInventoryContainer 的交叉引用找到此调用方。
        // 它写入 InventoryContainer.IsLoaded，置位时还处理该容器在待处理树中的记录。
        [SigPattern("48 89 5C 24 ? 48 89 74 24 ? 57 48 83 EC 20 41 0F B6 D8 8B FA 48 8B F1 E8 ? ? ? ? 88 58 ?")]
        internal static IntPtr SetInventoryContainerLoadedFuncPtr { get; set; }

        internal void SetInventoryContainerLoaded(InventoryType inventoryType, bool isLoaded)
            => SetInventoryContainerLoadedFuncPtr.Call(Ptr, inventoryType, isLoaded);
    }
}
