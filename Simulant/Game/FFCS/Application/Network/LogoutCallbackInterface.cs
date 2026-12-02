using System;
using System.Runtime.InteropServices;

namespace Simulant.Game.FFCS.Application.Network
{
    // Application::Network::LogoutCallbackInterface
    // 无基类，大小 0x08。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Application/Network/LogoutCallbackInterface.cs
    internal struct LogoutCallbackInterface : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        /// <summary>项目便捷重载，使用正常登出参数返回标题画面。</summary>
        internal void OnLogout() => OnLogout(new LogoutParams { Code = 10000 });

        internal void OnLogout(LogoutParams logoutParams)
            => Ptr.CallVFunc(1, RemoteInput.Struct(logoutParams));

        [StructLayout(LayoutKind.Explicit, Size = 0x08)]
        internal struct LogoutParams
        {
            [FieldOffset(0x00)]
            internal int Type; // 2 opens the Dialogue box
            [FieldOffset(0x04)]
            internal int Code; // 10000 for normal logout, 90002 for disconnect (lost connection)
        }
    }
}
