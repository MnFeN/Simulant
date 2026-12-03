using System;

namespace Simulant.Game.FFCS.Client.Game.Gauge
{
    // 原生 Client::Game::Gauge::DancerGauge，继承 JobGauge，大小 0x10。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Gauge/JobGauges.cs
    internal struct DancerGauge : IMemoryObject
    {
        public IntPtr Ptr { get; set; }
        internal MemoryField<byte> Feathers => Ptr.Field<byte>(0x08);
        internal MemoryField<byte> Esprit => Ptr.Field<byte>(0x09);
        internal MemoryArray<byte> DanceSteps => Ptr.ArrayField<byte>(0x0A, 4);
        internal MemoryField<byte> StepIndex => Ptr.Field<byte>(0x0E);
    }

    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Gauge/JobGaugeEnums.cs
    internal enum DanceStep : byte
    {
        Finish = 0,
        Emboite = 1,
        Entrechat = 2,
        Jete = 3,
        Pirouette = 4
    }
}
