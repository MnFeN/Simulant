using Simulant.Game.FFCS.Client.Network;
using Simulant.Game.FFCS.Client.UI;
using Simulant.Game.FFCS.Common.Component.BGCollision;
using Simulant.Game.FFCS.Common.Configuration;
using System;

namespace Simulant.Game.FFCS.Client.System.Framework
{
    // Client::System::Framework::Framework
    // 无基类，大小 0x35D8。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/System/Framework/Framework.cs
    public struct Framework : IMemoryObject
    {
        [SigPattern("48 8B 1D * * * * 8B 7C 24")]
        public static IntPtr InstancePtrPtr { get; set; }

        public static Framework Instance
            => InstancePtrPtr.ReadPtr().As<Framework>();

        public IntPtr Ptr { get; set; }

        // 取内嵌 Client::System::Configuration::SystemConfig 的基类视图。
        internal SystemConfig SystemConfig => Ptr.As<SystemConfig>(0x10);

        // FFCS 未声明。国服/国际服 7.58。
        // 从格式串 FFXIV_CHR%016llX 找到批量读取入口，再沿该入口的交叉引用找到 Framework 的转发函数。
        // 它读取此指针，作为加载器实例传入。
        internal CharacterConfigLoader CharacterConfigLoader => Ptr.ReadPtr(0x578).As<CharacterConfigLoader>();

        public MemoryField<byte> ClientLanguage => Ptr.Field<byte>(0x580);

        public NetworkModuleProxy NetworkModuleProxy
            => Ptr.ReadPtr(0x1678).As<NetworkModuleProxy>();

        public UIModule UIModule
            => Ptr.ReadPtr(0x2B68).As<UIModule>();

        internal BGCollisionModule BGCollisionModule
            => Ptr.ReadPtr(0x2B58).As<BGCollisionModule>();
    }
}
