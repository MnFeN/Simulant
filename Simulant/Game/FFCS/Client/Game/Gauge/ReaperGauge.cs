using System;

namespace Simulant.Game.FFCS.Client.Game.Gauge
{
    // 原生 Client::Game::Gauge::ReaperGauge，继承 JobGauge，大小 0x30。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Gauge/JobGauges.cs
    internal struct ReaperGauge : IMemoryObject
    {
        public IntPtr Ptr { get; set; }
        internal MemoryField<byte> Soul => Ptr.Field<byte>(0x08);
        internal MemoryField<byte> Shroud => Ptr.Field<byte>(0x09);
        internal MemoryField<ushort> EnshroudedTimeRemaining => Ptr.Field<ushort>(0x0A);
        internal MemoryField<byte> LemureShroud => Ptr.Field<byte>(0x0C);
        internal MemoryField<byte> VoidShroud => Ptr.Field<byte>(0x0D);
    }
}
