using Simulant.Core.Entity;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimEntityManager
    {
        private readonly Dictionary<EntityBase, SimScheduleScope> _stageEntities =
            new Dictionary<EntityBase, SimScheduleScope>();
        private readonly HashSet<MarkerType> _stageMarkers = new HashSet<MarkerType>();

        /// <summary>阶段标记的失败清理独立于场地和原生实体回收。</summary>
        internal bool HasStageMarkers
        {
            get
            {
                lock (_gate)
                    return _stageMarkers.Count != 0;
            }
        }

        private void OwnEntity(EntityBase entity, SimScheduleScope scope)
        {
            _owned.Add(entity);
            if (scope != _scheduler.RootScope)
                _stageEntities.Add(entity, scope);
        }

        /// <summary>清除本场阶段标记，保留失败项以便在角色回收后重试。</summary>
        internal void ClearStageMarkers()
        {
            lock (_gate)
            {
                if (_stageMarkers.Count == 0)
                    return;
                if (IsCurrentWorld?.Invoke() == false)
                {
                    _stageMarkers.Clear();
                    return;
                }

                var errors = new List<Exception>();
                foreach (var marker in _stageMarkers.ToArray())
                    try
                    {
                        Mark(marker, MarkingController.NoTarget);
                    }
                    catch (Exception error)
                    {
                        errors.Add(error);
                    }

                if (errors.Count != 0)
                    throw new AggregateException("部分阶段标记清理失败。", errors);
            }
        }

        private void CancelStageSpawns(SimScheduleScope scope)
        {
            lock (_gate)
                foreach (var pending in _networkSpawns.Where(pending => pending.Scope == scope).ToArray())
                    CancelPendingNetworkSpawn(pending);
        }

        /// <summary>退场后保留小队并移交需要继续在场的实体。</summary>
        internal void RetireStage(SimScheduleScope stage, SimScheduleScope transition, Action exitStage, SimActor[] retained,
            SimActor keepTargetable = null, ushort? retainedStatus = null)
        {
            _scheduler.CancelScope(stage);
            CancelStageSpawns(stage);
            ClearMechanics(stage);
            exitStage();

            SetCombatTarget(null);
            RestoreActionCombat();
            foreach (var actor in Party)
            {
                actor.StopMoving();
                actor.StopCasting();
                actor.BehaviorController?.ResetStage(actor);
            }

            lock (_gate)
            {
                if (retainedStatus.HasValue)
                {
                    // 保留跨阶段状态的原施加者，避免回收时由实体依赖提前移除状态。
                    var statuses = _statuses.Where(status => status.Scope == stage && status.StatusId == retainedStatus).ToArray();
                    var sources = statuses.Select(status => status.Source.Identity).Distinct();
                    retained = retained.Concat(sources.Select(identity => _actors[identity])
                        .Where(actor => _stageEntities.TryGetValue(actor.Entity, out var owner) && owner == stage)).Distinct().ToArray();
                    foreach (var status in statuses)
                    {
                        status.Scope = transition;
                        if (status.Expiry != null)
                            status.Expiry = ScheduleStatusExpiry(status, status.ExpiresAt);
                    }
                }
                _enemyEntries.RemoveAll(entry => entry.Actor != keepTargetable &&
                    _stageEntities.TryGetValue(entry.Actor.Entity, out var scope) && scope == stage);
                foreach (var actor in retained)
                {
                    _stageEntities[actor.Entity] = transition;
                    _partyEnmity.Remove(actor);
                    actor.FollowTopEnmity = EnmityFollowMode.Disabled;
                    actor.BossBehaviorController?.SetFacingRules(actor, null);
                    actor.StopCasting();
                    if (actor != keepTargetable && actor.Entity.IsTargetable)
                        actor.SetTargetable(false);
                }
                if (keepTargetable == null)
                    EnemyList?.Restore();
            }

            DeleteStageEntities(stage);
        }

        /// <summary>只变更留场演员的作用域。</summary>
        internal void TransferStageActors(SimScheduleScope stage, SimScheduleScope next, IReadOnlyList<SimActor> retained)
        {
            lock (_gate)
            {
                if (retained.Any(actor => !_stageEntities.TryGetValue(actor.Entity, out var owner) || owner != stage))
                    throw new InvalidOperationException("只能移交当前阶段已就绪的实体。");

                foreach (var actor in retained)
                    _stageEntities[actor.Entity] = next;
            }
        }

        /// <summary>结束前一段的机制，将留场演员连同当前仇恨和敌对列表交给后一段。</summary>
        internal void HandOffStage(SimScheduleScope stage, SimScheduleScope next, Action exitStage,
            IReadOnlyList<SimActor> retained, SimActor combatTarget)
        {
            TransferStageActors(stage, next, retained);
            _scheduler.CancelScope(stage);
            CancelStageSpawns(stage);
            ClearMechanics(stage);
            exitStage();

            foreach (var actor in retained)
                actor.StopCasting();
            foreach (var actor in Party)
            {
                actor.StopMoving();
                actor.StopCasting();
            }

            DeleteStageEntities(stage);
            lock (_gate)
            {
                _behaviors.SetTarget(combatTarget);
                QueueLimitBreakCharge();
            }
        }

        /// <summary>回收阶段实体、地面效果和仍留在其他角色身上的阶段状态。</summary>
        internal void DeleteStageEntities(SimScheduleScope scope)
        {
            lock (_gate)
            {
                var entities = _stageEntities.Where(pair => pair.Value == scope).Select(pair => pair.Key).ToArray();
                // Delete 不回收以实体为来源的地面效果。
                foreach (var effect in _groundEffects.Values.Where(effect => effect.Scope == scope ||
                    entities.Contains(effect.Source)).ToArray())
                    RemoveGroundEffect(effect.Source, effect.ActionId);
                foreach (var entity in entities)
                    Delete(entity);
                ClearStatuses(scope: scope);
            }
        }
    }
}
