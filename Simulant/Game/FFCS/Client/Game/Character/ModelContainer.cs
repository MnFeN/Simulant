using System;

namespace Simulant.Game.FFCS.Client.Game.Character
{
    // Client::Game::Character::ModelContainer
    //   Client::Game::Character::ContainerInterface
    // 原生大小 0x58。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Character/ModelContainer.cs
    public struct ModelContainer : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        // Inherits<ContainerInterface>
        private ContainerInterface ContainerInterface => Ptr.As<ContainerInterface>();
        #region ContainerInterface
        public Character OwnerObject => ContainerInterface.OwnerObject;
        #endregion

        internal MemoryField<int> ModelCharaId => Ptr.Field<int>(0x10);
    }

}
