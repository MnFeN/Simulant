using Simulant.Game.FFCS.Client.System.Framework;
using System;

namespace Simulant.Game.FFCS.Client.UI.Agent
{
    // Client::UI::Agent::AgentCountDownSettingDialog
    //   Client::UI::Agent::AgentInterface
    //     Component::GUI::AtkModuleInterface::AtkEventInterface
    // 大小 0x48。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/UI/Agent/AgentCountDownSettingDialog.cs
    internal struct AgentCountDownSettingDialog : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        // FFCS 未声明。国服/国际服 7.59。
        // 从区域包分派中查找取 AgentId 251 的倒计时处理分支。
        // 开始时将秒数写入 TimeRemaining，保存 InitiatorId，文本命令标志控制每 5 秒的提示。
        // 取消时清除 Active，关闭倒计时和确认窗口。两者均向聊天日志传入发起人的姓名和所属世界。
        [SigPattern("40 55 53 56 57 41 56 48 8D 6C 24 ?? 48 81 EC ?? ?? ?? ?? 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 45 00 4D 8B F1 41 0F B7 D8")]
        internal static IntPtr StartCountdownFuncPtr { get; set; }

        [SigPattern("40 55 53 56 57 41 56 41 57 48 8D 6C 24 ?? 48 81 EC ?? ?? ?? ?? 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 45 00 45 33 FF C6 41 ?? 00")]
        internal static IntPtr CancelCountdownFuncPtr { get; set; }

        // 项目便捷访问器。
        internal static AgentCountDownSettingDialog Instance()
            => Framework.Instance.UIModule.AgentModule.GetAgentPtr(AgentId.CountDownSettingDialog)
                .As<AgentCountDownSettingDialog>().ThrowIfNull("倒计时界面尚未就绪。");

        // 本地调用沿用请求中的发起人 ID，姓名和所属世界留空。单人时原生界面会取消非本机发起的倒计时。
        internal void StartCountdown(uint initiatorId, ushort seconds, bool fromTextCommand, byte recordReadyCheck)
            => StartCountdownFuncPtr.Call(Ptr, initiatorId, seconds, RemoteInput.CString(""), fromTextCommand, recordReadyCheck, (ushort)0);

        internal void CancelCountdown(uint initiatorId)
            => CancelCountdownFuncPtr.Call(Ptr, initiatorId, RemoteInput.CString(""), (ushort)0);
    }
}
