using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Simulant.UI
{
    public partial class PresetControl
    {
        private bool IsCurrentStart(SimPresetBase preset, int world, GameConnection connection, int version)
            => !IsDisposed && !Disposing && ReferenceEquals(_preset, preset) &&
                world == _host.WorldGeneration && ReferenceEquals(connection, GameInterop.Connection) &&
                version == Volatile.Read(ref _stopVersion);

        private void StartSession(SimPresetBase preset, int? seed, object snapshot, int attemptNumber,
            int world, GameConnection connection, int version)
        {
            if (preset.RestartOnWipe)
                seed = SimSession.CreateRandomSeed(_lastAttempt?.Seed);

            var session = preset.CreateSimSession(_host, seed, snapshot, attemptNumber);
            if (preset.RestartOnWipe)
            {
                _wipeRestart.Track(session);
                session.FailureTerminated = (attempt, drained) =>
                {
                    if (!IsDisposed && !Disposing && IsHandleCreated)
                        BeginInvoke((Action)(() => _ = RestartAfterFailure(preset, attempt, drained, world, connection, version)));
                };
            }

            _session = session;
            session.Start();
            _lastAttempt = (world, session.RandomSeed);
            _host.LogSim(FormattableString.Invariant($"本场模拟种子：{session.RandomSeed}"));
        }

        private async Task RestartAfterFailure(SimPresetBase preset, SimSession attempt, bool drained,
            int world, GameConnection connection, int version)
        {
            try
            {
                Task<bool> ready;
                lock (_sessionGate)
                {
                    if (!ReferenceEquals(_session, attempt) || !IsCurrentStart(preset, world, connection, version))
                        return;

                    if (attempt.Result == SimSessionResult.Error)
                    {
                        StopSessionCore(SimSessionResult.Error);
                        return;
                    }

                    if (!_wipeRestart.TryClaim(attempt, drained))
                        return;

                    StopSessionCore(SimSessionResult.Wipe);
                    if (_session != null)
                        return;

                    ready = PrepareNextStart(attempt.InitialPhase, retry: true, version: version);
                }
                if (!await ready)
                    return;

                lock (_sessionGate)
                    if (_session == null && _wipeRestart.IsCurrent(attempt) && !attempt.HasPendingCleanup &&
                        IsCurrentStart(preset, world, connection, version) && GetStartBlockReason() == null)
                        StartSession(preset, null, attempt.OptionsSnapshot, attempt.AttemptNumber + 1,
                            world, connection, version);
            }
            catch (Exception error)
            {
                lock (_sessionGate)
                    if (IsCurrentStart(preset, world, connection, version) && _session?.Result == SimSessionResult.Error)
                        StopSessionCore(SimSessionResult.Error);
                _host.LogError("自动重开失败：" + error);
            }
            finally
            {
                RefreshSessionButtons();
            }
        }

        private void RefreshSessionButtons()
        {
            if (IsDisposed || Disposing)
                return;

            if (!InvokeRequired)
                UpdateButtons();
            else if (IsHandleCreated)
                BeginInvoke((Action)UpdateButtons);
        }
    }
}
