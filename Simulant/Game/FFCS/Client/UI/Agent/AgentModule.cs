using System;

namespace Simulant.Game.FFCS.Client.UI.Agent
{
    // Client::UI::Agent::AgentModule
    // 无基类，大小 0x1018。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/UI/Agent/AgentModule.cs
    public struct AgentModule : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        // +0x20 AgentInterface* Agents[509]
        public IntPtr GetAgentPtr(AgentId agentId)
            => Ptr.ReadPtr(0x20 + (int)agentId * IntPtr.Size);

        // 项目便捷访问器。
        // 国服/国际服 7.58 的 PlayerSetup 都从 Agent 表的索引 0 取得 Lobby Agent。
        internal AgentLobby Lobby => GetAgentPtr(AgentId.Lobby).As<AgentLobby>();

        public AgentLookingForGroup LookingForGroup
            => GetAgentPtr(AgentId.LookingForGroup).As<AgentLookingForGroup>();
    }

    public enum AgentId : uint
    {
        Lobby = 0,
        LookingForGroup = 130,
        CountDownSettingDialog = 251
    }
}
