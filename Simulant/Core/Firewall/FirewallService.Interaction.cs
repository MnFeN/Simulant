using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.Control;

namespace Simulant.Core.Firewall
{
    internal sealed partial class FirewallService
    {
        /// <summary>拦截场景交互，避免本地操作等待服务器响应。</summary>
        private Patch _interactionPatch;

        private static Patch CreateObjectInteractionPatch()
            => Patch.Overwrite(() => TargetSystem.InteractWithObjectFuncPtr, Patch.ReturnZero, warnOnByteMismatch: false);

        private void EnableInteractionHook()
        {
            if (_interactionPatch?.Enabled == true)
                return;

            // 交互若开始等待服务器响应，会影响防火墙期间的本地操作。
            EnableOptionalHook(ref _interactionPatch, CreateObjectInteractionPatch(), "场景交互拦截未能启用，可能与其他插件冲突。防火墙开启期间，请勿与旅馆门、雇员铃等实体交互。");
        }

        private void DisableInteractionHook()
        {
            if (Patch.Disable(ref _interactionPatch))
                _host.LogRuntime("场景交互拦截已关闭。");
        }
    }
}
