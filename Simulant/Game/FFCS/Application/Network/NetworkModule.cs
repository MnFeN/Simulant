using Simulant.Game.FFCS.Client.Network;
using System;

namespace Simulant.Game.FFCS.Application.Network
{
    // Application::Network::NetworkModule
    // 无基类，大小 0xC50。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Application/Network/NetworkModule.cs
    public struct NetworkModule : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        internal MemoryField<IntPtr> ZoneClient => Ptr.Field<IntPtr>(0xA70);
        internal MemoryField<IntPtr> ChatClient => Ptr.Field<IntPtr>(0xA78);

        public NetworkModulePacketReceiverCallback PacketReceiverCallback
            => (Ptr + 0xAA8).ReadPtr().As<NetworkModulePacketReceiverCallback>();
    }
}
