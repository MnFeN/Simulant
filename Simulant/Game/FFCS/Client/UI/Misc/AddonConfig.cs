using System;

namespace Simulant.Game.FFCS.Client.UI.Misc
{
    // Client::UI::Misc::AddonConfig
    //   Client::UI::Misc::UserFileManager::UserFileEvent
    // 大小 0x70。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/UI/Misc/AddonConfig.cs
    internal struct AddonConfig : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        internal MemoryField<bool> IsLoaded => Ptr.Field<bool>(0x50);
        internal AddonConfigDataSet ActiveDataSet => Ptr.ReadPtr(0x58).As<AddonConfigDataSet>();

        [SigPattern("E8 * * * * 4C 8B 7C 24 ? 41 C6 46 ? ?")]
        internal static IntPtr ApplyHudLayoutFuncPtr { get; set; }

        /// <summary>
        /// Applies the current HUD Layout
        /// </summary>
        internal void ApplyHudLayout() => ApplyHudLayoutFuncPtr.Call(Ptr);
    }

    // 原生 Client::UI::Misc::AddonConfigDataSet，无基类，大小 0xDC50。
    internal struct AddonConfigDataSet : IMemoryObject
    {
        public IntPtr Ptr { get; set; }
        internal MemoryField<int> CurrentHudLayout => Ptr.Field<int>(0xDC48);
    }
}
