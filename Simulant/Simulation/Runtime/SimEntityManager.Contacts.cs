using Simulant.Simulation.Checks;
using Simulant.Simulation.Timeline;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Simulation.Runtime
{
    // 传毒接线等的轮询调度相关逻辑。
    public sealed partial class SimEntityManager
    {
        private SimScheduledAction _contactUpdate;

        /// <summary>接线和状态传递共用每秒三次的判定，后加入的规则从下一次判定开始参与。</summary>
        internal void RefreshContactSchedule()
        {
            lock (_gate)
            {
                if (!_mechanicUpdatesEnabled)
                    return;

                if (!Tethers.Any(line => line.PickupEnd.HasValue) && !_statuses.Any(status => status.Definition.TransferRule != null))
                {
                    _contactUpdate?.Cancel();
                    _contactUpdate = null;
                }
                else if (_contactUpdate == null)
                    _contactUpdate = Scheduler.ScheduleRelativeToNode(1.00 / 3, UpdateContacts, "接触判定");
            }
        }

        private void UpdateContacts()
        {
            // 先排下一次，回调中撤销最后一条规则时会同时取消它。
            lock (_gate)
            {
                _contactUpdate = null;
                RefreshContactSchedule();
            }

            var snapshot = PartySnapshot.Capture(Party);
            var lines = Tethers.Where(line => line.PickupEnd.HasValue).ToArray();
            TransferStatuses(snapshot);
            foreach (var line in lines)
            {
                if (!_mechanicUpdatesEnabled)
                    return;
                line.Refresh(snapshot);
            }
        }

        private void TransferStatuses(PartySnapshot snapshot)
        {
            var notifications = new List<(TransferRule Rule, SimActor From, SimActor To)>();
            lock (_gate)
            {
                // 交接会增删状态。只遍历本轮开始时的持有者，新接收者从下一轮起传递。
                var now = Scheduler.ElapsedSeconds;
                foreach (var status in _statuses.Where(s => s.Definition.TransferRule != null && s.ExpiresAt > now).ToArray())
                {
                    var holder = snapshot.Members.FirstOrDefault(member => member.Actor == status.Participant);
                    if (holder.Actor == null || holder.Actor.Entity.Hp == 0 || !status.TryGetParam(out var param))
                        continue;

                    var definition = status.Definition;
                    var rule = definition.TransferRule;
                    IEnumerable<PartyMemberSnapshot> candidates = snapshot.InArea(rule.Area, holder.Position, exclude: holder.Actor);
                    if (!rule.KeepOriginal)
                        candidates = candidates.OrderBy(member => Vector2.DistanceSquared(member.Position, holder.Position));

                    (float Seconds, double ExpiresAt)? remaining = null;
                    if (rule.KeepExpiry)
                    {
                        var seconds = double.IsPositiveInfinity(status.ExpiresAt) ? 0 : (float)(status.ExpiresAt - now);
                        remaining = (seconds, status.ExpiresAt);
                    }
                    else if (rule.RestartSeconds.HasValue)
                        definition.Seconds = rule.RestartSeconds.Value;

                    foreach (var member in candidates)
                    {
                        var target = member.Actor;
                        if (target.Entity.Hp == 0 || _statuses.Any(other => other.Participant == target && now < other.ExpiresAt &&
                            (other.StatusId == status.StatusId || other.StatusId == rule.Immunity?.Id) && other.TryGetParam(out _)))
                            continue;

                        ApplyStatus(target, definition, param, remaining: remaining, inheritSource: status);
                        if (rule.OnTransfer != null)
                            notifications.Add((rule, holder.Actor, target));
                        if (rule.KeepOriginal)
                            continue;

                        RemoveOwnedStatus(status);
                        if (status.LockMovement)
                            RefreshMovementLocks();
                        if (rule.Immunity is StatusDef immunity)
                            immunity.Apply(Scheduler, () => ApplyStatus(holder.Actor, immunity, immunity.ExtraParam, inheritSource: status));
                        break;
                    }
                }
            }

            foreach (var item in notifications)
            {
                if (!_mechanicUpdatesEnabled)
                    return;
                item.Rule.OnTransfer(item.From, item.To);
            }
        }

        private void StopMechanicUpdates()
        {
            lock (_gate)
            {
                // 完成后仍能施加延迟状态，但不再启动判定。
                _mechanicUpdatesEnabled = false;
                PlayerAbility = null;
                _contactUpdate?.Cancel();
                _contactUpdate = null;
                StopTetherDistances();
            }
        }
    }
}
