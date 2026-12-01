using System;

namespace Simulant.Game.FFCS.Client.Game.Gauge
{
    // 原生 Client::Game::Gauge::AstrologianGauge，继承 JobGauge，大小 0x30。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Gauge/JobGauges.cs
    internal struct AstrologianGauge : IMemoryObject
    {
        public IntPtr Ptr { get; set; }
        internal MemoryField<short> Cards => Ptr.Field<short>(0x08); // TODO: use ushort
        internal MemoryField<AstrologianDraw> CurrentDraw => Ptr.Field<AstrologianDraw>(0x0A);
    }

    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Gauge/JobGaugeEnums.cs
    internal enum AstrologianCard
    {
        None = 0,
        Balance = 1,
        Bole = 2,
        Arrow = 3,
        Spear = 4,
        Ewer = 5,
        Spire = 6,
        Lord = 7,
        Lady = 8
    }

    internal enum AstrologianDraw : byte
    {
        Astral = 0,
        Umbral = 1
    }
}
