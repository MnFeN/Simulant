using Simulant.Simulation.Checks;
using Simulant.Simulation.Timeline;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimEntityManager
    {
        internal readonly List<SimTether> Tethers = new List<SimTether>();
        private SimScheduledAction _tetherDistance;

        internal void RemoveTether(SimTether line)
        {
            Tethers.Remove(line);
            if (line.PickupEnd.HasValue)
                RefreshContactSchedule();
            if (line.IsDynamic && !Tethers.Any(other => other.IsDynamic))
                StopTetherDistances();
        }

        internal void ScheduleTetherDistances()
        {
            if (_mechanicUpdatesEnabled && _tetherDistance == null && Tethers.Any(line => line.IsDynamic))
                _tetherDistance = Scheduler.ScheduleAfter(0.10, UpdateTetherDistances, "刷新连线距离");
        }

        private void UpdateTetherDistances()
        {
            _tetherDistance = null;
            var snapshot = PartySnapshot.Capture(Party);
            foreach (var line in Tethers.Where(line => line.IsDynamic).ToArray())
                line.Refresh(snapshot, checkPickup: false);
            ScheduleTetherDistances();
        }

        private void StopTetherDistances()
        {
            _tetherDistance?.Cancel();
            _tetherDistance = null;
        }
    }
}
