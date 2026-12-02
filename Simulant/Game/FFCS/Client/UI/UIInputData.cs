using System;
using static Simulant.Game.FFCS.Client.UI.Misc.UserFileManager;

namespace Simulant.Game.FFCS.Client.UI
{
    // Client::UI::UIInputData
    //   Component::GUI::AtkInputData
    //     Client::System::Input::InputData
    //   Client::UI::Misc::UserFileManager::UserFileEvent
    // 大小 0xA30。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/UI/UIInputData.cs
    internal struct UIInputData : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        internal UserFileEvent UserFileEvent => Ptr.As<UserFileEvent>(0x9D0);

        // FFCS 未声明。国服/国际服 7.58。
        // 在 AgentLobby.Update 阶段 19 回到标题时，GetUIInputData 返回的实例会调用此入口。
        // 其键盘布局分支在布局值为 1 时读取 keybind_104.ugd。
        [SigPattern("48 89 5C 24 10 48 89 74 24 18 57 48 81 EC 40 02 00 00 48 8B 05 ? ? ? ? 48 33 C4 48 89 84 24 30 02 00 00 48 8B F9 49 8B F0 48 8D 4C 24 20 8B DA")]
        internal static IntPtr LoadDefaultKeybindFuncPtr { get; set; }

        internal bool LoadDefaultKeybind(int keyboardLayout, ulong a3)
            => LoadDefaultKeybindFuncPtr.Call<bool>(Ptr, keyboardLayout, a3);
    }
}
