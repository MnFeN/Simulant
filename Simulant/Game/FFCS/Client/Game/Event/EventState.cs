using System;
using System.Runtime.InteropServices;

namespace Simulant.Game.FFCS.Client.Game.Event
{
    // 原生 Client::Game::Event::EventState，大小 0x30。
    // https://github.com/aers/FFXIVClientStructs/blob/25b5eb432128e40507dccdfd6428893d6bddc5dd/FFXIVClientStructs/FFXIV/Client/Game/Event/EventState.cs
    internal struct EventState : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        internal MemoryField<EventId> EventId => Ptr.Field<EventId>(0x08);
        internal MemoryField<byte> CurrentEvent => Ptr.Field<byte>(0x18); // TODO: use EventType
        internal MemoryField<uint> CurrentEventParam => Ptr.Field<uint>(0x1C);
    }

    // 原生 Client::Game::Event::EventId，无基类，大小 0x04。
    // https://github.com/aers/FFXIVClientStructs/blob/25b5eb432128e40507dccdfd6428893d6bddc5dd/FFXIVClientStructs/FFXIV/Client/Game/Event/EventHandler.cs
    [StructLayout(LayoutKind.Explicit, Size = 0x04)]
    internal struct EventId
    {
        [FieldOffset(0x00)] internal uint Id;
    }
}
