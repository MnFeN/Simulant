using Simulant.ACT;
using Simulant.Game;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.ExceptionServices;

namespace Simulant.Core.Firewall
{
    internal sealed partial class FirewallService
    {
        private readonly PluginHost _host;
        private readonly object _gate = new object();

        private IEnumerable<Patch> Patches()
        {
            yield return _receivePatch;
            yield return _sendPacketPatch;
            foreach (var upstream in _upstreamSendPatches)
                yield return upstream;
            yield return _interactionPatch;
            yield return _zoneDisconnectPatch;
            yield return _playerCustomizePatch;
        }

        public FirewallService(PluginHost host)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
        }

        /// <summary>收发包 Hook 均开启。</summary>
        public bool IsEnabled
        {
            get
            {
                lock (_gate)
                    return _receivePatch?.Enabled == true && _sendPacketPatch?.Enabled == true;
            }
        }

        /// <summary>仍持有入口恢复或代码洞释放责任，完整启用期间也为真。</summary>
        public bool HasPendingCleanup
        {
            get
            {
                lock (_gate)
                    return Patches().Any(patch => patch != null);
            }
        }

        public void Enable()
        {
            lock (_gate)
            {
                _host.EnsureFirewallAllowed();
                _host.CancelCastBeforeFirewall();

                try
                {
                    EnableInteractionHook();
                    EnableSendHook();
                    EnableReceiveHook();
                    EnableZoneDisconnectHook();
                    EnablePlayerCustomizePatch();
                    _host.PlayerActions?.UnlockJobActions(); // 关闭时不复原
                    _host.ZoneService.RecordInitialState();
                }
                catch (Exception enableError)
                {
                    try
                    {
                        DisableCore();
                        _host.ZoneService.ClearInitialState();
                    }
                    catch (Exception rollbackError)
                    {
                        throw new AggregateException("开启防火墙失败，且回滚失败。清理记录已保留。",
                            enableError, rollbackError);
                    }

                    throw;
                }
            }
        }

        public void Disable()
        {
            var zone = _host.ZoneService;
            if ((zone.HasPendingReturn || (IsEnabled && !zone.HasOfflinePractice)) && !zone.ExitToInitialTerritory())
                throw new InvalidOperationException("未能恢复开启防火墙前的区域或角色状态，防火墙保持原状。");
            zone.ExitOfflinePractice();
            try
            {
                lock (_gate)
                {
                    DisableCore();
                    _host.ZoneService.ClearInitialState();
                }
            }
            finally
            {
                ResetPlayerActions();
            }
        }

        /// <summary>退出模拟等前置清理失败时，仅在确认绑定进程已退出后重置防火墙。</summary>
        public bool TryResetExitedProcess()
        {
            lock (_gate)
            {
                var patches = Patches().Where(patch => patch != null).ToArray();
                if (patches.Length == 0 || patches.Any(patch => !patch.HasProcessExited))
                    return false;

                ResetExitedHook();
                _receivePatch = _sendPacketPatch = _interactionPatch = _zoneDisconnectPatch = null;
                _upstreamSendPatches = Array.Empty<Patch>();
                _playerCustomizePatch = null;
                _host.ZoneService.ClearInitialState();
                ResetPlayerActions();
                return true;
            }
        }

        /// <summary>处理进程切换：恢复仍可访问的旧进程，丢弃连接已关闭或内存实例已改绑的旧归属。</summary>
        public void ResetProcess()
        {
            try
            {
                lock (_gate)
                    DisableCore();
            }
            finally
            {
                ResetPlayerActions();
            }
        }

        private void DisableCore()
        {
            List<Exception> errors = null;

            void RunStep(Action step)
            {
                try
                {
                    step();
                }
                catch (Exception error)
                {
                    if (errors == null)
                        errors = new List<Exception>();

                    errors.Add(error);
                }
            }

            RunStep(DisablePlayerCustomizePatch);
            RunStep(DisableZoneDisconnectHook);
            RunStep(DisableReceiveHook);
            RunStep(DisableSendHook);
            RunStep(DisableInteractionHook);

            if (errors == null)
                return;

            if (errors.Count == 1)
                ExceptionDispatchInfo.Capture(errors[0]).Throw();

            throw new AggregateException("部分防火墙补丁未能恢复，已保留对应清理记录。", errors);
        }

        private bool EnableOptionalHook(ref Patch patch, Patch candidate, string warning)
        {
            patch = candidate;
            if (patch.TryEnable(out var error, _host.LogWarning))
                return true;

            patch = null;

            _host.LogWarning(error.Message + " " + warning);
            return false;
        }

        private void ResetExitedHook()
        {
            try
            {
                XivPluginInterop.TryRestoreNetworkTimeout();
            }
            catch (Exception error)
            {
                _host.LogWarning($"游戏进程已退出，恢复解析插件收包计时器失败：{error.Message}");
            }
            _host.LogWarning("关闭防火墙时清理失败，但原绑定的 FF14 进程已退出，已重置防火墙记录。");
        }

        private void ResetPlayerActions()
        {
            try
            {
                _host.PlayerActions?.Reset();
            }
            catch (Exception error)
            {
                _host.LogWarning($"重置本机模拟技能失败：{error.Message}");
            }
        }
    }
}
