using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game.Event;
using System;
using System.Diagnostics;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;

namespace Simulant.Core.Zone
{
    internal sealed partial class ZoneService
    {
        internal bool IsApplyingPhase => _phaseApplication.IsPending;

        public Task<bool> EnterPhase(PhaseData phaseData) => PreparePhase(phaseData, applyMapEffects: true);

        /// <summary>写入会话内转场环境，调用方在同一把锁下撤销写入资格。</summary>
        internal async Task<bool> ApplyPhaseEnvironmentAsync(PhaseData phaseData, object writeGate,
            Func<bool> canWrite, CancellationToken cancellationToken, bool applyWeather = true, bool applyBgm = true,
            float weatherTransitionSeconds = 1)
        {
            var connection = GameInterop.Connection;
            var worldGeneration = _host.WorldGeneration;

            bool IsCurrent() => connection != null && ReferenceEquals(connection, GameInterop.Connection) &&
                worldGeneration == _host.WorldGeneration;

            try
            {
                uint territoryId;
                lock (_stateGate)
                    territoryId = _simulatedTerritoryId ?? throw new OperationCanceledException();

                void CheckCurrent(CancellationToken token)
                {
                    token.ThrowIfCancellationRequested();
                    if (!IsCurrent())
                        throw new OperationCanceledException();
                }

                void CheckWrite(CancellationToken token)
                {
                    CheckCurrent(token);
                    if (!canWrite())
                        throw new OperationCanceledException();
                }

                void Write(CancellationToken token, Action apply)
                {
                    CheckCurrent(token);
                    connection.RunInFrame(() =>
                    {
                        lock (writeGate)
                        {
                            CheckWrite(token);
                            apply();
                        }
                    });
                }

                // 地图就绪时也可能立即写入，避免在模拟调度节点上等待原生帧锁。
                return await _simulationPhaseApplication.ApplyAsync(token => Task.Run(async () =>
                {
                    await _simulationPhaseApplication.WaitUntilAsync(current =>
                    {
                        lock (writeGate)
                            CheckWrite(current);
                        return IsMapReady(territoryId, out _);
                    }, token, "地图就绪");

                    var environment = _host.EnvironmentService;
                    if (applyWeather)
                        Write(token, () => environment.SetWeather(phaseData.Weather, weatherTransitionSeconds));
                    if (applyBgm)
                        Write(token, () => environment.SetBgm(phaseData.BGM));
                    await _simulationPhaseApplication.ApplyMapEffectsAsync(phaseData.MapEffectFlags, (slot, mask) =>
                    {
                        var played = false;
                        Write(token, () =>
                        {
                            var framework = EventFramework.Instance;
                            played = !framework.IsNull() &&
                                environment.RestoreMapEffect(framework.ContentDirector, slot, mask);
                        });
                        return played;
                    }, token);

                    lock (writeGate)
                        CheckWrite(token);
                }, token), cancellationToken);
            }
            catch (Exception error) when (error is OperationCanceledException ||
                cancellationToken.IsCancellationRequested || !IsCurrent())
            {
                return false;
            }
        }

        internal async Task<bool> PreparePhase(PhaseData phaseData, bool applyMapEffects)
        {
            try
            {
                if (!IsInSimulatedTerritory)
                    throw new InvalidOperationException("当前不在模拟区域中，无法进入阶段。");

                var openingEntrance = _openingEntrance;
                var applied = await ApplyPhaseData(phaseData, applyMapEffects);
                await openingEntrance;
                return applied;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
            catch (Exception ex)
            {
                _host.LogError("进入阶段失败：" + ex.ToString());
                return false;
            }
        }

        private Task<bool> ApplyPhaseData(PhaseData phaseData, bool applyMapEffects)
        {
            int worldVersion;
            uint territoryId;
            Vector3? spawn;
            bool placeBeforeReady;
            GreenScreenStage greenScreen;

            lock (_stateGate)
            {
                territoryId = _simulatedTerritoryId ?? throw new OperationCanceledException();
                worldVersion = _worldVersion;
                greenScreen = territoryId == GreenScreenStage.TerritoryId ? _greenScreen : null;
                var recommended = _spawnData?.Recommended;
                var phaseSpawn = phaseData.Spawn;
                spawn = phaseSpawn ?? (greenScreen != null ? TerritorySpawnData.GreenScreenPosition : recommended?.Position);
                placeBeforeReady = greenScreen == null && (phaseSpawn.HasValue || recommended?.Circle != null);
            }

            var useDefaults = phaseData == PhaseData.TerritoryDefaults && greenScreen == null;
            var defaults = useDefaults ? TerritoryEnvironmentData.ReadDefaults(GameDataService.Instance, territoryId) : default;
            var weather = useDefaults ? defaults.Weather : phaseData.Weather;
            var bgm = useDefaults ? defaults.Bgm : phaseData.BGM;
            var mapEffectFlags = phaseData.MapEffectFlags;
            var clock = Stopwatch.StartNew();
            _host.LogSim($"进入阶段 {phaseData.Name}：天气 {weather}，BGM {bgm}，坐标 {spawn?.ToString(null, System.Globalization.CultureInfo.InvariantCulture) ?? "null"}");

            void CheckCurrent(CancellationToken token)
            {
                token.ThrowIfCancellationRequested();
                EnsureWorld(worldVersion);
            }

            void SetSpawn(CancellationToken token)
            {
                CheckCurrent(token);

                if (!spawn.HasValue)
                    return;

                PlacePlayer(spawn.Value, () => CheckCurrent(token));
            }

            var needsDirector = useDefaults && ContentDirectorId != 0;

            foreach (var flag in mapEffectFlags)
                needsDirector |= flag.HasValue;

            string lastState = null;

            bool Ready(CancellationToken token)
            {
                CheckCurrent(token);
                var ready = IsMapReady(territoryId, out var state);

                if (ready && (needsDirector || useDefaults))
                {
                    var framework = EventFramework.Instance;
                    var director = framework.IsNull() ? default : framework.ContentDirector;
                    var directorReady = !director.IsNull();
                    ready = !needsDirector || directorReady;
                    state += $"；场地效果控制器已创建={directorReady}";
                    if (ready && useDefaults)
                    {
                        ready = EnvironmentService.TryReadDefaultMapEffects(director, defaults.RequiredMapEffectCount, out var flags);
                        mapEffectFlags = flags;
                        state += $"；场地效果槽位已就绪={ready}";
                    }
                }

                if (state != lastState)
                {
                    lastState = state;
                    _host.LogVerbose(FormattableString.Invariant($"[场地初始化] 区域 {territoryId}，{clock.Elapsed.TotalSeconds:F3} 秒：{state}"));
                }

                return ready;
            }

            void Apply(CancellationToken token)
            {
                CheckCurrent(token);
                if (greenScreen != null)
                {
                    greenScreen.ActivateFloor();
                    SetSpawn(token);
                    _host.LogRuntime("区域 1 已加载绿幕地板，角色已放置到场地内。");
                }
                else if (!placeBeforeReady)
                {
                    SetSpawn(token);
                }

                _host.EnvironmentService.SetWeather(weather);
                CheckCurrent(token);
                _host.EnvironmentService.SetBgm(bgm);
            }

            return _phaseApplication.ApplyAsync(token =>
            {
                if (placeBeforeReady)
                    SetSpawn(token);
            }, Apply, Ready, async token =>
            {
                if (applyMapEffects)
                {
                    // 地图就绪后，副本的部分场地组仍可能在加载。
                    await _phaseApplication.ApplyMapEffectsAsync(mapEffectFlags, (slot, mask) =>
                    {
                        CheckCurrent(token);
                        return _host.EnvironmentService.RestoreMapEffect(slot, mask);
                    }, token);
                }

                CheckCurrent(token);
                _host.LogVerbose(FormattableString.Invariant($"[场地初始化] 区域 {territoryId}，{clock.Elapsed.TotalSeconds:F3} 秒：阶段「{phaseData.Name}」已就绪。"));
            });
        }
    }
}
