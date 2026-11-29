using System;

namespace Simulant.Game.FFCS.Client.Game.Character
{
    // 原生 Client::Game::Character::CharacterData，无基类，大小 0x50。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Character/CharacterData.cs
    public struct CharacterData : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        public MemoryField<float> ModelScale => Ptr.Field<float>(0x8);
        public MemoryField<uint> Health => Ptr.Field<uint>(0xC);
        public MemoryField<uint> MaxHealth => Ptr.Field<uint>(0x10);
        public MemoryField<uint> Mana => Ptr.Field<uint>(0x14);
        public MemoryField<uint> MaxMana => Ptr.Field<uint>(0x18);
        public MemoryField<ushort> GatheringPoints => Ptr.Field<ushort>(0x1C);
        public MemoryField<ushort> MaxGatheringPoints => Ptr.Field<ushort>(0x1E);
        public MemoryField<ushort> CraftingPoints => Ptr.Field<ushort>(0x20);
        public MemoryField<ushort> MaxCraftingPoints => Ptr.Field<ushort>(0x22);
        public MemoryField<short> TransformationId => Ptr.Field<short>(0x24);
        public MemoryField<ushort> TitleId => Ptr.Field<ushort>(0x26);
        public MemoryField<ushort> StatusLoopVfxId => Ptr.Field<ushort>(0x28);
        public MemoryField<Job> ClassJob => Ptr.Field<Job>(0x2A);
        public MemoryField<byte> Level => Ptr.Field<byte>(0x2B);
        public MemoryField<byte> Icon => Ptr.Field<byte>(0x2C);
        public MemoryField<byte> SEPack => Ptr.Field<byte>(0x2D);
        public MemoryField<byte> ShieldValue => Ptr.Field<byte>(0x2E);
        public MemoryField<byte> Map => Ptr.Field<byte>(0x2F);
        public MemoryField<byte> OnlineStatus => Ptr.Field<byte>(0x30);
        public MemoryField<byte> Battalion => Ptr.Field<byte>(0x31);

        public MemoryField<byte> Flags => Ptr.Field<byte>(0x34);
        public MemoryBitField IsHostile => Ptr.BitField(0x34, 0);
        public MemoryBitField InCombat => Ptr.BitField(0x34, 1);

        // FFCS 未声明。国服 7.58（2026.11.03.0000.0000）：从 PacketDispatcher.HandleStatusEffectListDoublePacket
        // 进入共用的角色状态更新函数，跟踪负载中的 ClassJob。该入口写入 CharacterData.ClassJob，
        // 职业变化时调用 FFCS 声明的 ClassJobChanged(from, to) 虚函数。
        [SigPattern("44 0F B6 49 2A 88 51 2A 44 3B CA 74 ? 48 8B 01 44 0F B6 C2")]
        internal static IntPtr SetClassJobFuncPtr { get; set; }

        internal void SetClassJob(byte classJob) => SetClassJobFuncPtr.Call(Ptr, classJob);
    }

}
