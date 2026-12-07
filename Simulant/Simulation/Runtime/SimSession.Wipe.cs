using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.Event;
using Simulant.Game.FFCS.Client.Graphics.Environment;
using Simulant.Game.FFCS.Client.Network;
using System;
using System.Diagnostics;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimSession
    {
        private uint _wipeListener, _wipeTimeLeft;
        private bool _wipeWeatherRestored, _wipeReady, _wipeRecommenced;

        internal bool IsReplayingWipe => _wipeListener != 0;

        private void BeginReplayWipe()
        {
            if (!_preset.RestartOnWipe || !_roundStarted || _directorId == 0 || !IsCurrentWorld)
                return;

            var listener = _host.EntityProvider.GetMyself();
            if (listener == null)
                return;

            _wipeListener = listener.Id;
            _wipeWeatherRestored = _wipeReady = _wipeRecommenced = false;
            _wipeStartedAt = Stopwatch.GetTimestamp();
            var anchor = _scheduler.ElapsedSeconds;
            var secondsLeft = EventFramework.Instance.ContentDirector.ContentTimeLeft.Get();
            _wipeTimeLeft = secondsLeft > 0 && secondsLeft <= 7200
                ? (uint)secondsLeft
                : (uint)Math.Max(0, 7200 - anchor);

            // 国服 7.59 R2 第三把的重置。雾中团灭时沿用第二把提前散雾的分支。
            if (InitialPhase.Weather == 2 && EnvManager.Instance.ActiveWeather.Get() == 4)
                At(1.888, () => RestoreWipeWeather(3), "团灭后散雾");
            At(3.079, () =>
            {
                _connection.RunInFrame(() =>
                {
                    SendWipeDirector((DirectorCommand)0x80000028, 4);
                    SendWipeDirector((DirectorCommand)0x80000029);
                    SendWipeDirector(DirectorCommand.ClearBattleTalk);
                });
            }, "团灭重置演出");
            At(3.202, () =>
            {
                Cleanup();
                if (InitialPhase.Weather == 2)
                    SendWipeDirector((DirectorCommand)0x8000001E, 788);
                SendWipeDirector(DirectorCommand.Reset, _wipeTimeLeft);
            }, "团灭恢复场地");
            At(3.248, ReplayWipeReady, "团灭恢复天气并就绪");
            At(10.243, ReplayWipeRecommence, "团灭后重新开放");

            _connection.RunInFrame(() =>
            {
                SendWipeDirector(DirectorCommand.FadeOut);
                SendWipeControl(ActorControlCategory.CancelPreparedCutscene, 0, 0, 0);
            });

            void At(double delay, Action action, string name)
                => _scheduler.Schedule(anchor + delay, action, name, finishOnMechanicFailure: true,
                    scope: _scheduler.RootScope);
        }

        private void StopReplayWipe()
        {
            try
            {
                Interrupt(cancelCasts: true);
                Cleanup();
            }
            finally
            {
                ReplayWipeReady();
                ReplayWipeRecommence();
                _wipeListener = 0;
                if (IsCurrentWorld)
                    _host.PlayerActions.ResetCooldowns();
            }
        }

        private void ReplayWipeReady()
        {
            if (_wipeReady)
                return;

            RestoreWipeWeather(0);
            SendWipeDirector(DirectorCommand.Ready);
            _wipeReady = true;
        }

        private void ReplayWipeRecommence()
        {
            if (_wipeRecommenced)
                return;

            SendWipeDirector(DirectorCommand.Recommence, _wipeTimeLeft);
            _wipeRecommenced = true;
        }

        private void RestoreWipeWeather(float transition)
        {
            if (_wipeWeatherRestored || !IsCurrentWorld)
                return;

            _connection.RunInFrame(() =>
            {
                if (IsCurrentWorld)
                    _host.EnvironmentService.SetWeather(InitialPhase.Weather, transition);
            });
            _wipeWeatherRestored = true;
        }

        private void SendWipeDirector(DirectorCommand command, uint value = 0)
        {
            if (!IsCurrentWorld)
                return;

            SendWipeControl(ActorControlCategory.DirectorUpdate, _directorId, (uint)command, value);
            WriteDirectorLog(command, value);
        }

        private void SendWipeControl(ActorControlCategory category, uint a1, uint a2, uint a3)
            => _connection.RunInFrame(() =>
            {
                if (IsCurrentWorld)
                    PacketDispatcher.HandleActorControl(_wipeListener, category, a1, a2, a3, 0, 0, 0, 0, 0,
                        SimCombatLog.NoTarget, 0);
            });
    }
}
