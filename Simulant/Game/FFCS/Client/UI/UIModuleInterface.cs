using System;

namespace Simulant.Game.FFCS.Client.UI
{
    // 原生 Client::UI::UIModuleInterface，无基类，大小 0x08，是 UIModule 的基类。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/UI/UIModuleInterface.cs
    internal struct UIModuleInterface : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        internal void HandlePacket(UIModulePacketType type, uint uintParam, IntPtr packet)
            => Ptr.CallVFunc(125, (int)type, uintParam, packet);
    }

    internal enum UIModulePacketType
    {
        ClassJobChange = 2,
    }
}
