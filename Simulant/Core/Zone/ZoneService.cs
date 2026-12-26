using Simulant.Game;
using Simulant.Game.Data;
using Lumina.Excel.Sheets;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Game.Character;
using Simulant.Game.FFCS.Client.Game.Event;
using Simulant.Game.FFCS.Client.Game.Network;
using Simulant.Game.FFCS.Client.Game.Object;
using Simulant.Game.FFCS.Client.LayoutEngine;
using Simulant.Game.FFCS.Client.System.Framework;
using Simulant.Game.FFCS.Client.UI;
using System;
using System.Diagnostics;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;

namespace Simulant.Core.Zone
{
    internal sealed partial class ZoneService
    {
        private readonly PluginHost _host;
        private readonly object _stateGate = new object();
        private readonly PhaseApplication _phaseApplication = new PhaseApplication();
        private readonly PhaseApplication _entranceApplication = new PhaseApplication();
        private Task _openingEntrance = Task.CompletedTask;
        private TerritorySpawnData _spawnData;
        private uint? _simulatedTerritoryId;
        private int _worldVersion;
        private GreenScreenStage _greenScreen;
        public ZoneService(PluginHost host)
        {
            _host = host;
        }

        internal GreenScreenStage ActiveGreenScreen
        {
            get
            {
                GreenScreenStage stage;
                lock (_stateGate)
                {
                    stage = _simulatedTerritoryId == GreenScreenStage.TerritoryId ? _greenScreen : null;
                }

                return stage?.IsReady == true ? stage : null;
            }
        }

        private const uint InstanceContentDirectorPrefix = 0x80030000;
        private const uint PublicContentDirectorPrefix = 0x80040000;

        // 保留完整编号，切换区域时用同一个编号清理旧 Director。
        private uint _loadedContentDirectorId;

        internal uint ContentDirectorId
        {
            get
            {
                lock (_stateGate)
                    return _loadedContentDirectorId;
            }
        }

        private (uint TerritoryId, Vector3 Position, (Job Job, ulong Mainhand, ulong Offhand) JobState)? _initialState;
        private TerritoryReturnState _returnState;

        private enum TerritoryReturnState
        {
            InPlace,
            LoadRequired,
            LoadRequested
        }

        public bool IsInSimulatedTerritory
        {
            get
            {
                lock (_stateGate)
                    return _simulatedTerritoryId.HasValue;
            }
        }

        /// <summary>模拟切区已开始，仍需完成返回原区域。</summary>
        internal bool HasPendingReturn
        {
            get
            {
                lock (_stateGate)
                    return _returnState != TerritoryReturnState.InPlace;
            }
        }

        internal void CancelPendingPhase()
        {
            _phaseApplication.Cancel();
            _entranceApplication.Cancel();
        }

        // 外部换图/进程退出时只丢弃归属，不在新世界中清理旧副本实例。
        internal void InvalidateWorld()
        {
            GreenScreenStage greenScreen;
            lock (_stateGate)
            {
                _worldVersion++;
                _simulatedTerritoryId = null;
                ClearInitialState();
                _playerJobChangePending = false;
                _loadedContentDirectorId = 0;
                _spawnData = null;
                greenScreen = _greenScreen;
                _greenScreen = null;
            }

            CancelPendingPhase();
            _host.PlayerActions?.InvalidateSimLevel();
            ReleaseGreenScreen(greenScreen);
        }

        private void EnsureWorld(int worldVersion)
        {
            lock (_stateGate)
                if (_worldVersion != worldVersion)
                    throw new OperationCanceledException("地图操作所属的世界已经失效。");
        }

        public bool TryEnterTerritory(int territoryId)
        {
            CancelPendingPhase();

            GreenScreenStage newStage = null;
            try
            {
                int worldVersion;
                GreenScreenStage greenScreen = null;

                lock (_stateGate)
                {
                    if (_returnState == TerritoryReturnState.LoadRequested)
                        throw new InvalidOperationException("尚未确认返回原区域，请先重试退出模拟。");
                    if (!_initialState.HasValue)
                        throw new InvalidOperationException("请先开启防火墙，记录模拟前的区域和角色状态。");

                    worldVersion = _worldVersion;
                    if (territoryId == GreenScreenStage.TerritoryId)
                        greenScreen = _greenScreen;
                }

                GameMain.Instance.ThrowIfNull();

                if (territoryId == GreenScreenStage.TerritoryId && greenScreen == null)
                    greenScreen = newStage = GreenScreenStage.Load();

                var territory = GameDataService.Instance.GetSheet<TerritoryType>().GetRowOrDefault((uint)territoryId);

                lock (_stateGate)
                {
                    EnsureWorld(worldVersion);
                    _returnState = TerritoryReturnState.LoadRequired;
                    _simulatedTerritoryId = null;
                    _greenScreen?.BeginTransition();
                    if (newStage != null)
                    {
                        _greenScreen = newStage;
                        newStage = null;
                    }
                }

                LoadTerritoryInternal(territoryId, territory, worldVersion);

                lock (_stateGate)
                {
                    EnsureWorld(worldVersion);
                    _simulatedTerritoryId = (uint)territoryId;
                }

                _openingEntrance = PrepareSpawns(territory, worldVersion);
                var placeName = greenScreen != null ? GreenScreenStage.Name
                    : territory?.PlaceName.ValueNullable?.Name.ExtractText() ?? "未知区域";
                _host.LogSim($"已进入区域：{placeName} ({territoryId})");

                return true;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
            catch (Exception ex)
            {
                _host.LogError("进入区域失败：" + ex.ToString());
                return false;
            }
            finally
            {
                ReleaseGreenScreen(newStage);
            }
        }

        public bool ExitToInitialTerritory()
        {
            CancelPendingPhase();

            try
            {
                int worldVersion;
                (uint TerritoryId, Vector3 Position, (Job Job, ulong Mainhand, ulong Offhand) JobState)? initialState;
                TerritoryReturnState returnState;
                uint loadedDirectorId;

                lock (_stateGate)
                {
                    worldVersion = _worldVersion;
                    initialState = _initialState;
                    returnState = _returnState;
                    loadedDirectorId = _loadedContentDirectorId;
                }

                if (!initialState.HasValue)
                {
                    if (returnState != TerritoryReturnState.InPlace || loadedDirectorId != 0)
                    {
                        _host.LogError("初始区域与角色快照丢失，但仍处于模拟区域或副本控制器状态，不能安全退出。");
                        return false;
                    }

                    _host.PlayerActions?.RestoreSimPlayer();
                    return true;
                }

                var player = _host.EntityProvider.GetMyself();

                if (player == null || !player.IsAlive)
                {
                    _host.LogError("当前无法获取存活的本机玩家实体，未能恢复开启防火墙前的区域和职业状态；已保留恢复记录，请稍候重试关闭防火墙。");
                    return false;
                }

                var (territoryId, position, jobState) = initialState.Value;
                var reloadTerritory = returnState != TerritoryReturnState.InPlace;
                TerritoryType? territory = null;
                if (reloadTerritory)
                {
                    territory = GameDataService.Instance.GetSheet<TerritoryType>().GetRowOrDefault(territoryId);
                    lock (_stateGate)
                    {
                        EnsureWorld(worldVersion);
                        _simulatedTerritoryId = null;
                        _greenScreen?.BeginTransition();
                    }

                    if (returnState == TerritoryReturnState.LoadRequired)
                    {
                        LoadTerritoryInternal((int)territoryId, territory, worldVersion, exitingSimulation: true);

                        lock (_stateGate)
                        {
                            EnsureWorld(worldVersion);
                            _returnState = TerritoryReturnState.LoadRequested;
                        }
                    }

                    WaitForInitialTerritory(territoryId, worldVersion);
                }
                else
                {
                    _host.PlayerActions?.Reset();
                    if (loadedDirectorId != 0)
                    {
                        GameInterop.Connection.RunInFrame(() =>
                        {
                            EnsureWorld(worldVersion);
                            var events = EventFramework.Instance;
                            if (!events.IsNull())
                                events.FinalizeInstanceContent(loadedDirectorId);

                            lock (_stateGate)
                            {
                                EnsureWorld(worldVersion);
                                if (_loadedContentDirectorId == loadedDirectorId)
                                    _loadedContentDirectorId = 0;
                            }
                        });
                    }
                }

                GameInterop.Connection.RunInFrame(() =>
                {
                    EnsureWorld(worldVersion);
                    var myself = _host.EntityProvider.GetMyself();
                    if (myself != null && PluginHost.ClearSimulatedCombatStateInFrame(myself))
                        _host.LogRuntime("退出隔离前已清理残留的模拟战斗状态，解除职业切换锁定。");
                });

                RestorePlayerClass(jobState, worldVersion);
                RestoreInitialPosition(position, worldVersion);
                _host.PlayerActions?.RestoreSimPlayer();

                if (reloadTerritory)
                {
                    EnsureWorld(worldVersion);
                    _host.EnvironmentService.SetBgm(0);

                    GreenScreenStage greenScreen;
                    lock (_stateGate)
                    {
                        EnsureWorld(worldVersion);
                        if (!IsMapReady(territoryId, out var state))
                            throw new InvalidOperationException("恢复位置后，原区域尚未就绪：" + state);

                        _returnState = TerritoryReturnState.InPlace;
                        greenScreen = _greenScreen;
                        _greenScreen = null;
                    }
                    ReleaseGreenScreen(greenScreen);

                    var placeName = territory?.PlaceName.ValueNullable?.Name.ExtractText() ?? "未知区域";
                    _host.LogSim($"已返回真实区域：{placeName} ({territoryId})");
                }

                return true;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
            catch (Exception ex)
            {
                _host.LogError("恢复原区域或角色状态失败：" + ex.Message);
                return false;
            }
        }

        private void ReleaseGreenScreen(GreenScreenStage stage)
        {
            try
            {
                stage?.Dispose();
            }
            catch (Exception ex)
            {
                _host.LogWarning("未能释放绿幕场景资源：" + ex.Message);
            }
        }

        internal void RecordInitialState()
        {
            uint territoryId;
            Vector3 position;

            lock (_stateGate)
            {
                if (_initialState.HasValue)
                    return;

                territoryId = GameMain.Instance.ThrowIfNull().CurrentTerritoryTypeId.Get();
                if (territoryId == 0)
                    throw new InvalidOperationException("当前真实区域尚未就绪，无法记录开启防火墙前的状态。");

                var player = _host.EntityProvider.GetMyself()
                    ?? throw new InvalidOperationException("无法获取玩家实体，不能记录开启防火墙前的状态。");
                position = player.Pos3D;
                _initialState = (territoryId, position, CapturePlayerJob(player));
            }

            _host.LogRuntime($"已记录真实地图：{territoryId}");
            _host.LogRuntime(FormattableString.Invariant($"已记录真实位置：{position.X}, {position.Y}, {position.Z}"));
        }

        internal void ClearInitialState()
        {
            lock (_stateGate)
            {
                _initialState = null;
                _originalMainhand = null;
                _originalOffhand = null;
                _returnState = TerritoryReturnState.InPlace;
            }
        }

        private void WaitForInitialTerritory(uint territoryId, int worldVersion)
        {
            // ACT 的卸载入口是同步的。限时等待游戏进程完成换图，超时后保留记录供重试。
            var clock = Stopwatch.StartNew();

            while (true)
            {
                EnsureWorld(worldVersion);
                if (IsMapReady(territoryId, out var state))
                    return;

                if (clock.Elapsed.TotalSeconds >= 5)
                    throw new TimeoutException($"等待原区域 {territoryId} 就绪超过 5 秒：{state}");

                Thread.Sleep(50);
            }
        }

        private void RestoreInitialPosition(Vector3 initialPosition, int worldVersion)
        {
            EnsureWorld(worldVersion);
            var me = _host.EntityProvider.GetMyself()
                ?? throw new InvalidOperationException("无法获取玩家实体，不能恢复真实位置。");

            EnsureWorld(worldVersion);
            // 用 ActorSetPos 同步位置，避免角色停在半空。
            me.ActorSetPos(initialPosition, me.Heading);
            EnsureWorld(worldVersion);
            var actual = me.Pos3D;
            if (!(Vector3.Distance(actual, initialPosition) <= 0.1f))
                throw new InvalidOperationException(FormattableString.Invariant(
                    $"真实位置验证失败：期望 {initialPosition}，实际 {actual}。"));

            _host.LogRuntime(FormattableString.Invariant($"已恢复真实位置：{actual.X}, {actual.Y}, {actual.Z}"));
        }

        private static bool IsMapReady(uint territoryId, out string state)
        {
            var game = GameMain.Instance.ThrowIfNull();
            var world = LayoutWorld.Instance();
            var layout = world.IsNull() ? default : world.ActiveLayout;
            var loadState = game.TerritoryLoadState.Get();
            var currentTerritory = game.CurrentTerritoryTypeId.Get();
            var layoutTerritory = layout.IsNull() ? 0u : layout.TerritoryTypeId;
            var layerFilterKey = layout.IsNull() ? 0u : layout.LayerFilterKey;
            var initState = layout.IsNull() ? -1 : layout.InitState.Get();
            state = $"地图加载状态={loadState}，当前区域={currentTerritory}；"
                + (layout.IsNull() ? "场地尚不存在" : $"场地区域={layoutTerritory}，版型={layerFilterKey}，初始化状态={initState}");

            // 原生按指定版型加载时，LayoutManager 的区域编号为 0。
            var matchingLayout = layoutTerritory == territoryId ||
                (layoutTerritory == 0 && layerFilterKey != 0 && layerFilterKey == game.CurrentTerritoryFilterKey);
            return territoryId != 0 && loadState == 2 && currentTerritory == territoryId && matchingLayout && initState == 7;
        }

        private void LoadTerritoryInternal(int territoryId, TerritoryType? territory, int worldVersion, bool exitingSimulation = false)
        {
            EnsureWorld(worldVersion);
            _entranceApplication.Cancel();

            lock (_stateGate)
                _spawnData = null;

            _host.PrepareEntityWorldChange((uint)territoryId, exitingSimulation);
            GameInterop.Connection.RunInFrame(() => SwitchTerritoryInFrame(territoryId, territory, worldVersion));
            EnsureWorld(worldVersion);
            _host.CompleteEntityWorldChange();
            _host.PlayerActions.ResetCooldowns();
        }

        private void SwitchTerritoryInFrame(int territoryId, TerritoryType? territory, int worldVersion)
        {
            EnsureWorld(worldVersion);
            var player = _host.EntityProvider.GetMyself()
                ?? throw new InvalidOperationException("无法确认本机角色，不能清理旧区域。");
            uint loadedDirectorId;

            lock (_stateGate)
            {
                EnsureWorld(worldVersion);
                loadedDirectorId = _loadedContentDirectorId;
            }

            if (loadedDirectorId != 0)
            {
                _host.LogVerbose($"FinalizeContentDirector: {loadedDirectorId:X8}");
                EnsureWorld(worldVersion);
                EventFramework.Instance.FinalizeInstanceContent(loadedDirectorId);

                lock (_stateGate)
                {
                    EnsureWorld(worldVersion);
                    _loadedContentDirectorId = 0;
                }
            }

            // 同一帧内按原生入口回收旧区域对象，再卸载布局。客户端的整区清理会同时销毁本机角色。
            _host.LogVerbose("回收旧区域对象");
            EnsureWorld(worldVersion);
            ClearOtherCharacters(player.Address);
            ClientObjectManager.Instance.ThrowIfNull().DeleteAllObjects();
            EventObjectManager.Instance.ThrowIfNull().Clear();
            StandObjectManager.Instance().ThrowIfNull().Clear();
            ReactionEventObjectManager.Instance().ThrowIfNull().DeleteAllObjects();

            EnsureWorld(worldVersion);
            DisableCurrentObjects(worldVersion);

            var nextDirectorId = ResolveContentDirectorId(territory);

            if (nextDirectorId != 0)
            {
                _host.LogVerbose($"SetupContentDirector: {nextDirectorId:X8}");
                EnsureWorld(worldVersion);
                EventFramework.Instance.SetupInstanceContent(nextDirectorId, nextDirectorId & 0xFFFF);

                lock (_stateGate)
                {
                    EnsureWorld(worldVersion);
                    _loadedContentDirectorId = nextDirectorId;
                }
            }

            _host.LogVerbose($"LoadZone: {territoryId}");
            EnsureWorld(worldVersion);
            GameMain.Instance.ThrowIfNull().LoadZone((uint)territoryId);

            _host.LogVerbose($"SetTerritoryTypeId: {territoryId}");
            EnsureWorld(worldVersion);
            EventFramework.Instance.ThrowIfNull().SetTerritoryTypeId((ushort)territoryId);

            // 原生 ZoneInit 也会通知 UIModule，卫月在此更新当前区域。
            _host.LogVerbose($"UIModule ZoneInit: {territoryId}");
            EnsureWorld(worldVersion);
            Framework.Instance.UIModule.Ptr.As<UIModuleInterface>().HandleZoneInitPacket(new ZoneInitPacket
            {
                TerritoryTypeId = (ushort)territoryId
            });
        }

        private static void ClearOtherCharacters(IntPtr player)
        {
            var manager = CharacterManager.Instance().ThrowIfNull();
            var characters = manager.BattleCharas.Get();
            if (player == IntPtr.Zero || Array.IndexOf(characters, player) < 0)
                throw new InvalidOperationException("原生角色表中未找到本机角色，不能清理旧区域。");

            for (var index = 0; index < characters.Length; index++)
            {
                var character = characters[index];
                if (character != IntPtr.Zero && character != player)
                    manager.DeleteCharacterAtIndex(index);
            }
        }

        // 需要扫描全部实体（含本地实体），似乎有实体模型的时候游戏有概率会炸
        // to-do: EntityProvider
        private void DisableCurrentObjects(int worldVersion)
        {
            var count = 0;

            foreach (var entity in GameObjectManager.Instance().Objects.IndexSorted.GameObjects)
            {
                EnsureWorld(worldVersion);

                if (entity.IsNull())
                    continue;

                try
                {
                    entity.DisableDraw();
                }
                catch (Exception ex)
                {
                    _host.LogWarning("DisableDraw 失败：" + ex.Message);
                }

                count++;
            }

            _host.LogVerbose($"DisableDraw 时实体总数：{count}");
        }

        private static uint ResolveContentDirectorId(TerritoryType? territory)
        {
            var content = territory?.ContentFinderCondition.ValueNullable?.Content;
            if (!content.HasValue || content.Value.RowId == 0)
                return 0;

            var reference = content.Value;
            if (reference.Is<InstanceContent>())
                return InstanceContentDirectorPrefix | reference.RowId;
            if (reference.Is<PublicContent>())
                return PublicContentDirectorPrefix | reference.RowId;
            return 0;
        }
    }
}
