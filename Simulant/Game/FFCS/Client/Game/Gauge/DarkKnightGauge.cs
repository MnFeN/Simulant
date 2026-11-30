using System;

namespace Simulant.Game.FFCS.Client.Game.Gauge
{
    // 原生 Client::Game::Gauge::DarkKnightGauge，继承 JobGauge，大小 0x18。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Gauge/JobGauges.cs
    internal struct DarkKnightGauge : IMemoryObject
    {
        public IntPtr Ptr { get; set; }
        internal MemoryField<byte> Blood => Ptr.Field<byte>(0x08);
        internal MemoryField<byte> DarkArtsState => Ptr.Field<byte>(0x09);
        internal MemoryField<ushort> DarksideTimer => Ptr.Field<ushort>(0x0A);
        internal MemoryField<ushort> ShadowTimer => Ptr.Field<ushort>(0x0C);
        internal MemoryField<ushort> DeliriumStep => Ptr.Field<ushort>(0x10);
    }
}
