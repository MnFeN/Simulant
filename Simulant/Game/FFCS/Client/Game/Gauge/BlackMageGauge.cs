using System;

namespace Simulant.Game.FFCS.Client.Game.Gauge
{
    // 原生 Client::Game::Gauge::BlackMageGauge，继承 JobGauge，大小 0x30。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Gauge/JobGauges.cs
    internal struct BlackMageGauge : IMemoryObject
    {
        public IntPtr Ptr { get; set; }
        internal MemoryField<short> EnochianTimer => Ptr.Field<short>(0x08);
        public MemoryField<sbyte> ElementStance => Ptr.Field<sbyte>(0x0A);
        internal MemoryField<byte> UmbralHearts => Ptr.Field<byte>(0x0B);
        internal MemoryField<byte> PolyglotStacks => Ptr.Field<byte>(0x0C);
        internal MemoryBitField EnochianActive => Ptr.BitField(0x0D, 0);
        internal MemoryBitField ParadoxActive => Ptr.BitField(0x0D, 1);
        private MemoryField<byte> BitFieldD => Ptr.Field<byte>(0x0D);

        internal int AstralSoulStacks
        {
            get => (BitFieldD >> 2) & 7;
            set => BitFieldD.Set((byte)((BitFieldD & 0xE3) | value << 2));
        }

        internal int UmbralStacks => Math.Max(0, -(sbyte)ElementStance);
        internal int AstralStacks => Math.Max(0, (int)(sbyte)ElementStance);
    }
}
