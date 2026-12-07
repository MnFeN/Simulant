using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Simulant.Content.U7a.Presets
{
    internal sealed partial class SoloEncounterLogic
    {
        private sealed class JunctionRun
        {
            internal readonly Junction Spec;
            internal readonly SimScheduleScope Scope;
            internal readonly double Anchor;
            internal double ReadyDeadline => Anchor + Spec.Timing.EngagedAt + Spec.Timing.ReadyTimeout;
            internal readonly StageRun Next;
            internal double? TargetableAt, EnvironmentAt;
            internal bool OpeningScheduled, EngageScheduled, PresentationReady;
            internal Action WhenSceneReady, FinishPresentation;

            internal JunctionRun(Junction spec, SimScheduleScope scope, double anchor, StageRun next)
            {
                Spec = spec;
                Scope = scope;
                Anchor = anchor;
                Next = next;
                PresentationReady = !spec.WaitsForPresentation;
            }
        }

        private double _killAt, _pandoraReadyAt;
        private SimScheduleScope _transitionScope;
        private JunctionRun _junction;
        private SimActor _replayShiva;
        private readonly object _environmentWriteGate = new object();
        private bool _canWriteEnvironment;
        private CancellationTokenSource _environmentCancellation;
        private volatile Task<bool> _environmentTask;
        private volatile bool _restoreWeather, _restoreBgm;

        internal override bool HasPendingCleanup => EntityManager.HasStageMarkers || _restoreWeather || _restoreBgm || _pandoraPresentationListener != 0 ||
            _environmentTask?.IsCompleted == false;

        private void BeginTransition(SimScheduleScope previous, SoloStage from)
        {
            var spec = GetJunction(from);
            var anchor = _killAt = Scheduler.ElapsedSeconds;
            _transitionScope = CreateAttemptScope();
            var old = _activeRun.Logic;
            var actor = old is AbsoluteZeroLogic ice ? ice.JunctionSpeaker : (old as U7aExerciseLogic)?.JunctionActor;
            var retained = spec.RetainActors?.Invoke(actor) ?? new[] { actor };
            var keepTargetable = spec.PreserveTargetable ? retained[0] : null;
            RecordStageMistakes(from);
            EntityManager.RetireStage(previous, _transitionScope, old.ExitStage, retained, keepTargetable,
                from == SoloStage.P2 ? (ushort?)StatusId.过量光 : null);

            var next = _nextRun ?? QueueStage(spec.Next, Math.Max(anchor, anchor + spec.Timing.PrepareAt), prepareOnly: true);
            _nextRun = null;
            var run = _junction = new JunctionRun(spec, _transitionScope, anchor, next);
            At(run, 0, () => spec.Play(run, actor), $"交界演出：{StageName(from)}");
            Schedule(run, run.ReadyDeadline, () =>
            {
                if (!next.IsReadyBy(run.ReadyDeadline))
                    throw new TimeoutException($"等待{StageName(spec.Next)}场景就绪超时。");
            }, "检查下一阶段场景就绪期限");
            TryScheduleOpening(run);
        }

        private void SceneReady(StageRun stage, Action openBoss, Action<double> engage)
        {
            stage.ReadyAt = Scheduler.ElapsedSeconds;
            stage.OpenBoss = openBoss;
            stage.Engage = engage;
            if (_junction?.Next == stage)
            {
                if (stage.Stage == SoloStage.P3)
                    _junction.WhenSceneReady?.Invoke();
                TryScheduleOpening(_junction);
            }
            else if (_activeRun == stage && stage.Stage == SoloStage.Crystallize)
                TryStartBorrowedCrystal(stage);
        }

        private void TryScheduleOpening(JunctionRun run)
        {
            var next = run.Next;
            if (run.OpeningScheduled || !next.IsReadyBy(run.ReadyDeadline) ||
                (next.Stage == SoloStage.P3 && !run.PresentationReady))
                return;
            run.OpeningScheduled = true;

            var timing = run.Spec.Timing;
            var anchor = run.Anchor;
            LogTiming("场景就绪", anchor + timing.SceneReadyAt, next.ReadyAt, next.ReadyAt);
            if (timing.TargetableAfterEngaged)
            {
                run.WhenSceneReady?.Invoke();
                return;
            }

            Scheduler.Schedule(timing.TargetableTime(anchor, next.ReadyAt), () =>
            {
                if (Session.Result.HasValue)
                    return;
                next.OpenBoss();
                if (next.Stage == SoloStage.P25)
                {
                    WriteReplayBgm(U7a.P25.BGM);
                    run.EnvironmentAt = Scheduler.ElapsedSeconds;
                }
                var actual = Scheduler.ElapsedSeconds;
                run.TargetableAt = actual;
                LogTiming("Boss 可选中", anchor + timing.TargetableAt, next.ReadyAt, actual);
                TryEngage(run);
            }, "开放下一阶段 Boss", finishOnMechanicFailure: false, scope: next.Scope);
        }

        private void TryEngage(JunctionRun run)
        {
            var timing = run.Spec.Timing;
            var next = run.Next;
            if (run.EngageScheduled || !run.PresentationReady || !run.EnvironmentAt.HasValue ||
                !run.OpeningScheduled || (!timing.TargetableAfterEngaged && !run.TargetableAt.HasValue))
                return;

            run.EngageScheduled = true;
            var scheduled = timing.EngageTime(run.Anchor, next.ReadyAt, run.TargetableAt.GetValueOrDefault(), run.EnvironmentAt.Value);
            Scheduler.Schedule(scheduled, () =>
            {
                if (Session.Result.HasValue)
                    return;
                var actual = Scheduler.ElapsedSeconds;
                var origin = timing.MechanicOrigin(actual);
                LogTiming("Engaged", run.Anchor + timing.EngagedAt, next.ReadyAt, actual);
                if (!timing.TargetableAfterEngaged)
                    LogTiming("机制原点", run.Anchor + timing.OriginAt, next.ReadyAt, actual);
                ActivateStage(next);
                next.Engage(origin);
            }, $"放行{StageName(next.Stage)}开战", finishOnMechanicFailure: false, scope: next.Scope);
        }

        private SimScheduledAction At(JunctionRun run, double offset, Action action, string name)
            => Schedule(run, run.Anchor + offset, action, name);

        private SimScheduledAction After(JunctionRun run, double delay, Action action, string name)
            => Schedule(run, Scheduler.ElapsedSeconds + delay, action, name);

        private SimScheduledAction Schedule(JunctionRun run, double at, Action action, string name)
            => Scheduler.Schedule(at, () =>
            {
                if (!Session.Result.HasValue)
                    action();
            }, name, finishOnMechanicFailure: false, scope: run.Scope);

        private void BeginEnvironmentWrite(PhaseData phase, SimScheduleScope scope, double timeout, Action ready,
            bool weather = true, bool bgm = true, float transitionSeconds = 1)
        {
            _restoreWeather = _restoreBgm = true;
            var cancellation = _environmentCancellation = new CancellationTokenSource();
            var scheduler = Scheduler;
            lock (_environmentWriteGate)
                _canWriteEnvironment = true;

            var write = _environmentTask = _host.ZoneService.ApplyPhaseEnvironmentAsync(phase, _environmentWriteGate,
                () => _canWriteEnvironment && !Session.Result.HasValue && Session.IsCurrentAttempt(scheduler), cancellation.Token,
                weather, bgm, transitionSeconds);
            var deadline = scheduler.ScheduleAfter(timeout, () =>
            {
                if (write.Status != TaskStatus.RanToCompletion || !write.Result)
                    throw new TimeoutException($"等待{phase.Name}环境写入超时。");
            }, $"检查{phase.Name}环境写入期限", finishOnMechanicFailure: false, scope: scope);

            _ = write.ContinueWith(task =>
            {
                var error = task.Exception;
                scheduler.ScheduleAfter(0, () =>
                {
                    if (Session.Result.HasValue || !Session.IsCurrentAttempt(scheduler))
                        return;
                    if (task.Status != TaskStatus.RanToCompletion || !task.Result)
                        throw new InvalidOperationException($"未能应用{phase.Name}环境。", error);

                    deadline.Cancel();
                    CancelEnvironmentWrite();
                    ready();
                }, $"确认{phase.Name}环境写入结果", finishOnMechanicFailure: false, scope: scope);
            }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        }

        private void FinishTransition()
        {
            var run = _junction;
            run.Spec.OnEngaged?.Invoke(run);
            if (run.FinishPresentation != null)
                run.FinishPresentation();
            else if (run.Spec.EarliestReleaseAt is double offset && run.Anchor + offset > Scheduler.ElapsedSeconds)
                At(run, offset, () => ReleaseTransition(run), "回收转场演员");
            else
                ReleaseTransition(run);

            _transitionScope = null;
            _junction = null;
        }

        private void ReleaseTransition(JunctionRun run)
        {
            EntityManager.DeleteStageEntities(run.Scope);
            Scheduler.CancelScope(run.Scope);
        }

        private void LogPandoraTargetable()
        {
            var actual = Scheduler.ElapsedSeconds;
            var target = _killAt + J5.TargetableAt;
            LogTiming("潘多拉可选中", target, _pandoraReadyAt, actual);
            LogTiming("机制原点", target, _pandoraReadyAt, actual);
        }

        private void LogTiming(string step, double target, double ready, double actual)
            => _host.LogSim(FormattableString.Invariant(
                $"[单人绝本] {step}：目标 {target:F3} 秒，就绪 {ready:F3} 秒，实际 {actual:F3} 秒，偏差 {actual - target:+0.000;-0.000;0.000} 秒。"));

        protected override void OnStop()
        {
            _actLog?.End(Session.IsCurrentWorld);
            try
            {
                CancelEnvironmentWrite();
            }
            finally
            {
                try
                {
                    FinishPandoraPresentation();
                }
                finally
                {
                    try
                    {
                        _activeRun?.Logic?.ExitStage();
                    }
                    finally
                    {
                        try
                        {
                            EntityManager.ClearStageMarkers();
                        }
                        finally
                        {
                            RestoreEnvironment();
                        }
                    }
                }
            }
        }

        private void WriteReplayEnvironment(Action write)
        {
            var scheduler = Scheduler;
            if (!Session.IsCurrentAttempt(scheduler) || Session.Result.HasValue)
                return;

            GameInterop.Connection.RunInFrame(() =>
            {
                lock (_environmentWriteGate)
                {
                    if (Session.IsCurrentAttempt(scheduler) && !Session.Result.HasValue)
                        write();
                }
            });
        }

        private void WriteReplayWeather(byte weather, float transitionSeconds)
            => WriteReplayEnvironment(() =>
            {
                _restoreWeather = true;
                _host.EnvironmentService.SetWeather(weather, transitionSeconds);
            });

        private void WriteReplayBgm(ushort bgm)
            => WriteReplayEnvironment(() =>
            {
                _restoreBgm = true;
                // 起跑曲占用场景 0，后续换曲也要更新这一层。
                _host.EnvironmentService.SetBgm(bgm);
            });

        private void CancelEnvironmentWrite()
        {
            lock (_environmentWriteGate)
                _canWriteEnvironment = false;

            var cancellation = _environmentCancellation;
            _environmentCancellation = null;
            if (cancellation == null)
                return;
            if (_environmentTask?.IsCompleted == false)
            {
                cancellation.Cancel();
                _ = _environmentTask.ContinueWith(_ => cancellation.Dispose(), TaskScheduler.Default);
                return;
            }

            cancellation.Dispose();
            _environmentTask = null;
        }

        private void RestoreEnvironment()
        {
            try
            {
                if (_restoreWeather && Session.IsCurrentWorld && !Session.IsReplayingWipe)
                    _host.EnvironmentService.SetWeather(Session.InitialPhase.Weather);
                _restoreWeather = false;
            }
            finally
            {
                if (_restoreBgm && Session.IsCurrentWorld)
                    _host.EnvironmentService.SetBgm(Session.InitialPhase.BGM);
                _restoreBgm = false;
            }
        }
    }
}
