using System.Runtime.InteropServices;

namespace Simulant.Game.FFCS.Client.Game.Network
{
    // FFCS 未声明。国服/国际服 7.58。
    // 从 Zone IPC 的 PlayerSetup 分支进入处理函数，
    // 再沿 PlayerState 初始化调用核对身份、角色资料和职业表的字段读取。
    // 0xC00 是国服原型实测使用的本地调用缓冲区大小。这里声明两版已核对的字段。
    [StructLayout(LayoutKind.Explicit, Size = 0xC00)]
    internal unsafe struct PlayerSetupPacket
    {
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
        internal fixed short ClassJobLevels[35];
        // 以零结尾的 UTF-8 名称。后续在线 ID 字段从 +0x36C 开始。
        [FieldOffset(0x34C)]
        internal fixed byte Name[32];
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
