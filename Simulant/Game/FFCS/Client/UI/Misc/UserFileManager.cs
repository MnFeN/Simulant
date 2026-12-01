using System;

namespace Simulant.Game.FFCS.Client.UI.Misc
{
    // Client::UI::Misc::UserFileManager
    // 继承 ResourceEventListener，大小 0x20。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/UI/Misc/UserFileManager.cs
    internal struct UserFileManager : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        // FFCS 未声明。国服 7.58（2026.11.03.0000.0000）：
        // 沿 UIInputData.LoadDefaultKeybind 追到资源请求，入口以此指针记录未完成的读取。
        // 实测默认键位资源读入后清零。
        internal MemoryField<IntPtr> PendingResourceHandle => Ptr.Field<IntPtr>(0x08);

        // Client::UI::Misc::UserFileManager::UserFileEvent
        // ctor inlined
        // 大小 0x48，无基类。
        internal struct UserFileEvent : IMemoryObject
        {
            public IntPtr Ptr { get; set; }

            internal UserFileManager UserFileManager => Ptr.ReadPtr(0x10).As<UserFileManager>();
        }
    }
}
