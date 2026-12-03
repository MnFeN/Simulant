using System;

namespace Simulant.Game.FFCS.Client.Game.Gauge
{
    // 原生 Client::Game::Gauge::SamuraiGauge，继承 JobGauge，大小 0x10。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Gauge/JobGauges.cs
    internal struct SamuraiGauge : IMemoryObject
    {
        public IntPtr Ptr { get; set; }
        internal MemoryField<KaeshiAction> Kaeshi => Ptr.Field<KaeshiAction>(0x0A);
        internal MemoryField<byte> Kenki => Ptr.Field<byte>(0x0B);
        internal MemoryField<byte> MeditationStacks => Ptr.Field<byte>(0x0C);
        internal MemoryField<SenFlags> SenFlags => Ptr.Field<SenFlags>(0x0D);
    }

    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Gauge/JobGaugeEnums.cs
    internal enum KaeshiAction : byte
    {
        Higanbana = 1,
        Goken = 2,
        Setsugekka = 3,
        Namikiri = 4
    }

    [Flags]
    internal enum SenFlags : byte
    {
        None = 0,
        Setsu = 1 << 0,
        Getsu = 1 << 1,
        Ka = 1 << 2
    }
}
