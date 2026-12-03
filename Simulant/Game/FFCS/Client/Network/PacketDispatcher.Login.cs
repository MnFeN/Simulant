using Simulant.Game.FFCS.Client.Game.Network;
using System;

namespace Simulant.Game.FFCS.Client.Network
{
    // Client::Network::PacketDispatcher
    //   Client::Network::Protocol::Zone::PacketReceiverCallbackInterface
    //   Client::Network::Protocol::Chat::PacketReceiverCallbackInterface
    // 大小 0x30。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Network/PacketDispatcher.cs
    public partial struct PacketDispatcher
    {
        // FFCS 未声明。国服/国际服 7.58。
        // Zone IPC 分发的 PlayerSetup 分支直接调用此入口。
        // 它初始化 PlayerState，并通知 AgentLobby 设置 IsLoggedIn 和角色配置所用的 ContentId。
        [SigPattern("40 53 48 83 EC 20 48 8D 0D ? ? ? ? 48 8B DA E8 ? ? ? ? 48 8B D3 48 8D 0D ? ? ? ?")]
        internal static IntPtr HandlePlayerSetupPacketFuncPtr { get; set; }

        internal static void HandlePlayerSetupPacket(uint targetId, PlayerSetupPacket packet)
            => HandlePlayerSetupPacketFuncPtr.Call(targetId, RemoteInput.Struct(packet));

        // FFCS 未声明。国服 7.58、7.59，国际服 7.58。
        // 从 Zone IPC 的任务完成记录分支定位接收位图和长度的调用。
        // 它填充 QuestManager._completedQuests，并通过 RaptureAtkModule 请求刷新主菜单。
        [SigPattern("48 83 EC 28 4C 8B C1 48 81 FA ? ? ? ? 0F 85 ? ? ? ? 48 8D 05 ? ? ? ? B9 05 00 00 00")]
        internal static IntPtr HandleQuestCompletionFlagsFuncPtr { get; set; }

        internal static void HandleQuestCompletionFlags(QuestCompletionFlags flags)
            => HandleQuestCompletionFlagsFuncPtr.Call(RemoteInput.Struct(flags), (ulong)QuestCompletionFlags.ByteCount);

        // FFCS 未声明。国服/国际服 7.58。
        // Zone IPC 分发的 PlayerClassInfo 分支直接调用此入口。
        // 它更新 PlayerState 的职业和等级，并向 UIModule 发出 ClassJobChange 通知。
        [SigPattern("48 89 5C 24 08 48 89 74 24 10 57 48 83 EC 30 48 8B 3D ? ? ? ? 48 8D 0D ? ? ? ? 48 8B DA 33 D2 E8 ? ? ? ? 0F B6 13")]
        internal static IntPtr HandlePlayerClassInfoPacketFuncPtr { get; set; }

        internal static void HandlePlayerClassInfoPacket(uint targetId, PlayerClassInfoPacket packet)
            => HandlePlayerClassInfoPacketFuncPtr.Call(targetId, RemoteInput.Struct(packet));

        // FFCS 未声明。国服/国际服 7.58。
        // Zone IPC 分发的 PlayerStats 分支直接调用此入口。
        // 它依 BaseParam.PacketIndex 将负载中的属性写入 PlayerState。
        [SigPattern("48 89 5C 24 08 48 89 74 24 10 57 48 83 EC 20 33 FF 48 8B F2 8B DF E8 ? ? ? ? 85 C0 74 ? 90")]
        internal static IntPtr HandlePlayerStatsPacketFuncPtr { get; set; }

        internal static void HandlePlayerStatsPacket(uint targetId, PlayerStatsPacket packet)
            => HandlePlayerStatsPacketFuncPtr.Call(targetId, RemoteInput.Struct(packet));

        [SigPattern("4C 8B DC 55 56 41 56 48 81 EC ? ? ? ? 48 8B 05 ? ? ? ? 48 33 C4 48 89 84 24 ? ? ? ? 41 0F B6 F0")]
        internal static IntPtr HandleZoneInitPacketFuncPtr { get; set; }

        // a3 has something to do with ContentsReplay
        internal static void HandleZoneInitPacket(uint entityId, ZoneInitPacket packet, byte a3)
            => HandleZoneInitPacketFuncPtr.Call(entityId, RemoteInput.Struct(packet), a3);
    }
}
