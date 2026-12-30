using Simulant.Game.FFCS.Client.Game.Character;
using Simulant.Game.FFCS.Client.Game.Network;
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

        // FFCS 未声明。国服 7.58、7.59，国际服 7.58。
        // AgentLobby 原生登出使用虚槽 2 清除输入掩码，该入口按 ushort 掩码更新 UIInputModule。
        // 沿 UIInputModule 检查 CMD_CHAT 的路径确认掩码 2 控制聊天键位。
        internal void EnableChatInput()
            => Ptr.CallVFunc(2, (ushort)2, true);

        /// <summary>通过 UIModule.HandlePacket 通知界面切换区域，按指针传入进图包。</summary>
        internal void HandleZoneInitPacket(ZoneInitPacket packet)
            => Ptr.CallVFunc(125, (int)UIModulePacketType.ZoneInit, 0u, RemoteInput.Struct(packet));

        /// <summary>通过 UIModule.HandlePacket 通知界面切换职业，职业编号由 uintParam 传入，包指针为空。</summary>
        internal void HandleClassJobChange(Job job)
            => Ptr.CallVFunc(125, (int)UIModulePacketType.ClassJobChange, (uint)job, IntPtr.Zero);

        internal void ToggleUi(UiFlags flags, bool enable, bool disableTransition = true)
            => Ptr.CallVFunc(159, (int)flags, enable, disableTransition);

        internal void ShowWideText(string text, int layer = 0, bool isTop = true, bool isFast = false, uint logMessageId = 0)
            => Ptr.CallVFunc(183, RemoteInput.CString(text), layer, isTop, isFast, logMessageId);
    }

    internal enum UIModulePacketType
    {
        ClassJobChange = 2,
        ZoneInit = 5,
    }
}
