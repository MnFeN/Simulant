using System;

namespace Simulant.Game.FFCS.Client.Game.Gauge
{
    // 原生 Client::Game::Gauge::RedMageGauge，继承 JobGauge，大小 0x50。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Gauge/JobGauges.cs
    internal struct RedMageGauge : IMemoryObject
    {
        public IntPtr Ptr { get; set; }
        internal MemoryField<byte> WhiteMana => Ptr.Field<byte>(0x08);
        internal MemoryField<byte> BlackMana => Ptr.Field<byte>(0x09);
        internal MemoryField<byte> ManaStacks => Ptr.Field<byte>(0x0A);
    }
}
