using System;

namespace Simulant.Game.FFCS.Client.Game.UI
{
    // 原生 Client::Game::UI::WarpInfo，无基类，大小 0xE8。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/UI/WarpInfo.cs
    internal struct WarpInfo : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        [SigPattern("48 8D 0D * * * * E8 ? ? ? ? 84 C0 75 ? 48 8B D7")]
        internal static IntPtr InstancePtr { get; set; }

        internal static WarpInfo Instance() => InstancePtr.As<WarpInfo>();

        internal MemoryField<uint> State => Ptr.Field<uint>(0x00);
    }
}
