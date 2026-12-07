using Simulant.ACT;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimSession : IDisposable
    {
        private enum DirectorCommand : uint
        {
            FadeOut = 0x40000005,
            Recommence = 0x40000006,
            Reset = 0x4000000F,
            Ready = 0x40000011,
            ClearBattleTalk = 0x40000013
        }

        private readonly PluginHost _host;
        private readonly SimLogicBase _logic;
        private readonly SimEntityManager _entityManager;
        private readonly SimPresetBase _preset;
        private readonly object _lifecycleLock = new object();
        private SimScheduler _scheduler;
        private int _cleanupRequired;
        private int _failureRetained;
        private volatile bool _waymarksPendingCleanup;
        private volatile bool _phaseWeatherPendingCleanup;
        private volatile IReadOnlyList<ushort?> _initialMapEffects;
        private int _nextMapEffectToRestore;
        private int _environmentWorld;
        private GameConnection _connection;
        private int _result;
        private int _technicalError;
        private volatile bool _disposed;
        private bool _roundStarted;
        private int _stopping;
        private uint _directorId;
        private long _wipeStartedAt;

        public int RandomSeed { get; }
        /// <summary>整串自动重开共用的选项快照。</summary>
        internal object OptionsSnapshot { get; }
        internal PhaseData InitialPhase { get; }
        /// <summary>包含自动重开在内的当前尝试序号。</summary>
        internal int AttemptNumber { get; }
        public bool IsRunning => _scheduler?.IsRunning == true;
        internal bool HasPendingCleanup => _entityManager.HasPendingCleanup || _waymarksPendingCleanup || _phaseWeatherPendingCleanup ||
            _initialMapEffects != null || Volatile.Read(ref _failureRetained) != 0 || _logic.HasPendingCleanup ||
            _host.EnvironmentService.HasScreenFade(this) || IsReplayingWipe;
        internal long RestartNotBefore => _wipeStartedAt == 0 ? 0 : _wipeStartedAt + Stopwatch.Frequency / 2;

        /// <summary>排空结束后在调度线程通知，参数表示是否正常完成失败收尾。</summary>
        internal Action<SimSession, bool> FailureTerminated { get; set; }

        /// <summary>记录首个结果，后续诊断和停止不能覆盖它。</summary>
        internal bool TrySetResult(SimSessionResult reason)
            => Interlocked.CompareExchange(ref _result, (int)reason, 0) == 0;

        /// <summary>当前尝试的首个终局。</summary>
        internal SimSessionResult? Result
        {
            get
            {
                var result = Volatile.Read(ref _result);
                return result == 0 ? (SimSessionResult?)null : (SimSessionResult)result;
            }
        }

        /// <summary>失败收尾中的技术错误仍会撤销团灭重开资格。</summary>
        internal bool HasTechnicalError => Volatile.Read(ref _technicalError) != 0;

        /// <summary>旧连接或旧世代不能再写入会话的原生资源。</summary>
        internal bool IsCurrentWorld => _environmentWorld == _host.WorldGeneration &&
            ReferenceEquals(_connection, GameInterop.Connection);

        /// <summary>校验续步仍属于本次尝试和世界。</summary>
        internal bool IsCurrentAttempt(SimScheduler scheduler) => !_disposed && IsCurrentWorld &&
            ReferenceEquals(_scheduler, scheduler) && !scheduler.RootScope.IsCancelled;

        /// <summary>写入单练天气并登记恢复责任。</summary>
        internal void SetPhaseWeather(SimScheduler scheduler, byte weatherId, float transitionSeconds)
        {
            var connection = _connection;
            if (connection == null || !IsCurrentAttempt(scheduler))
                return;

            connection.RunInFrame(() =>
            {
                if (!IsCurrentAttempt(scheduler))
                    return;
                _phaseWeatherPendingCleanup = true;
                _host.EnvironmentService.SetWeather(weatherId, transitionSeconds);
            });
        }

        internal static int DelayMillisecondsUntil(long timestamp)
            => (int)Math.Ceiling(Math.Max(0, timestamp - Stopwatch.GetTimestamp()) * 1000d / Stopwatch.Frequency);

        /// <summary>抽取本场种子，可排除上一场的种子。</summary>
        internal static int CreateRandomSeed(int? previousSeed = null)
        {
            int seed;
            do
                seed = BitConverter.ToInt32(Guid.NewGuid().ToByteArray(), 0) & int.MaxValue;
            while (seed == previousSeed);
            return seed;
        }

        internal SimSession(PluginHost host, SimPresetBase preset, int? randomSeed, object optionsSnapshot, int attemptNumber)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _preset = preset;
            _ = preset ?? throw new ArgumentNullException(nameof(preset));
            _ = preset.SimLogicType ?? throw new NullReferenceException($"{preset.GetType().Name} 预设类型未定义 SimLogicType，或 SimLogicType 为 null。");

            if (!typeof(SimLogicBase).IsAssignableFrom(preset.SimLogicType))
                throw new InvalidOperationException($"{preset.GetType().Name} 预设的逻辑类型 {preset.SimLogicType.Name} 不继承自 SimLogicBase。");

            _entityManager = new SimEntityManager(_host.EntitySpawner,
                ex => _host.LogError("清理模拟实体失败：" + ex))
            {
                CombatLog = new SimCombatLog(() => _preset.GenerateActLogs(_host, OptionsSnapshot),
                    XivNetworkLog.WriteLine, _host.LogWarning),
                EnemyList = new SimEnemyList(_host),
                IsCurrentWorld = () => IsCurrentWorld
            };

            RandomSeed = randomSeed ?? CreateRandomSeed();
            OptionsSnapshot = optionsSnapshot;
            InitialPhase = preset.GetInitialPhase(optionsSnapshot);
            AttemptNumber = attemptNumber;
            _logic = (SimLogicBase)Activator.CreateInstance(preset.SimLogicType, _host, preset);
            _logic.Session = this;
            _logic.EntityManager = _entityManager;
            _logic.FinishTimeline = () =>
            {
                if (Volatile.Read(ref _failureRetained) != 0)
                    return;

                _scheduler.Cancel();
                // 自然收尾时保留场地标点，显式停止时再清除并发送重开通知。
                Cleanup(clearWaymarks: false);
            };
        }

        public void Start()
        {
            if (Monitor.IsEntered(_lifecycleLock) || _scheduler?.IsSchedulerThread == true)
                throw new InvalidOperationException("不能在本会话的启动、停止或时间轴节点内重启会话，请等待当前调用退出后再开始。");

            lock (_lifecycleLock)
            {
                if (_disposed)
                    throw new ObjectDisposedException(nameof(SimSession));

                if (IsRunning)
                    throw new InvalidOperationException("SimSession 已在运行中。");

                var world = _host.WorldGeneration;
                var connection = GameInterop.Connection;
                StopCore();

                if (_disposed)
                    throw new ObjectDisposedException(nameof(SimSession));

                if (HasPendingCleanup)
                    throw new InvalidOperationException("上次模拟的实体或场地尚未完全清理，请先停止并重试清理。");

                _environmentWorld = world;
                _connection = connection;
                WaitUntil(RestartNotBefore);
                _wipeStartedAt = 0;

                Volatile.Write(ref _result, 0);
                Volatile.Write(ref _technicalError, 0);
                _scheduler = new SimScheduler(HandleFailure, OnFailureTerminated);

                try
                {
                    // 假队员的轮询读盘与技能间隔不影响机制随机序列。
                    var random = new Random(RandomSeed);
                    _entityManager.BehaviorRandom = new Random(random.Next());
                    _logic.Random = random;
                    _entityManager.Scheduler = _scheduler;
                    _logic.Scheduler = _scheduler;
                    Interlocked.Exchange(ref _cleanupRequired, 1);
                    // 行为来自插件全局配置；每次模拟取独立快照，不受窗口编辑或预设切换影响。
                    _entityManager.PlayerBehavior = _host.Configuration.SimulatedParty.Copy();
                    _entityManager.SelfJudgementAdvance = _host.Configuration.SimLatency;
                    _logic.Prepare();

                    _initialMapEffects = _preset.GetInitialMapEffects(OptionsSnapshot);
                    _nextMapEffectToRestore = 0;
                    var slot = 0;
                    if (!ApplyInitialMapEffects(ref slot))
                        throw new OperationCanceledException("模拟所属区域已变更。");

                    var waymarks = _preset.Waymarks;
                    if (waymarks != null)
                    {
                        EnsureCurrentWorld();
                        // 写入中途失败也要清理标点。
                        _waymarksPendingCleanup = true;
                        GameMarkers.PlaceWaymarks(waymarks);
                    }

                    _scheduler.Schedule(0, _logic.Start, "初始化模拟");
                    _directorId = _host.ZoneService?.ContentDirectorId ?? 0;
                    EnsureCurrentWorld();
                    _host.PlayerActions.BeginSimulation(_entityManager, checked((byte)_preset.Level));
                    EnsureCurrentWorld();
                    _host.PlayerActions.ResetCooldowns();
                    _roundStarted = true;
                    _scheduler.Start();
                }
                catch
                {
                    TrySetResult(SimSessionResult.Error);
                    _roundStarted = false;
                    StopCore();
                    throw;
                }
            }
        }

        private void EnsureCurrentWorld()
        {
            if (!IsCurrentWorld)
                throw new OperationCanceledException("模拟所属区域已变更。");
        }

        private void HandleFailure(Exception error, string node)
        {
            var mechanicFailure = error is SimMechanicFailedException;
            var firstResult = TrySetResult(mechanicFailure ? SimSessionResult.Wipe : SimSessionResult.Error);
            if (!mechanicFailure)
                Volatile.Write(ref _technicalError, 1);
            Interlocked.Exchange(ref _failureRetained, 1);
            var alreadyReported = error is SimMechanicFailedException failure && failure.AlreadyReported;
            var reason = error is SimMechanicFailedException ? error.Message :
                $"节点「{node ?? "未命名"}」执行失败：{error.Message}";

            try
            {
                if (firstResult)
                {
                    _logic.OnTerminalFailure();
                    if (mechanicFailure)
                        BeginReplayWipe();
                }

                if (mechanicFailure)
                {
                    if (!alreadyReported)
                        _host.LogWarning(reason);
                }
                else
                    _host.LogError($"时间轴节点「{node ?? "未命名"}」执行失败：{error}");
            }
            finally
            {
                try
                {
                    if (!alreadyReported)
                        GameChat.SendEcho(reason, playSound: true);
                }
                catch (Exception chatError)
                {
                    _host.LogWarning("模拟错误的聊天提示发送失败：" + chatError.Message);
                }
            }
        }

        private void OnFailureTerminated(bool drained)
        {
            var interrupted = Interrupt(cancelCasts: false);
            FailureTerminated?.Invoke(this, drained && interrupted);
        }

        private bool Interrupt(bool cancelCasts)
        {
            try
            {
                _entityManager.Interrupt(cancelCasts);
                return true;
            }
            catch (Exception interruptError)
            {
                _host.LogError("中断模拟行为失败，已保留清理责任：" + interruptError);
                return false;
            }
        }

        public void Stop() => Stop(SimSessionResult.Stopped);

        /// <summary>停止当前尝试并记录结束原因。</summary>
        internal void Stop(SimSessionResult reason) => Stop(reason, dispose: false);

        private void Stop(SimSessionResult reason, bool dispose)
        {
            // 外部停止可能持有生命周期锁并等待当前节点；节点不能再反向等待该锁。
            if (_scheduler?.IsSchedulerThread == true)
            {
                RecordStop(reason, dispose);
                return;
            }

            lock (_lifecycleLock)
                RecordStop(reason, dispose);
        }

        private void RecordStop(SimSessionResult reason, bool dispose)
        {
            TrySetResult(reason);
            _disposed |= dispose;
            StopCore();
        }

        private void StopCore()
        {
            // Dispose 先取消并等待当前节点退出，再允许释放节点引用的原生实体。
            _scheduler?.Dispose();
            if (Interlocked.Exchange(ref _stopping, 1) != 0)
                return;

            try
            {
                _host.PlayerActions.EndSimulation(_entityManager, restorePlayerState: IsCurrentWorld);
            }
            finally
            {
                try
                {
                    if (_roundStarted || IsReplayingWipe)
                    {
                        _roundStarted = false;
                        StopRound();
                    }
                    else
                        Cleanup();
                }
                finally
                {
                    Volatile.Write(ref _stopping, 0);
                }
            }
        }

        private void StopRound()
        {
            if (IsReplayingWipe)
            {
                StopReplayWipe();
                return;
            }

            if (_preset.RestartOnWipe && (!IsCurrentWorld || Result == SimSessionResult.Cleared))
            {
                Interrupt(cancelCasts: true);
                Cleanup();
                if (IsCurrentWorld)
                    _host.PlayerActions.ResetCooldowns();
                return;
            }

            Interrupt(cancelCasts: true);
            _wipeStartedAt = Stopwatch.GetTimestamp();
            WriteDirectorLog(DirectorCommand.FadeOut);

            WaitUntil(_wipeStartedAt, 100);
            WriteDirectorLog(DirectorCommand.ClearBattleTalk);
            ExceptionDispatchInfo cleanupError = null;
            try
            {
                Cleanup();
            }
            catch (Exception error)
            {
                // 先写完触发器重置日志，再将清理异常交还调用者。
                cleanupError = ExceptionDispatchInfo.Capture(error);
            }

            WaitUntil(_wipeStartedAt, 200);
            WriteDirectorLog(DirectorCommand.Reset);
            WaitUntil(_wipeStartedAt, 300);
            WriteDirectorLog(DirectorCommand.Ready);
            WaitUntil(_wipeStartedAt, 400);
            WriteDirectorLog(DirectorCommand.Recommence);
            if (IsCurrentWorld)
                _host.PlayerActions.ResetCooldowns();

            cleanupError?.Throw();
        }

        private void WriteDirectorLog(DirectorCommand command, uint value = 0)
            => _entityManager.CombatLog.Director(_directorId, (uint)command, value, 0, 0, 0);

        private static void WaitUntil(long timestamp, int offsetMilliseconds = 0)
        {
            var deadline = timestamp + Stopwatch.Frequency * offsetMilliseconds / 1000;
            int delay;
            while ((delay = DelayMillisecondsUntil(deadline)) > 0)
                Thread.Sleep(delay);
        }

        private bool ApplyInitialMapEffects(ref int slot)
        {
            var effects = _initialMapEffects;
            for (; slot < effects.Count; slot++)
            {
                if (!IsCurrentWorld)
                    return false;
                if (effects[slot] is ushort mask && !_host.EnvironmentService.RestoreMapEffect((uint)slot, mask))
                    throw new InvalidOperationException($"无法应用场地效果（槽位 0x{slot:X2}，动画 0x{mask:X}）。");
            }
            return IsCurrentWorld;
        }

        private void Cleanup(bool clearWaymarks = true)
        {
            Interlocked.Exchange(ref _failureRetained, 0);

            try
            {
                if (Interlocked.Exchange(ref _cleanupRequired, 0) != 0 || _logic.HasPendingCleanup)
                    _logic.Stop();
                else if (_entityManager.HasPendingCleanup)
                    _entityManager.Clear();
            }
            finally
            {
                // 机制回收也可能播放场地效果，等它完成后再恢复初始状态。
                if (_initialMapEffects != null && (!_entityManager.HasPendingCleanup || !IsCurrentWorld))
                {
                    try
                    {
                        ApplyInitialMapEffects(ref _nextMapEffectToRestore);
                        _initialMapEffects = null;
                    }
                    catch (Exception ex)
                    {
                        _host.LogError("恢复模拟场地效果失败，请再次停止模拟重试：" + ex);
                    }
                }
                if (_phaseWeatherPendingCleanup)
                {
                    try
                    {
                        if (IsCurrentWorld)
                            _host.EnvironmentService.SetWeather(InitialPhase.Weather);
                        _phaseWeatherPendingCleanup = false;
                    }
                    catch (Exception ex)
                    {
                        _host.LogError("恢复模拟天气失败，请再次停止模拟重试：" + ex);
                    }
                }
                if (clearWaymarks && _waymarksPendingCleanup)
                {
                    try
                    {
                        if (IsCurrentWorld)
                            GameMarkers.ClearWaymarks();
                        _waymarksPendingCleanup = false;
                    }
                    catch (Exception ex)
                    {
                        _host.LogError("清理模拟场地标点失败，已保留清理责任，请再次停止模拟重试：" + ex);
                    }
                }
                try
                {
                    _host.EnvironmentService.RestoreScreenFade(this, 30);
                }
                catch (Exception ex)
                {
                    _host.LogError("恢复模拟黑屏失败，请再次停止模拟重试：" + ex);
                }
            }
        }

        public void Dispose() => Dispose(SimSessionResult.Stopped);

        /// <summary>结束并释放会话，记录调用方传入的停止原因。</summary>
        internal void Dispose(SimSessionResult reason) => Stop(reason, dispose: true);
    }
}
