using System;

namespace Simulant.Game.FFCS.Client.UI
{
    // Client::UI::RaptureAtkModule
    //   Component::GUI::AtkModule
    //     Component::GUI::AtkModuleInterface
    //   Common::Configuration::ConfigBase::ChangeEventInterface
    // FFCS 大小 0x2A980。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/UI/RaptureAtkModule.cs
    internal struct RaptureAtkModule : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        // FFCS 也直接定义了 UIScene 字段，但 7.58 国服为 0x8300，国际服为 0x8310，避免使用。

        // 国服/国际服 7.58。原生入口按客户端自身布局读取并切换当前场景。
        // 目标已是当前场景时返回 false。
        [SigPattern("E8 * * * * 49 89 9E ? ? ? ? 49 89 5E")]
        internal static IntPtr ChangeUISceneFuncPtr { get; set; }

        internal bool ChangeUIScene(GameUIScene scene) => ChangeUISceneFuncPtr.Call<bool>(Ptr, (uint)scene);
    }

    internal enum GameUIScene : ushort
    {
        LobbyMain = 0,
        GameMain = 1,
    }
}
