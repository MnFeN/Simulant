using Simulant.Game.FFCS.Client.Game.Network;
using Simulant.Game.FFCS.Client.Game.Object;
using System;

namespace Simulant.Game.FFCS.Client.Network
{
    // Client::Network::PacketDispatcher
    //   Client::Network::Protocol::Zone::PacketReceiverCallbackInterface
    //   Client::Network::Protocol::Chat::PacketReceiverCallbackInterface
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Network/PacketDispatcher.cs
    public partial struct PacketDispatcher
    {
        // FFCS 未声明此方法，名称来自上游 ida/data.yml。
        // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/ida/data.yml#L7015
        // 国服 7.58、7.59 从回放与区域包分发的 SystemLogMessage 分支跟入，
        // 入口将包体的事件编号、LogMessage 行号、0x0C 起的参数指针和 0x08 的参数个数
        // 交给 EventFramework.ProcessSystemLogMessage。事件处理器虚表第 45 项在参数个数为零时跳过参数读取。
        [SigPattern("44 0F B6 4B 08 4C 8D 43 ? 8B 53 04 8B 0B E8 * * * *")]
        internal static IntPtr HandleSystemLogMessagePacketFuncPtr { get; set; }

        /// <summary>
        /// 交给客户端显示不带格式化参数的系统提示。
        /// ACT 日志: SystemLogMessage 0x29，由模拟层另行写入。
        /// 客户端按提示类型自动生成聊天日志，例如绝伊甸的时间压缩提示为 ChatLog 00:0839。
        /// </summary>
        internal static void HandleSystemLogMessagePacket(uint eventId, uint messageId)
            => HandleSystemLogMessagePacketFuncPtr.ThrowIfZero("原生系统提示函数尚未定位。")
                .Call(eventId, messageId, IntPtr.Zero, (byte)0);

        // FFCS 未声明此方法，名称来自上游 ida/data.yml。
        // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/ida/data.yml#L7081
        // 国服 7.58、7.59 从 NpcYell.Instance 的定位指令回到所在函数。
        // 区域包和回放分发均传入包体指针，该函数取出说话者、名称和喊话行号交给 QueueYell。
        [SigPattern("48 83 EC ? 48 8B 05 ? ? ? ? 48 33 C4 48 89 44 24 ? 0F 10 41 ? 44 0F B7 41 ? 48 8D 44 24 ? 44 8B 49 08 48 8B 11")]
        internal static IntPtr HandleNPCYellPacketFuncPtr { get; set; }

        /// <summary>
        /// 将 NPC 喊话送入客户端队列，按 NpcYell 的 OutputType 显示气泡、对白框或聊天文字。
        /// ACT 日志: NpcYell 0x10A，由模拟层另行写入。
        /// OutputType 包含聊天输出时，客户端会自动生成聊天日志 ChatLog 00:0044。
        /// </summary>
        internal static void HandleNPCYellPacket(NpcYellPacket packet)
            => HandleNPCYellPacketFuncPtr.ThrowIfZero("原生 NPC 喊话函数尚未定位。")
                .Call(RemoteInput.Struct(packet));

        // FFCS 未声明。国服 7.58、7.59 从区域包分发的 BattleTalk2/4/8 共用分支跟入，
        // 按 DirectorId 查 EventHandler，虚表第 43 项查副本文本并排队格式化，最终调用 ShowBattleTalkImage。
        // 包体 0x1C 起依次为名称类型、背景样式和参数个数。当前对白无需格式化参数。
        [SigPattern("8B 4B 08 89 44 24 ? 8B 43 ? 89 54 24 ? 48 8B 13 89 44 24 ? 8B 43 ? 89 44 24 ? E8 * * * *")]
        internal static IntPtr HandleBattleTalkPacketFuncPtr { get; set; }

        /// <summary>
        /// 将战斗对白交给副本控制器查表并显示对白框。
        /// ACT 日志: BattleTalk2 0x10B，由模拟层另行写入。
        /// 客户端会自动生成聊天日志 ChatLog 00:0044。
        /// </summary>
        internal static void HandleBattleTalkPacket(uint directorId, GameObjectId speaker, byte nameType,
            uint nameId, uint textId, uint milliseconds, uint style, uint image)
            => HandleBattleTalkPacketFuncPtr.ThrowIfZero("原生战斗对白函数尚未定位。")
                .Call(directorId, speaker.Id, nameType, nameId, textId, milliseconds, style, image, IntPtr.Zero, (byte)0);
    }
}
