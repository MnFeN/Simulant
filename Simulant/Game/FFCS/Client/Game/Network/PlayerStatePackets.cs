using System.Runtime.InteropServices;

namespace Simulant.Game.FFCS.Client.Game.Network
{
    // FFCS 未声明。国服 7.58、7.59，国际服 7.58。
    // 从 Zone IPC 的 PlayerSetup 分支进入处理函数，
    // 再沿 PlayerState 初始化调用核对身份、角色资料和职业表的字段读取。
    // 0xC00 是国服原型实测使用的本地调用缓冲区大小。
    [StructLayout(LayoutKind.Explicit, Size = 0xC00)]
    internal unsafe struct PlayerSetupPacket
    {
        internal const int ClassJobLevelCount = 35;
        internal const int MountUnlockByteCount = 45;
        internal const int OrnamentUnlockByteCount = 8;
        internal const int GlassesStyleUnlockByteCount = 9;
        internal const int UnlockLinkByteCount = 92;
        internal const int AetheryteUnlockByteCount = 30;
        internal const int HowToUnlockByteCount = 38;
        internal const int CompanionUnlockByteCount = 75;
        internal const int TripleTriadCardUnlockByteCount = 60;
        internal const int OrchestrionRollUnlockByteCount = 112;
        internal const int InstanceContentUnlockByteCount = 76;
        internal const int MiscContentUnlockByteCount = 5;

        [FieldOffset(0x00)]
        internal ulong ContentId;
        [FieldOffset(0x18)]
        internal uint EntityId;
        [FieldOffset(0x82)]
        internal byte MaxLevel;
        [FieldOffset(0x83)]
        internal byte MaxExpansion;
        [FieldOffset(0x87)]
        internal byte Race;
        [FieldOffset(0x88)]
        internal byte Tribe;
        [FieldOffset(0x89)]
        internal byte Sex;
        [FieldOffset(0x8A)]
        internal byte ClassJobId;
        // 按 ClassJob.ExpArrayIndex 索引，调用时写入对应职业等级。
        [FieldOffset(0x164)]
        internal fixed short ClassJobLevels[ClassJobLevelCount];

        // FFCS 未声明。国服 7.58、7.59，国际服 7.58。
        // PlayerSetup 的 PlayerState 初始化调用把这三段数据写入坐骑、时尚配饰和眼镜样式位图。
        // 国服 7.59 的 IsGlassesStyleUnlocked 可读到样式 71，包含跟在上游 8 字节声明后的第 9 字节。
        [FieldOffset(0x2E2)]
        internal fixed byte MountUnlocks[MountUnlockByteCount];
        [FieldOffset(0x30F)]
        internal fixed byte OrnamentUnlocks[OrnamentUnlockByteCount];
        [FieldOffset(0x317)]
        internal fixed byte GlassesStyleUnlocks[GlassesStyleUnlockByteCount];

        // 以零结尾的 UTF-8 名称。后续在线 ID 字段从 +0x36C 开始。
        [FieldOffset(0x34C)]
        internal fixed byte Name[32];

        // FFCS 未声明。国服 7.58、7.59，国际服 7.58。
        // 沿 PacketDispatcher.HandlePlayerSetupPacket 的 PlayerState 初始化调用，
        // 核对写入 UIState._unlockLinks 后用于刷新主菜单的位图。
        [FieldOffset(0x38C)]
        internal fixed byte UnlockLinks[UnlockLinkByteCount];

        // FFCS 未声明。国服 7.58、7.59，国际服 7.58。
        // 同一初始化调用将这几段写入 UIState 对应的解锁位图，
        // 并按置位数量重算宠物与九宫幻卡的持有数量。
        [FieldOffset(0x3E8)]
        internal fixed byte AetheryteUnlocks[AetheryteUnlockByteCount];
        [FieldOffset(0x61C)]
        internal fixed byte HowToUnlocks[HowToUnlockByteCount];
        [FieldOffset(0x642)]
        internal fixed byte CompanionUnlocks[CompanionUnlockByteCount];
        [FieldOffset(0x9A2)]
        internal fixed byte TripleTriadCardUnlocks[TripleTriadCardUnlockByteCount];

        // FFCS 未声明。国服 7.58、7.59，国际服 7.58。
        // 同一初始化调用分两批各复制 56 字节到 PlayerState._unlockedOrchestrionRolls。
        [FieldOffset(0xA30)]
        internal fixed byte OrchestrionRollUnlocks[OrchestrionRollUnlockByteCount];

        // FFCS 未声明。国服 7.58、7.59，国际服 7.58。
        // 同一初始化调用写入 PlayerState 从 _unlockedSpecialContent 到 _unlockedFrontlines 的连续位图，
        // 包含特殊玩法、团队任务、迷宫挑战、行会令、讨伐歼灭战、水晶冲突和纷争前线。
        [FieldOffset(0xADB)]
        internal fixed byte InstanceContentUnlocks[InstanceContentUnlockByteCount];

        // FFCS 未声明。国服 7.58、7.59，国际服 7.58。
        // 同一初始化调用写入 PlayerState._unlockedMiscContent 起点的五个字节。
        // 沿 UIState.IsInstanceContentUnlocked 的 LookupIndex 分支核对索引范围为 1 至 40。
        [FieldOffset(0xB7D)]
        internal fixed byte MiscContentUnlocks[MiscContentUnlockByteCount];
    }

    // FFCS 未声明。国服 7.58、7.59，国际服 7.58。
    // Zone IPC 的任务完成记录分支将负载开头的 751 字节拷贝到 QuestManager._completedQuests。
    // QuestManager.IsQuestComplete 取任务行号的低 16 位，同一字节内从最高位开始对应任务。
    [StructLayout(LayoutKind.Explicit, Size = ByteCount)]
    internal unsafe struct QuestCompletionFlags
    {
        internal const int ByteCount = 751;

        [FieldOffset(0)]
        internal fixed byte Flags[ByteCount];
    }

    // FFCS 未声明。国服/国际服 7.58。
    // 从 Zone IPC 的 PlayerClassInfo 分支进入处理函数，
    // 依次核对 PlayerState 的职业、当前等级与职业等级写入，以及转职日志分支。
    [StructLayout(LayoutKind.Explicit, Size = 0x08)]
    internal struct PlayerClassInfoPacket
    {
        [FieldOffset(0x00)]
        internal byte ClassJobId;
        [FieldOffset(0x02)]
        internal byte Unk02;
        // 非零时使用 LogMessage 1281 的「专家」文案：XX 的职业转换成了专家 XXX。
        [FieldOffset(0x03)]
        internal byte IsSpecialist;
        [FieldOffset(0x04)]
        internal ushort CurrentLevel;
        [FieldOffset(0x06)]
        internal ushort ClassJobLevel;
    }

    // FFCS 未声明。国服/国际服 7.58。
    // 从 Zone IPC 的 PlayerStats 分支进入处理函数，对照 BaseParam 表循环和末尾的固定次数循环，
    // 核对两组值的读取范围。
    [StructLayout(LayoutKind.Explicit, Size = 0x90)]
    internal unsafe struct PlayerStatsPacket
    {
        // 按 BaseParam.PacketIndex 索引。
        [FieldOffset(0x00)]
        internal fixed int Attributes[30];
        // 原生处理函数将这组值写到 PlayerState +0x190 起的六个槽位。
        [FieldOffset(0x78)]
        internal fixed int Unk78[6];
    }
}
