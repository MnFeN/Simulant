using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7a.Presets
{
    /// <summary>整场只在首次开战时同步时间轴，阶段转场沿用现有机制与地图日志。</summary>
    internal sealed class SoloEncounterActLog
    {
        private readonly SimCombatLog _log;
        private bool _engaged;

        internal SoloEncounterActLog(SimCombatLog log) => _log = log;

        internal void Engage()
        {
            if (_engaged)
                return;

            _engaged = true;
            _log?.EncounterCombatState(true);
        }

        internal void End(bool currentWorld = true)
        {
            if (!_engaged)
                return;

            _engaged = false;
            if (currentWorld)
                _log?.EncounterCombatState(false);
        }
    }

    internal sealed partial class SoloEncounterLogic
    {
        private SoloEncounterActLog _actLog;
    }
}
