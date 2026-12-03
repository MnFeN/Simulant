using System;

namespace Simulant.Game.FFCS.Client.Game.Gauge
{
    // 原生 Client::Game::Gauge::ViperGauge，继承 JobGauge，大小 0x18。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Gauge/JobGauges.cs
    internal struct ViperGauge : IMemoryObject
    {
        public IntPtr Ptr { get; set; }
        internal MemoryField<byte> RattlingCoilStacks => Ptr.Field<byte>(0x08);
        internal MemoryField<byte> AnguineTribute => Ptr.Field<byte>(0x09);
        internal MemoryField<byte> SerpentOffering => Ptr.Field<byte>(0x0A);
        internal MemoryField<DreadCombo> DreadCombo => Ptr.Field<DreadCombo>(0x0B);
        internal MemoryField<ushort> ReawakenedTimer => Ptr.Field<ushort>(0x0E);
        internal MemoryField<byte> SerpentComboState => Ptr.Field<byte>(0x10);
    }

    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Gauge/JobGaugeEnums.cs
    internal enum DreadCombo : byte
    {
        Dreadwinder = 1,
        HuntersCoil = 2,
        SwiftskinsCoil = 3,
        PitOfDread = 4,
        HuntersDen = 5,
        SwiftskinsDen = 6
    }

    internal enum SerpentCombo : byte
    {
        DeathRattle = 1,
        LastLash = 2,
        FirstLegacy = 3,
        SecondLegacy = 4,
        ThirdLegacy = 5,
        FourthLegacy = 6
    }
}
