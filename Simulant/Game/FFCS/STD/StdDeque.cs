using System;
using System.Runtime.InteropServices;

namespace Simulant.Game.FFCS.STD
{
    // 原生 std::deque<T> 的值布局，大小 0x28。
    // https://github.com/aers/FFXIVClientStructs/blob/25b5eb432128e40507dccdfd6428893d6bddc5dd/FFXIVClientStructs/STD/StdDeque.cs
    [StructLayout(LayoutKind.Explicit, Size = 0x28)]
    internal struct StdDeque
    {
        [FieldOffset(0x08)] internal IntPtr Map; // pointer to array of pointers (size MapSize) to arrays of T (size BlockSize)
        [FieldOffset(0x10)] internal ulong MapSize; // size of map
        [FieldOffset(0x18)] internal ulong MyOff; // offset of current first element
        [FieldOffset(0x20)] internal ulong MySize; // current length

        // 项目封装。读取指定元素块的首地址，调用者按元素布局计算块号。
        internal IntPtr GetBlock(ulong blockIndex)
            => Map.ReadPtr(checked((int)((blockIndex & (MapSize - 1)) * (ulong)IntPtr.Size)));
    }
}
