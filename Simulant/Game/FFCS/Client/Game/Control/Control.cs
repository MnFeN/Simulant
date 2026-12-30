using System;
using System.Numerics;
using BattleChara = Simulant.Game.FFCS.Client.Game.Character.Character;

namespace Simulant.Game.FFCS.Client.Game.Control
{
    // Client::Game::Control::Control
    // 无基类，大小 0x76F0。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Control/Control.cs
    internal struct Control : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        [SigPattern("4C 8D 35 * * * * 48 8B 09")]
        internal static IntPtr InstancePtr { get; set; }

        internal static Control Instance() => InstancePtr.As<Control>();

        internal CameraManager CameraManager => Ptr.As<CameraManager>();
        internal MemoryField<uint> LocalPlayerEntityId => Ptr.Field<uint>(0x7698);
        internal BattleChara LocalPlayer => Ptr.ReadPtr(0x76A0).As<BattleChara>();
        internal MemoryField<Matrix4x4> ViewProjectionMatrix => Ptr.Field<Matrix4x4>(0x76B0);
    }
}
