using Simulant.Game.FFCS.Application.Network;
using System;

namespace Simulant.Game.FFCS.Client.Network
{
    // Client::Network::NetworkModuleProxy
    //   Client::System::Common::NonCopyable
    // https://github.com/aers/FFXIVClientStructs/blob/aad0de66f0a6b49f257d224499dd685ceba567da/FFXIVClientStructs/FFXIV/Client/Network/NetworkModuleProxy.cs
    public struct NetworkModuleProxy : IMemoryObject
    {

        public IntPtr Ptr { get; set; }
        public NetworkModule NetworkModule => Ptr.ReadPtr(0x8).As<NetworkModule>();
    }
}

