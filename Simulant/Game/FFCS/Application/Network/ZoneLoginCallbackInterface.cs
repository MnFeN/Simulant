using System;

namespace Simulant.Game.FFCS.Application.Network
{
    // Application::Network::ZoneLoginCallbackInterface
    // 无基类，大小 0x08。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Application/Network/ZoneLoginCallbackInterface.cs
    internal struct ZoneLoginCallbackInterface : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        internal void OnZoneLogin() => Ptr.CallVFunc(1);
    }
}
