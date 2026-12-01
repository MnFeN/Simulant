using Simulant.Core.Entity;
using Simulant.Game;
using System;
using static Simulant.Simulation.Runtime.PlayerActions.PlayerActionRules;

namespace Simulant.Simulation.Runtime.PlayerActions
{
    /// <summary>模拟由属性同步下发的加速倍率，并在对应状态结束时恢复。</summary>
    internal sealed class PlayerHaste
    {
        private (GameConnection Connection, Character Player, int Previous, int Applied)? _effect;

        internal bool IsApplied => _effect.HasValue;

        internal void Apply(Character player, int reduction)
        {
            var haste = Haste;
            var previous = haste.Get();
            if (_effect.HasValue && previous == _effect.Value.Applied)
                return;

            var applied = (int)(previous * (100L - reduction) / 100);
            _effect = (GameInterop.Connection, player, previous, applied);
            haste.Set(applied);
        }

        internal void Clear()
        {
            if (!_effect.HasValue)
                return;

            var (connection, player, previous, applied) = _effect.Value;
            if (ReferenceEquals(GameInterop.Connection, connection) && player.IsAlive)
            {
                var haste = Haste;
                if (haste.Get() == applied)
                    haste.Set(previous);
            }
            _effect = null;
        }
    }
}
