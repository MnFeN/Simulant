using System;

namespace Simulant.Game.FFCS.Client.Game.Gauge
{
    // 原生 Client::Game::Gauge::SummonerGauge，继承 JobGauge，大小 0x10。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Gauge/JobGauges.cs
    internal struct SummonerGauge : IMemoryObject
    {
        public IntPtr Ptr { get; set; }
        internal MemoryField<ushort> SummonTimer => Ptr.Field<ushort>(0x08); // millis counting down
        internal MemoryField<ushort> AttunementTimer => Ptr.Field<ushort>(0x0A); // millis counting down
        internal MemoryField<byte> ReturnSummon => Ptr.Field<byte>(0x0C); // Pet sheet (23=Carbuncle, the only option now)
        internal MemoryField<AetherFlags> AetherFlags => Ptr.Field<AetherFlags>(0x0F); // bitfield
        private MemoryField<byte> BitFieldE => Ptr.Field<byte>(0x0E); // Count of "Attunement cost" resource
        internal byte AttunementType => (byte)(BitFieldE.Get() & 3);
        internal byte AttunementCount => (byte)(BitFieldE.Get() >> 2);

        // 项目封送方法，按 FFCS 的两位类型和六位层数一次写入。
        internal void SetAttunement(byte type, byte count) => BitFieldE.Set((byte)(type | (count << 2)));
    }
}
