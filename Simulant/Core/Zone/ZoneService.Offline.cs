using Lumina.Excel.Sheets;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Game.Control;
using Simulant.Game.FFCS.Client.Game.Network;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Game.FFCS.Client.Network;
using Simulant.Game.FFCS.Client.System.Framework;
using Simulant.Game.FFCS.Client.UI;
using Simulant.Game.FFCS.Client.UI.Agent;
using Simulant.Game.FFCS.Client.UI.Info;
using Simulant.Game.FFCS.Client.UI.Misc;
using System;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;

namespace Simulant.Core.Zone
{
    internal sealed partial class ZoneService
    {
        private const ushort OfflineInn = 177;
        private const uint OfflineEntityId = 0x10000001;
        internal const uint SimulantAppearanceBaseId = 17207;
        private const uint EmptyEntityId = 0xE0000000;
        private const Job OfflineJob = Job.PLD;
        private const byte OfflineLevel = 100;
        private const string OfflineName = "Simulant";

        private readonly PhaseApplication _offlineEntry = new PhaseApplication();
        private volatile GameConnection _offlineConnection;

        internal bool HasOfflinePractice => _offlineConnection != null;
        internal uint? OfflinePlayerId => HasOfflinePractice ? (uint?)OfflineEntityId : null;

        internal bool IsAtTitle()
        {
            var game = GameMain.Instance;
            return GameInterop.IsReady && game.TerritoryLoadState.Get() == 4 && game.CurrentTerritoryTypeId.Get() == 0;
        }

        internal async Task<bool> CanEnterOfflinePracticeFromTitleAsync(GameConnection connection)
        {
            if (_host.Configuration.DeveloperMode)
                return true;

            var processId = connection.Memory.Process.Id;
            var hasTcpConnection = await Task.Run(() => HasTcpConnection(processId));
            EnsureOfflineConnection(connection);
            return !hasTcpConnection;
        }

        internal void CancelOfflineEntry() => _offlineEntry.Cancel();

        internal void InvalidateOfflinePractice()
        {
            CancelOfflineEntry();
            _offlineConnection = null;
        }

        internal Task<bool> EnterOfflinePracticeAsync(bool importLatestProfile)
        {
            var connection = GameInterop.Connection ?? throw new InvalidOperationException("游戏已断开连接。");
            return _offlineEntry.ApplyAsync(async token =>
            {
                void InFrame(System.Action action) => connection.RunInFrame(() =>
                {
                    token.ThrowIfCancellationRequested();
                    EnsureOfflineConnection(connection);
                    action();
                });

                Task WaitUntil(Func<bool> ready, string stage) => _offlineEntry.WaitUntilAsync(_ =>
                {
                    EnsureOfflineConnection(connection);
                    return ready();
                }, token, stage);

                var data = GameDataService.Instance;
                var npc = data.GetSheet<BNpcBase>().GetRow(SimulantAppearanceBaseId);
                var customize = npc.BNpcCustomize.Value;
                var spawn = CreateOfflinePlayerSpawn(data, npc, customize);
                var setup = CreateOfflinePlayerSetup(data, customize);
                var questFlags = CreateOfflineQuestCompletionFlags(data);
                var stats = CreateOfflinePlayerStats(data);

                var gameDirectory = Path.GetDirectoryName(connection.Image.File.Path);
                var documentsDirectory = System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments);
                var inputFiles = default(UserFileManager);
                InFrame(() =>
                {
                    RequireOfflineTitle();
                    var input = Framework.Instance.UIModule.Ptr.As<UIModuleInterface>().GetUIInputData();
                    inputFiles = input.UserFileEvent.UserFileManager;
                    input.LoadDefaultKeybind(1, 0);
                });
                await WaitUntil(() => inputFiles.PendingResourceHandle.Get() == IntPtr.Zero, "默认键位资源加载");
                var commonConfig = await Task.Run(() => OfflineCharacterProfile.Prepare(gameDirectory, documentsDirectory, importLatestProfile), token);

                var loader = default(CharacterConfigLoader);
                InFrame(() =>
                {
                    RequireOfflineTitle();
                    loader = Framework.Instance.CharacterConfigLoader;
                    if (!loader.Load(OfflineCharacterProfile.SimCharacterId, 0x3FFF))
                        throw new InvalidOperationException("客户端未接受虚拟角色配置的读取请求。");
                });
                await WaitUntil(() => !loader.IsLoading.Get(), "虚拟角色配置读取");

                _host.PrepareEntityWorldChange(OfflineInn);
                var lobby = default(AgentLobby);
                InFrame(() =>
                {
                    RequireOfflineTitle();
                    lobby = Framework.Instance.UIModule.AgentModule.Lobby.ThrowIfNull("无法获取大厅状态。");
                    // 离线批量读取结束后，共通设置仍可能是标题界面的默认值。
                    if (!string.IsNullOrEmpty(commonConfig))
                        Framework.Instance.SystemConfig.UiConfig.LoadFromText(commonConfig);

                    // 一旦开始推进 Lobby，后续任一步失败都要走原生登出恢复标题。
                    _offlineConnection = connection;
                    StartOfflineLogin(lobby, setup, stats, spawn.Common.Position);
                });

                await WaitUntil(() => IsMapReady(OfflineInn, out _), "后桅旅店布局就绪");
                token.ThrowIfCancellationRequested();
                PacketDispatcher.HandleSpawnPlayerPacket(OfflineEntityId, spawn);
                await WaitUntil(() => !Control.Instance().LocalPlayer.IsNull() && WarpInfo.Instance().State == 0 && lobby.LobbyUpdateStage == 1, "本机角色与入区界面就绪");
                InFrame(() => FinishOfflineEntry(data, questFlags));
                _host.CompleteEntityWorldChange();
            });
        }

        internal void ExitOfflinePractice()
        {
            var connection = _offlineConnection;
            if (connection == null)
                return;

            if (!ReferenceEquals(connection, GameInterop.Connection) || connection.Memory.Process?.HasExited == true)
            {
                _offlineConnection = null;
                return;
            }

            EnsureDisconnected();
            _host.PrepareEntityWorldChange(0, exitingSimulation: true);
            var lobby = default(AgentLobby);
            connection.RunInFrame(() =>
            {
                EnsureOfflineConnection(connection);
                lobby = Framework.Instance.UIModule.AgentModule.Lobby.ThrowIfNull("无法获取大厅状态。");
                // 进场可能在 ZoneInit 前失败，此时仍在标题，但已写入本机 ID。
                if (!IsLoggingOut(lobby) && (!IsAtTitle() || Control.Instance().LocalPlayerEntityId == OfflineEntityId))
                {
                    lobby.LogoutCallbackInterface.OnLogout();
                }
            });

            var clock = Stopwatch.StartNew();
            while (true)
            {
                EnsureOfflineConnection(connection);
                if (!IsLoggingOut(lobby) && IsAtTitle() && Control.Instance().LocalPlayer.IsNull())
                    break;
                if (clock.Elapsed.TotalSeconds >= 8)
                    throw new TimeoutException("等待离线角色登出超过 8 秒，可以重试关闭防火墙。");

                Thread.Sleep(50);
            }

            InvalidateWorld();
            _offlineConnection = null;
            _host.CompleteEntityWorldChange();
            _host.LogSim("已结束离线练习，返回标题界面。");
        }

        private static void EnsureOfflineConnection(GameConnection connection)
        {
            if (!ReferenceEquals(connection, GameInterop.Connection) || !GameInterop.IsReady)
                throw new InvalidOperationException("离线练习所属的游戏连接已失效。");
        }

        private static bool HasTcpConnection(int processId)
        {
            var query = $"SELECT RemotePort FROM MSFT_NetTCPConnection WHERE OwningProcess = {processId} AND RemotePort <> 0";
            using (var searcher = new ManagementObjectSearcher(@"root\StandardCimv2", query))
            using (var connections = searcher.Get())
            using (var entries = connections.GetEnumerator())
                return entries.MoveNext();
        }

        private static void EnsureDisconnected()
        {
            var network = Framework.Instance.NetworkModuleProxy.NetworkModule;
            if (!network.ZoneClient.Get().IsZero() || !network.ChatClient.Get().IsZero() || GameMain.Instance.ConnectedToZone)
                throw new InvalidOperationException("客户端存在游戏区域或聊天连接，无法执行标题界面的离线操作。");
        }

        private void RequireOfflineTitle()
        {
            if (!IsAtTitle())
                throw new InvalidOperationException("请等待游戏回到空闲的标题界面后再进入离线练习。");
            EnsureDisconnected();
        }

        private static bool IsLoggingOut(AgentLobby lobby)
        {
            // 原生登出推进阶段 18、19，重试时只需继续等待。
            var stage = lobby.LobbyUpdateStage.Get();
            return stage == 18 || stage == 19;
        }

        private static SpawnPlayerPacket CreateOfflinePlayerSpawn(GameDataService data, BNpcBase npc, BNpcCustomize customize)
        {
            var point = TerritorySpawnData.Scan(data, data.GetSheet<TerritoryType>().GetRow(OfflineInn)).Recommended
                ?? throw new InvalidOperationException("后桅旅店没有可用的本机出生点。");
            // 模型和服装来自 Simulant，手中的武器按当前职业加载。
            var (mainhand, offhand, _, _) = JobEquipment.GetWeapons(data.GetSheet<ClassJob>().GetRow((uint)OfflineJob));
            var appearance = new PlayerAppearanceSnapshot
            {
                Customize = NetworkNpcSpawnSpec.EncodeCustomize(customize),
                MainhandWeaponModel = mainhand,
                OffhandWeaponModel = offhand
            };
            var spawn = new NetworkPlayerSpawnSpec
            {
                Job = OfflineJob,
                Level = OfflineLevel,
                Name = OfflineName,
                Pos = point.Position,
                UseJobEquipment = false
            }.ToPacket(0, appearance);
            spawn.ContentId = OfflineCharacterProfile.SimCharacterId;
            spawn.Common.ModelChara = checked((ushort)npc.ModelChara.RowId);
            NetworkNpcSpawnSpec.ApplyNpcEquipment(ref spawn.Common, npc.NpcEquip.Value);
            return spawn;
        }

        private static unsafe PlayerSetupPacket CreateOfflinePlayerSetup(GameDataService data, BNpcCustomize customize)
        {
            var setup = new PlayerSetupPacket
            {
                ContentId = OfflineCharacterProfile.SimCharacterId,
                EntityId = OfflineEntityId,
                MaxLevel = OfflineLevel,
                MaxExpansion = 5,
                Race = checked((byte)customize.Race.RowId),
                Tribe = checked((byte)customize.Tribe.RowId),
                Sex = customize.Gender,
                ClassJobId = (byte)OfflineJob
            };

            for (var i = 0; i < PlayerSetupPacket.ClassJobLevelCount; i++)
                setup.ClassJobLevels[i] = OfflineLevel;

            new Span<byte>(setup.OrnamentUnlocks, PlayerSetupPacket.OrnamentUnlockByteCount).Fill(byte.MaxValue);
            new Span<byte>(setup.GlassesStyleUnlocks, PlayerSetupPacket.GlassesStyleUnlockByteCount).Fill(byte.MaxValue);
            new Span<byte>(setup.AetheryteUnlocks, PlayerSetupPacket.AetheryteUnlockByteCount).Fill(byte.MaxValue);
            new Span<byte>(setup.HowToUnlocks, PlayerSetupPacket.HowToUnlockByteCount).Fill(byte.MaxValue);
            new Span<byte>(setup.OrchestrionRollUnlocks, PlayerSetupPacket.OrchestrionRollUnlockByteCount).Fill(byte.MaxValue);

            // 客户端按置位数统计持有数量，这三组只填写现有的收藏条目。
            var mounts = new Span<byte>(setup.MountUnlocks, PlayerSetupPacket.MountUnlockByteCount);
            foreach (var mount in data.GetSheet<Mount>())
                if (mount.RowId != 0 && mount.ModelChara.RowId != 0)
                    SetOfflineUnlock(mounts, (uint)mount.Order);

            var companions = new Span<byte>(setup.CompanionUnlocks, PlayerSetupPacket.CompanionUnlockByteCount);
            foreach (var companion in data.GetSheet<Companion>())
                if (companion.RowId != 0 && companion.Model.RowId != 0)
                    SetOfflineUnlock(companions, companion.RowId);

            // IsTripleTriadCardUnlocked 使用卡片数据的 Unknown0 索引。
            var cards = new Span<byte>(setup.TripleTriadCardUnlocks, PlayerSetupPacket.TripleTriadCardUnlockByteCount);
            foreach (var card in data.GetSheet<TripleTriadCardResident>())
                if (card.RowId != 0 && card.TripleTriadCardRarity.RowId != 0)
                    SetOfflineUnlock(cards, card.Unknown0);

            for (var i = 0; i < PlayerSetupPacket.UnlockLinkByteCount; i++)
                setup.UnlockLinks[i] = byte.MaxValue;

            for (var i = 0; i < PlayerSetupPacket.InstanceContentUnlockByteCount; i++)
                setup.InstanceContentUnlocks[i] = byte.MaxValue;
            for (var i = 0; i < PlayerSetupPacket.MiscContentUnlockByteCount; i++)
                setup.MiscContentUnlocks[i] = byte.MaxValue;

            var name = PacketCodec.EncodeActorName(OfflineName);
            for (var i = 0; i < name.Length; i++)
                setup.Name[i] = name[i];

            return setup;
        }

        private static void SetOfflineUnlock(Span<byte> flags, uint index)
        {
            var offset = (int)(index >> 3);
            if (offset < flags.Length)
                flags[offset] |= (byte)(1 << (int)(index & 7));
        }

        private static unsafe QuestCompletionFlags CreateOfflineQuestCompletionFlags(GameDataService data)
        {
            var completion = new QuestCompletionFlags();
            foreach (var quest in data.GetSheet<Quest>())
            {
                var questId = (ushort)quest.RowId;
                var offset = questId >> 3;
                if (questId != 0 && offset < QuestCompletionFlags.ByteCount)
                    completion.Flags[offset] |= (byte)(0x80 >> (questId & 7));
            }
            return completion;
        }

        private static unsafe PlayerStatsPacket CreateOfflinePlayerStats(GameDataService data)
        {
            var speed = data.GetSheet<ParamGrow>().GetRow(OfflineLevel).BaseSpeed;
            var parameters = data.GetSheet<BaseParam>();
            var stats = new PlayerStatsPacket();
            foreach (var attribute in new[] { PlayerAttribute.SkillSpeed, PlayerAttribute.SpellSpeed, PlayerAttribute.Haste })
            {
                var index = parameters.GetRow((uint)attribute).PacketIndex;
                if ((uint)index >= 30)
                    throw new InvalidOperationException($"属性 {attribute} 的索引超出本机角色属性范围。");

                stats.Attributes[index] = attribute == PlayerAttribute.Haste ? 100 : speed;
            }
            return stats;
        }

        private static void StartOfflineLogin(AgentLobby lobby, PlayerSetupPacket setup, PlayerStatsPacket stats, Vector3 position)
        {
            var control = Control.Instance();
            control.LocalPlayerEntityId.Set(OfflineEntityId);
            Framework.Instance.UIModule.Ptr.As<UIModuleInterface>().GetRaptureAtkModule2().ChangeUIScene(GameUIScene.GameMain);
            LobbyState.Instance().StopBgm();
            lobby.LobbyUIStage.Set(1);
            lobby.LobbyUpdateStage.Set(16);
            lobby.ZoneLoginCallbackInterface.OnZoneLogin();
            PacketDispatcher.HandlePlayerSetupPacket(OfflineEntityId, setup);
            PacketDispatcher.HandlePlayerClassInfoPacket(OfflineEntityId, new PlayerClassInfoPacket
            {
                ClassJobId = (byte)OfflineJob,
                Unk02 = 1,
                CurrentLevel = OfflineLevel,
                ClassJobLevel = OfflineLevel
            });
            PacketDispatcher.HandlePlayerStatsPacket(OfflineEntityId, stats);
            // 普通入区允许客户端自行恢复移动，首次登录分支会等待服务器的登录任务。
            PacketDispatcher.HandleZoneInitPacket(OfflineEntityId, new ZoneInitPacket
            {
                TerritoryTypeId = OfflineInn,
                PositionX = position.X,
                PositionY = position.Y,
                PositionZ = position.Z
            }, 0);
            // ZoneInit 会从连接侧重设本机 ID，离线时在这里补回。
            control.LocalPlayerEntityId.Set(OfflineEntityId);
        }

        private static void FinishOfflineEntry(GameDataService data, QuestCompletionFlags questFlags)
        {
            var ui = Framework.Instance.UIModule;
            var uiInterface = ui.Ptr.As<UIModuleInterface>();
            // 完成离线会话的名单同步，通知小队界面和角色管理器刷新显示
            // 否则队友显示不出来，游戏内名字会显示为“其他游戏角色”
            uiInterface.GetInfoModule().GetInfoProxyById(InfoProxyId.Blacklist).EndRequest();
            JobGaugeManager.Instance().InitializeGauge(OfflineJob);
            uiInterface.HandlePacket(UIModulePacketType.ClassJobChange, (uint)OfflineJob, IntPtr.Zero);
            var hotbar = uiInterface.GetRaptureHotbarModule();
            for (uint index = 0; index < 18; index++)
                hotbar.LoadSavedHotbar((uint)OfflineJob, index);

            uiInterface.GetAddonConfig().ApplyHudLayout();
            var equipment = JobEquipment.Sets[OfflineJob];
            SetPlayerWeaponItems(OfflineEntityId, equipment.MainhandItemId, equipment.OffhandItemId);
            PacketDispatcher.HandleActorControl(OfflineEntityId, ActorControlCategory.ZoneIn, 0, 0, 0, 0, 0, 0, 0, 0, EmptyEntityId, 0);

            foreach (var item in data.GetSheet<McGuffin>())
                if (item.RowId != 0 && item.RowId <= byte.MaxValue && item.UIData.RowId != 0)
                    PacketDispatcher.HandleActorControl(OfflineEntityId, ActorControlCategory.UnlockMcGuffin, 0, item.RowId, 1, 0, 0, 0, 0, 0, EmptyEntityId, 0);

            PacketDispatcher.HandleQuestCompletionFlags(questFlags);
            uiInterface.EnableChatInput();
            ui.FadeMiddle(false, 1);
        }
    }
}
