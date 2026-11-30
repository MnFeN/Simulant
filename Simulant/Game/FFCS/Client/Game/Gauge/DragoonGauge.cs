using System;

namespace Simulant.Game.FFCS.Client.Game.Gauge
{
    // 原生 Client::Game::Gauge::DragoonGauge，继承 JobGauge，大小 0x10。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Gauge/JobGauges.cs
    internal struct DragoonGauge : IMemoryObject
    {
        public IntPtr Ptr { get; set; }
        internal MemoryField<short> LotdTimer => Ptr.Field<short>(0x08);
        internal MemoryField<byte> LotdState => Ptr.Field<byte>(0x0A); // This seems to only ever be 0 or 2 now
        internal MemoryField<byte> FirstmindsFocusCount => Ptr.Field<byte>(0x0C);
    }
}
