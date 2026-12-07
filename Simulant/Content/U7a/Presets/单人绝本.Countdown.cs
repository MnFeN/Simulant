using Simulant.Game;
using Simulant.Game.FFCS.Client.System.Framework;
using Simulant.Simulation.Timeline;
using System;

namespace Simulant.Content.U7a.Presets
{
    internal sealed partial class SoloEncounterLogic
    {
        private void StartCountdown(SimScheduleScope scope, Action engage)
        {
            var scheduler = Scheduler;
            var seconds = _options.CountdownSeconds;
            ShowCountdownText($"距离开战还有 {seconds} 秒");
            var start = scheduler.ElapsedSeconds;
            for (var remaining = seconds - 1; remaining > 0; remaining--)
            {
                var second = remaining;
                scheduler.Schedule(start + seconds - second,
                    () => ShowCountdownText($"距离开战还有 {second} 秒"),
                    "显示开打倒计时", finishOnMechanicFailure: false, scope: scope);
            }
            scheduler.Schedule(start + seconds, () =>
            {
                if (!Session.IsCurrentAttempt(scheduler) || Session.Result.HasValue)
                    return;
                ShowCountdownText("开战！");
                engage();
            }, "倒计时结束后开战", finishOnMechanicFailure: false, scope: scope);
        }

        private void ShowCountdownText(string text)
        {
            var scheduler = Scheduler;
            var connection = GameInterop.Connection;
            if (!Session.IsCurrentAttempt(scheduler))
                return;
            connection.RunInFrame(() =>
            {
                if (Session.IsCurrentAttempt(scheduler) && !Session.Result.HasValue)
                    Framework.Instance.UIModule.ShowWideText(text);
            });
        }
    }
}
