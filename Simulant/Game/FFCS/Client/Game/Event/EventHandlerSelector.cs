using System;

namespace Simulant.Game.FFCS.Client.Game.Event
{
    // 原生 Client::Game::Event::EventHandlerSelector。
    // 继承 Component::GUI::AtkModuleInterface::AtkEventInterface，大小 0x428。
    // https://github.com/aers/FFXIVClientStructs/blob/25b5eb432128e40507dccdfd6428893d6bddc5dd/FFXIVClientStructs/FFXIV/Client/Game/Event/EventHandlerSelector.cs
    /// <summary>
    /// Singleton that manages selecting one of the multiple event handlers (eg. one of the several shops provided by a single vendor).
    /// </summary>
    internal struct EventHandlerSelector : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        [SigPattern("48 8D 0D * * * * 48 63 C2 48 C1 E0 05")]
        internal static IntPtr InstancePtr { get; set; }

        internal static EventHandlerSelector Instance() => InstancePtr.As<EventHandlerSelector>();

        internal MemoryField<int> OptionsCount => Ptr.Field<int>(0x418); // num valid elements in Options array
        internal MemoryField<uint> AddonId => Ptr.Field<uint>(0x41C);
    }
}
