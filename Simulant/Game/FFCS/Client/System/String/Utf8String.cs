using System;
using System.Runtime.InteropServices;

namespace Simulant.Game.FFCS.Client.System.String
{
    // Client::System::String::Utf8String，无基类。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/System/String/Utf8String.cs
    [StructLayout(LayoutKind.Explicit, Size = 0x68)]
    internal struct Utf8String
    {
        [FieldOffset(0x00)] public IntPtr Text;
        [FieldOffset(0x08)] public long Capacity;
        [FieldOffset(0x10)] public long BytesUsed;
        [FieldOffset(0x18)] public long Length;

        [SigPattern("E8 * * * * 41 8B CF EB 15")]
        internal static IntPtr Ctor_FromSequenceFuncPtr { get; set; }

        internal static void Ctor_FromSequence(IntPtr ptr, RemoteInput str, UIntPtr length)
            => Ctor_FromSequenceFuncPtr.Call(ptr, str, length);

        [SigPattern("E8 * * * * C7 44 F5")]
        internal static IntPtr DtorFuncPtr { get; set; }

        internal static void Dtor(IntPtr ptr)
            => DtorFuncPtr.Call(ptr);
    }
}
