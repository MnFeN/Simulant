using Simulant.Game;

namespace Simulant.Core.Firewall
{
    internal sealed partial class FirewallService
    {
        // 补丁改写 NetworkModule 调用 LogoutCallbackInterface.OnLogout（虚槽 1）前的分支。
        // 命中 90002 条件时，jg 跳到回调之后继续清理区域和聊天连接。其余状态照常回调。
        // FFCS 绑定直接调用虚槽 1，防火墙开启时通过该绑定主动调用仍会执行回调。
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
