using System;

namespace Simulant.Game.FFCS.Client.UI
{
    // FFCS 未声明。国服/国际服 7.58。沿 AgentLobby.UpdateLobbyUIStage 的阶段 31，
    // 停止大厅音乐的分支先取得大厅状态单例，再传给停止函数。
    internal struct LobbyState : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        [SigPattern("E8 * * * * 48 8B C8 E8 ? ? ? ? EB ? 8B CB E8 ? ? ? ? C6 86 ? ? ? ? 06")]
        internal static IntPtr InstanceFuncPtr { get; set; }

        internal static LobbyState Instance()
            => InstanceFuncPtr.Call<IntPtr>().As<LobbyState>();

        // 让大厅的 SoundData 淡出 500 毫秒，并清空保存的声音指针和曲目编号。
        [SigPattern("E8 ? ? ? ? 48 8B C8 E8 * * * * EB ? 8B CB E8 ? ? ? ? C6 86 ? ? ? ? 06")]
        internal static IntPtr StopBgmFuncPtr { get; set; }

        internal void StopBgm()
            => StopBgmFuncPtr.Call(Ptr);
    }
}
