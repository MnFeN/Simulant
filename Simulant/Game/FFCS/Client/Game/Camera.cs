using System;

namespace Simulant.Game.FFCS.Client.Game
{
    // Client::Game::Camera
    //   Client::Game::CameraBase
    // 大小 0x2C0。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Camera.cs
    internal struct Camera : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        internal MemoryField<float> Distance => Ptr.Field<float>(0x124);
        internal MemoryField<float> DirH => Ptr.Field<float>(0x140); // 0 is north, increases CW
        internal MemoryField<float> DirV => Ptr.Field<float>(0x144); // 0 is horizontal, positive is looking up, negative looking down
        internal MemoryField<float> InterpDistance => Ptr.Field<float>(0x18C);
    }
}
