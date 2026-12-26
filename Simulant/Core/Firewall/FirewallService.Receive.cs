using Simulant.ACT;
using Simulant.Game;
using System;

namespace Simulant.Core.Firewall
{
    internal sealed partial class FirewallService
    {
        /// <summary>防火墙开启期间拦截区域收包的补丁。</summary>
        private Patch _receivePatch;

        private static Patch CreateReceivePatch()
            => Patch.Overwrite(() => AddressStore.ForwardZonePacketFuncPtr, new byte[] { 0xC3 }); // ret

        private void EnableReceiveHook()
        {
            if (_receivePatch?.Enabled == true)
                return;

            _receivePatch = CreateReceivePatch();

            if (!XivPluginInterop.TrySuspendNetworkTimeout())
                _host.LogWarning("禁用解析插件收包计时器失败，如果右下角出现无法接收数据的 ACT 弹窗属于正常现象。");

            // 在 Zone 回调转发处返回，保留 NetworkModule 的出队和连接维护。
            _receivePatch.Enable(_host.LogWarning);
            _host.LogRuntime("收包 Hook 已开启，拦截区域包分发。");
        }

        private void DisableReceiveHook()
        {
            if (_receivePatch == null)
                return;

            try
            {
                XivPluginInterop.TryRestoreNetworkTimeout();
            }
            catch (Exception error)
            {
                _host.LogWarning("恢复解析插件收包计时器失败（继续卸载收包 Hook）：" + error.Message);
            }

            if (Patch.Disable(ref _receivePatch))
                _host.LogRuntime("收包 Hook 已关闭，恢复正常收包。");
        }
    }
}
