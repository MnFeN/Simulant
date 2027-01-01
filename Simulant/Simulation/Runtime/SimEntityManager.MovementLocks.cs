using Simulant.Core.Entity;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimEntityManager
    {
        private readonly HashSet<SimActor> _movementLockedActors = new HashSet<SimActor>();
        private SimScheduledAction _statusLockPoll;
        private (Character Player, bool Original) _movementLock;
        private (Character Player, bool Original) _actionLock;
        private bool HasPlayerLocks => _movementLock.Player != null || _actionLock.Player != null;

        private void RefreshStatusLocks()
        {
            var now = _scheduler?.ElapsedSeconds ?? 0;
            var locked = new HashSet<SimActor>();
            Character actionPlayer = null;

            if (_acceptingEntities && !_isClearing)
                foreach (var status in _statuses)
                {
                    var lockActions = status.LockActions && status.Actor.Identity.Slot == 0;
                    if ((!status.LockMovement && !lockActions) || now >= status.ExpiresAt ||
                        !status.Participant.IsActive || !status.TryGetParam(out _))
                        continue;

                    if (status.LockMovement)
                        locked.Add(status.Participant);
                    if (lockActions)
                        actionPlayer = status.Actor;
                }

            foreach (var actor in _movementLockedActors)
                if (!locked.Contains(actor))
                    actor.MovementLocked = false;

            _movementLockedActors.Clear();

            foreach (var actor in locked)
            {
                actor.MovementLocked = true;
                _movementLockedActors.Add(actor);
                _movement.StopVoluntary(actor);
            }

            var movementPlayer = locked.FirstOrDefault(actor => actor.Entity.Identity.Slot == 0)?.Entity;
            SyncPlayerLocks(movementPlayer, actionPlayer);

            if (locked.Count == 0 && actionPlayer == null)
            {
                _statusLockPoll?.Cancel();
                _statusLockPoll = null;
            }
            else if (_statusLockPoll == null)
                _statusLockPoll = _scheduler.ScheduleAfter(0.05, () =>
                {
                    lock (_gate)
                    {
                        _statusLockPoll = null;
                        RefreshStatusLocks();
                    }
                }, "更新状态造成的移动与技能限制");
        }

        // 状态图标不会改变客户端权限。条件 28 限制移动，条件 29 禁止常规技能请求，两者可独立生效。
        private void SyncPlayerLocks(Character movementPlayer, Character actionPlayer)
        {
            Sync(ref _movementLock, movementPlayer, 28);
            Sync(ref _actionLock, actionPlayer, 29);

            void Sync(ref (Character Player, bool Original) held, Character player, int index)
            {
                if (held.Player?.Identity == player?.Identity)
                    return;

                // 换图或退回标题后，客户端已重置 Conditions；不把旧玩家的限制恢复到新身份。
                if (held.Player?.IsAlive == true)
                    Conditions.Instance().Set(index, held.Original);
                held = default;
                if (player == null)
                    return;

                if (Conditions.InstancePtr == IntPtr.Zero || Conditions.SetFuncPtr == IntPtr.Zero)
                    throw new InvalidOperationException("本机状态限制函数尚未定位，请重新初始化。");

                var conditions = Conditions.Instance();
                var original = index == 28 ? conditions.SufferingStatusAffliction.Get() : conditions.SufferingStatusAffliction2.Get();
                held = (player, original);
                conditions.Set(index, true);
            }
        }

        private void ClearStatusLocks()
        {
            lock (_gate)
            {
                _statusLockPoll?.Cancel();
                _statusLockPoll = null;

                foreach (var actor in _movementLockedActors)
                    actor.MovementLocked = false;

                _movementLockedActors.Clear();

                SyncPlayerLocks(null, null);
            }
        }
    }
}
