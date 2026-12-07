using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimEntityManager
    {
        private readonly List<SimMechanic> _mechanics = new List<SimMechanic>();
        private readonly Dictionary<SimMechanic, SimScheduleScope> _mechanicScopes =
            new Dictionary<SimMechanic, SimScheduleScope>();

        internal Action<SimMechanicFailedException, bool> ContinuedMechanicFailure { get; set; }

        /// <summary>交给继续模式记录，其他会话进入原有失败流程。</summary>
        internal void FailMechanic(SimMechanicFailedException failure, bool mistakeRecorded = false)
        {
            if (ContinuedMechanicFailure == null)
                throw failure;
            ContinuedMechanicFailure(failure, mistakeRecorded);
        }

        /// <summary>使用本会话小队和调度器开始单次机制；创建成功前即持有其清理责任。</summary>
        public void RunMechanic(SimMechanic mechanic)
        {
            if (mechanic == null)
                throw new ArgumentNullException(nameof(mechanic));

            lock (_gate)
            {
                EnsureAcceptingEntities();
                mechanic.Claim(new MechanicContext(this, _scheduler, Party), ReleaseMechanic);
                _mechanics.Add(mechanic);
                _mechanicScopes.Add(mechanic, _scheduler.CurrentScope);
            }

            mechanic.Begin();
        }

        private void ReleaseMechanic(SimMechanic mechanic)
        {
            lock (_gate)
            {
                _mechanics.Remove(mechanic);
                _mechanicScopes.Remove(mechanic);
            }
        }

        /// <summary>中断机制和移动，可同时取消读条。实体保留到会话清理。</summary>
        internal void Interrupt(bool cancelCasts = false)
        {
            SimMechanic[] mechanics;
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
                StopLimitBreakCharge();
                _networkGeneration++;
                _networkPoll?.Cancel();
                _networkPoll = null;

                foreach (var pending in _networkSpawns)
                    pending.OnReady = null;

                mechanics = _mechanics.ToArray();
                actors = _actors.Values.ToArray();
            }

            List<Exception> errors = null;
            TryCleanup(ClearMovementLocks);
            _behaviors?.Dispose();
            if (cancelCasts)
                foreach (var actor in actors)
                    TryCleanup(actor.StopCasting);

            foreach (var mechanic in mechanics)
            {
                try
                {
                    mechanic.Interrupt();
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
                throw new AggregateException("部分机制或移动中断失败，已保留现场及清理责任。", errors);
        }

        private void ClearMechanics() => ClearMechanics(null);

        private void ClearMechanics(SimScheduleScope scope)
        {
            SimMechanic[] mechanics;

            lock (_gate)
                mechanics = scope == null ? _mechanics.ToArray() :
                    _mechanics.Where(mechanic => _mechanicScopes[mechanic] == scope).ToArray();

            List<Exception> errors = null;

            foreach (var mechanic in mechanics)
            {
                try
                {
                    mechanic.Stop();
                }
                catch (Exception error)
                {
                    (errors ?? (errors = new List<Exception>())).Add(error);
                }
            }

            if (errors != null)
                throw new AggregateException("部分机制清理失败，已保留角色和清理责任。", errors);
        }
    }
}
