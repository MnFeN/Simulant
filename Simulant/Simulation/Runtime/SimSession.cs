using Simulant.ACT;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace Simulant.Simulation.Runtime
{
    public sealed class SimSession : IDisposable
    {
        private readonly PluginHost _host;
        private SimPresetBase _run;
        private readonly SimEntityManager _entityManager;
        private readonly SimPresetBase _preset;
        private readonly object _lifecycleLock = new object();
        private SimScheduler _scheduler;
        private int _failureRetained;
        private volatile bool _waymarksPendingCleanup;
        private volatile IReadOnlyList<ushort?> _initialMapEffects;
        private int _nextMapEffectToRestore;
        private int _environmentWorld;
        private volatile bool _disposed;
        private bool _roundStarted;
        private int _stopping;
        private long _wipeStartedAt;

        public int RandomSeed { get; }
        public bool IsRunning => _scheduler?.IsRunning == true;
        internal bool HasPendingCleanup => _entityManager.HasPendingCleanup || _waymarksPendingCleanup ||
            _initialMapEffects != null || Volatile.Read(ref _failureRetained) != 0;
        internal long RestartNotBefore => _wipeStartedAt == 0 ? 0 : _wipeStartedAt + Stopwatch.Frequency / 2;

        internal static int DelayMillisecondsUntil(long timestamp)
            => (int)Math.Ceiling(Math.Max(0, timestamp - Stopwatch.GetTimestamp()) * 1000d / Stopwatch.Frequency);

        internal SimSession(PluginHost host, SimPresetBase preset, int? randomSeed = null)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _preset = preset ?? throw new ArgumentNullException(nameof(preset));

            _entityManager = new SimEntityManager(_host.EntitySpawner,
                ex => _host.LogError("清理模拟实体失败：" + ex))
            {
                CombatLog = new SimCombatLog(() => _host.Configuration.GenerateActLogs, XivNetworkLog.WriteLine, _host.LogWarning),
                EnemyList = new SimEnemyList(_host)
            };

            RandomSeed = randomSeed ?? (BitConverter.ToInt32(Guid.NewGuid().ToByteArray(), 0) & int.MaxValue);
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
                StopCore();

                if (_disposed)
                    throw new ObjectDisposedException(nameof(SimSession));

                if (HasPendingCleanup)
                    throw new InvalidOperationException("上次模拟的实体或场地尚未完全清理，请先停止并重试清理。");

                _environmentWorld = world;
                WaitUntil(RestartNotBefore);
                _wipeStartedAt = 0;

                _scheduler = new SimScheduler(HandleFailure, () => Interrupt(cancelCasts: false));

                try
                {
                    _run = _preset.CreateRun(_host);
                    // 只在开场派生随机源，接线顺序和绕路重抽不影响后续机制点名。
                    _run.Random = new Random(RandomSeed);
                    _run.MovementRandom = new Random(_run.Random.Next());
                    _entityManager.BehaviorRandom = new Random(_run.MovementRandom.Next());
                    _entityManager.Scheduler = _scheduler;
                    _run.Scheduler = _scheduler;
                    // 行为来自插件全局配置；每次模拟取独立快照，不受窗口编辑或预设切换影响。
                    _entityManager.PlayerBehavior = _host.Configuration.SimulatedParty.Copy();
                    _entityManager.SelfJudgementAdvance = _host.Configuration.SimLatency;
                    _entityManager.DirectorId = _host.ZoneService?.ContentDirectorId ?? 0;
                    _run.Prepare(_entityManager);

                    _initialMapEffects = _preset.InitialMapEffects;
                    _nextMapEffectToRestore = 0;
                    var slot = 0;
                    if (!ApplyInitialMapEffects(ref slot))
                        throw new OperationCanceledException("模拟所属区域已变更。");

                    var waymarks = _preset.Waymarks;
                    if (waymarks != null)
                    {
                        // 写入中途失败也要清理标点。
                        _waymarksPendingCleanup = true;
                        GameMarkers.PlaceWaymarks(waymarks);
                        _entityManager.CombatLog.Waymarks(waymarks);
                    }

                    _host.PlayerActions.BeginSimulation(_entityManager, checked((byte)_preset.Level));
                    _host.PlayerActions.ResetCooldowns();
                    _roundStarted = true;
                    _scheduler.Start(_run.Start);
                }
                catch
                {
                    _roundStarted = false;
                    StopCore();
                    throw;
                }
            }
        }

        private void HandleFailure(Exception error, string node)
        {
            Interlocked.Exchange(ref _failureRetained, 1);
            var alreadyReported = error is SimMechanicFailedException failure && failure.AlreadyReported;
            var reason = error is SimMechanicFailedException ? error.Message :
                $"节点「{node ?? "未命名"}」执行失败：{error.Message}";

            try
            {
                if (error is SimMechanicFailedException)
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

        private void Interrupt(bool cancelCasts)
        {
            try
            {
                _entityManager.Interrupt(cancelCasts);
            }
            catch (Exception interruptError)
            {
                _host.LogError("中断模拟行为失败，已保留清理责任：" + interruptError);
            }
        }

        public void Stop()
        {
            // 外部停止可能持有生命周期锁并等待当前节点；节点不能再反向等待该锁。
            if (_scheduler?.IsSchedulerThread == true)
            {
                StopCore();
                return;
            }

            lock (_lifecycleLock)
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
                _host.PlayerActions.EndSimulation(_entityManager);
            }
            finally
            {
                try
                {
                    ClearPartyMarks();
                    if (_roundStarted)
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

        /// <summary>调度停止后按客户端当前头标立即清除，队员回收前逐条记录实际被清标的人。</summary>
        private void ClearPartyMarks()
        {
            var party = _entityManager.Party;
            if (party.Count == 0 || _environmentWorld != _host.WorldGeneration)
                return;

            // 外部标记和换标都可能改变目标，不能按预设曾经安排的头标清理。
            var targets = GameMarkers.ReadTargetMarkers();
            var source = _host.EntityProvider.GetMyself();
            for (var i = 0; i < targets.Length; i++)
            {
                var target = party.Find(actor => actor.Id == targets[i]);
                if (target == null)
                    continue;

                GameMarkers.ClearMarker((MarkerType)i, source?.Id ?? MarkingController.NoTarget);
                _entityManager.CombatLog.Mark(false, i, source, target.Id, target.Entity);
            }
        }

        private void StopRound()
        {
            Interrupt(cancelCasts: true);
            _wipeStartedAt = Stopwatch.GetTimestamp();
            _entityManager.LogDirector(DirectorCommand.FadeOut);

            WaitUntil(_wipeStartedAt, 100);
            _entityManager.LogDirector(DirectorCommand.ClearBattleTalk);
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
            _entityManager.LogDirector(DirectorCommand.Reset);
            WaitUntil(_wipeStartedAt, 300);
            _entityManager.LogDirector(DirectorCommand.Ready);
            WaitUntil(_wipeStartedAt, 400);
            _entityManager.LogDirector(DirectorCommand.Recommence);
            _host.PlayerActions.ResetCooldowns();

            cleanupError?.Throw();
        }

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
                if (_environmentWorld != _host.WorldGeneration)
                    return false;
                if (effects[slot] is ushort mask && !_host.EnvironmentService.PlayMapEffectDirect((uint)slot, mask, logFailure: false))
                    throw new InvalidOperationException($"无法应用场地效果（槽位 0x{slot:X2}，动画 0x{mask:X}）。");
            }
            return _environmentWorld == _host.WorldGeneration;
        }

        private void Cleanup()
        {
            Interlocked.Exchange(ref _failureRetained, 0);

            try
            {
                var run = Interlocked.Exchange(ref _run, null);
                if (run != null)
                {
                    try
                    {
                        run.Stop();
                    }
                    finally
                    {
                        _entityManager.Clear();
                    }
                    _host.LogSim("模拟已停止。");
                }
                else if (_entityManager.HasPendingCleanup)
                    _entityManager.Clear();
            }
            finally
            {
                // 机制回收也可能播放场地效果，等它完成后再恢复初始状态。
                if (_initialMapEffects != null && (!_entityManager.HasPendingCleanup || _environmentWorld != _host.WorldGeneration))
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
                if (_waymarksPendingCleanup)
                {
                    try
                    {
                        if (_environmentWorld == _host.WorldGeneration)
                            GameMarkers.ClearWaymarks();
                        _waymarksPendingCleanup = false;
                    }
                    catch (Exception ex)
                    {
                        _host.LogError("清理模拟场地标点失败，已保留清理责任，请再次停止模拟重试：" + ex);
                    }
                }
            }
        }

        public void Dispose()
        {
            if (_scheduler?.IsSchedulerThread == true)
            {
                _disposed = true;
                StopCore();
                return;
            }

            lock (_lifecycleLock)
            {
                _disposed = true;
                StopCore();
            }
        }
    }
}
