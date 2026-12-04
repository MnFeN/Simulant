using Simulant.Game.FFCS.Client.System.String;
using System;
using System.Runtime.InteropServices;

namespace Simulant.Game.FFCS.Common.Configuration
{
    // Common::Configuration::ConfigBase
    //   Client::System::Common::NonCopyable
    // 大小 0x110。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Common/Configuration/ConfigBase.cs
    internal struct ConfigBase : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        // FFCS 未声明。国服/国际服 7.58。沿 CharacterConfigLoader 的读取完成回调，
        // 确认入口接收 COMMON.DAT 的 Utf8String，并通过原生配置变更通知更新界面。
        [SigPattern("48 89 5C 24 ? 56 48 81 EC ? ? ? ? 48 8B 05 ? ? ? ? 48 33 C4 48 89 84 24 ? ? ? ? 8B 41 ? 48 8B F2 48 8B D9 83 F8 07")]
        internal static IntPtr LoadFromTextFuncPtr { get; set; }

        internal void LoadFromText(string text)
        {
            var input = RemoteInput.CString(text);
            var memory = GameInterop.Connection.Memory;
            var storage = memory.AllocateMemory(Marshal.SizeOf<Utf8String>())
                .ThrowIfZero("无法分配角色配置文本缓冲区。");
            try
            {
                Utf8String.Ctor_FromSequence(storage, input, new UIntPtr((uint)input.Bytes.Length - 1));
                try
                {
                    LoadFromTextFuncPtr.Call(Ptr, storage);
                }
                finally
                {
                    Utf8String.Dtor(storage);
                }
            }
            finally
            {
                memory.FreeMemory(storage);
            }
        }
    }
}
