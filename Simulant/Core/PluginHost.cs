using Advanced_Combat_Tracker;
using Simulant.ACT;
using Simulant.Core.Entity;
using Simulant.Core.Zone;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Game.Event;
using Simulant.Game.FFCS.Client.Game.Object;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Game.FFCS.Client.Network;
using Simulant.Game.FFCS.Client.System.Framework;
using Simulant.Game.FFCS.Client.UI;
using Simulant.Game.FFCS.Component.GUI;
using GameControl = Simulant.Game.FFCS.Client.Game.Control.Control;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using TerritoryType = Lumina.Excel.Sheets.TerritoryType;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.UI;
using SimuMagic;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Simulant.Core
{
    public sealed class PluginHost
    {
        public static PluginHost Instance { get; set; } // 由 PluginMain 在启用和卸载时维护。

        public ExternalProcessMemory Memory => GameInterop.Connection.Memory;

        private readonly Label _statusLabel;
        private readonly SimulantUI _ui;
        private FormEx.StaWindow<TraySliderForm> _updateNotification;

        private readonly object _initLock = new object();
        private readonly object _subscriptionGate = new object();
        private readonly object _disposeGate = new object();
        private readonly SemaphoreSlim _processRefresh = new SemaphoreSlim(0, 1);
        private bool _retryConnection;
        private bool _disconnectPending;
        private FFXIV_ACT_Plugin.FFXIV_ACT_Plugin _subscribedXivPlugin;
        private bool _subscriptionsStopped;
        private bool _disposing;
        private volatile bool _disposeCompleted;
        private string _actionRequestTraceError;

        internal PluginLog PluginLog = new PluginLog();
        internal Configuration Configuration { get; private set; } = new Configuration();
        internal PluginUpdater Updater { get; }
        internal string PluginFilePath => ActGlobals.oFormActMain?.ActPlugins
            .FirstOrDefault(entry => entry.pluginObj?.GetType() == typeof(PluginMain))?.pluginFile?.FullName;
        internal string ConfigurationPath { get; } = Path.Combine(Application.StartupPath, "Config", "Simulant.config.xml");

        internal bool GameDataReady { get; private set; }
        internal bool GameDataLoading { get; private set; }

        private readonly GameDataLanguage _gameDataLanguage;
        private GameDataService _gameData;
        private GameImageFile? _gameDataFile;
        private GameImageScan _gameImage;
        internal bool PluginReady { get; private set; }
        internal bool IsInitializing { get; private set; }
        internal bool FirewallEnabled => FirewallService != null && FirewallService.IsEnabled;
        internal bool IsSwitchingTerritory => _ui?.IsSwitchingTerritory == true;
        internal bool IsGameForeground => Utils.WindowFocus.IsProcessForeground(_entityProcess?.Id ?? 0);
        internal bool CanRunDebug => PluginReady && !IsInitializing && !Disposed && !IsSwitchingTerritory
            && (FirewallEnabled || Configuration.DeveloperMode);

        internal void EnsureDebugAllowed()
        {
            if (!CanRunDebug)
                throw new InvalidOperationException("请等待插件连接游戏并完成区域切换；未开启开发者模式时，调试操作必须启用防火墙。");
        }

        internal void SetStudioEnabled(bool enabled)
        {
            // 资源加载、实例创建和临时引用释放使用同一个游戏连接。
            lock (_initLock)
                Studio.SetEnabled(enabled);
        }

        internal void ChangeStudioSettings(Environment.StudioSettings settings)
        {
            lock (_initLock)
                Studio.ChangeSettings(settings);
        }

        internal void SaveStudioSettings()
        {
            lock (_initLock)
            {
                var settings = Studio.Settings;
                if (Configuration.Studio.Equals(settings))
                    return;

                var snapshot = Configuration.Copy();
                snapshot.Studio = settings;
                snapshot.Save(ConfigurationPath);
                Configuration = snapshot;
            }
        }

        internal bool TryGetStudioPlayerTransform(out System.Numerics.Vector3 position, out float heading)
        {
            lock (_initLock)
            {
                position = default;
                heading = 0f;
                return PluginReady && !Disposed && !IsInitializing && !IsSwitchingTerritory &&
                    GameInterop.IsReady && Studio.TryGetPlayerTransform(out position, out heading);
            }
        }

        internal void PollStudio()
        {
            if (!Monitor.TryEnter(_initLock))
                return;

            Exception failure = null;
            try
            {
                if (!Disposed && PluginReady && !IsInitializing)
                    Studio.Update();
            }
            catch (Exception error)
            {
                Studio.StopTracking();
                failure = error;
            }
            finally
            {
                Monitor.Exit(_initLock);
            }

            if (failure != null)
                LogWarning("更新摄影棚失败：" + failure);
        }

        internal void PollActionRequests()
        {
            if (!Monitor.TryEnter(_initLock))
                return;

            try
            {
                if (!PluginReady || Disposed || IsSwitchingTerritory)
                {
                    PlayerActions.ClearCastTracking();
                    return;
                }

                var requests = FirewallService.DrainActionRequests(out var dropped);
                PlayerActions.HandleActionRequests(requests, dropped);

                if (dropped != 0)
                    LogVerbose($"[技能请求] 采集队列丢弃 {dropped} 条。");

                _actionRequestTraceError = null;
            }
            catch (Exception error)
            {
                if (_actionRequestTraceError != error.Message)
                    LogWarning("处理技能请求失败：" + error.Message);

                _actionRequestTraceError = error.Message;
            }
            finally
            {
                Monitor.Exit(_initLock);
            }
        }

        internal void EnsureFirewallAllowed()
        {
            if (!PluginReady || IsInitializing || Disposed || IsSwitchingTerritory)
                throw new InvalidOperationException("请等待插件连接游戏并完成区域切换，再启用防火墙。");

            if (EntityProvider.GetMyself()?.Hp == 0)
                throw new InvalidOperationException("角色已倒地，请复活后再启用防火墙。");

            if (Configuration.DeveloperMode)
            {
                EnsureEquippedInventoryReady();
                return;
            }

            var game = GameMain.Instance.ThrowIfNull();
            if (game.TerritoryLoadState.Get() != 2)
                throw new InvalidOperationException("请等待地图加载完成后再启用防火墙。");

            var territory = GameDataService.Instance.GetSheet<TerritoryType>().GetRowOrDefault(game.CurrentTerritoryTypeId.Get());
            if (territory?.TerritoryIntendedUse.RowId != (uint)TerritoryIntendedUseEnum.Inn)
                throw new InvalidOperationException("未开启开发者模式时，仅允许在旅馆地图内启用防火墙。");

            EnsureEquippedInventoryReady();
        }

        private void EnsureEquippedInventoryReady()
        {
            if (!GameInterop.IsReady ||
                InventoryManager.InstancePtr == IntPtr.Zero ||
                InventoryManager.GetInventoryContainerFuncPtr == IntPtr.Zero)
                return;

            var equippedLoaded = true;
            try
            {
                GameInterop.Connection?.RunInFrame(() =>
                {
                    var manager = InventoryManager.Instance();
                    if (manager.IsNull())
                        return;

                    var container = manager.GetInventoryContainer(InventoryType.EquippedItems);
                    if (!container.IsNull())
                        equippedLoaded = container.IsLoaded.Get();
                });
            }
            catch (Exception error)
            {
                LogWarning("开启防火墙前检查装备栏状态失败：" + error.Message);
                return;
            }

            if (!equippedLoaded)
                throw new InvalidOperationException("装备栏数据正在加载或同步中，请稍候再开启防火墙。");
        }

        internal void CancelCastBeforeFirewall()
        {
            var player = EntityProvider.GetMyself();
            if (player == null || !player.Native.CastInfo.IsCasting)
                return;

            // 取消请求和结果都需要正常通信，读条结束前不能开启收发包拦截。
            UIState.Instance().ThrowIfNull().Hotbar.CancelCast();
            var elapsed = Stopwatch.StartNew();
            while (player.Native.CastInfo.IsCasting)
            {
                if (elapsed.ElapsedMilliseconds >= 2000)
                    throw new TimeoutException("游戏未确认结束读条，防火墙未开启。");

                Thread.Sleep(20);
            }

            EnsureFirewallAllowed();
        }

        internal void ChangeSimPlayerJob(Job job, byte level)
        {
            lock (_initLock)
                PlayerActions.ChangeSimPlayerJob(job, level);
        }

        /// <summary>
        /// 用于统一尝试解除预期行为以外的操作（如切换职业、排本、小水晶传送等）造成的防火墙状态卡死。
        /// </summary>
        internal void ResetPlayerConditions()
        {
            try
            {
                var connection = GameInterop.Connection ?? throw new InvalidOperationException("游戏已断开连接。");
                connection.RunInFrame(() =>
                {
                    var conditions = Conditions.Instance();
                    conditions.Normal.Set(true);
                    conditions.Dead.Set(false);
                    conditions.Crafting.Set(false);
                    conditions.Gathering.Set(false);
                    conditions.MeldingMateria.Set(false);
                    conditions.AnimLock.Set(false);
                    conditions.Carrying.Set(false);
                    conditions.RidingPillion.Set(false);
                    conditions.InThatPosition.Set(false);
                    conditions.Occupied.Set(false);
                    conditions.Casting.Set(false);
                    conditions.SufferingStatusAffliction.Set(false);
                    conditions.SufferingStatusAffliction2.Set(false);
                    conditions.Occupied30.Set(false);
                    conditions.OccupiedInEvent.Set(false);
                    conditions.OccupiedInQuestEvent.Set(false);
                    conditions.Occupied33.Set(false);
                    conditions.OccupiedInCutSceneEvent.Set(false);
                    conditions.TradeOpen.Set(false);
                    conditions.Occupied38.Set(false);
                    conditions.Occupied39.Set(false);
                    conditions.ExecutingCraftingAction.Set(false);
                    conditions.PreparingToCraft.Set(false);
                    conditions.ExecutingGatheringAction.Set(false);
                    conditions.Fishing.Set(false);
                    conditions.BetweenAreas.Set(false);
                    conditions.Jumping.Set(false);
                    conditions.UsingChocoboTaxi.Set(false);
                    conditions.OccupiedSummoningBell.Set(false);
                    conditions.BetweenAreas51.Set(false);
                    conditions.SystemError.Set(false);
                    conditions.LoggingOut.Set(false);
                    conditions.MountOrOrnamentTransition.Set(false);
                    conditions.WatchingCutscene.Set(false);
                    conditions.Jumping61.Set(false);
                    conditions.SufferingStatusAffliction63.Set(false);
                    conditions.Mounting.Set(false);
                    conditions.CarryingItem.Set(false);
                    conditions.BeingMoved.Set(false);
                    conditions.Mounting71.Set(false);
                    conditions.SufferingStatusAffliction72.Set(false);
                    conditions.SufferingStatusAffliction73.Set(false);
                    conditions.WatchingCutscene78.Set(false);
                    conditions.Casting87.Set(false);
                    conditions.MountImmobile.Set(false);

                    var ui = Framework.Instance.UIModule.Ptr.As<UIModuleInterface>();
                    try
                    {
                        ClearInteraction(ui); // 清除当前队列中的交互，如点击场景实体、NPC 后正在等待网络数据的交互状态
                    }
                    finally
                    {
                        ui.ToggleUi(UiFlags.All, true); // 部分交互状态会隐藏快捷栏等 UI，这里直接恢复所有 UI 的显示

                        var player = EntityProvider.GetMyself();
                        if (player != null)
                        {
                            player.Native.RenderFlags.Set(VisibilityFlags.None);
                            player.Redraw();
                        }
                    }
                });
                LogRuntime("已尝试解除卡死。如果仍卡在空中，可传送至鼠标指向位置（默认分号键）。如果卡死是因为防火墙未开启时的操作，建议小退。");
            }
            catch (Exception error)
            {
                LogWarning("解除卡死失败：" + error.Message);
            }

            if (FirewallEnabled && GameInterop.IsReady)
            {
                try
                {
                    GameInterop.Connection?.RunInFrame(() =>
                        ClearSimulatedCombatStateInFrame(EntityProvider.GetMyself()));
                }
                catch (Exception error)
                {
                    LogWarning("解除卡死时清理模拟战斗状态失败：" + error.Message);
                }
            }
        }

        /// <summary>在游戏帧内清理模拟战斗残留的战斗态，避免退出隔离后职业切换被锁定。</summary>
        internal static bool ClearSimulatedCombatStateInFrame(Character myself)
        {
            var cleared = false;
            var inCombatCondition = Conditions.InstancePtr != IntPtr.Zero && Conditions.Instance().InCombat.Get();
            var inCombatFlag = myself != null && myself.Native.InCombat.Get();
            if (!inCombatCondition && !inCombatFlag)
                return false;

            if (myself != null && PacketDispatcher.HandleActorControlFuncPtr != IntPtr.Zero)
            {
                myself.ActorControl(ActorControlCategory.SetBattle, 0);
                cleared = true;
            }

            if (Conditions.InstancePtr != IntPtr.Zero && Conditions.SetFuncPtr != IntPtr.Zero)
            {
                Conditions.Instance().SetInCombat(false);
                cleared = true;
            }

            if (myself != null && myself.Native.InCombat.Get())
            {
                myself.Native.InCombat.Set(false);
                cleared = true;
            }

            return cleared;
        }

        private static void ClearInteraction(UIModuleInterface ui)
        {
            var events = EventFramework.Instance.ThrowIfNull();
            try
            {
                var selector = EventHandlerSelector.Instance();
                uint addonId = selector.AddonId;
                if (addonId != 0)
                    ui.GetRaptureAtkModule2().Ptr.As<AtkModuleInterface>().CloseAddon(addonId);
                if (selector.OptionsCount != 0)
                    events.InteractWithHandlerFromSelector(-1);

                EventId pendingId = events.EventState1.EventId;
                if (pendingId.Id != 0)
                    PacketDispatcher.HandleActorControl(GameControl.Instance().LocalPlayerEntityId,
                        ActorControlCategory.EndInteraction, 0, 0, 0, 0, 0, 0, 0, 0, 0xE0000000, 0);

                // 先结束等待切入的事件，避免当前事件结束后又开始一个场景。
                CancelInteraction(events.EventState2);

                var queue = events.ActiveEvents;
                while (queue.MySize != 0)
                {
                    var head = queue.GetBlock(queue.MyOff).As<EventState>();
                    var cancelled = CancelInteraction(head);
                    var next = events.ActiveEvents;
                    if (next.MySize >= queue.MySize)
                        throw new InvalidOperationException($"客户端未能结束交互事件 0x{cancelled:X8}。");

                    queue = next;
                }
            }
            finally
            {
                events.ClearFinishedEvents();
            }
        }

        private static uint CancelInteraction(EventState state)
        {
            // 沿用客户端本地取消事件时的结束结果。
            const uint cancelResult = 1;
            EventId id = state.EventId;
            if (id.Id != 0)
                PacketDispatcher.HandleEventFinishPacket(id.Id, state.CurrentEvent, state.CurrentEventParam, cancelResult);
            return id.Id;
        }

        internal Firewall.FirewallService FirewallService;
        internal ZoneService ZoneService;
        internal Environment.EnvironmentService EnvironmentService;
        internal Environment.StudioService Studio { get; }
        internal EntityProvider EntityProvider;
        internal EntitySpawner EntitySpawner;
        internal Party.SimPartyService PartyService;
        internal EntityRegistry EntityRegistry;
        internal Test DebugTest { get; }
        internal SimCommandListener Commands { get; }
        internal SimActionService PlayerActions { get; }

        private readonly object _debugGate = new object();
        private SimScheduler _debugScheduler;
        private SimEntityManager _debugEntities;
        private bool _debugStopping;
        private int _debugStoppingThreadId;
        private SimScheduler _stoppingDebugScheduler;
        private (int Id, DateTime Started)? _entityProcess;
        private uint _entityZoneId;
        internal uint CurrentTerritoryId => Volatile.Read(ref _entityZoneId);
        private int _worldGeneration;
        internal int WorldGeneration => Volatile.Read(ref _worldGeneration);

        internal bool HasPendingDebugEntityCleanup
        {
            get
            {
                bool pending;

                lock (_debugGate)
                    pending = _debugStopping || (_debugEntities?.HasPendingCleanup ?? false);

                return pending || (DebugTest?.HasPendingEntityTestCleanup ?? false);
            }
        }

        // 调试入口也有明确的行为和资源归属，不再把调度器藏在实体/生成器中。
        internal SimEntityManager DebugEntities
        {
            get
            {
                EnsureDebugAllowed();
                lock (_debugGate)
                {
                    if (Disposed)
                        throw new ObjectDisposedException(nameof(PluginHost));

                    if (_debugStopping)
                        throw new InvalidOperationException("正在清理调试实体，请等待清理结束。");

                    if (_debugScheduler == null)
                    {
                        if (_debugEntities?.HasPendingCleanup ?? false)
                            throw new InvalidOperationException("上次调试实体尚未清理完成，请再次清除后重试。");

                        SimScheduler debugScheduler = null;

                        debugScheduler = new SimScheduler((ex, node) =>
                        {
                            try
                            {
                                LogError($"调试节点「{node}」失败：{ex}");
                            }
                            finally
                            {
                                StopDebugEntities(debugScheduler);
                            }
                        });

                        SimEntityManager debugEntities = null;

                        try
                        {
                            debugEntities = new SimEntityManager(EntitySpawner, ex => LogError("调试实体清理失败：" + ex))
                            {
                                PlayerBehavior = Configuration.SimulatedParty.Copy()
                            };
                            debugEntities.Scheduler = debugScheduler;
                            debugScheduler.Start();
                        }
                        catch
                        {
                            try
                            {
                                debugScheduler.Dispose();
                            }
                            finally
                            {
                                debugEntities?.Clear();
                            }

                            throw;
                        }

                        _debugScheduler = debugScheduler;
                        _debugEntities = debugEntities;
                    }

                    return _debugEntities;
                }
            }
        }

        internal void StopDebugEntities()
        {
            try
            {
                DebugTest?.StopEntityBehaviorTest();
            }
            finally
            {
                StopDebugEntities(null);
            }
        }

        private void StopDebugEntities(SimScheduler expectedScheduler)
        {
            SimScheduler scheduler;
            SimEntityManager entities;
            var waitedForStop = false;

            lock (_debugGate)
            {
                if (expectedScheduler != null && !ReferenceEquals(_debugScheduler, expectedScheduler))
                    return;

                if (_debugStopping)
                {
                    // 外部停止可能正在等待调度线程；调度线程和同线程重入不能反向等待。
                    if ((_stoppingDebugScheduler?.IsSchedulerThread ?? false) ||
                        _debugStoppingThreadId == Thread.CurrentThread.ManagedThreadId)
                        return;

                    scheduler = _stoppingDebugScheduler;
                    entities = null;

                    while (_debugStopping)
                        Monitor.Wait(_debugGate);

                    waitedForStop = true;
                }
                else
                {
                    scheduler = _debugScheduler;
                    entities = _debugEntities;
                    _debugScheduler = null;
                    _debugStopping = true;
                    _debugStoppingThreadId = Thread.CurrentThread.ManagedThreadId;
                    _stoppingDebugScheduler = scheduler;
                }
            }

            if (waitedForStop)
            {
                // 若停止由调度线程发起，清理完成时该回调仍可能尚未返回。
                scheduler?.Dispose();
                return;
            }

            try
            {
                try
                {
                    scheduler?.Dispose();
                }
                finally
                {
                    entities?.Clear();
                }
            }
            finally
            {
                lock (_debugGate)
                {
                    // 失败记录继续留在原 manager，下一次手动清理只重试这一批资源。
                    if (ReferenceEquals(_debugEntities, entities) && !(entities?.HasPendingCleanup ?? false))
                        _debugEntities = null;

                    _debugStopping = false;
                    _debugStoppingThreadId = 0;
                    _stoppingDebugScheduler = null;
                    Monitor.PulseAll(_debugGate);
                }
            }
        }

        internal void PrepareEntityWorldChange(uint? nextZoneId = null, bool exitingSimulation = false)
        {
            void Cleanup(Action action)
            {
                try
                {
                    action();
                }
                catch (Exception error) when (exitingSimulation)
                {
                    LogWarning("退出模拟时清理失败：" + error.Message + "；继续返回真实区域。");
                }
            }

            Cleanup(() => _ui?.StopCurrentSession());
            Cleanup(StopDebugEntities);
            lock (_initLock)
                Studio?.StopTracking();
            Cleanup(VfxManager.Clear);
            Cleanup(() => PlayerActions?.Reset());
            Cleanup(() => PartyService?.RestoreAll());
            Cleanup(() => EntitySpawner?.Clear());
            EntitySpawner?.ResetWorld();
            VfxManager.InvalidateWorld();
            Interlocked.Increment(ref _worldGeneration);
            // 本地切图已经在这里清理；稍后到达的相同区域通知不应停止新会话。
            Volatile.Write(ref _entityZoneId, nextZoneId ?? XivPluginInterop.plugin?.DataRepository.GetCurrentTerritoryID() ?? 0);
        }

        internal void CompleteEntityWorldChange()
        {
            lock (_initLock)
            {
                if (PluginReady && !IsInitializing && !Disposed)
                    EntitySpawner.ResumeWorld();
            }
        }

        public PluginHost(TabPage pluginScreenSpace, Label pluginStatusText)
        {
            _statusLabel = pluginStatusText;
            pluginScreenSpace.Text = "仿生石";

            try
            {
                Configuration = Simulant.Configuration.Load(ConfigurationPath);

                if (!File.Exists(ConfigurationPath))
                    Configuration.Save(ConfigurationPath);
            }
            catch (Exception error)
            {
                LogError("读取或创建全局配置失败，本次使用默认设置，已有文件保持不变：" + error);
            }

            _gameDataLanguage = Configuration.GameDataLanguage;
            Updater = new PluginUpdater(this, typeof(PluginMain).Assembly.GetName().Version);
            _ui = new SimulantUI(this)
            {
                Dock = DockStyle.Fill
            };
            pluginScreenSpace.Controls.Add(_ui);

            FirewallService = new Firewall.FirewallService(this);
            ZoneService = new ZoneService(this);
            EnvironmentService = new Environment.EnvironmentService(this);
            Studio = new Environment.StudioService(this);
            EntityRegistry = new EntityRegistry();
            EntityProvider = new EntityProvider(EntityRegistry,
                () => ZoneService.OfflinePlayerId ?? XivPluginInterop.plugin?.DataRepository.GetCurrentPlayerID() ?? 0);
            EntitySpawner = new EntitySpawner(EntityRegistry, EntityProvider, LogError, () => CanRunDebug);
            PartyService = new Party.SimPartyService(this);
            DebugTest = new Test(this);
            Commands = new SimCommandListener(LogError);
            PlayerActions = new SimActionService(this);
            Commands.Received += _ui.ReceiveSimulationCommand;

            _statusLabel.Text = "仿生石已启动，等待 FFXIV 解析插件绑定游戏。";

            _ = WatchGameProcessAsync();
            _ = Updater.CheckAsync();
        }

        internal void OpenReleasePage()
        {
            try
            {
                Process.Start(new ProcessStartInfo(PluginUpdater.ReleasesUrl)
                {
                    UseShellExecute = true
                });
            }
            catch (Exception error)
            {
                LogError("打开发布页面失败：" + error.Message);
            }
        }

        internal void ShowUpdateNotification(string message)
        {
            void ReportError(Exception error) => LogWarning("显示更新提示失败：" + error.GetBaseException().Message);

            lock (_disposeGate)
            {
                if (Disposed)
                    return;

                try
                {
                    _updateNotification?.Dispose();
                    _updateNotification = FormEx.ShowOnSta(
                        () => new TraySliderForm("仿生石更新", message + "\n是否查看更新日志？", "查看更新日志", OpenReleasePage),
                        ReportError);
                }
                catch (Exception error)
                {
                    ReportError(error);
                }
            }
        }

        private async Task<GameImageScan> PrepareGameAsync(string path, Func<bool> isCurrent)
        {
            var file = new GameImageFile(path);
            var scan = PrepareGameImageAsync(file);
            await Task.WhenAll(scan, LoadGameDataAsync(file, isCurrent));
            return scan.Result;
        }

        private async Task<GameImageScan> PrepareGameImageAsync(GameImageFile file)
        {
            if (_gameImage?.File.Matches(file) == true)
                return _gameImage;

            LogRuntime("正在扫描游戏 EXE：" + file.Path);
            var image = await Task.Run(() => GameImageScanner.Scan(file));
            if (Disposed)
                return image;

            _gameImage = image;
            foreach (var address in image.Addresses.Where(address => !address.Value.HasValue))
                LogError("地址扫描失败：" + SigAddressScanner.GetPropKey(address.Key));

            LogRuntime($"EXE 扫描完成，定位地址 {image.Addresses.Count(address => address.Value.HasValue)} / {image.Addresses.Count}。");
            return image;
        }

        private async Task LoadGameDataAsync(GameImageFile file, Func<bool> isCurrent)
        {
            GameDataService candidate = null;

            try
            {
                if (_gameDataFile?.Matches(file) == true)
                {
                    if (isCurrent())
                        GameDataReady = true;
                    return;
                }

                GameDataLoading = true;
                _ui?.UpdateControlStates();
                LogRuntime("正在读取游戏客户端数据……");
                candidate = await Task.Run(() => new GameDataService(file.Path, _gameDataLanguage, LogWarning));

                lock (_initLock)
                {
                    if (!isCurrent())
                        return;

                    candidate.Activate();
                    _gameData = candidate;
                    _gameDataFile = file;
                    candidate = null;
                    GameDataReady = true;
                }

                LogRuntime($"Lumina 游戏数据加载完成（{_gameData.Language}）。");
            }
            catch (Exception error)
            {
                if (isCurrent())
                {
                    GameDataReady = false;
                    LogError("游戏数据加载失败：" + error.Message);
                }
            }
            finally
            {
                candidate?.Dispose();
                GameDataLoading = false;
                if (!Disposed)
                    _ui?.UpdateControlStates();
            }
        }

        internal void SaveConfiguration(Configuration configuration)
        {
            if (Disposed)
                throw new InvalidOperationException("插件已卸载，不能保存配置。");

            var stopDebug = Configuration.DeveloperMode && !configuration.DeveloperMode && !FirewallEnabled;
            lock (_initLock)
            {
                var snapshot = configuration.Copy();
                // 全局设置窗口打开期间，区域选择、预设、悬浮窗和摄影棚可能各自保存。
                snapshot.Presets = Configuration.Copy().Presets;
                snapshot.QuickControlsLocation = Configuration.QuickControlsLocation;
                snapshot.SelectedTerritoryId = Configuration.SelectedTerritoryId;
                snapshot.SelectedPhaseKey = Configuration.SelectedPhaseKey;
                snapshot.Studio = Configuration.Studio;
                snapshot.Save(ConfigurationPath);

                Configuration = snapshot;
            }

            if (stopDebug)
            {
                try
                {
                    StopDebugEntities();
                }
                catch (Exception error)
                {
                    LogWarning("开发者模式已关闭，停止调试时发生错误：" + error.Message);
                }
            }

            _ui?.UpdateControlStates();
            SignalProcessRefresh();
            LogRuntime("全局配置已保存。未连接时使用配置的游戏路径，模拟队员设置从下一次模拟开始生效。");
        }

        internal void SaveQuickControlsLocation(System.Drawing.Point location)
        {
            try
            {
                lock (_initLock)
                {
                    if (Disposed || Configuration.QuickControlsLocation == location)
                        return;
                    var snapshot = Configuration.Copy();
                    snapshot.QuickControlsLocation = location;
                    snapshot.Save(ConfigurationPath);
                    Configuration = snapshot;
                }
            }
            catch (Exception error)
            {
                LogWarning("保存快捷控制悬浮窗位置失败：" + error.Message);
            }
        }

        internal void SaveTerritorySelection(int territoryId, string phaseKey)
        {
            try
            {
                lock (_initLock)
                {
                    if (Disposed || (Configuration.SelectedTerritoryId == territoryId && Configuration.SelectedPhaseKey == phaseKey))
                        return;

                    var snapshot = Configuration.Copy();
                    snapshot.SelectedTerritoryId = territoryId;
                    snapshot.SelectedPhaseKey = phaseKey;
                    snapshot.Save(ConfigurationPath);
                    Configuration = snapshot;
                }
            }
            catch (Exception error)
            {
                LogWarning("保存区域与阶段选择失败：" + error.Message);
            }
        }

        internal void SavePresetOptions(Simulation.SimPresetBase preset)
        {
            lock (_initLock)
            {
                if (Disposed)
                    return;

                var snapshot = Configuration.Copy();
                var values = preset.Options.Select(option =>
                    new KeyValuePair<string, string>(option.PropertyName, option.SerializeValue()));
                if (!snapshot.UpdatePreset(preset.GetType().FullName, values))
                    return;

                snapshot.Save(ConfigurationPath);
                Configuration = snapshot;
            }
        }

        internal void RetryGameConnection()
        {
            _retryConnection = true;
            SignalProcessRefresh();
        }

        /// <summary>用解析插件当前绑定的进程校验预扫结果，并在连接就绪后开放操作。</summary>
        private async Task<bool> ConnectGameProcessAsync(Process process, (int Id, DateTime Started) identity)
        {
            bool IsCurrent()
            {
                if (Disposed)
                    return false;

                RefreshXivPlugin();
                return GetProcessIdentity(ReadGameProcess()) == identity;
            }

            IsInitializing = true;
            _ui?.UpdateControlStates();

            try
            {
                if (!System.Environment.Is64BitProcess)
                    throw new InvalidOperationException("模拟器需要 64 位 ACT。");

                var module = process.MainModule;
                var path = module.FileName;
                var image = await PrepareGameAsync(path, IsCurrent);

                lock (_initLock)
                {
                    if (!IsCurrent())
                        return false;

                    if (!GameDataReady)
                        return true;

                    if (!image.File.Matches(new GameImageFile(path)))
                        return false;

                    PluginReady = false;
                    lock (_subscriptionGate)
                        Commands.Stop();

                    ZoneService.CancelPendingPhase();
                    if (GameInterop.IsConnectedTo(process))
                        PrepareEntityWorldChange();

                    GameInterop.Disconnect();

                    // EXE 扫描和旧会话清理期间解析插件都可能切换进程。
                    if (!IsCurrent())
                        return false;

                    try
                    {
                        GameInterop.Connect(process, module.BaseAddress, image, LogWarning);
                        SigAddressScanner.Bind(image, module.BaseAddress);

                        if (!IsCurrent())
                        {
                            GameInterop.Disconnect();
                            return false;
                        }

                        try
                        {
                            ReservedData.Register();
                        }
                        catch (Exception error)
                        {
                            LogWarning("副本 RSV 和 RSF 数据加载失败，可在游戏就绪后重试连接：" + error.Message);
                        }

                        EntitySpawner.ResumeWorld();
                        lock (_subscriptionGate)
                            Commands.Start(ActGlobals.oFormActMain);
                        PluginReady = true;
                    }
                    catch
                    {
                        GameInterop.Disconnect();
                        throw;
                    }

                    RememberGamePath(path);
                }

                LogRuntime($"已连接 FFXIV 进程（PID {identity.Id}），开始监听 sim 默语命令。");
                _statusLabel.Text = "仿生石已连接游戏。";
                return true;
            }
            catch (Exception error)
            {
                if (!IsCurrent())
                    return false;

                _statusLabel.Text = PluginReady ? "重试失败，仍连接到游戏。" : "连接游戏失败，可重试连接。";
                LogError("准备或连接游戏失败：" + error);
                return true;
            }
            finally
            {
                IsInitializing = false;
                if (!Disposed)
                    _ui?.UpdateControlStates();
            }
        }

        private void RememberGamePath(string path)
        {
            if (!string.IsNullOrWhiteSpace(Configuration.FfxivPath))
                return;

            try
            {
                var snapshot = Configuration.Copy();
                snapshot.FfxivPath = path;
                snapshot.Save(ConfigurationPath);
                Configuration = snapshot;
                LogRuntime("已保存解析插件绑定的游戏路径：" + path);
            }
            catch (Exception error)
            {
                LogWarning("保存自动检测的游戏路径失败：" + error.Message);
            }
        }

        public bool Disposed { get; private set; }

        public void Dispose()
        {
            lock (_disposeGate)
            {
                if (_disposeCompleted)
                    return;

                if (_disposing)
                    throw new InvalidOperationException("插件正在卸载，请等待本轮清理结束后重试。");

                _disposing = true;

                try
                {
                    lock (_initLock)
                    {
                        Disposed = true;
                        PluginReady = false;
                        Studio?.StopTracking();
                    }

                    if (_ui != null && !_ui.IsDisposed)
                        _ui.Enabled = false;

                    Updater?.Dispose();

                    List<Exception> failures = null;

                    void TryCleanup(string message, Action cleanup)
                    {
                        try
                        {
                            cleanup();
                        }
                        catch (Exception error)
                        {
                            (failures ?? (failures = new List<Exception>())).Add(
                                new InvalidOperationException(message, error));

                            try
                            {
                                LogError(message + "：" + error);
                            }
                            catch
                            { /* 日志失败不能遮蔽清理错误或中断其余资源回收。 */
                            }
                        }
                    }

                    void ThrowIfFailed()
                    {
                        if (failures != null)
                            throw new AggregateException("插件卸载未完成，清理记录已保留；请再次卸载或重新启用插件以重试。", failures);
                    }

                    TryCleanup("卸载时取消命令日志订阅失败", () =>
                    {
                        lock (_subscriptionGate)
                            Commands?.Stop();
                    });

                    // 资源清理失败可留待重试，但不能阻止返回真实环境并恢复通信。
                    TryCleanup("卸载时取消离线进场失败", () => ZoneService?.CancelOfflineEntry());
                    TryCleanup("卸载时取消阶段等待失败", () => ZoneService?.CancelPendingPhase());

                    TryCleanup("卸载时关闭更新提示失败", () =>
                    {
                        _updateNotification?.Dispose();
                        _updateNotification = null;
                    });
                    TryCleanup("卸载时关闭工具窗口失败", () => _ui?.CloseToolWindows());
                    TryCleanup("卸载时停止模拟失败", () => _ui?.StopCurrentSession());
                    TryCleanup("卸载时停止调试失败", StopDebugEntities);
                    TryCleanup("卸载时清理模拟技能失败", () => PlayerActions?.Reset());
                    TryCleanup("卸载时恢复小队失败", () => PartyService?.RestoreAll());
                    TryCleanup("卸载时清理特效失败", VfxManager.Clear);
                    TryCleanup("卸载时释放实体资源失败", () => EntitySpawner?.Dispose());

                    TryCleanup("卸载时关闭防火墙失败", () =>
                    {
                        if (FirewallService?.HasPendingCleanup == true || ZoneService?.HasOfflinePractice == true)
                            FirewallService.Disable();
                    });

                    ThrowIfFailed();

                    lock (_subscriptionGate)
                    {
                        // 失败期间继续接收世界失效；全部原生资源清理完成后才取消订阅。
                        _subscriptionsStopped = true;
                        var subscribedPlugin = _subscribedXivPlugin;

                        if (subscribedPlugin != null)
                        {
                            TryCleanup("卸载时取消进程订阅失败", () =>
                                subscribedPlugin.DataSubscription.ProcessChanged -= OnFFXIVProcessChanged);
                            TryCleanup("卸载时取消区域订阅失败", () =>
                                subscribedPlugin.DataSubscription.ZoneChanged -= OnFFXIVZoneChanged);

                            if (failures == null)
                            {
                                _subscribedXivPlugin = null;
                                XivPluginInterop.plugin = null;
                            }
                        }
                    }

                    ThrowIfFailed();

                    GameInterop.Disconnect();
                    _gameData?.Dispose();
                    _gameData = null;
                    _gameDataFile = null;
                    _gameImage = null;
                    GameDataReady = false;
                    _ui?.Dispose();

                    if (!_statusLabel.IsDisposed)
                        _statusLabel.Text = "插件已卸载";

                    _disposeCompleted = true;
                }
                catch
                {
                    try
                    {
                        if (!_statusLabel.IsDisposed)
                            _statusLabel.Text = "插件卸载未完成，请再次卸载或重新启用以重试。";
                    }
                    catch
                    { /* 状态栏失效时仍须向调用方报告原始清理失败。 */
                    }

                    throw;
                }
                finally
                {
                    _disposing = false;
                }
            }
        }

        /// <summary>在 ACT 界面线程串行处理启动预扫、解析插件通知、定期检查和手动重试。</summary>
        private async Task WatchGameProcessAsync()
        {
            // 等待 PluginMain 登记当前宿主后，再开始自动初始化。
            await Task.Yield();
            string attemptedPath = null;
            string observationError = null;
            var connectPending = false;

            while (!_disposeCompleted)
            {
                try
                {
                    RefreshXivPlugin();
                    var process = ReadGameProcess();
                    var identity = GetProcessIdentity(process);
                    if (UpdateGameProcess(identity))
                    {
                        connectPending = identity.HasValue;
                        attemptedPath = null;
                    }

                    var retry = _retryConnection;
                    _retryConnection = false;
                    var oldConnectionClosed = !Disposed && FinishProcessDisconnect();
                    if (!Disposed && identity.HasValue)
                    {
                        connectPending |= retry;
                        if (connectPending && oldConnectionClosed && !FirewallService.HasPendingCleanup)
                            connectPending = !await ConnectGameProcessAsync(process, identity.Value);
                    }
                    else if (!Disposed)
                    {
                        if (retry)
                            LogRuntime("正在等待 FFXIV 解析插件绑定游戏进程。");

                        var configuredPath = Configuration.FfxivPath;
                        if (retry || !string.Equals(attemptedPath, configuredPath, StringComparison.OrdinalIgnoreCase))
                        {
                            attemptedPath = configuredPath;
                            var path = FfxivInstallation.Resolve(configuredPath);
                            if (path != null)
                                await PrepareGameAsync(path, () => !Disposed &&
                                    string.Equals(Configuration.FfxivPath, configuredPath, StringComparison.OrdinalIgnoreCase) &&
                                    !GetProcessIdentity(ReadGameProcess()).HasValue);
                        }
                    }

                    observationError = null;
                }
                catch (Exception error)
                {
                    if (!Disposed && observationError != error.Message)
                        LogError("准备客户端或读取 FFXIV 绑定状态失败：" + error.Message);
                    observationError = error.Message;
                }

                // 部分版本的解析插件偶尔漏报 ProcessChanged，定期以 DataRepository 为准。
                if (!_disposeCompleted)
                    await _processRefresh.WaitAsync(1000);
            }
        }

        private void RefreshXivPlugin()
        {
            lock (_subscriptionGate)
            {
                if (Disposed || _subscriptionsStopped)
                    return;

                var parser = ActGlobals.oFormActMain?.ActPlugins
                    .Where(entry => entry.cbEnabled?.Checked != false)
                    .Select(entry => entry.pluginObj as FFXIV_ACT_Plugin.FFXIV_ACT_Plugin)
                    .FirstOrDefault(plugin => plugin?.PluginStarted == true &&
                        plugin.DataRepository != null && plugin.DataSubscription != null);
                var previous = _subscribedXivPlugin;
                if (ReferenceEquals(previous, parser))
                    return;

                if (previous != null)
                {
                    previous.DataSubscription.ProcessChanged -= OnFFXIVProcessChanged;
                    previous.DataSubscription.ZoneChanged -= OnFFXIVZoneChanged;
                }

                _subscribedXivPlugin = parser;
                XivPluginInterop.plugin = parser;

                if (parser != null)
                {
                    parser.DataSubscription.ProcessChanged += OnFFXIVProcessChanged;
                    parser.DataSubscription.ZoneChanged += OnFFXIVZoneChanged;
                }
            }
        }

        private Process ReadGameProcess() => _subscribedXivPlugin?.DataRepository?.GetCurrentFFXIVProcess();

        private static (int Id, DateTime Started)? GetProcessIdentity(Process process)
        {
            try
            {
                return process == null || process.HasExited ? ((int, DateTime)?)null : (process.Id, process.StartTime);
            }
            catch (InvalidOperationException)
            {
                // 读取 PID 和启动时间之间进程可能已经退出。
                return null;
            }
        }

        private void OnFFXIVProcessChanged(Process process) => SignalProcessRefresh();

        private void SignalProcessRefresh()
        {
            lock (_processRefresh)
            {
                if (_processRefresh.CurrentCount == 0)
                    _processRefresh.Release();
            }
        }

        /// <summary>切换目标时使旧世界和地址失效，并尝试恢复旧进程中仍存在的防火墙。</summary>
        private bool UpdateGameProcess((int Id, DateTime Started)? identity)
        {
            Exception cleanupError = null;

            lock (_initLock)
            {
                if (_disposeCompleted || _entityProcess == identity)
                    return false;

                _entityProcess = identity;
                PluginReady = false;
                lock (_subscriptionGate)
                    Commands?.Stop();

                Interlocked.Increment(ref _worldGeneration);
                Studio?.StopTracking();
                VfxManager.InvalidateProcess();
                Volatile.Write(ref _entityZoneId, _subscribedXivPlugin?.DataRepository?.GetCurrentTerritoryID() ?? 0);
                ZoneService?.InvalidateOfflinePractice();
                ZoneService?.InvalidateWorld();
                PartyService?.InvalidateWorld();
                EntitySpawner?.ResetWorld();

                _disconnectPending = true;
                try
                {
                    FirewallService?.ResetProcess();
                    GameInterop.Disconnect();
                    _disconnectPending = false;
                }
                catch (Exception error)
                {
                    // 在旧进程的防火墙恢复完成前，保留它的连接供清理使用。
                    cleanupError = error;
                }
            }

            if (!Disposed)
            {
                _statusLabel.Text = identity.HasValue ? "正在准备连接 FFXIV……" : "等待 FFXIV 解析插件绑定游戏。";
                _ui?.OnEntityWorldChanged();
            }

            if (cleanupError != null)
            {
                var message = FirewallService?.HasPendingCleanup == true
                    ? "切换进程时清理旧连接失败，请重试关闭防火墙："
                    : "切换进程时清理旧连接失败：";
                LogError(message + cleanupError);
            }

            return true;
        }

        private bool FinishProcessDisconnect()
        {
            lock (_initLock)
            {
                if (!_disconnectPending)
                    return true;

                if (FirewallService.HasPendingCleanup && !FirewallService.TryResetExitedProcess())
                    return false;

                GameInterop.Disconnect();
                _disconnectPending = false;
            }

            _ui?.UpdateControlStates();
            return true;
        }

        private void OnFFXIVZoneChanged(uint zoneId, string zoneName)
        {
            if (ShouldIgnoreZoneChanged(zoneId))
                return;

            lock (_initLock)
            {
                if (_disposeCompleted || CurrentTerritoryId == zoneId)
                    return;

                Volatile.Write(ref _entityZoneId, zoneId);
                Interlocked.Increment(ref _worldGeneration);
                Studio?.StopTracking();
                VfxManager.InvalidateWorld();
                ZoneService?.InvalidateWorld();
                PartyService?.InvalidateWorld();
                // 外部换图发生后只能失效旧引用，不能再尝试释放上一场景的内存。
                EntitySpawner?.ResetWorld();
                PlayerActions?.Reset();
            }

            _ui?.OnEntityWorldChanged();
        }

        private bool ShouldIgnoreZoneChanged(uint zoneId)
        {
            var isolated = FirewallEnabled
                || FirewallService?.HasPendingCleanup == true
                || ZoneService?.IsInSimulatedTerritory == true
                || ZoneService?.HasPendingReturn == true
                || ZoneService?.HasOfflinePractice == true;
            if (!isolated || !GameInterop.IsReady)
                return false;

            if (zoneId == 0 || ZoneService?.IsAtTitle() == true)
                return false;

            LogVerbose($"隔离/模拟期间忽略异步区域变化事件 (zoneId={zoneId}, current={CurrentTerritoryId})，保留职业与区域恢复快照。");
            return true;
        }

        internal void RefreshSpawnPointPicker() => _ui?.RefreshSpawnPointPicker();

        internal void Log(LogType type, string message)
        {
            PluginLog.Add(type, message);
            _ui?.RefreshLogView();
        }

        internal void LogError(string message) => Log(LogType.Error, message);
        internal void LogWarning(string message) => Log(LogType.Warning, message);
        internal void LogRuntime(string message) => Log(LogType.Runtime, message);
        internal void LogSim(string message) => Log(LogType.Sim, message);
        internal void LogVerbose(string message) => Log(LogType.Verbose, message);
    }
}
