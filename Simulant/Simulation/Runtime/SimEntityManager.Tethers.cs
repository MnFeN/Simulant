using Simulant.Simulation.Checks;
using Simulant.Simulation.Timeline;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimEntityManager
    {
        internal readonly List<SimTether> Tethers = new List<SimTether>();
        private SimScheduledAction _tetherPickup, _tetherDistance;

        internal void RemoveTether(SimTether line)
        {
            Tethers.Remove(line);
            if (!Tethers.Any(other => other.PickupEnd.HasValue || other.IsDynamic))
                StopTetherUpdates();
        }

        internal void ScheduleTetherUpdates()
        {
            if (_tetherPickup == null && Tethers.Any(line => line.PickupEnd.HasValue))
                _tetherPickup = Scheduler.ScheduleRelativeToNode(1.00 / 3, UpdateTethers, "刷新连线");
            if (_tetherDistance == null && Tethers.Any(line => line.IsDynamic))
                _tetherDistance = Scheduler.ScheduleAfter(0.10, UpdateTetherDistances, "刷新连线距离");
        }

        // 同一轮刷新共用站位快照，按连线创建顺序处理转移。
        private void UpdateTethers()
        {
            _tetherPickup = null;
            var snapshot = PartySnapshot.Capture(Party);
            foreach (var line in Tethers.Where(line => line.PickupEnd.HasValue).ToArray())
                line.Refresh(snapshot);
            ScheduleTetherUpdates();
        }

        private void UpdateTetherDistances()
        {
            _tetherDistance = null;
            var snapshot = PartySnapshot.Capture(Party);
            foreach (var line in Tethers.Where(line => line.IsDynamic).ToArray())
                line.Refresh(snapshot, checkPickup: false);
            ScheduleTetherUpdates();
        }

        private void StopTetherUpdates()
        {
            _tetherPickup?.Cancel();
            _tetherPickup = null;
            _tetherDistance?.Cancel();
            _tetherDistance = null;
        }
    }
}
