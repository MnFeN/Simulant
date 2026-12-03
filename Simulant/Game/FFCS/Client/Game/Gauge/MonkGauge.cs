using System;

namespace Simulant.Game.FFCS.Client.Game.Gauge
{
    // 原生 Client::Game::Gauge::MonkGauge，继承 JobGauge，大小 0x10。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Gauge/JobGauges.cs
    internal struct MonkGauge : IMemoryObject
    {
        public IntPtr Ptr { get; set; }
        internal MemoryField<byte> Chakra => Ptr.Field<byte>(0x08); // Chakra count
        internal MemoryField<BeastChakraType> BeastChakra1 => Ptr.Field<BeastChakraType>(0x09); // OpoOpoChakra = 1, RaptorChakra = 2, CoeurlChakra = 3 (only one value)
        internal MemoryField<BeastChakraType> BeastChakra2 => Ptr.Field<BeastChakraType>(0x0A); // OpoOpoChakra = 1, RaptorChakra = 2, CoeurlChakra = 3 (only one value)
        internal MemoryField<BeastChakraType> BeastChakra3 => Ptr.Field<BeastChakraType>(0x0B); // OpoOpoChakra = 1, RaptorChakra = 2, CoeurlChakra = 3 (only one value)
        internal MemoryField<byte> BeastChakraStacks => Ptr.Field<byte>(0x0C);
        internal MemoryField<NadiFlags> Nadi => Ptr.Field<NadiFlags>(0x0D); // LunarNadi = 1, SolarNadi = 2, Both = 3
        internal MemoryField<ushort> BlitzTimeRemaining => Ptr.Field<ushort>(0x0E); // 20 seconds
    }

    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Gauge/JobGaugeEnums.cs
    internal enum BeastChakraType : byte
    {
        None = 0,
        OpoOpo = 1,
        Raptor = 2,
        Coeurl = 3
    }

    [Flags]
    internal enum NadiFlags : byte
    {
        Lunar = 1,
        Solar = 2
    }
}
