using System;

namespace Simulant.Game.FFCS.Common.Configuration
{
    // Common::Configuration::SystemConfig
    //   Common::Configuration::ConfigBase
    //     Client::System::Common::NonCopyable
    // 大小 0x450。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Common/Configuration/SystemConfig.cs
    internal struct SystemConfig : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        internal ConfigBase UiConfig => Ptr.As<ConfigBase>(0x118);
    }
}
