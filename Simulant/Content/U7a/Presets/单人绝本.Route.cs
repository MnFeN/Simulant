using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Globalization;
using System.Linq;

namespace Simulant.Content.U7a.Presets
{
    // 数值是各阶段独立的随机编号。
    internal enum SoloStage
    {
        P1 = 1, P2 = 2, P25 = 25, P3 = 3, P4 = 41, Crystallize = 4, P5 = 5
    }

    internal sealed partial class SoloEncounterLogic
    {
        private sealed class StageRun
        {
            internal readonly SoloStage Stage;
            internal readonly SimScheduleScope Scope;
            internal SimLogicBase Logic;
            internal SimActor IntroSpeaker;
            internal bool IntroSpeakerQueued;
            internal Action OpenBoss;
            internal Action<double> Engage;
            internal double ReadyAt;

            internal bool IsReadyBy(double deadline) => Engage != null && ReadyAt <= deadline;

            internal StageRun(SoloStage stage, SimScheduleScope scope)
            {
                Stage = stage;
                Scope = scope;
            }
        }

        private StageRun _activeRun, _nextRun, _prewarmedP3;
        private CrystallizeTimeLogic _crystal;

        /// <summary>同一阶段编号统一解析初始、重试与转场的环境。</summary>
        internal static PhaseData EnvironmentFor(SoloStage stage)
        {
            switch (stage)
            {
                case SoloStage.P1: return U7a.P1;
                case SoloStage.P2: return U7a.P2;
                case SoloStage.P25: return U7a.P25;
                case SoloStage.P3: return U7a.P3;
                case SoloStage.P4: return U7a.P4Opening;
                case SoloStage.Crystallize: return U7a.P4;
                case SoloStage.P5: return U7a.P5;
                default: throw new ArgumentOutOfRangeException(nameof(stage));
            }
        }

        internal static string StageName(SoloStage stage)
        {
            switch (stage)
            {
                case SoloStage.P25: return "P2.5";
                case SoloStage.P4: return "P4 前半";
                case SoloStage.Crystallize: return "时间结晶";
                default: return stage.ToString();
            }
        }

        private static SimPresetBase StagePreset(SoloStage stage)
        {
            switch (stage)
            {
                case SoloStage.P1: return new P1完整();
                case SoloStage.P2: return new P2完整();
                case SoloStage.P25: return new P25绝对零度();
                case SoloStage.P3: return new P3完整();
                case SoloStage.P4: return new P4前半();
                case SoloStage.Crystallize: return new P42时间结晶();
                case SoloStage.P5: return new P5完整();
                default: throw new ArgumentOutOfRangeException(nameof(stage));
            }
        }

        private void StartRoute(SoloStage start)
        {
            var run = QueueStage(start, Scheduler.ElapsedSeconds, prepareOnly: false);
            ActivateStage(run);
        }

        private void ActivateStage(StageRun run)
        {
            _activeRun = run;
            _activeStage = run.Scope;
        }

        private StageRun QueueStage(SoloStage stage, double at, bool prepareOnly, P4场景 scene = null)
        {
            var run = new StageRun(stage, CreateAttemptScope());
            Scheduler.Schedule(at, () =>
            {
                if (Session.Result.HasValue)
                    return;
                var preset = StagePreset(stage);
                var logic = run.Logic = (SimLogicBase)Activator.CreateInstance(preset.SimLogicType, _host, preset);
                logic.IsStage = true;
                logic.Session = Session;
                logic.Scheduler = Scheduler;
                logic.EntityManager = EntityManager;
                logic.StageWeatherWrite = WriteReplayWeather;
                logic.Random = StageRandom(Session.RandomSeed, (int)stage);
                logic.StageSignal = signal => HandleStageSignal(run.Scope, (int)stage, signal);

                var role = _playerRole.ToString();
                if (logic is CrystallizeTimeLogic crystal)
                {
                    _crystal = crystal;
                    role = ((int)_playerRole).ToString(CultureInfo.InvariantCulture);
                    crystal.BorrowedScene = scene;
                    if (scene != null)
                        crystal.StageSceneReady = engage => SceneReady(run, null, engage);
                }
                if (logic is AbsoluteZeroLogic ice)
                    ice.JunctionSpeaker = run.IntroSpeaker;
                if (logic is U7aExerciseLogic exercise)
                {
                    if (prepareOnly)
                        exercise.StageSceneReady = (openBoss, engage) => SceneReady(run, openBoss, engage);
                    if (stage != SoloStage.P4 && stage != SoloStage.P5)
                        exercise.StagePrewarmNext = advanceAt => PrewarmNextStage(stage, advanceAt);
                    if (stage == SoloStage.P4)
                    {
                        exercise.StagePrepareCrystallize = (actors, origin) => PrepareCrystallize(run, actors, origin);
                        exercise.StageHandOffCrystallize = (actors, origin) => HandOffCrystallize(run, actors, origin);
                    }
                }
                if (!prepareOnly && _options.CountdownSeconds != 0)
                    logic.StageOpeningCountdown = engage => StartCountdown(run.Scope, engage);
                if (prepareOnly && logic is PandoraLogic pandora)
                    pandora.OnTargetable = LogPandoraTargetable;
                preset.Options.Single(option => option.PropertyName == nameof(U7aExerciseLogic.PlayerSlot)).RestoreValue(role);
                logic.LoadOptionsFrom(SoloStrategyOptions.StageOptions(stage, preset, _options.Strategies));
                logic.Start();
            }, $"准备{StageName(stage)}", finishOnMechanicFailure: false, scope: run.Scope);
            return run;
        }

        private static Random StageRandom(int seed, int phase) => new Random(unchecked(seed * 397 ^ phase));

        private void PrewarmNextStage(SoloStage from, double advanceAt)
        {
            if (from == SoloStage.P25 && _prewarmedP3 != null)
            {
                _nextRun = _prewarmedP3;
                _prewarmedP3 = null;
                return;
            }

            var junction = GetJunction(from);
            // P2.5 直接起跑时，巫女也应在融合演出前完成预置。
            var prepareAt = from == SoloStage.P25 ? Scheduler.ElapsedSeconds : advanceAt + junction.Timing.PrepareAt;
            _nextRun = QueueStage(junction.Next, Math.Max(0, prepareAt), prepareOnly: true);
            if (from == SoloStage.P2)
            {
                // 巫女和台词演员在绝对零度起读前同批预置。
                var prewarmAt = Math.Max(0, advanceAt - IceSpeakerSpawnLead);
                _prewarmedP3 = QueueStage(SoloStage.P3, prewarmAt, prepareOnly: true);
                PrepareIceSpeaker(_nextRun, prewarmAt);
            }
        }

        private const double CrystallizePrepareLead = 4;
        private const double CrystallizeReadyTimeout = 5;
        private double? _crystallizeOrigin;

        private void PrepareCrystallize(StageRun previous, P4场景 scene, double origin)
        {
            if (_activeRun != previous)
                return;
            _nextRun = QueueStage(SoloStage.Crystallize, Math.Max(0, origin - CrystallizePrepareLead), prepareOnly: true, scene: scene);
        }

        private void HandOffCrystallize(StageRun previous, P4场景 scene, double origin)
        {
            if (Session.Result.HasValue)
                return;
            CheckPlayerDeath();
            if (_activeRun != previous || previous.Scope.IsCancelled)
                return;

            var next = _nextRun ?? QueueStage(SoloStage.Crystallize, Scheduler.ElapsedSeconds, prepareOnly: true, scene: scene);
            EntityManager.HandOffStage(previous.Scope, next.Scope, previous.Logic.ExitStage, scene.Actors, scene.Shiva);
            RecordStageMistakes(SoloStage.P4);
            _nextRun = null;
            ActivateStage(next);
            _crystallizeOrigin = origin;
            Scheduler.Schedule(origin + CrystallizeReadyTimeout, () =>
            {
                if (_crystallizeOrigin.HasValue)
                    throw new TimeoutException("等待时间结晶的辅助就绪超时。");
            }, "检查时间结晶预备期限", finishOnMechanicFailure: false, scope: next.Scope);
            TryStartBorrowedCrystal(next);
        }

        private void TryStartBorrowedCrystal(StageRun run)
        {
            if (!_crystallizeOrigin.HasValue || !run.IsReadyBy(_crystallizeOrigin.Value + CrystallizeReadyTimeout))
                return;
            var target = _crystallizeOrigin.Value;
            _crystallizeOrigin = null;
            var startAt = Math.Max(target, run.ReadyAt);
            var crystal = (CrystallizeTimeLogic)run.Logic;
            Scheduler.Schedule(Math.Max(Scheduler.ElapsedSeconds, startAt - CrystallizeTimeLogic.ReplayWeatherLead),
                crystal.ApplyReplayOpening, "时间结晶前天气与地板", finishOnMechanicFailure: false, scope: run.Scope);
            Scheduler.Schedule(startAt, () =>
            {
                if (Session.Result.HasValue)
                    return;
                var actual = Math.Max(target, Scheduler.ElapsedSeconds);
                LogTiming("时间结晶机制原点", target, run.ReadyAt, actual);
                run.Engage(actual);
            }, "开始时间结晶双读条", finishOnMechanicFailure: false, scope: run.Scope);
        }
    }
}
