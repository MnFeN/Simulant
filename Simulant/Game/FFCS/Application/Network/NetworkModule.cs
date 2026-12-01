using Simulant.Game.FFCS.Client.Network;
using System;

namespace Simulant.Game.FFCS.Application.Network
{
    // Application::Network::NetworkModule
    // https://github.com/aers/FFXIVClientStructs/blob/aad0de66f0a6b49f257d224499dd685ceba567da/FFXIVClientStructs/FFXIV/Application/Network/NetworkModule.cs
    public struct NetworkModule : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        internal MemoryField<IntPtr> ZoneClient => Ptr.Field<IntPtr>(0xA70);

        public NetworkModulePacketReceiverCallback PacketReceiverCallback
            => (Ptr + 0xAA8).ReadPtr().As<NetworkModulePacketReceiverCallback>();
    }
}
