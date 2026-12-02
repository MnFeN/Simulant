using System;

namespace Simulant.Game.FFCS.Client.UI.Info
{
    // 原生 Client::UI::Info::InfoProxyInterface，无基类，大小 0x18。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/UI/Info/InfoProxyInterface.cs
    internal struct InfoProxyInterface : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        /// <summary>
        /// Gets called after all data is received from the server.
        /// </summary>
        internal void EndRequest() => Ptr.CallVFunc(10);
    }
}
