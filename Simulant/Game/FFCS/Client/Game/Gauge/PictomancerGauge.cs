using System;

namespace Simulant.Game.FFCS.Client.Game.Gauge
{
    // 原生 Client::Game::Gauge::PictomancerGauge，继承 JobGauge，大小 0x10。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Gauge/JobGauges.cs
    internal struct PictomancerGauge : IMemoryObject
    {
        public IntPtr Ptr { get; set; }
        internal MemoryField<byte> PalleteGauge => Ptr.Field<byte>(0x08);
        internal MemoryField<byte> Paint => Ptr.Field<byte>(0x0A);
        internal MemoryField<CanvasFlags> CanvasFlags => Ptr.Field<CanvasFlags>(0x0B);
        internal MemoryField<CreatureFlags> CreatureFlags => Ptr.Field<CreatureFlags>(0x0C);
    }

    // 原生 CanvasFlags 与 CreatureFlags，分别对应量谱中的画布与生物标志。
    // 从 FFXIV/Client/Game/Gauge/JobGaugeEnums.cs 拆分到各个职业内部。
    [Flags]
    internal enum CanvasFlags : byte
    {
        Pom = 1,
        Wing = 2,
        Claw = 4,
        Maw = 8,
        Weapon = 16,
        Landscape = 32
    }

    [Flags]
    internal enum CreatureFlags : byte
    {
        Pom = 1,
        Wings = 2,
        Claw = 4,
        MooglePortait = 16,
        MadeenPortrait = 32
    }
}
