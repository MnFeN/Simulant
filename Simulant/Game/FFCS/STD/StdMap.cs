using System;
using System.Runtime.InteropServices;

namespace Simulant.Game.FFCS.STD
{
    // https://github.com/aers/FFXIVClientStructs/blob/aad0de66f0a6b49f257d224499dd685ceba567da/FFXIVClientStructs/STD/StdMap.cs
    // https://github.com/aers/FFXIVClientStructs/blob/aad0de66f0a6b49f257d224499dd685ceba567da/FFXIVClientStructs/STD/Helper/RedBlackTree.cs
    [StructLayout(LayoutKind.Sequential)]
    internal struct StdMap
    {
        internal IntPtr Head;
        internal long LongCount;

        // 国服/国际服 7.58。
        // 由 LayoutWorld.GetLayoutInstance 跟到 LayoutManager.GetLayoutInstance。
        // 外层树比较 byte 键，内层树比较 ulong 键，两层均从节点 +0x28 取指针值。
        [StructLayout(LayoutKind.Explicit, Size = 0x30)]
        internal struct PointerNode
        {
            [FieldOffset(0x00)] internal IntPtr Left;
            [FieldOffset(0x08)] internal IntPtr Parent;
            [FieldOffset(0x10)] internal IntPtr Right;
            [FieldOffset(0x19)] internal byte IsNil;
            [FieldOffset(0x20)] internal byte ByteKey;
            [FieldOffset(0x20)] internal ulong UInt64Key;
            [FieldOffset(0x28)] internal IntPtr Value;
        }
    }
}
