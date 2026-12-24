using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game.Data;
using Simulant.Simulation.Runtime.PlayerActions;
using System.Collections.Generic;
using System.Linq;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimEntityManager
    {
        /// <summary>提交同一次技能的结算包。后续包在自己的节点确定命中目标。</summary>
        internal void ResolveActionEffects(ActionEffectPackets packets, JobActionsBase job)
        {
            var preparedStatuses = CollectingActionStatuses?.Statuses;
            var startedAt = _scheduler.ElapsedSeconds;
            for (var index = 0; index < packets.Packets.Count; index++)
            {
                var packet = packets.Packets[index];
                var request = index == 0 ? packet.Request : null;
                var resolvedAt = startedAt + packet.Delay;
                if (index == 0 && packet.Delay == 0)
                {
                    ResolvePacket(packet, request);
                    continue;
                }

                _scheduler.Schedule(resolvedAt, () =>
                {
                    if (_acceptingEntities && packet.Caster.IsAlive && packet.Caster.HP != 0)
                        ResolvePacket(packet, request);
                }, "判定后续技能结算包");
            }

            void ResolvePacket(ActionEffects packet, ActionRequest request)
            {
                CollectActionStatuses(request, job, () =>
                {
                    // 组包时已确定的状态只随登记它的效果槽结算。
                    if (preparedStatuses?.Count > 0)
                        _actionStatuses.Statuses.AddRange(preparedStatuses.Where(status =>
                            FindActionStatusTargetIndex(status.HitEffects, packet.Hits) >= 0));
                    ResolvePlayerPacket(packet, request);
                });
            }
        }

        private void ResolvePlayerPacket(ActionEffects packet, ActionRequest request)
        {
            var resolvedAt = _scheduler.ElapsedSeconds;
            packet.Build?.Invoke(packet);
            ResolveActionResults(packet.Caster, request, packet.AnimationTarget, packet.ActionId, packet.Hits,
                positionOverride: packet.Request.GroundPosition, playerJudgementAt: resolvedAt);
            packet.AfterResolution?.Invoke();
        }

        /// <summary>到达命中节点时，同步该目标槽里的治疗、回蓝和复活。伤害演出由原生目标轨播放。</summary>
        private void SchedulePlayerVitals(Character source, uint actionId,
            IReadOnlyList<(Character Target, List<ActionEffect> Effects)> hits, double resolvedAt, int casterModelId)
        {
            var timing = GameDataService.Instance.GetActionEffectTiming(actionId, casterModelId);
            for (var index = 0; index < hits.Count; index++)
            {
                var hit = hits[index];
                if (!hit.Effects.Any(effect => effect.Type == 0x04 || effect.Type == 0x0B || effect.Type == LimitBreakReviveEffectType))
                    continue;

                var delay = timing?.GetDelay(index) ?? StatusDelayInfo.DefaultInitDelay;
                _scheduler.Schedule(resolvedAt + delay,
                    () => ApplyPlayerVitals(source, hit.Target, hit.Effects), "结算技能血蓝与复活");
            }
        }

        private void ApplyPlayerVitals(Character source, Character target, IReadOnlyList<ActionEffect> effects)
        {
            lock (_gate)
            {
                if (!_acceptingEntities || !source.IsAlive)
                    return;
                foreach (var effect in effects)
                {
                    if (effect.Type == LimitBreakReviveEffectType)
                    {
                        var actor = FindActor(target);
                        if (actor?.IsActive == true)
                            actor.Revive(target.MaxHP, checked((ushort)target.MaxMp));
                        continue;
                    }

                    if (effect.Type != 0x04 && effect.Type != 0x0B)
                        continue;
                    var recipient = (effect.Param4 & 0x80) != 0 ? source : target;
                    if (!recipient.IsAlive || recipient.HP == 0)
                        continue;

                    if (effect.Type == 0x04)
                    {
                        var amount = (uint)effect.Value;
                        if ((effect.Param4 & 0x40) != 0)
                            amount |= (uint)effect.Param3 << 16;
                        PlayerActionRules.RestoreHp(recipient, amount);
                    }
                    else
                        PlayerActionRules.ChangeMp(recipient, effect.Value);
                }
            }
        }
    }
}
