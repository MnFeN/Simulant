using Simulant.Game.FFCS.Client.UI.Info;
using Simulant.Game.FFCS.Client.UI.Misc;
using System;

namespace Simulant.Game.FFCS.Client.UI
{
    // 原生 Client::UI::UIModuleInterface，无基类，大小 0x08，是 UIModule 的基类。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/UI/UIModuleInterface.cs
    internal struct UIModuleInterface : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        internal RaptureAtkModule GetRaptureAtkModule2() 
            => Ptr.CallVFunc<IntPtr>(8).As<RaptureAtkModule>();

        internal RaptureHotbarModule GetRaptureHotbarModule()
            => Ptr.CallVFunc<IntPtr>(13).As<RaptureHotbarModule>();

        internal AddonConfig GetAddonConfig() 
            => Ptr.CallVFunc<IntPtr>(19).As<AddonConfig>();

        internal InfoModule GetInfoModule()
            => Ptr.CallVFunc<IntPtr>(35).As<InfoModule>();

        internal UIInputData GetUIInputData() 
            => Ptr.CallVFunc<IntPtr>(81).As<UIInputData>();

        internal void HandlePacket(UIModulePacketType type, uint uintParam, IntPtr packet)
            => Ptr.CallVFunc(125, (int)type, uintParam, packet);
    }

    internal enum UIModulePacketType
    {
        ClassJobChange = 2,
    }
}
