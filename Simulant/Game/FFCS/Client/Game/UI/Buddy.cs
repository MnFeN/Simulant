using System;

namespace Simulant.Game.FFCS.Client.Game.UI
{
    // 原生 Client::Game::UI::Buddy，无基类，大小 0x23FC，内嵌于 UIState。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/UI/Buddy.cs
    internal struct Buddy : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        internal PetInfo PetInfo => Ptr.As<PetInfo>(0x23C0);

        // 原生 Client::Game::UI::Buddy::BuddyMember，无基类，大小 0x3F0。
        internal struct BuddyMember : IMemoryObject
        {
            public IntPtr Ptr { get; set; }

            internal MemoryField<uint> EntityId => Ptr.Field<uint>(0);

            // |----------|----------------|
            // | Type     | Sheet          |
            // |----------|----------------|
            // | Chocobo  | Mount          |
            // | Pet      | Pet            |
            // | Squadron | Unused         |
            // | Trust    | DawnGrowMember |
            // |----------|----------------|
            internal MemoryField<byte> DataId => Ptr.Field<byte>(0xC);
        }
    }

    // 原生 Client::Game::UI::PetInfo，无基类，大小 0x10，内嵌于 Buddy。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/UI/Buddy.cs
    /// <summary>
    /// Carbuncle, Eos/Selene, Machinists Rook Autoturret/Automaton Queen, Whitemages Lilybell, probably more
    /// </summary>
    internal struct PetInfo : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        internal Buddy.BuddyMember Pet => Ptr.ReadPtr().As<Buddy.BuddyMember>();
    }
}
