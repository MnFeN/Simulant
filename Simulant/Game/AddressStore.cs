using System;

namespace Simulant.Game
{
    internal static class AddressStore
    {
        //NetworkModule.UpdateZoneClient
        // → PacketReceiverCallback 主虚表槽 1 → ForwardZonePacketFuncPtr
        // → PacketDispatcher 的 Zone 虚表槽 1 → OnReceivePacketFuncPtr

        // 国服 7.58 的签名；国际服 7.58 未命中，更换了保存包头和参数的寄存器。
        // 两版都可沿 PacketDispatcher 构造函数写入的 Zone 虚表槽 1 找到 OnReceivePacket（见 Hyperborea）。
        // 为避免与 OmenTools 冲突，收包 Hook 已改用 ForwardZonePacketFuncPtr。
        
        //[SigPattern("48 89 5C 24 ?? 55 56 57 41 54 41 55 41 56 41 57 48 8D AC 24 ?? ?? ?? ?? B8 ?? ?? ?? ?? E8 ?? ?? ?? ?? 48 2B E0 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 85 ?? ?? ?? ?? 45 0F B7 78 ?? 4D 8B E8 8B F2 48 8B F9")]
        //[Patch(5)]
        //internal static IntPtr OnReceivePacketFuncPtr { get; set; }

        // FFCS 未声明。国服/国际服 7.58。
        // NetworkModule.UpdateZoneClient 取出区域包后，通过 PacketReceiverCallback 的主虚表槽 1 调用本入口。
        // 本入口把 this 调整到 +0x08 的 PacketDispatcher 子对象，经其 Zone 虚表槽 1 尾跳到 OnReceivePacket。
        // 签名包含了后一个函数的指令，以区分同形转发。
        [SigPattern("48 8B 41 08 48 83 C1 08 48 FF 60 08 CC CC CC CC 80 61 24 FC 48 8D 05 ?? ?? ?? ?? 48 89 01")]
        [Patch(4)]
        internal static IntPtr ForwardZonePacketFuncPtr { get; set; }

        // Hyperborea
        // 从 ZoneClient.SendPacket 沿转发调用进入。入口前三条 mov 只用 rsp 寻址，共 15 字节，
        // 将 rbx、rsi、r12 保存到调用者预留的栈槽，可原样搬入代码洞内的同一栈帧。
        [SigPattern("48 89 5C 24 ?? 48 89 74 24 ?? 4C 89 64 24 ?? 55 41 56 41 57 48 8B EC 48 83 EC 70")]
        [Patch(15)]
        public static IntPtr OnSendPacketFuncPtr { get; set; }

        // FFCS 未声明。国服/国际服 7.59。
        // 下列四个 SendZonePacket 用于在离线状态下接收客户端请求。
        // 离线时 ZoneClient 为空，多数请求在上游判空后被拦截，故需要额外 Hook 以下四个上游函数。

        // 从构包函数的 call 追到 NetworkModuleProxy，再沿代理的 call 进入 NetworkModule。
        // 四个入口都以 rdx 传递发送描述符，在 ZoneClient 判空后调用 ZoneClient.SendPacket。
        // 离线采集须在判空前进行。普通发送末参为 0，立即发送为 1，编号仅区分三个普通入口。
        // 各代理的直接调用指令相同。三个普通入口用前一函数的 ret 和对齐填充区分，Patch 偏移跳过这段前缀。

        // GameMain.ExecuteCommand 写入命令参数并清零尾部字段后发送。
        [SigPattern("C3 CC CC CC CC CC CC CC CC CC 48 83 EC 38 48 8B 89 ?? ?? ?? ?? 48 85 C9 74 ?? C6 44 24 ?? 00")]
        [Patch(14, offset: 10)]
        internal static IntPtr SendZonePacketFuncPtr { get; set; }

        // ActionManager.UseActionLocation 的普通技能构包函数检查立即发送标志后，第一处 call 立即发送，第二处普通发送。
        [SigPattern("48 83 EC 38 48 8B 89 ?? ?? ?? ?? 48 85 C9 74 ?? C6 44 24 ?? 01")]
        [Patch(14)]
        internal static IntPtr SendZonePacketImmediateFuncPtr { get; set; }

        // 从 AgentCountDownSettingDialog 确认事件追到开始倒计时的构包函数，写入两个标记后发送。
        // InfoProxyPartyInvite.InviteToPartyInInstanceByEntityId 也走此入口。
        [SigPattern("C3 CC CC CC 48 83 EC 38 48 8B 89 ?? ?? ?? ?? 48 85 C9 74 ?? C6 44 24 ?? 00")]
        [Patch(14, offset: 4)]
        internal static IntPtr SendZonePacket2FuncPtr { get; set; }

        // CharaCard.RequestCharaCardForGameObject 写入冒险者铭牌请求的两个标记后发送。
        [SigPattern("C3 CC CC CC CC CC CC CC CC CC CC CC CC CC CC 48 83 EC 38 48 8B 89 ?? ?? ?? ?? 48 85 C9 74 ?? C6 44 24 ?? 00")]
        [Patch(14, offset: 15)]
        internal static IntPtr SendZonePacket3FuncPtr { get; set; }

        // 从 ZoneClient.SendPacket 的交叉引用还能找到两个同形的普通入口。
        // 对应的 NetworkModuleProxy 转发函数均未发现调用者或地址引用，未安装 Hook。

        // 国服 7.58、7.59。沿 HandleActorControl 的三个收包分支进入各自的回放记录函数。
        // mov r8d, imm32 的立即数从指令 +2 开始，低 16 位为 opcode。栈上的包体长度区分三个调用点。
        [SigPattern("41 B8 ? ? 00 00 48 C7 44 24 ? 18 00 00 00 4C 8B CB 8B D6 48 8B CF E8 ? ? ? ?")]
        internal static IntPtr ActorControlOpcodeLocatePtr { get; set; }

        [SigPattern("41 B8 ? ? 00 00 48 C7 44 24 ? 28 00 00 00 4C 8B CD 41 8B D7 48 8B CB E8 ? ? ? ?")]
        internal static IntPtr ActorControlSelfOpcodeLocatePtr { get; set; }

        [SigPattern("41 B8 ? ? 00 00 48 C7 44 24 ? 20 00 00 00 4C 8B CB 8B D6 48 8B CF E8 ? ? ? ?")]
        internal static IntPtr ActorControlTargetOpcodeLocatePtr { get; set; }

        // Hyperborea
        //                      ↓ ↓ ↓ ↓
        [SigPattern("C7 44 24 ? ? ? ? ? 48 F7 F1")]
        public static IntPtr HeartBeatOpcodeLocatePtr { get; set; }
        public static ushort HeartBeatOpcode => HeartBeatOpcodeLocatePtr.Read<ushort>(0x4);

        // FFCS 未声明。国服/国际服 7.58。
        // 从 NetworkModule 的区域更新出发，跟踪读取 ZoneClient 状态后将 90002 写入下线参数的分支。
        // 该分支随后调用 LogoutCallback.OnLogout，再进入区域和聊天连接回收。
        // 通配下线参数的栈偏移和 NetworkModule 成员位移，保留原因码与分支布局。
        // cmovg ecx, edx：前面的 cmp 检查区域连接状态，edx 是 90002。
        [SigPattern("83 F8 04 BA 92 5F 01 00 0F 4F CA 89 4C 24 ?? 49 8B 8E ?? ?? ?? ?? EB 08 C7 44 24 ?? 91 5F 01 00 48 8B 01 48 8D 54 24 ?? FF 50 08 49 8B 8E ?? ?? ?? ??")]
        [Patch(3, offset: 8)]
        internal static IntPtr ZoneDisconnectBranchPtr { get; set; }

        // FFCS 未声明。国服、国际服 7.59。
        // 从 CharacterBase.Create 的玩家绘制调用者进入捏脸修正函数。
        // 复制 26 字节后在 E8 ? ? ? ? 处调用有效性检查，若有异常数据则调用后修正，无异常（true）时直接返回。
        // Hook 用于将 NPC 外观应用于自身，防止 NPC 的脸型、肤色、发型被校正。
        [SigPattern("F2 0F 10 4A ? 0F 11 01 F2 0F 11 49 ? 66 89 41 ? 49 8B C8 " +
            "E8 ? ? ? ? 0F B6 E8 84 C0 0F 85 ? ? ? ?")]
        [Patch(5, offset: 20)]
        internal static IntPtr PlayerCustomizeValidationCallPtr { get; set; }

        // 从 ActionManager.UseActionLocation 沿普通动作分支进入构包函数，跟踪其交给区域发送包装的缓冲区。
        // 确认缓冲头写入 opcode 和长度，正文 +0x10 写完整目标身份，+0x18 写 extraParam。
        // 三条签名都从 mov dword ptr [rsp+20h], imm32 开始，opcode 是指令 +4 的低 16 位，
        // 高两字节为零，随后用长度写入和正文存储指令区分三个构包函数。
        //                       ↓ ↓ ↓  ↓
        [SigPattern("C7 44 24 20 ? ? 00 00 45 33 C0 48 C7 44 24 28 30 00 00 00 89 ? 24 40 0F B6 ?")]
        internal static IntPtr ActionRequestOpcodeLocatePtr { get; set; }

        // 从 ActionManager.UseActionLocation 沿地面选点分支进入构包函数。
        // 核对 location 的三个 float 按原生 XYZ 写入正文 +0x0C，opcode 和长度写入之后是动作类型、请求序号的存储。
        //                       ↓ ↓ ↓  ↓
        [SigPattern("C7 44 24 20 ? ? 00 00 48 C7 44 24 28 28 00 00 00 89 ? 24 40 40 88 ? 24 45 66 89 ? 24 46")]
        internal static IntPtr GroundActionRequestOpcodeLocatePtr { get; set; }

        // 从 ActionManager.UseActionLocation 检查末尾参数 a7 的非零分支，沿调用进入构包函数。
        // 核对解析后的 GameObjectId 按 64 位写在正文 +0x10，+0x18 紧跟 location 的三个 float。
        //                       ↓ ↓ ↓  ↓
        [SigPattern("C7 44 24 20 ? ? 00 00 48 C7 44 24 28 38 00 00 00 89 ? 24 40 40 88 ? 24 45 48 89 ? 24 50")]
        internal static IntPtr TargetedGroundActionRequestOpcodeLocatePtr { get; set; }

        // 从 GameMain.ExecuteCommand 找到写入区域发送描述符的 opcode。
        // 紧接着写入长度和正文，依次保存 command 与四个参数，可与 Hotbar.CancelCast 的调用参数互证。
        // 参数存储指令的 ModR/M 字节通配，允许编译器换用源寄存器。签名末条存储的栈位移为 0x4C，坐标命令为 0x50。
        //                       ↓ ↓ ↓  ↓
        [SigPattern("C7 44 24 20 ? ? 00 00 48 C7 44 24 28 30 00 00 00 89 ? 24 40 89 ? 24 44 89 ? 24 48 89 ? 24 4C")]
        internal static IntPtr ExecuteCommandOpcodeLocatePtr { get; set; }

        // 从 ActionManager.UseAction 的 PetAction 选点分支出发，沿地面选点确认进入 GameMain.ExecuteLocationCommand。
        // 确认命令 1800 的 PetAction 行号在正文 +0x04，location 的三个原生 float 从正文 +0x14 开始。
        // 和 ExecuteCommand 一样从描述符 opcode 的写入指令定位，后续长度和参数存储用于区分构包函数。
        //                       ↓ ↓ ↓  ↓
        [SigPattern("C7 44 24 20 ? ? 00 00 48 C7 44 24 28 30 00 00 00 89 ? 24 40 89 ? 24 44 89 ? 24 48 89 ? 24 50")]
        internal static IntPtr ExecuteLocationCommandOpcodeLocatePtr { get; set; }

        // FFCS 未声明。国服/国际服 7.59。
        // 从 AgentCountDownSettingDialog 的确认事件沿 Active 两个分支追到构包函数。
        // opcode 在指令 +4，开始写入 16 位秒数，取消在同一位置写入单字节 0。
        [SigPattern("C7 44 24 ?? ?? ?? ?? ?? 48 8B C8 48 C7 44 24 ?? 38 00 00 00 0F 11 44 24 ?? 66 89 74 24 ??")]
        internal static IntPtr CountdownOpcodeLocatePtr { get; set; }

        [SigPattern("C7 44 24 ?? ?? ?? ?? ?? 48 8B C8 48 C7 44 24 ?? 38 00 00 00 0F 11 44 24 ?? C6 44 24 ?? 00")]
        internal static IntPtr CountdownCancelOpcodeLocatePtr { get; set; }

    }

}
