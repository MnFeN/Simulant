using Simulant.Simulation.Checks;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimEntityManager
    {
        private readonly List<SimCheck> _checks = new List<SimCheck>();

        /// <summary>使用本会话小队启动判定，开始前先登记清理责任。</summary>
        public void RunCheck(SimCheck check)
        {
            if (check == null)
                throw new ArgumentNullException(nameof(check));

            lock (_gate)
            {
                EnsureAcceptingEntities();
                check.Claim(new CheckContext(this, _scheduler, Party), ReleaseCheck);
                _checks.Add(check);
            }

            check.Begin();
        }

        private void ReleaseCheck(SimCheck check)
        {
            lock (_gate)
                _checks.Remove(check);
        }

        /// <summary>中断判定和移动，可同时取消读条。实体保留到会话清理。</summary>
        internal void Interrupt(bool cancelCasts = false)
        {
            SimCheck[] checks;
            SimActor[] actors;

            lock (_gate)
            {
                _acceptingEntities = false;
                if (cancelCasts)
                    _castsEnabled = false;

                _partyEnmityPoll?.Cancel();
                _partyEnmityPoll = null;
                _enemyListPoll?.Cancel();
                _enemyListPoll = null;
                StopMechanicUpdates();
                StopLimitBreakCharge();
                _networkGeneration++;
                _networkPoll?.Cancel();
                _networkPoll = null;

                foreach (var pending in _networkSpawns)
                    pending.OnReady = null;

                checks = _checks.ToArray();
                actors = _actors.Values.ToArray();
            }

            List<Exception> errors = null;
            TryCleanup(ClearMovementLocks);
            _behaviors?.Dispose();
            if (cancelCasts)
                foreach (var actor in actors)
                    TryCleanup(actor.StopCasting);

            foreach (var check in checks)
            {
                try
                {
                    check.Interrupt();
                }
                catch (Exception error)
                {
                    (errors ?? (errors = new List<Exception>())).Add(error);
                }
            }

            foreach (var actor in actors)
            {
                try
                {
                    actor.StopMoving();
                }
                catch (Exception error)
                {
                    (errors ?? (errors = new List<Exception>())).Add(error);
                }
            }

            if (errors != null)
                throw new AggregateException("部分判定或移动中断失败，已保留现场及清理责任。", errors);
        }

        private void ClearChecks()
        {
            SimCheck[] checks;

            lock (_gate)
                checks = _checks.ToArray();

            List<Exception> errors = null;

            foreach (var check in checks)
            {
                try
                {
                    check.Stop();
                }
                catch (Exception error)
                {
                    (errors ?? (errors = new List<Exception>())).Add(error);
                }
            }

            if (errors != null)
                throw new AggregateException("部分判定清理失败，已保留角色和清理责任。", errors);
        }
    }
}
