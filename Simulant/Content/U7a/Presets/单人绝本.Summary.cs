using Simulant.Core;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Content.U7a.Presets
{
    internal sealed partial class SoloEncounterLogic
    {
        private double _startAt, _clearAt;
        private bool _summaryPublished;
        private int _wipes;
        private readonly List<(SoloStage Stage, int Mistakes)> _stageMistakes = new List<(SoloStage, int)>();
        private readonly Dictionary<SoloStage, int> _additionalMistakes = new Dictionary<SoloStage, int>();

        private void ResetSummary()
        {
            _runStarted = _summaryPublished = false;
            _wipes = 0;
            _stageMistakes.Clear();
            _additionalMistakes.Clear();
        }

        private void RecordStageMistakes(SoloStage stage)
        {
            var logic = _activeRun.Logic;
            var mistakes = logic is CrystallizeTimeLogic crystal ? crystal.Mistakes : ((U7aExerciseLogic)logic).Mistakes;
            _stageMistakes.Add((stage, mistakes));
        }

        private void PublishSummary()
        {
            if (_summaryPublished)
                return;
            _summaryPublished = true;
            RecordStageMistakes(SoloStage.P5);
            var partial = _options.Start == SoloStage.P1 ? "" : $"（非完整，从{StageName(_options.Start)}起跑）";
            var stageMistakes = _stageMistakes.Select(stage =>
            {
                _additionalMistakes.TryGetValue(stage.Stage, out var additional);
                return $"{StageName(stage.Stage)}失误 {stage.Mistakes + additional} 次";
            });
            var wipes = _options.ContinueAfterWipe ? $"，团灭 {_wipes} 次" : "";
            var message = FormattableString.Invariant(
                $"[单人绝本] 过本{partial}，用时 {_clearAt - _startAt:F3} 秒，尝试 {Session.AttemptNumber} 次{wipes}。{string.Join("，", stageMistakes)}。");
            _host.LogSim(message);
            GameChat.SendEcho(message);
        }
    }
}
