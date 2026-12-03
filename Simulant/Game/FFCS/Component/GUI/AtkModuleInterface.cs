using System;

namespace Simulant.Game.FFCS.Component.GUI
{
    // 原生 Component::GUI::AtkModuleInterface，无基类，大小 0x08。
    // https://github.com/aers/FFXIVClientStructs/blob/25b5eb432128e40507dccdfd6428893d6bddc5dd/FFXIVClientStructs/FFXIV/Component/GUI/AtkModuleInterface.cs
    internal struct AtkModuleInterface : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        internal bool CloseAddon(uint addonId) => Ptr.CallVFunc<bool>(21, addonId);
    }
}
