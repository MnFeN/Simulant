using Simulant.Game.FFCS.Application.Network;
using System;

namespace Simulant.Game.FFCS.Client.UI.Agent
{
    // Client::UI::Agent::AgentLobby
    //   Client::UI::Agent::AgentInterface
    //     Component::GUI::AtkModuleInterface::AtkEventInterface
    //   Component::GUI::AtkMessageBoxManager::AtkMessageBoxEvent
    //   Application::Network::LogoutCallbackInterface
    //   Application::Network::ZoneLoginCallbackInterface
    // 大小 0x23D8。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/UI/Agent/AgentLobby.cs
    internal struct AgentLobby : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        internal LogoutCallbackInterface LogoutCallbackInterface => Ptr.As<LogoutCallbackInterface>(0x30);
        internal ZoneLoginCallbackInterface ZoneLoginCallbackInterface => Ptr.As<ZoneLoginCallbackInterface>(0x38);

        // 国服/国际服 7.58。沿 Update、PlayerSetup 和 OnZoneLogin 核对阶段及登录字段。
        internal MemoryField<byte> LobbyUpdateStage => Ptr.Field<byte>(0x129C);
        internal MemoryField<byte> LobbyUIStage => Ptr.Field<byte>(0x129F);
        // set in ProcessPacketPlayerSetup, unset in LogoutCallbackInterface_OnLogout
        internal MemoryField<bool> IsLoggedIn => Ptr.Field<bool>(0x12D8);
        // set in ZoneLoginCallbackInterface_OnZoneLogin (+0x38)
        internal MemoryField<bool> IsLoggedIntoZone => Ptr.Field<bool>(0x12D9);
    }
}
