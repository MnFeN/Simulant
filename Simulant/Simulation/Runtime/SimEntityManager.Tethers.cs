using Simulant.Simulation.Checks;
using Simulant.Simulation.Timeline;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimEntityManager
    {
        internal readonly List<SimTether> Tethers = new List<SimTether>();
        private SimScheduledAction _tetherUpdate;

        internal void RemoveTether(SimTether line)
        {
            Tethers.Remove(line);
            if (!Tethers.Any(other => other.NeedsUpdate))
                StopTetherUpdates();
        }

        internal void ScheduleTetherUpdates()
        {
            if (_tetherUpdate == null && Tethers.Any(line => line.NeedsUpdate))
                _tetherUpdate = Scheduler.ScheduleAfter(0.10, UpdateTethers, "刷新连线");
        }

        // 同一轮刷新共用站位快照，按连线创建顺序处理转移。
        private void UpdateTethers()
        {
            _tetherUpdate = null;
            var snapshot = PartySnapshot.Capture(Party);
            foreach (var line in Tethers.Where(line => line.NeedsUpdate).ToArray())
                line.Refresh(snapshot);
            ScheduleTetherUpdates();
        }

        private void StopTetherUpdates()
        {
            _tetherUpdate?.Cancel();
            _tetherUpdate = null;
        }
    }
}
