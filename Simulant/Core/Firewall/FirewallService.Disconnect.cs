using Simulant.Game;

namespace Simulant.Core.Firewall
{
    internal sealed partial class FirewallService
    {
        // jg 跳到 OnLogout 后第一条指令，继续原生连接清理；其余状态仍执行原回调。
        private static readonly byte[] SkipDisconnectLogout = { 0x7F, 0x21 };

        /// <summary>遇到 90002 断线时保留本地模拟现场的补丁。</summary>
        private Patch _zoneDisconnectPatch;

        private static Patch CreateZoneDisconnectPatch()
            => Patch.Overwrite(() => AddressStore.ZoneDisconnectBranchPtr, SkipDisconnectLogout);

        private void EnableZoneDisconnectHook()
        {
            if (_zoneDisconnectPatch?.Enabled == true)
                return;

            var enabled = EnableOptionalHook(ref _zoneDisconnectPatch, CreateZoneDisconnectPatch(),
                "90002 服务器断线的本地拦截未启用，断线时仍按游戏流程退出。");

            if (enabled)
                _host.LogRuntime("90002 服务器断线的本地拦截已开启。");
        }

        private void DisableZoneDisconnectHook()
        {
            if (Patch.Disable(ref _zoneDisconnectPatch))
                _host.LogRuntime("90002 服务器断线的本地拦截已关闭。");
        }
    }
}
