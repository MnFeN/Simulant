using Simulant.Game.FFCS.Client.Game.Object;
using System;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Simulant.Game.FFCS.Client.Game.UI
{
    // Client::Game::UI::MarkingController，无基类。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/UI/MarkingController.cs
    internal struct MarkingController : IMemoryObject
    {
        public const uint NoTarget = 0xE0000000;
        internal const int LetterCount = 26;

        [SigPattern("48 8D 0D * * * * 4C 8B 85")]
        public static IntPtr InstancePtr { get; set; }

        public static MarkingController Instance => InstancePtr.As<MarkingController>();
        public IntPtr Ptr { get; set; }

        internal MemoryArray<GameObjectId> Markers => Ptr.ArrayField<GameObjectId>(0x10, 17); //17 * GameObjectId
        internal MemoryArray<uint> LetterMarkers => Ptr.ArrayField<uint>(0x98, LetterCount); //26 * ObjectId

        [StructLayout(LayoutKind.Explicit, Size = 0x20)]
        internal struct FieldMarker
        {
            [FieldOffset(0x00)] public Vector3 Position;
            [FieldOffset(0x10)] public int X;
            [FieldOffset(0x14)] public int Y;
            [FieldOffset(0x18)] public int Z;
            [FieldOffset(0x1C)] public byte Active;
        }

        internal delegate void FieldMarkerUpdate(Span<FieldMarker> markers);

        internal void UpdateFieldMarkers(FieldMarkerUpdate update)
        {
            GameFunctions.CheckStatus(Ptr);
            var memory = GameInterop.Connection.Memory;
            var start = Ptr + 0x1E0;
            var size = 8 * Marshal.SizeOf<FieldMarker>();
            var bytes = memory.ReadBytes(start, size);
            if (bytes == null || bytes.Length != size)
                throw new InvalidOperationException("未能完整读取场地标点。");

            update(MemoryMarshal.Cast<byte, FieldMarker>(bytes.AsSpan()));

            if (memory.WriteBytes(start, bytes) != bytes.Length)
                throw new InvalidOperationException("未能完整写入场地标点。");
        }
    }
}
