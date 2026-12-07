#pragma warning disable IDE1006
using Simulant.Content.U7a.Presets;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.FFCS.Client.System.Framework;
using Simulant.Simulation.Runtime;
using Simulant.Utils;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;

namespace Simulant.UI
{
    public partial class SimulantUI : UserControlEx
    {
        private readonly PluginHost _host;
        private ToolStripMenuItem _addEntityMenuItem;
        private ToolStripMenuItem _debugMenuItem;
        private ToolStripMenuItem _actionResourceMenuItem;
        private FormEx.StaWindow<ActionListForm> _actionListForm;
        private ToolStripMenuItem _exdResourceMenuItem;
        private FormEx.StaWindow<ExdBrowserForm> _exdBrowserForm;
        private FormEx.StaWindow<EnvironmentEditorForm> _environmentEditorForm;
        private FormEx.StaWindow<GreenScreenForm> _greenScreenForm;
        private Form _resizeHost;
        private bool _resizeLayoutSuspended;

        public SimulantUI()
        {
            InitializeComponent();
            UpdateFirewallButton(false);
        }

        internal SimulantUI(PluginHost host) : this()
        {
            _host = host;
            ConfigureMainMenu();
            BindGroundTeleport();
            var actionRequestTimer = new Timer(components) { Interval = 20 };
            actionRequestTimer.Tick += (_, __) => _host.PollActionRequests();
            actionRequestTimer.Start();
            var toolTip = new ToolTip(components);
            toolTip.SetToolTip(btnInitPlugin, "插件会自动连接游戏。需要重试时，请先关闭防火墙并完成清理。");
            toolTip.SetToolTip(lblSpawnPoint, "候选来自游戏当前所在的地图，第一项为推荐出生点。");
            logView.Bind(_host); // would RefreshLogView
            presetControl.Bind(_host);
            UpdateControlStates();
            Disposed += (_, __) => CloseToolWindows();
        }

        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            AttachResizeHost(FindForm());
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            AttachResizeHost(FindForm());
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            AttachResizeHost(null);
            base.OnHandleDestroyed(e);
        }

        private void AttachResizeHost(Form host)
        {
            if (ReferenceEquals(_resizeHost, host))
                return;

            if (_resizeHost != null)
            {
                _resizeHost.ResizeBegin -= HostResizeBegin;
                _resizeHost.ResizeEnd -= HostResizeEnd;
                ResumeResizeLayout();
            }

            _resizeHost = host;
            if (host != null)
            {
                host.ResizeBegin += HostResizeBegin;
                host.ResizeEnd += HostResizeEnd;
            }
        }

        private void HostResizeBegin(object sender, EventArgs e)
        {
            if (_resizeLayoutSuspended)
                return;

            // The host can keep resizing the tab. Hold the child layout until the final bounds are known.
            _resizeLayoutSuspended = true;
            SuspendLayout();
        }

        private void HostResizeEnd(object sender, EventArgs e)
            => ResumeResizeLayout();

        private void ResumeResizeLayout()
        {
            if (!_resizeLayoutSuspended)
                return;

            _resizeLayoutSuspended = false;
            ResumeLayout(!IsDisposed && !Disposing);
            if (!IsDisposed && !Disposing)
                Invalidate(true);
        }

        private void btnInitPlugin_Click(object sender, EventArgs e)
            => _host.RetryGameConnection();

        private void btnConfiguration_Click(object sender, EventArgs e)
        {
            using (var form = new ConfigurationForm(_host))
                form.ShowDialog(this);
        }

        private void btnResetPlayerConditions_Click(object sender, EventArgs e)
            => _host.ResetPlayerConditions();

        private void btnMenu_Click(object sender, EventArgs e)
            => btnMenu.ContextMenuStrip.Show(btnMenu, 0, btnMenu.Height);

        private void ConfigureMainMenu()
        {
            var menu = new ContextMenuStripEx(components) { ShowImageMargin = false };
            menu.Items.Add("配置", null, btnConfiguration_Click);
            var update = new ToolStripMenuItem("更新");
            update.DropDownItems.Add("检查更新", null, async (_, __) => await _host.Updater.CheckAsync());
            update.DropDownItems.Add("安装更新", null, async (_, __) => await _host.Updater.InstallAsync());
            update.DropDownItems.Add("打开发布页面", null, (_, __) => _host.OpenReleasePage());

            menu.Items.Add(update);
            var debug = new ToolStripMenuItem("调试功能");
            _addEntityMenuItem = new ToolStripMenuItem("添加实体")
            {
                ToolTipText = "单击生成网络 NPC 或场景物件；右键可生成玩家、使用本地备用方式或清理实体。未开启开发者模式时，生成实体需要启用防火墙。"
            };
            _debugMenuItem = new ToolStripMenuItem("调试")
            {
                ToolTipText = "单击测试网络 NPC；右键选择网络玩家、小队列表或本地三实体测试。运行时再次点击停止。"
            };
            debug.DropDownItems.AddRange(new ToolStripItem[]
            {
                _addEntityMenuItem, _debugMenuItem
            });
            var resources = new ToolStripMenuItem("游戏资源");

            _exdResourceMenuItem = new ToolStripMenuItem("通用 exd", null, (_, __) => OpenExdBrowser());

            resources.DropDownItems.Add(_exdResourceMenuItem);

            _actionResourceMenuItem = new ToolStripMenuItem("Action", null, (_, __) => OpenActionList());

            resources.DropDownItems.Add(_actionResourceMenuItem);
            menu.Items.Add(resources);
            menu.Items.Add("绿幕控制", null, (_, __) => OpenGreenScreen());
            debug.DropDown.ShowItemToolTips = true;
            menu.Items.Add(debug);
            BindDebugMenuItem(menu, _addEntityMenuItem, ConfigureNetworkEntityMenu(), btnAddBNpc_Click);
            BindDebugMenuItem(menu, _debugMenuItem, ConfigureEntityTestMenu(), btnDebug_Click);
            menu.Opening += (_, __) => UpdateControlStates();
            btnMenu.ContextMenuStrip = menu;
        }

        // 菜单项沿用旧按钮的左键操作和右键选项；右键不能同时触发生成或测试。
        private static void BindDebugMenuItem(ContextMenuStrip menu, ToolStripMenuItem item,
            ContextMenuStrip options, EventHandler command)
        {
            var rightClick = false;
            menu.Opening += (_, __) => rightClick = false;
            item.MouseDown += (_, e) => rightClick = e.Button == MouseButtons.Right;

            item.Click += (sender, e) =>
            {
                if (!rightClick)
                    command(sender, e);
            };

            item.MouseUp += (_, e) =>
            {
                if (e.Button != MouseButtons.Right)
                    return;

                var position = Cursor.Position;
                menu.Close();
                options.Show(position);
            };
        }

        internal void StopCurrentSession()
            => StopCurrentSession(SimSessionResult.Stopped);

        /// <summary>将停止原因转交给预设控制。</summary>
        internal void StopCurrentSession(SimSessionResult reason)
            => presetControl.StopCurrentSession(reason);

        internal void ReceiveSimulationCommand(string command)
        {
            System.Action action;
            switch (command?.Trim().ToLowerInvariant())
            {
                case "logout":
                    action = () => Framework.Instance.UIModule.AgentModule.Lobby.LogoutCallbackInterface.OnLogout();
                    break;
                case "start":
                    action = presetControl.StartCurrentSession;
                    break;
                case "stop":
                    action = StopCurrentSession;
                    break;
                case "retry":
                    action = presetControl.RetryCurrentSession;
                    break;
                case "fix":
                    action = _host.ResetPlayerConditions;
                    break;
                case "a":
                case "action":
                    action = OpenActionList;
                    break;
                case "exd":
                    action = OpenExdBrowser;
                    break;
                case "env":
                    action = OpenEnvironmentEditor;
                    break;
                default:
                    var arguments = command?.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                    if (arguments?.Length == 2 && string.Equals(arguments[0], "solo", StringComparison.OrdinalIgnoreCase))
                    {
                        action = () => _host.LogSim(单人绝本.SelectStart(arguments[1]));
                        break;
                    }
                    if (arguments?.Length != 2 || !Enum.TryParse<Job>(arguments[0], true, out var job) ||
                        !string.Equals(arguments[0], job.ToString(), StringComparison.OrdinalIgnoreCase))
                        return;

                    action = () =>
                    {
                        if (!byte.TryParse(arguments[1], out var level))
                            throw new InvalidOperationException("职业切换命令需要有效的等级，例如 /e sim pld 100。");

                        _host.ChangeSimPlayerJob(job, level);
                    };
                    break;
            }

            if (IsDisposed || Disposing || _host.Disposed || !IsHandleCreated)
                return;

            // 日志线程只投递命令，与按钮操作共用界面线程，串行完成停止和重开。
            BeginInvoke(new System.Action(() =>
            {
                if (IsDisposed || Disposing || _host.Disposed)
                    return;

                try
                {
                    action();
                }
                catch (Exception error)
                {
                    _host.LogError("执行模拟命令失败：" + error);
                }
            }));
        }

        internal void OnEntityWorldChanged()
        {
            if (IsDisposed || Disposing || _host.Disposed)
                return;

            if (InvokeRequired)
            {
                if (IsHandleCreated)
                    BeginInvoke(new System.Action(OnEntityWorldChanged));

                return;
            }

            StopCurrentSession(SimSessionResult.ZoneChanged);
            _host.StopDebugEntities();
            _host.CompleteEntityWorldChange();
            _environmentEditorForm?.TryPost(form => form.RefreshStudioState());
            UpdateControlStates();
        }

        internal void UpdateControlStates()
        {
            if (IsDisposed || Disposing || _host.Disposed)
                return;

            if (InvokeRequired)
            {
                BeginInvoke(new System.Action(UpdateControlStates));
                return;
            }

            var gameDataReady = GameDataAvailable;
            if (gameDataReady)
                RestoreTerritorySelection();

            var pluginReady = _host.PluginReady && !_host.IsInitializing;
            var firewallEnabled = _host.FirewallEnabled;
            var firewallReady = pluginReady && firewallEnabled;
            var firewallPending = _host.FirewallService?.HasPendingCleanup == true || _host.ZoneService?.HasOfflinePractice == true;
            lblConnection.Text = _host.IsInitializing ? "正在连接" : pluginReady ? "游戏已连接" : "未连接";
            lblConnection.ForeColor = pluginReady ? WorkbenchTheme.Accent : WorkbenchTheme.Muted;

            // 连接中或仍需清理防火墙时禁用手动重试。
            btnInitPlugin.Enabled = !_host.IsInitializing && !_switchingTerritory && !firewallPending;

            // 游戏数据加载完：允许选地图、输入区域 ID、选择阶段
            btnSelectTerritory.Enabled = gameDataReady && !_switchingTerritory;
            lblTerritoryId.Enabled = gameDataReady;
            numTerritoryId.Enabled = gameDataReady && !_switchingTerritory;
            lblTerritory.Enabled = gameDataReady;
            cbxPhase.Enabled = gameDataReady && !_switchingTerritory;

            // 插件初始化完成：允许防火墙和调试
            chkToggleFirewall.Enabled = !_host.IsInitializing && !_switchingTerritory && (pluginReady || firewallPending);
            // 保留清理入口，状态文字以防火墙实际启用状态为准。
            SetFirewallToggleChecked(firewallPending);
            UpdateFirewallButton(firewallEnabled);
            _debugMenuItem.Enabled = _host.CanRunDebug || _host.DebugTest?.HasPendingEntityTestCleanup == true;
            _addEntityMenuItem.Enabled = _host.CanRunDebug || _host.HasPendingDebugEntityCleanup;
            _actionResourceMenuItem.Enabled = gameDataReady;
            _exdResourceMenuItem.Enabled = gameDataReady;

            // 防火墙开启：允许加载区域、退出模拟
            btnSimEnter.Enabled = firewallReady && !_switchingTerritory;
            btnSimExit.Enabled = firewallReady && !_switchingTerritory;
            UpdateSpawnPointPicker(firewallReady && gameDataReady, !_switchingTerritory);
            presetControl.UpdateQuickControls();
        }

        #region Firewall
        private bool _updatingFirewallToggle;

        private async void chkToggleFirewall_CheckedChanged(object sender, EventArgs e)
        {
            if (_updatingFirewallToggle)
                return;

            if (chkToggleFirewall.Checked)
            {
                await TryEnableFirewallAsync();
            }
            else
            {
                TryDisableFirewall();
            }
        }

        private async Task TryEnableFirewallAsync()
        {
            var firewall = _host.FirewallService;
            var zone = _host.ZoneService;
            var fromTitle = false;
            try
            {
                if (zone.IsAtTitle())
                {
                    var connection = GameInterop.Connection;
                    _switchingTerritory = true;
                    try
                    {
                        UpdateControlStates();
                        if (await zone.CanEnterOfflinePracticeFromTitleAsync(connection))
                        {
                            var choice = MessageBox.Show(this,
                                "读入最近保存的角色配置？\n选择「否」将继续使用虚拟角色自己的配置。",
                                "进入离线练习", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
                            if (choice == DialogResult.Cancel || connection != GameInterop.Connection)
                                return;

                            fromTitle = true;
                            _host.LogSim("正在从标题界面进入离线练习……");
                            if (!await zone.EnterOfflinePracticeAsync(choice == DialogResult.Yes))
                                return;
                        }
                    }
                    finally
                    {
                        _switchingTerritory = false;
                    }
                }

                firewall.Enable();
                _host.LogSim("防火墙已成功开启。");
            }
            catch (Exception ex)
            {
                _host.LogError("防火墙开启失败：" + ex.Message);
                if (fromTitle && zone.HasOfflinePractice)
                {
                    try
                    {
                        firewall.Disable();
                    }
                    catch (Exception cleanupError)
                    {
                        _host.LogError("离线进场失败后未能返回标题，请重试关闭防火墙：" + cleanupError.Message);
                    }
                }
            }
            finally
            {
                UpdateControlStates();
            }
        }

        private void TryDisableFirewall()
        {
            void TryCleanup(string description, System.Action cleanup)
            {
                try
                {
                    cleanup();
                }
                catch (Exception ex)
                {
                    _host.LogWarning(description + "：" + ex.Message + "；继续退出模拟并关闭防火墙。");
                }
            }

            try
            {
                TryCleanup("取消阶段等待失败", _host.ZoneService.CancelPendingPhase);
                TryCleanup("停止模拟失败", StopCurrentSession);
                TryCleanup("停止调试失败", _host.StopDebugEntities);
                TryCleanup("恢复小队失败", () => _host.PartyService?.RestoreAll());
                TryCleanup("回收模拟实体失败", _host.EntitySpawner.Clear);

                _host.FirewallService.Disable();
                _host.LogSim("防火墙已成功关闭。");
                SetFirewallToggleChecked(false);
                ShowZoneDisconnectNotice();
            }
            catch (Exception ex)
            {
                if (_host.FirewallService.TryResetExitedProcess())
                    _host.LogWarning("关闭防火墙的清理失败，但原绑定的 FF14 进程已退出，防火墙已重置：" + ex.Message);
                else
                    _host.LogError("防火墙关闭失败：" + ex.Message);
                SetFirewallToggleChecked(_host.FirewallService.HasPendingCleanup);
            }
            finally
            {
                UpdateControlStates();
            }
        }

        private void ShowZoneDisconnectNotice()
        {
            try
            {
                // 已回到大厅时 ZoneClient 也为空，只提示仍留在游戏里的角色。
                if (_host.EntityProvider.GetMyself() == null)
                    return;

                var network = Framework.Instance.NetworkModuleProxy.NetworkModule;
                if (network.ZoneClient.Get().IsZero())
                {
                    new TraySliderForm("服务器连接断开",
                        "当前已处于离线状态，但防火墙拦截了返回标题界面，角色仍可保留在游戏中。\n\n" +
                        "离线的原因可能是网络波动、服务器关闭、插件故障等。\n\n" +
                        "你可以尝试重新开启防火墙使用模拟功能；如果要恢复联网，请关闭防火墙并返回角色界面，或重启游戏。", "确认")
                        .Show(FindForm());
                }
            }
            catch (Exception error)
            {
                _host.LogWarning("显示区域连接提示失败：" + error.Message);
            }
        }

        private void SetFirewallToggleChecked(bool value)
        {
            _updatingFirewallToggle = true;
            chkToggleFirewall.Checked = value;
            _updatingFirewallToggle = false;
        }

        private void UpdateFirewallButton(bool enabled)
        {
            var colors = WorkbenchTheme.GetButtonColors(enabled ? ButtonTone.Primary : ButtonTone.Default);
            chkToggleFirewall.Text = enabled ? "防火墙已开启" : "防火墙未开启";
            chkToggleFirewall.BackColor = colors.Background;
            chkToggleFirewall.ForeColor = enabled ? colors.Foreground : WorkbenchTheme.PaleRed;
        }

        #endregion Firewall
        private bool GameDataAvailable => _host.GameDataReady && !_host.GameDataLoading;

        private void OpenActionList()
            => ShowResourceWindow(ref _actionListForm, () => new ActionListForm(_host));

        private void OpenExdBrowser()
            => ShowResourceWindow(ref _exdBrowserForm, () => new ExdBrowserForm());

        private void OpenGreenScreen()
            => ShowToolWindow(ref _greenScreenForm, () => new GreenScreenForm(_host));

        private void ShowResourceWindow<T>(ref FormEx.StaWindow<T> window, Func<T> create) where T : FormEx
        {
            if (!GameDataAvailable)
            {
                _host.LogWarning("游戏数据尚未就绪，请等待加载完成后再打开检索窗口。");
                return;
            }

            ShowToolWindow(ref window, create);
        }

        private void btnEnvironment_Click(object sender, EventArgs e) => OpenEnvironmentEditor();

        private void OpenEnvironmentEditor()
        {
            if (_host != null)
                ShowToolWindow(ref _environmentEditorForm, () => new EnvironmentEditorForm(_host));
        }

        private void ShowToolWindow<T>(ref FormEx.StaWindow<T> window, Func<T> create) where T : FormEx
        {
            if (window?.TryPost(form => form.ShowInForeground()) != true)
            {
                window = FormEx.ShowOnSta(() =>
                {
                    var form = create();
                    form.ShowInTaskbar = true;
                    return form;
                }, error => _host.LogError("工具窗口出错：" + error.Message));
            }
        }

        internal void CloseToolWindows()
        {
            List<Exception> failures = null;
            TryClose(() => _actionListForm?.Dispose());
            TryClose(() => _exdBrowserForm?.Dispose());
            TryClose(() => _environmentEditorForm?.Dispose());
            TryClose(() => _greenScreenForm?.Dispose());
            TryClose(presetControl.CloseQuickControls);

            if (failures != null)
                throw new AggregateException(failures);

            void TryClose(System.Action close)
            {
                try { close(); }
                catch (Exception error) { (failures ?? (failures = new List<Exception>())).Add(error); }
            }
        }

        internal void RefreshLogView()
            => logView.RefreshLogView();

        private async void btnDebug_Click(object sender, EventArgs e)
            => await RunEntityTest((ModifierKeys & Keys.Shift) != 0
                ? Test.EntityTestKind.LocalEntities : Test.EntityTestKind.NetworkNpc);

        private ContextMenuStrip ConfigureEntityTestMenu()
        {
            var menu = new ContextMenuStripEx(components);
            menu.Items.Add("网络 NPC 测试", null, async (_, __) => await RunEntityTest(Test.EntityTestKind.NetworkNpc));
            menu.Items.Add("网络玩家测试（职业套装与复制外观）", null, async (_, __) => await RunEntityTest(Test.EntityTestKind.NetworkPlayer));
            menu.Items.Add("小队列表测试（血量、状态与仇恨）", null, async (_, __) => await RunEntityTest(Test.EntityTestKind.NetworkParty));
            menu.Items.Add("本地三实体测试", null, async (_, __) => await RunEntityTest(Test.EntityTestKind.LocalEntities));
            return menu;
        }

        private async Task RunEntityTest(Test.EntityTestKind kind)
        {
            try
            {
                await _host.DebugTest.Run(kind);
            }
            catch (Exception ex)
            {
                _host.LogError("测试执行出现异常：" + ex);
            }
        }

        string _addBNpcInputCache = null;
        private void btnAddBNpc_Click(object sender, EventArgs e)
            => SpawnManualEntity(false);

        private void SpawnManualEntity(bool local)
        {
            if (!_host.PluginReady || _host.IsInitializing)
            {
                _host.LogWarning("插件尚未完成初始化；如有未回收实体，请右键选择清理后再重试初始化。");
                return;
            }

            try
            {
                _host.EnsureDebugAllowed();
                string result;

                using (var form = new SimpleInputForm(
                    "输入实体数据",

                    "BattleNpc:\n　参数 1：BaseID (uint)\n　　对于 BNpc 应为 1-999999\n　参数 2（可选）：NameID (uint)\n　参数 3（可选）：等级 (byte)\n\n" +
                    "EventObject: \n　参数 1：BaseID (uint)\n　　对于 EObj 应为 2000001-2999999\n　参数 2（可选）：当前动画状态 (ushort)\n　　默认 1，通常为 2^n\n　参数 3（可选）：EObj 实体表索引\n　　默认 39，仅允许 0-39，重复时会覆盖已有实体",

                    _addBNpcInputCache ?? "17839, 13561, 100"))
                {
                    result = form.GetInput();
                }

                if (result == null)
                    return;

                _addBNpcInputCache = result;

                var (baseId, a2, a3) = result.ParseArgs<uint, uint?, uint?>((1, null), (2, null));

                if (baseId > 0 && baseId < 1000000) // BattleNpc
                {
                    var nameId = a2 ?? 0;
                    var level = checked((byte)(a3 ?? 1));

                    if (local)
                    {
                        var me = _host.EntityProvider.GetMyself() ?? throw new InvalidOperationException("当前无法获取玩家实体。");
                        var bnpc = _host.DebugEntities.SpawnBNpc(baseId, nameId, level);
                        bnpc.Pos3D = me.Pos3D;
                        bnpc.Heading = me.Heading;
                        bnpc.SetReadyToDraw();
                        bnpc.EnableDraw();

                        _host.LogSim($"已生成 BNpc: ID={bnpc.Id:X8}, BaseID={baseId}, NameID={nameId}, Index={bnpc.Entity.Identity.Slot}, Ptr={bnpc.Address.Hex()}");
                    }
                    else
                    {
                        var me = GetManualSpawnSource();
                        _host.DebugEntities.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
                        {
                            BNpcBaseId = baseId,
                            BNpcNameId = nameId,
                            Level = level,
                            Pos = me.Pos3D,
                            Heading = me.Heading
                        }, LogManualNetworkEntity);
                    }
                }

                else if (baseId > 2000000 && baseId < 3000000) // EventObject
                {
                    var timelineState = checked((ushort)(a2 ?? 1));
                    var objectIndex = checked((byte)(a3 ?? 39));

                    var me = _host.EntityProvider.GetMyself() ?? throw new InvalidOperationException("当前无法获取玩家实体。");
                    var data = new EventObjectSpawnSpec
                    {
                        Index = objectIndex,
                        BaseId = baseId,
                        Pos = me.Pos3D,
                        Heading = me.Heading,
                        SharedTimelineState = timelineState,
                    };
                    var eobj = _host.DebugEntities.SpawnEObj(data);

                    _host.LogSim($"已生成 EObj: ID={eobj.Id:X8}, BaseID={baseId}, TimelineState={timelineState}, Index={eobj.Identity.Slot} ({data.Index}), Ptr={eobj.Address.Hex()}");
                }
                else
                    throw new ArgumentOutOfRangeException(nameof(baseId), baseId, "BaseID 不属于 BattleNpc / EventObject 的有效范围。");
            }
            catch (Exception ex)
            {
                _host.LogError("生成实体失败：" + ex);
            }
        }
    }
}
#pragma warning restore IDE1006
