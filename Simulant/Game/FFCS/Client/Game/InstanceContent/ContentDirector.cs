using Simulant.Game.FFCS.Client.Game.Event;
using System;
using System.IO;

namespace Simulant.Game.FFCS.Client.Game.InstanceContent
{
    // Client::Game::InstanceContent::ContentDirector
    //   Client::Game::Event::Director
    //     Client::Game::Event::LuaEventHandler
    //       Client::Game::Event::EventHandler
    // https://github.com/aers/FFXIVClientStructs/blob/aad0de66f0a6b49f257d224499dd685ceba567da/FFXIVClientStructs/FFXIV/Client/Game/InstanceContent/ContentDirector.cs
    public struct ContentDirector : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        // Inherits<Director>
        // private Director Director => Ptr.As<Director>();
        // #region Director
        // #endregion
        public MemoryField<byte> ContentTypeRowId => Ptr.Field<byte>(0x4E6);
        public MapEffectList MapEffects => Ptr.ReadPtr(0xC90).As<MapEffectList>();
        /// <remarks> This might also be a countdown until the content starts (e.g. Frontlines), then the actual time left of the content. </remarks>
        public MemoryField<float> ContentTimeLeft => Ptr.Field<float>(0xCF0);

        [SigPattern("E8 * * * * 3A C3 74 ?? 44 0F B7 C5")]
        public static IntPtr PlayMapEffectTimelineFuncPtr { get; set; }

        /// <summary>按照本项目命名应为 PlayMapEffectDirect，是最底层的播放函数，不包含写入的 maskTimelineIndex。</summary>
        public bool PlayMapEffectTimeline(uint index, ushort playTimelineIndex)
            => PlayMapEffectTimelineFuncPtr.Call<bool>(Ptr, index, playTimelineIndex);

        public uint GetCurrentLevel() => Ptr.CallVFunc<uint>(304);

        public uint GetMaxLevel() => Ptr.CallVFunc<uint>(305);

        // 国服/国际服 7.58。
        // InstanceContentDirector 和 PublicContentDirector 的虚槽 331 读取各自的时限并将分钟换算为秒。
        /// <summary>获取副本时限，单位为秒。</summary>
        public uint GetContentTimeMax() => Ptr.CallVFunc<uint>(331);

        public struct MapEffectList : IMemoryObject
        {
            public IntPtr Ptr { get; set; }

            internal const int Capacity = 128;

            // [FieldOffset(0x00), FixedSizeArray] internal FixedSizeArray128<MapEffectItem> _items;
            public MapEffectItem GetItem(int index) => Ptr.As<MapEffectItem>(0x00 + index * MapEffectItemSize); // temp until we implement the array struct
            public MemoryField<ushort> ItemCount => Ptr.Field<ushort>(0x602);
            public MemoryField<byte> Dirty => Ptr.Field<byte>(0x604);
        }

        private const int MapEffectItemSize = 0x0C;
        public struct MapEffectItem : IMemoryObject
        {
            public IntPtr Ptr { get; set; }

            public MemoryField<uint> LayoutId => Ptr.Field<uint>(0x00); // ContentDirectorManagedSG.Unknown0
            public MemoryField<byte> Unknown1 => Ptr.Field<byte>(0x05); // ContentDirectorManagedSG.Unknown1
            public MemoryField<ushort> State => Ptr.Field<ushort>(0x08);
            public MemoryField<byte> Flags => Ptr.Field<byte>(0x0A);

            // FFCS 未声明。国服/国际服 7.58。沿 PlayMapEffectTimeline 的调用处追到场地更新循环。
            // 表示该槽位是否待补播。后续补播成功后自动清除此位。
            internal MemoryBitField IsTimelinePending => Ptr.BitField(0x0A, 0);

            // FFCS 未声明。国服/国际服 7.58。沿 PlayMapEffectTimeline 的调用处追到 ApplyMapEffect。
            // 场地更新补播成功时，自动设置此值为 1。
            // 该位为 0 时，收包逻辑跳过 TimelineIndex 的即时播放。
            internal MemoryBitField IsTimelineApplied => Ptr.BitField(0x0A, 1);
        }
    }
}
