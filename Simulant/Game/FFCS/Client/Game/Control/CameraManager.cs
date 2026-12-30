using System;

namespace Simulant.Game.FFCS.Client.Game.Control
{
    // Client::Game::Control::CameraManager
    // 无基类，大小 0x190。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Control/CameraManager.cs
    internal struct CameraManager : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        internal Camera Camera => Ptr.ReadPtr().As<Camera>();
        internal MemoryField<int> ActiveCameraIndex => Ptr.Field<int>(0x48);
    }
}
