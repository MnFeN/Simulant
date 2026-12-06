using Simulant.Core;
using Simulant.Core.Entity;
using System.Collections.Generic;
using System.Linq;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimEntityManager
    {
        private static bool IsDamageEffect(ActionEffect effect)
            => effect.Type == 0x03;

        internal void ResolveDamageHits(IEnumerable<SimActor> targets)
        {
            foreach (var target in targets.Where(actor => actor?.IsActive == true).Select(actor => actor.Entity).Distinct())
                ResolveDamageHit(target);
        }

        internal void ResolveDamageHit(Character target)
        {
            if (!_acceptingEntities || !target.IsAlive || target.HP == 0 || target.IsDamageImmune)
                return;

            BreakShields(target);
            var playerActions = PluginHost.Instance?.PlayerActions?.Entities;
            if (!ReferenceEquals(playerActions, this))
                playerActions?.BreakShields(target);
        }

        private void BreakShields(Character target)
        {
            lock (_gate)
            {
                // 破盾回调补上的下一层盾由下一次命中处理。
                foreach (var shield in _statuses.Where(status => status.BreaksOnDamage &&
                    status.Actor.Identity == target.Identity).ToArray())
                {
                    if (!IsStatusActive(shield))
                        continue;

                    RemoveOwnedStatus(shield);
                    if (_acceptingEntities && shield.Source.IsAlive)
                        shield.OnBreak?.Invoke(shield.Actor);
                }
            }
        }
    }
}
