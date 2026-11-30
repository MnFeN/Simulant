using Simulant.ACT;
using Simulant.Game;

namespace Simulant.Core.Firewall
{
    internal sealed partial class FirewallService
    {
        /// <summary>防火墙开启期间拦截区域收包的补丁。</summary>
        private Patch _receivePatch;

        private static Patch CreateReceivePatch()
            => Patch.Overwrite(() => AddressStore.OnReceivePacketFuncPtr, Patch.ReturnZero);

        private void EnableReceiveHook()
        {
            if (_receivePatch?.Enabled == true)
                return;

            _receivePatch = CreateReceivePatch();

            if (!XivPluginInterop.TrySuspendNetworkTimeout())
                _host.LogWarning("禁用解析插件收包计时器失败，如果右下角出现无法接收数据的 ACT 弹窗属于正常现象。");

            // 可以拦截全部收包，恢复后不会掉线
            _receivePatch.Enable(_host.LogWarning);
            _host.LogVerbose($"OnReceivePacketFuncPtr at {(ulong)_receivePatch.TargetPtr:X}");
            _host.LogRuntime("收包 Hook 已开启，拦截全部收包。");
        }

        private void DisableReceiveHook()
        {
            if (_receivePatch == null)
                return;

            XivPluginInterop.TryRestoreNetworkTimeout();
            if (Patch.Disable(ref _receivePatch))
                _host.LogRuntime("收包 Hook 已关闭，恢复正常收包。");
        }
    }
}
