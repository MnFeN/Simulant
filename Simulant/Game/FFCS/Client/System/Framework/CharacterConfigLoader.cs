using System;

namespace Simulant.Game.FFCS.Client.System.Framework
{
    // FFCS 未声明。国服/国际服 7.58 的原生角色配置加载器，暂用此类型名。
    // 实例由 Framework +0x578 持有。沿 FFXIV_CHR%016llX 的引用可复核批量读取入口。
    internal struct CharacterConfigLoader : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        // FFCS 未声明。国服/国际服 7.58。
        // Load 接受读取请求后置位，IsBusy 会检查该字节。沿 Load 的完成回调可见它在读取结束时被清零。
        internal MemoryField<bool> IsLoading => Ptr.Field<bool>(0x01);

        // FFCS 未声明。国服/国际服 7.58。
        // Load 检查此字节是否非零，条件满足后才提交角色配置的读取请求。
        internal MemoryField<byte> Unk02 => Ptr.Field<byte>(0x02);

        // FFCS 未声明。国服/国际服 7.58。
        // 沿 Load 的文件读入完成路径，可见 +0x1E8 的回调入口接收此指针作为上下文。
        internal MemoryField<IntPtr> CompletionCallbackContext => Ptr.Field<IntPtr>(0x1F0);

        // FFCS 未声明。国服/国际服 7.58。
        // 引用 FFXIV_CHR%016llX 的批量读取入口。
        // 它用 ContentId 生成目录名，再按掩码登记角色配置文件。国服实测读取完成后可应用该角色的 HUD 和快捷栏。
        [SigPattern("48 89 5C 24 08 48 89 6C 24 18 48 89 74 24 20 48 89 54 24 10 57 41 56 41 57 48 83 EC 20 41 8B E8 4C 8B FA 48 8B F1")]
        internal static IntPtr LoadFuncPtr { get; set; }

        internal bool Load(ulong contentId, uint mask) => LoadFuncPtr.Call<bool>(Ptr, contentId, mask);

        // FFCS 未声明。国服/国际服 7.58。
        // 在 Load 的上层读取流程中，此检查汇总底层文件任务、加载器 +0x210 的待处理工作和 +0x01 的读取状态。
        [SigPattern("40 53 48 83 EC 20 48 8B D9 E8 ? ? ? ? 84 C0 75 ? 48 83 BB ? ? ? ? 00")]
        internal static IntPtr IsBusyFuncPtr { get; set; }

        internal bool IsBusy() => IsBusyFuncPtr.Call<bool>(Ptr);
    }
}
