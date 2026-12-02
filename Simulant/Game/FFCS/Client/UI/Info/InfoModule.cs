using System;

namespace Simulant.Game.FFCS.Client.UI.Info
{
    // 原生 Client::UI::Info::InfoModule，无基类，大小 0x1C78。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/UI/Info/InfoModule.cs
    internal struct InfoModule : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        [SigPattern("E8 * * * * 45 85 E4 7E 5C")]
        internal static IntPtr GetInfoProxyByIdFuncPtr { get; set; }

        internal InfoProxyInterface GetInfoProxyById(InfoProxyId id)
            => GetInfoProxyByIdFuncPtr.Call<IntPtr>(Ptr, (uint)id).As<InfoProxyInterface>();
    }

    internal enum InfoProxyId : uint
    {
        Blacklist = 5,
    }
}
