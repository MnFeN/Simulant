using System;

namespace Simulant.Game.FFCS.Client.Game.Gauge
{
    // 原生 Client::Game::Gauge::BardGauge，继承 JobGauge，大小 0x10。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Gauge/JobGauges.cs
    internal struct BardGauge : IMemoryObject
    {
        public IntPtr Ptr { get; set; }
        internal MemoryField<ushort> SongTimer => Ptr.Field<ushort>(0x08);
        internal MemoryField<byte> Repertoire => Ptr.Field<byte>(0x0C);
        internal MemoryField<byte> SoulVoice => Ptr.Field<byte>(0x0D);
        internal MemoryField<byte> RadiantFinaleCoda => Ptr.Field<byte>(0x0E);
        internal MemoryField<SongFlags> SongFlags => Ptr.Field<SongFlags>(0x0F); // bitfield
    }

    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Gauge/JobGaugeEnums.cs
    [Flags]
    internal enum SongFlags : byte
    {
        None = 0,
        MagesBallad = 1 << 0,
        ArmysPaeon = 1 << 1,
        WanderersMinuet = MagesBallad | ArmysPaeon,
        MagesBalladLastPlayed = 1 << 2,
        ArmysPaeonLastPlayed = 1 << 3,
        WanderersMinuetLastPlayed = MagesBalladLastPlayed | ArmysPaeonLastPlayed,
        MagesBalladCoda = 1 << 4,
        ArmysPaeonCoda = 1 << 5,
        WanderersMinuetCoda = 1 << 6
    }
}
