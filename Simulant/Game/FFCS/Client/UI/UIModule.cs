using Simulant.Game.FFCS.Client.UI.Agent;
using Simulant.Game.FFCS.Component.GUI;
using System;

namespace Simulant.Game.FFCS.Client.UI
{
    // Client::UI::UIModule
    //   Client::UI::UIModuleInterface
    //   Component::GUI::AtkModuleEvent
    //   Component::Excel::ExcelLanguageEvent
    //   Common::Configuration::ConfigBase::ChangeEventInterface
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/UI/UIModule.cs
    public struct UIModule : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        public AgentModule AgentModule
            => Ptr.CallVFunc<IntPtr>(37).As<AgentModule>();

        internal RaptureShellModule ShellModule => Ptr.CallVFunc<IntPtr>(9).As<RaptureShellModule>();

        public AtkModule AtkModule => Ptr.CallVFunc<IntPtr>(7).As<AtkModule>();

        /// <summary>显示客户端原生的快速横幅提示。</summary>
        internal void ShowWideText(string text)
            => Ptr.CallVFunc(183, RemoteInput.CString(text), 0, true, true, 0u);

        // FFCS 未声明。国服/国际服 7.58。
        // 从 WarpInfo 完成入区时的界面调用复核淡入虚槽，再沿相邻虚槽对 RaptureAtkModule 的调用核对淡出。
        // 淡入和淡出分别使用虚槽 148、149。
        /// <summary>使用区域切换的 FadeMiddle 层，帧数按 59.94 帧/秒计算。</summary>
        internal void FadeMiddle(bool toBlack, uint frames)
            => Ptr.CallVFunc(toBlack ? 149 : 148, 0u, frames, 1u, (byte)0, 0u);
    }

    [Flags]
    internal enum UiFlags
    {
        None = 0,
        Shortcuts = 1 << 0, // disable ui shortcuts
        Hud = 1 << 1,
        Nameplates = 1 << 2,
        Chat = 1 << 3,
        ActionBars = 1 << 4,
        Unk32 = 1 << 5, // same as 1 ?
        TargetInfo = 1 << 6, // + disable system menu / ESC key

        // 项目组合掩码，用于统一恢复临时隐藏的界面。
        All = Shortcuts | Hud | Nameplates | Chat | ActionBars | Unk32 | TargetInfo
    }
}
