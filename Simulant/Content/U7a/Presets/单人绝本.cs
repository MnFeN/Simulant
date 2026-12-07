using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Simulant.Content.U7a.Presets
{
    [PhaseSelectionOrder(9)]
    internal sealed class 单人绝本 : SimPresetBase
    {
        private const SoloStage DefaultStart = SoloStage.P1;
        private static SoloStage _nextStart = DefaultStart;
        private readonly SimOption<ExerciseRole> _playerRole = U7aExerciseOptions.Player("自身职责");

        private readonly SimOption<int> _countdownSeconds = new ComboBoxOption<int>(
            nameof(SoloOptions.CountdownSeconds), "开打倒计时", 10,
            new Map<int> { [0] = "关", [5] = "5 秒", [10] = "10 秒", [15] = "15 秒" });
        private readonly SimOption<bool> _continueAfterWipe = new ComboBoxOption<bool>(
            nameof(SoloOptions.ContinueAfterWipe), "团灭后", false,
            new Map<bool> { [false] = "灭了重来", [true] = "灭了继续推进" });
        private readonly SimOption<bool> _generateActLogs = new CheckBoxOption(
            nameof(SoloOptions.GenerateActLogs), "生成 ACT 日志", true, "向 ACT 时间轴、触发器和统计输出本场模拟事件。");

        public override int TerritoryId => 1238;
        public override string Name => "单人绝本";
        public override string Author => "阿洛 / Akitokunnn";
        public override DateTime LastUpdated => new DateTime(2026, 12, 6);
        public override PhaseData Phase => U7a.P1;
        public override int Level => 100;
        public override Type SimLogicType => typeof(SoloEncounterLogic);
        public override WaymarkLayout Waymarks => U7a.Waymarks;
        public override bool RestartOnWipe => true;
        public override string Description => "与同一支小队从 P1 开始连续挑战绝伊甸，每次尝试重新随机。";
        private readonly SimOptionBase[] _strategyOptions = SoloStrategyOptions.EditorOptions().ToArray();

        public override List<SimOptionBase> Options { get; }

        public 单人绝本()
        {
            Options = new List<SimOptionBase> { _playerRole, _countdownSeconds, _continueAfterWipe, _generateActLogs };
            Options.AddRange(_strategyOptions);
        }

        internal override object CaptureOptions(PluginHost host)
        {
            var strategies = _strategyOptions.Where(option => option.PropertyName != null)
                .Select(option => (Name: option.PropertyName, Value: option.SerializeValue()))
                .Where(option => option.Value != null)
                .ToDictionary(option => option.Name, option => option.Value);
            return new SoloOptions(_playerRole.GetValue(), _nextStart, _countdownSeconds.GetValue(), _continueAfterWipe.GetValue(),
                new ReadOnlyDictionary<string, string>(strategies), _generateActLogs.GetValue());
        }
        internal override bool GenerateActLogs(PluginHost host, object snapshot) => ((SoloOptions)snapshot).GenerateActLogs;
        internal override PhaseData GetInitialPhase(object snapshot) => SoloEncounterLogic.EnvironmentFor(((SoloOptions)snapshot).Start);
        internal override IReadOnlyList<ushort?> GetInitialMapEffects(object snapshot) => GetInitialPhase(snapshot).MapEffectFlags;

        /// <summary>设置下一次手动开始的起跑阶段。</summary>
        internal static string SelectStart(string stage)
        {
            switch (stage.ToLowerInvariant())
            {
                case "default":
                    _nextStart = DefaultStart;
                    break;
                case "p1":
                    _nextStart = SoloStage.P1;
                    break;
                case "p2":
                    _nextStart = SoloStage.P2;
                    break;
                case "p2.5":
                case "p25":
                    _nextStart = SoloStage.P25;
                    break;
                case "p3":
                    _nextStart = SoloStage.P3;
                    break;
                case "p4":
                case "p4-1":
                case "p41":
                case "p4前半":
                    _nextStart = SoloStage.P4;
                    break;
                case "p42":
                case "p4-2":
                case "时间结晶":
                    _nextStart = SoloStage.Crystallize;
                    break;
                case "p5":
                    _nextStart = SoloStage.P5;
                    break;
                default:
                    return "[单人绝本] 起跑阶段可选 p1、p2、p2.5、p3、p4-1、p4-2、p5 或 default。";
            }

            return $"[单人绝本] 下次开始从{SoloEncounterLogic.StageName(_nextStart)}起跑。";
        }
    }

    internal sealed class SoloOptions
    {
        internal ExerciseRole Role { get; }
        internal SoloStage Start { get; }

        internal int CountdownSeconds { get; }
        internal bool ContinueAfterWipe { get; }
        internal bool GenerateActLogs { get; }
        internal IReadOnlyDictionary<string, string> Strategies { get; }

        internal SoloOptions(ExerciseRole role, SoloStage start, int countdownSeconds, bool continueAfterWipe,
            IReadOnlyDictionary<string, string> strategies, bool generateActLogs)
        {
            Role = role;
            Start = start;
            CountdownSeconds = countdownSeconds;
            ContinueAfterWipe = continueAfterWipe;
            GenerateActLogs = generateActLogs;
            Strategies = strategies;
        }
    }

    internal sealed partial class SoloEncounterLogic : SimLogicBase
    {
        private SoloOptions _options;
        private ExerciseRole _playerRole => _options.Role;
        private SimScheduleScope _activeStage;
        private bool _runStarted;

        public SoloEncounterLogic(PluginHost host, SimPresetBase preset) : base(host, preset)
        {
        }

        protected override void LoadOptions()
        {
            _options = (SoloOptions)Session.OptionsSnapshot;
            if (_options.ContinueAfterWipe)
                EntityManager.ContinuedMechanicFailure = RecordWipe;
        }

        protected override void BuildTimeline(SimTimeline timeline)
        {
            ResetSummary();
            _actLog = new SoloEncounterActLog(EntityManager.CombatLog);
            EntityManager.CombatLog.TrackEncounterCombatants = true;
            _activeRun = _nextRun = _prewarmedP3 = null;
            _activeStage = _transitionScope = null;
            _junction = null;
            _crystallizeOrigin = null;
            _crystal = null;
            _replayShiva = null;
            timeline.At(0, () => BeginEnvironmentWrite(Session.InitialPhase, Scheduler.RootScope, 10,
                () => GeneratePartyMembers((int)_playerRole, () => StartRoute(_options.Start))), "准备单人绝本环境和小队");
        }

        internal override void OnTerminalFailure() => _actLog?.End(Session.IsCurrentWorld);

        private SimScheduleScope CreateAttemptScope()
        {
            var scheduler = Scheduler;
            return scheduler.CreateScope(() => Session.IsCurrentAttempt(scheduler));
        }

        private bool HandleStageSignal(SimScheduleScope scope, int phase, SimStageSignal signal)
        {
            if (signal == SimStageSignal.CombatEnded)
            {
                if (Session.Result.HasValue)
                    return false;

                CheckPlayerDeath();
                if (scope.IsCancelled || scope != _activeStage)
                    return false;

                if ((SoloStage)phase == SoloStage.P5)
                {
                    if (!Session.TrySetResult(SimSessionResult.Cleared))
                        return false;
                    _clearAt = Scheduler.ElapsedSeconds;
                    _actLog.End();
                }
                else
                    BeginTransition(scope, (SoloStage)phase);
                return true;
            }

            if (scope.IsCancelled || scope != _activeStage)
                return false;

            if (signal == SimStageSignal.EndingFinished)
            {
                if (Session.Result != SimSessionResult.Cleared)
                    return false;
                PublishSummary();
                return true;
            }

            if (Session.Result.HasValue)
                return false;
            if (!_runStarted)
            {
                _runStarted = true;
                _startAt = Scheduler.ElapsedSeconds;
                _actLog.Engage();
                ScheduleDeathCheck();
            }

            if (_transitionScope != null)
                FinishTransition();
            return true;
        }

        private void ScheduleDeathCheck()
            => Scheduler.ScheduleAfter(0.2, () =>
            {
                if (Session.Result.HasValue || !Session.IsCurrentAttempt(Scheduler))
                    return;
                CheckPlayerDeath();
                ScheduleDeathCheck();
            }, "检查玩家是否倒地", finishOnMechanicFailure: false, scope: Scheduler.RootScope);

        private void CheckPlayerDeath()
        {
            var player = Party[(int)_playerRole - 1];
            if (player.IsActive && player.Entity.HP == 0)
                EntityManager.FailMechanic(new SimMechanicFailedException("玩家倒地"));
            else if (_options.ContinueAfterWipe && Party.Any(member => member.IsActive && member.Entity.HP == 0))
                ReviveParty();
        }

        private void RecordWipe(SimMechanicFailedException failure, bool mistakeRecorded)
        {
            if (Session.Result.HasValue || !Session.IsCurrentAttempt(Scheduler))
                return;

            _wipes++;
            if (!mistakeRecorded)
            {
                var stage = _activeRun.Stage;
                _additionalMistakes.TryGetValue(stage, out var count);
                _additionalMistakes[stage] = count + 1;
            }
            _host.LogWarning($"[单人绝本] 第 {_wipes} 次团灭，继续推进。{failure.Message}");
            if (!failure.AlreadyReported)
                GameChat.SendEcho(failure.Message, playSound: true);
            ReviveParty();
        }

        private void ReviveParty()
        {
            var connection = GameInterop.Connection;
            connection.RunInFrame(() =>
            {
                if (!Session.IsCurrentAttempt(Scheduler))
                    return;
                foreach (var member in Party)
                    if (member.IsActive && member.Entity.HP == 0)
                        member.Revive(member.Entity.MaxHP);
            });
        }
    }
}
