using System;

namespace Simulant.Game.FFCS.Client.Game
{
    // 原生 Client::Game::Condition，无基类，大小 0x74。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Conditions.cs
    /// <summary>本机的操作限制；状态图标与这些由服务器下发的限制彼此独立。</summary>
    public struct Conditions : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        [SigPattern("48 8D 0D * * * * 66 2B D8")]
        public static IntPtr InstancePtr { get; set; }

        // FFCS 未声明。国服 7.59。从 EventFramework.InteractWithHandlerFromSelector 写入事件占用处找到。
        // 按条件编号更新对应字节，Occupied 改变时同步可见性，收包更新也逐项调用此入口。
        [SigPattern("83 FA 70 7D ?? 53 48 83 EC 20 48 63 C2 41 0F B6 D8")]
        public static IntPtr SetFuncPtr { get; set; }

        internal void Set(int index, bool value) => SetFuncPtr.Call(Ptr, index, value);

        public static Conditions Instance() => InstancePtr.As<Conditions>();

        public MemoryField<bool> Normal => Ptr.Field<bool>(1);
        public MemoryField<bool> Dead => Ptr.Field<bool>(2);
        public MemoryField<bool> Crafting => Ptr.Field<bool>(5);
        public MemoryField<bool> Gathering => Ptr.Field<bool>(6);
        public MemoryField<bool> MeldingMateria => Ptr.Field<bool>(7);
        public MemoryField<bool> AnimLock => Ptr.Field<bool>(8);
        public MemoryField<bool> Carrying => Ptr.Field<bool>(9);
        public MemoryField<bool> RidingPillion => Ptr.Field<bool>(10);
        public MemoryField<bool> InThatPosition => Ptr.Field<bool>(11);
        public MemoryField<bool> Occupied => Ptr.Field<bool>(25);
        public MemoryField<bool> InCombat => Ptr.Field<bool>(26);
        public MemoryField<bool> Casting => Ptr.Field<bool>(27);
        public MemoryField<bool> SufferingStatusAffliction => Ptr.Field<bool>(28);
        public MemoryField<bool> SufferingStatusAffliction2 => Ptr.Field<bool>(29);
        public MemoryField<bool> Occupied30 => Ptr.Field<bool>(30);
        public MemoryField<bool> OccupiedInEvent => Ptr.Field<bool>(31); // EVENT_STATE_LIGHT
        public MemoryField<bool> OccupiedInQuestEvent => Ptr.Field<bool>(32); // EVENT_STATE_NORMAL
        public MemoryField<bool> Occupied33 => Ptr.Field<bool>(33); // EVENT_STATE_PRIORITY
        public MemoryField<bool> OccupiedInCutSceneEvent => Ptr.Field<bool>(35);
        public MemoryField<bool> TradeOpen => Ptr.Field<bool>(37);
        public MemoryField<bool> Occupied38 => Ptr.Field<bool>(38);
        /// <remarks> Observed during Materialize (Desynthesis, Materia Extraction, Aetherial Reduction) and Repair. </remarks>
        public MemoryField<bool> Occupied39 => Ptr.Field<bool>(39);
        public MemoryField<bool> ExecutingCraftingAction => Ptr.Field<bool>(40);
        public MemoryField<bool> PreparingToCraft => Ptr.Field<bool>(41);
        public MemoryField<bool> ExecutingGatheringAction => Ptr.Field<bool>(42); // includes Fishing
        public MemoryField<bool> Fishing => Ptr.Field<bool>(43);
        public MemoryField<bool> BetweenAreas => Ptr.Field<bool>(45);
        public MemoryField<bool> Jumping => Ptr.Field<bool>(48); // CONDITION_JUMP
        public MemoryField<bool> UsingChocoboTaxi => Ptr.Field<bool>(49);
        public MemoryField<bool> OccupiedSummoningBell => Ptr.Field<bool>(50); // EVENT_STATE_STORAGE
        public MemoryField<bool> BetweenAreas51 => Ptr.Field<bool>(51);
        public MemoryField<bool> SystemError => Ptr.Field<bool>(52);
        public MemoryField<bool> LoggingOut => Ptr.Field<bool>(53);
        public MemoryField<bool> MountOrOrnamentTransition => Ptr.Field<bool>(57);
        public MemoryField<bool> WatchingCutscene => Ptr.Field<bool>(58); // EVENT_STATE_MOUNT_NORMAL ???
        public MemoryField<bool> Jumping61 => Ptr.Field<bool>(61); // CONDITION_GIMMICK_JUMP
        public MemoryField<bool> SufferingStatusAffliction63 => Ptr.Field<bool>(63);
        public MemoryField<bool> Mounting => Ptr.Field<bool>(64); // EVENT_STATE_MOUNT_LIGHT
        public MemoryField<bool> CarryingItem => Ptr.Field<bool>(65); // EVENT_STATE_CARRY
        public MemoryField<bool> BeingMoved => Ptr.Field<bool>(70);
        /// <remarks> Observed in Cosmic Exploration while using the actions Astrodrill (only briefly) and Solar Flarethrower. </remarks>
        public MemoryField<bool> Mounting71 => Ptr.Field<bool>(71); // EVENT_STATE_SHAPESHIFT ???
        public MemoryField<bool> SufferingStatusAffliction72 => Ptr.Field<bool>(72);
        public MemoryField<bool> SufferingStatusAffliction73 => Ptr.Field<bool>(73);
        public MemoryField<bool> WatchingCutscene78 => Ptr.Field<bool>(78); // EVENT_STATE_BATTLE
        public MemoryField<bool> Casting87 => Ptr.Field<bool>(87);
        public MemoryField<bool> MountImmobile => Ptr.Field<bool>(88);

        /// <summary>只更新禁止自主移动的异常状态标志，不改写其他操作限制。</summary>
        public void SetMovementLocked(bool locked) => Set(28, locked);

        /// <summary>只更新本机战斗状态标志，不改写其他操作限制。</summary>
        public void SetInCombat(bool inCombat) => Set(26, inCombat);
    }
}
