using System;

namespace Simulant.Game.FFCS.Client.Game.Gauge
{
    // 原生 Client::Game::Gauge::MachinistGauge，继承 JobGauge，大小 0x10。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Gauge/JobGauges.cs
    internal struct MachinistGauge : IMemoryObject
    {
        public IntPtr Ptr { get; set; }
        internal MemoryField<short> OverheatTimeRemaining => Ptr.Field<short>(0x08);
        internal MemoryField<short> SummonTimeRemaining => Ptr.Field<short>(0x0A);
        internal MemoryField<byte> Heat => Ptr.Field<byte>(0x0C);
        internal MemoryField<byte> Battery => Ptr.Field<byte>(0x0D);
        internal MemoryField<byte> LastSummonBatteryPower => Ptr.Field<byte>(0x0E);
        internal MemoryField<byte> TimerActive => Ptr.Field<byte>(0x0F);
    }
}
