using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ActionRow = Lumina.Excel.Sheets.Action;
using static Simulant.Utils.Maths.Angles;

namespace Simulant.Simulation.Runtime
{
    /// <summary>会话内假玩家共用一个低频更新节点；机制意图优先，技能和走动只修饰表现。</summary>
    internal sealed partial class SimActorBehaviorController : IDisposable
    {
        private sealed class State
        {
            public SimActor Actor;
            public SimActorBehaviorOptions Options;
            public SimJobActions Actions;
            public Vector2 Anchor;
            public bool Initialized, ManualMovement, InCombat;
            public int ActionIndex;
            public uint OwnCast;
            public uint SelectedTarget = 0xE0000000;
            public double NextAction, NextIdle, NextRefresh, NextFacing, SuspendedUntil;
            public MovePlan Move;
            public bool Sprinting;
            public SimScheduledAction SprintEffect;
        }

        private readonly object _gate = new object();
        private readonly Dictionary<SimActor, State> _states = new Dictionary<SimActor, State>();
        private readonly SimScheduler _scheduler;
        private readonly SimMovementController _movement;
        private readonly Random _random;
        private readonly Action _update;
        private readonly Action<SimActor, bool> _sprintEffect;
        private SimScheduledAction _tick;
        private SimActor _target;
        private Vector2 _targetPosition;
        private float _targetRadius;
        private bool _disposed;
        private const double TickSeconds = 0.1;
        private const double SlideSeconds = 0.45;
        private const byte RunSpeed = 60;

        internal SimActorBehaviorController(SimScheduler scheduler, SimMovementController movement,
            Action<SimActor, bool> sprintEffect = null, Random random = null)
        {
            _scheduler = scheduler;
            _movement = movement;
            _update = Tick;
            _sprintEffect = sprintEffect;
            _random = random ?? new Random();
        }

        internal void Add(SimActor actor, SimActorBehaviorOptions options)
        {
            lock (_gate)
            {
                if (_disposed)
                    return;

                _states.Add(actor, new State
                {
                    Actor = actor,
                    Options = options.Copy(),
                    Actions = SimJobActions.For(actor.Job),
                    NextAction = _scheduler.ElapsedSeconds + _random.NextDouble() * 2.5
                });
                actor.BehaviorController = this;
                QueueTick();
            }
        }

        internal void Configure(SimActor actor, SimActorBehaviorOptions options)
        {
            var copy = (options ?? throw new ArgumentNullException(nameof(options))).Copy();

            lock (_gate)
            {
                if (_states.TryGetValue(actor, out var state))
                {
                    state.Options = copy;
                    state.NextRefresh = 0;

                    if (!copy.AttackTarget)
                        CancelOwnCast(state);

                    QueueTick();
                }
                else
                    throw new InvalidOperationException("只有本会话生成的网络假玩家可以配置拟人行为。");
            }
        }

        internal bool InCombat
        {
            get
            {
                lock (_gate)
                    return _target?.IsActive == true;
            }
        }

        internal void SetTarget(SimActor target)
        {
            lock (_gate)
            {
                if (_disposed || ReferenceEquals(_target, target))
                    return;

                _target = target;

                foreach (var state in _states.Values)
                {
                    CancelOwnCast(state);
                    state.NextRefresh = 0;

                    if (target != null)
                        state.NextAction = _scheduler.ElapsedSeconds + 0.2 + _random.NextDouble() * 1.8;
                    else if (state.Move == null && !state.ManualMovement)
                        _movement.Stop(state.Actor);
                }

                QueueTick();
            }
        }

        internal void Remove(SimActor actor)
        {
            lock (_gate)
            {
                if (!_states.TryGetValue(actor, out var state))
                    return;

                state.SprintEffect?.Cancel();
                _states.Remove(actor);
            }

            _sprintEffect?.Invoke(actor, false);
        }

        /// <summary>显式低层移动接管路线；完成后再以新的站位为中心空闲活动。</summary>
        internal void ManualMove(SimActor actor)
        {
            lock (_gate)
                if (_states.TryGetValue(actor, out var state))
                {
                    SetSprintEffect(state, false);
                    state.Move = null;
                    state.ManualMovement = true;
                    state.NextIdle = _scheduler.ElapsedSeconds + 5;
                    QueueTick();
                }
        }

        internal void ManualAction(SimActor actor)
        {
            lock (_gate)
                if (_states.TryGetValue(actor, out var state))
                {
                    state.OwnCast = 0;
                    state.NextAction = _scheduler.ElapsedSeconds + 2.5;
                }
        }

        /// <summary>强制移动、回返或眩晕期间交出控制，避免自动走位把原生动作覆盖。</summary>
        internal void Suspend(SimActor actor, double seconds)
        {
            lock (_gate)
            {
                if (!_states.TryGetValue(actor, out var state))
                    return;

                CancelOwnCast(state);
                _movement.Stop(actor);
                SetSprintEffect(state, false);
                state.Move = null;
                state.ManualMovement = true;
                state.SuspendedUntil = Math.Max(state.SuspendedUntil, _scheduler.ElapsedSeconds + seconds);
                state.NextIdle = state.SuspendedUntil + 5;
                state.NextAction = Math.Max(state.NextAction, state.SuspendedUntil);
            }
        }

        /// <summary>交还阶段暂停和走位意图，让同一批队员能进入下一段。</summary>
        internal void ResetStage(SimActor actor)
        {
            lock (_gate)
            {
                var state = _states[actor];
                state.SuspendedUntil = 0;
                state.Move = null;
                state.ManualMovement = false;
                state.Initialized = false;
                SetSprintEffect(state, false);
            }
        }

        private void Tick()
        {
            lock (_gate)
            {
                _tick = null;

                if (_disposed)
                    return;

                var now = _scheduler.ElapsedSeconds;
                foreach (var boss in _bossStates)
                    UpdateBossFollow(boss.Key, boss.Value, now);

                var inCombat = InCombat;
                var targetable = inCombat && _target.Entity.IsTargetable && _target.Entity.HP != 0;

                if (inCombat)
                {
                    _targetPosition = _target.Pos;
                    _targetRadius = _target.Entity.HitboxRadius;
                }

                foreach (var state in _states.Values)
                {
                    var actor = state.Actor;

                    if (!actor.IsActive)
                        continue;

                    if (actor.MovementLocked)
                    {
                        if (state.Move != null)
                            state.Move.Running = false;

                        continue;
                    }

                    if (!CanResumeMovement(state, now))
                        continue;

                    if (!state.Initialized)
                    {
                        state.Anchor = actor.Pos;
                        state.Initialized = true;
                        state.NextIdle = now + 3 + _random.NextDouble() * 3;
                    }

                    if (actor.Entity.HP == 0)
                    {
                        CancelOwnCast(state);
                        _movement.Stop(actor);
                        SetSprintEffect(state, false);
                        continue;
                    }

                    if (!targetable || !state.Options.AttackTarget)
                        CancelMeleeApproach(state, now);

                    UpdateMovement(state, now);
                    RefreshCombat(state, now, inCombat, targetable);

                    if (!inCombat)
                    {
                        CancelOwnCast(state);
                        continue;
                    }

                    if (targetable && state.Options.AttackTarget)
                    {
                        UpdateMeleeReturn(state, now);

                        if (now >= state.NextFacing && !actor.IsMoving)
                        {
                            FaceTarget(actor);
                            state.NextFacing = now + 0.5;
                        }

                        UpdateAction(state, now);
                    }
                    else
                        CancelOwnCast(state);

                    UpdateIdle(state, now, targetable);
                }

                QueueTick();
            }
        }

        // 击退按实际到达落点恢复；原生插值尚未结束时不覆盖轨迹，也不额外追加固定等待。
        private bool CanResumeMovement(State state, double now)
            => now >= state.SuspendedUntil && !_movement.IsKnockingBack(state.Actor);

        private void RefreshCombat(State state, double now, bool inCombat, bool targetable)
        {
            // 原生调用只在入战、目标或拔刀状态需要改变时发送，不重复刷相同的收包操作。
            var selected = inCombat && targetable && state.Options.AttackTarget ? _target.Id : 0xE0000000u;

            if (state.SelectedTarget != selected)
            {
                state.Actor.Entity.SetNetworkTarget(selected == 0xE0000000 ? null : _target.Entity);
                state.SelectedTarget = selected;
            }

            if (state.InCombat != inCombat)
            {
                state.Actor.Entity.ActorControl(ActorControlCategory.SetBattle, inCombat ? 1u : 0u);
                state.InCombat = inCombat;
            }

            if (now < state.NextRefresh)
                return;

            state.NextRefresh = now + 1;

            if (inCombat && !state.Actor.Entity.IsWeaponDrawn)
                // Sapphire Chara::setStance：Active=1，第二参数固定为 1。
                state.Actor.Entity.ActorControl(ActorControlCategory.ToggleWeapon, 1, 1);
        }

        private void UpdateAction(State state, double now)
        {
            var actor = state.Actor;
            var actions = state.Actions;

            if (actions == null || now < state.NextAction || actor.Entity.CastingActionId != 0 || actor.HasPendingAction)
                return;

            var distance = Vector2.Distance(actor.Pos, _targetPosition) - _targetRadius;
            var moving = actor.IsMoving || MustRun(state, now);
            var step = actions.Loop[state.ActionIndex % actions.Loop.Length];
            var id = actions.Caster && moving ? actions.MovingAction :
                actions.Melee && distance > 3 ? actions.DistantAction : step.Id;

            if (id == 0 || !GameDataService.Instance.GetSheet<ActionRow>().TryGetRow(id, out var action))
                return;

            var range = action.Range >= 0 ? action.Range : actions.Melee ? 3 : 25;

            if (distance > range)
                return;

            var castTime = id == step.Id && step.Instant ? 0 : SimActor.CastDuration(action.Cast100ms);

            if (castTime > 0 && (moving || !CanWait(state, now, castTime + 0.3)))
            {
                if (!actions.Caster)
                    return;

                id = actions.MovingAction;

                if (!GameDataService.Instance.GetSheet<ActionRow>().TryGetRow(id, out action) || (action.Cast100ms / 10f) != 0)
                    return;

                castTime = 0;
            }

            if (castTime > 0)
            {
                actor.Cast(id, target: _target, castTime: castTime);
                state.OwnCast = id;
            }
            else
                actor.ExecuteAction(id, _target);

            state.NextAction = now + Math.Max(2.5, castTime) + _random.NextDouble() * 0.12;

            if (id == step.Id)
                state.ActionIndex = (state.ActionIndex + 1) % actions.Loop.Length;
        }

        private void UpdateIdle(State state, double now, bool targetable)
        {
            if (state.Move != null || state.ManualMovement || state.Actor.IsMoving || now < state.NextIdle || state.Options.IdleRadius <= 0)
                return;

            if (state.Actor.RemainingCastTime > 0 || state.Actor.Entity.CastingActionId != 0)
                return;

            state.NextIdle = now + 4 + _random.NextDouble() * 4;
            var angle = Deg(_random.NextDouble() * 360);
            var radius = (float)(state.Options.IdleRadius * (0.3 + _random.NextDouble() * 0.7));
            var position = state.Anchor + new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * radius;

            // 以原站位为锚，不累计漂移；已经在近战范围内时也不因闲逛丢失攻击距离。
            if (targetable && state.Options.AttackTarget && state.Actions?.Melee == true &&
                Vector2.Distance(state.Anchor, _targetPosition) <= _targetRadius + 3 &&
                Vector2.Distance(position, _targetPosition) > _targetRadius + 2.8)
                return;

            var plan = new MovePlan
            {
                Destination = position,
                HoldUntil = now
            };
            plan.Points.AddRange(CreateRoute(state.Actor.Pos, position, state.Options.RouteAngleDegrees, _random));

            // 空闲路线也使用角度绕路，但整条折线必须留在原站位的圆形范围内。
            if (plan.Points.Exists(point => Vector2.Distance(point, state.Anchor) > state.Options.IdleRadius))
            {
                plan.Points.Clear();
                plan.Points.Add(position);
            }

            plan.Arrival = now + TravelTime(state.Actor.Pos, plan);
            plan.Latest = plan.Arrival + 1;
            state.Move = plan;
        }

        private void FaceTarget(SimActor actor)
        {
            if (actor.IsMoving)
                return;

            FaceDirection(actor, _targetPosition - actor.Pos, RunSpeed);
        }

        private static void FaceDirection(SimActor actor, Vector2 direction, byte speed)
        {
            if (direction.LengthSquared() < 0.01f)
                return;

            var heading = (float)Math.Atan2(direction.X, direction.Y);
            var difference = Math.Atan2(Math.Sin(heading - actor.Heading), Math.Cos(heading - actor.Heading));

            if (Math.Abs(difference) > 0.05)
                actor.SendActorMove(actor.Pos3D, heading, speed);
        }

        private void CancelOwnCast(State state)
        {
            if (state.OwnCast == 0)
                return;

            state.Actor.StopTargetedCast();
            state.OwnCast = 0;
        }

        private void QueueTick(bool immediate = false)
        {
            if (_disposed)
                return;

            if (_tick != null)
            {
                // 紧急意图提前唤醒同一个共享更新节点，不额外等待最多 0.1 秒的行为轮询。
                if (!immediate || _tick.Seconds <= _scheduler.ElapsedSeconds || !_tick.Cancel())
                    return;

                _tick = null;
            }

            if (_bossStates.Values.Any(state => state.Mode != EnmityFollowMode.Disabled || state.AiFollowing) ||
                _states.Values.Any(state => _target != null || state.Move != null || state.ManualMovement || state.InCombat ||
                    state.SelectedTarget != 0xE0000000))
                _tick = _scheduler.ScheduleAfter(immediate ? 0 : TickSeconds, _update, "更新模拟战斗与走位",
                    finishOnMechanicFailure: false, scope: _scheduler.RootScope);
        }

        public void Dispose()
        {
            State[] states;

            lock (_gate)
            {
                _disposed = true;
                _tick?.Cancel();
                _tick = null;
                // 角色的读条和原生移动由原有控制器收尾，避免重复清理或打断失败现场的特效。
                states = new List<State>(_states.Values).ToArray();

                foreach (var state in states)
                    state.SprintEffect?.Cancel();

                _states.Clear();
                _bossStates.Clear();
                _target = null;
            }

            foreach (var state in states)
                _sprintEffect?.Invoke(state.Actor, false);
        }
    }
}
