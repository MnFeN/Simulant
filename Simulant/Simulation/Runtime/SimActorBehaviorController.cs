using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ActionRow = Lumina.Excel.Sheets.Action;
using static Simulant.Utils.Maths;

namespace Simulant.Simulation.Runtime
{
    /// <summary>会话内假玩家共用一个低频更新节点；机制意图优先，技能和走动只修饰表现。</summary>
    internal sealed partial class SimActorBehaviorController : IDisposable
    {
        private sealed class State
        {
            public SimActor Actor, Target;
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

        private struct TargetSnapshot
        {
            public bool Active, Targetable;
            public Vector2 Position;
            public float Radius;
        }

        private readonly object _gate = new object();
        private readonly Dictionary<SimActor, State> _states = new Dictionary<SimActor, State>();
        private readonly SimScheduler _scheduler;
        private readonly SimMovementController _movement;
        private readonly Random _random;
        // 机制移动只在收到指令时取样，攻击和闲逛的轮询次数不影响下一次取点。
        private readonly Random _movementRandom;
        private readonly Action _update;
        private readonly Action<SimActor, bool> _sprintEffect;
        private SimScheduledAction _tick;
        // 单人练习没有假玩家，且预设可能在网络队员就绪前先选定全队目标。
        private SimActor _defaultTarget;
        private readonly Dictionary<SimActor, TargetSnapshot> _targets = new Dictionary<SimActor, TargetSnapshot>();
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
            _movementRandom = new Random(_random.Next());
        }

        internal void Add(SimActor actor, SimActorBehaviorOptions options)
        {
            lock (_gate)
            {
                if (_disposed)
                    return;

                var copy = options.Copy();
                _states.Add(actor, new State
                {
                    Actor = actor,
                    Target = _defaultTarget,
                    Actions = SimJobActions.For(actor.Job),
                    NextAction = _scheduler.ElapsedSeconds + _random.NextDouble() * 2.5
                });
                actor.BehaviorOptions = copy;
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
                    actor.BehaviorOptions = copy;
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
                    return _states.Count == 0
                        ? _defaultTarget?.IsActive == true
                        : _states.Values.Any(state => state.Target?.IsActive == true);
            }
        }

        internal void SetTarget(SimActor target, SimActor member = null)
        {
            lock (_gate)
            {
                if (_disposed)
                    return;

                if (member == null)
                    _defaultTarget = target;

                foreach (var state in _states.Values)
                {
                    if (state.Target == target || member != null && member != state.Actor)
                        continue;

                    state.Target = target;
                    CancelOwnCast(state);
                    CancelMeleeApproach(state, _scheduler.ElapsedSeconds);
                    state.NextRefresh = 0;
                    state.NextFacing = 0;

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

        internal void CancelOwnCast(SimActor actor)
        {
            lock (_gate)
                if (_states.TryGetValue(actor, out var state))
                    CancelOwnCast(state);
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

        /// <summary>击退轨迹发完时立即检查排队的走位，仍遵守独立的眩晕和移动限制。</summary>
        internal void ResumeAfterKnockback()
        {
            lock (_gate)
                QueueTick(immediate: true);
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

                // 每轮只读取一次同一目标的原生状态和位置。
                _targets.Clear();
                foreach (var state in _states.Values)
                {
                    var actor = state.Actor;

                    if (!actor.IsActive)
                        continue;

                    if (actor.MovementLocked && state.Move != null)
                        state.Move.Running = false;

                    if (!CanResumeMovement(state, now))
                        continue;

                    if (!state.Initialized)
                    {
                        state.Anchor = _movement.PositionAfterKnockback(actor);
                        state.Initialized = true;
                        state.NextIdle = now + 3 + _random.NextDouble() * 3;
                    }

                    if (actor.Entity.Hp == 0)
                    {
                        CancelOwnCast(state);
                        _movement.Stop(actor);
                        SetSprintEffect(state, false);
                        continue;
                    }

                    var target = ReadTarget(state.Target);
                    if (!target.Targetable || !state.Actor.BehaviorOptions.AttackTarget)
                        CancelMeleeApproach(state, now);

                    if (!actor.MovementLocked)
                        UpdateMovement(state, now);

                    RefreshCombat(state, now, target);

                    if (!target.Active)
                    {
                        CancelOwnCast(state);
                        continue;
                    }

                    if (target.Targetable && state.Actor.BehaviorOptions.AttackTarget)
                    {
                        if (!actor.MovementLocked)
                        {
                            UpdateMeleeReturn(state, now, target);

                            if (now >= state.NextFacing && !actor.IsMoving)
                            {
                                var position = _movement.PositionAfterKnockback(actor);
                                FaceDirection(actor, target.Position - position, RunSpeed, position);
                                state.NextFacing = now + 0.5;
                            }
                        }

                        if (!actor.ActionsLocked)
                            UpdateAction(state, now, target);
                    }
                    else
                        CancelOwnCast(state);

                    if (!actor.MovementLocked)
                        UpdateIdle(state, now, target);
                }

                QueueTick();
            }
        }

        private TargetSnapshot ReadTarget(SimActor target)
        {
            if (target == null)
                return default;

            if (!_targets.TryGetValue(target, out var snapshot))
            {
                snapshot.Active = target.IsActive;
                snapshot.Targetable = snapshot.Active && target.Entity.IsTargetable && target.Entity.Hp != 0;
                if (snapshot.Targetable)
                {
                    snapshot.Position = target.Pos;
                    snapshot.Radius = target.Entity.HitboxRadius;
                }
                _targets.Add(target, snapshot);
            }
            return snapshot;
        }

        // 假队员按发出的击退轨迹恢复自主行为，不把客户端插值延迟叠加到控制时间上。
        private bool CanResumeMovement(State state, double now)
            => now >= state.SuspendedUntil && !_movement.IsKnockingBack(state.Actor);

        private void RefreshCombat(State state, double now, TargetSnapshot target)
        {
            // 原生调用只在入战、目标或拔刀状态需要改变时发送，不重复刷相同的收包操作。
            var selected = target.Targetable && state.Actor.BehaviorOptions.AttackTarget ? state.Target.Id : 0xE0000000u;

            if (state.SelectedTarget != selected)
            {
                state.Actor.Entity.SetNetworkTarget(selected == 0xE0000000 ? null : state.Target.Entity);
                state.SelectedTarget = selected;
            }

            if (state.InCombat != target.Active)
            {
                state.Actor.Entity.ActorControl(ActorControlCategory.SetBattle, target.Active ? 1u : 0u);
                state.InCombat = target.Active;
            }

            if (now < state.NextRefresh)
                return;

            state.NextRefresh = now + 1;

            if (target.Active && !state.Actor.Entity.IsWeaponDrawn)
                // Sapphire Chara::setStance：Active=1，第二参数固定为 1。
                state.Actor.Entity.ActorControl(ActorControlCategory.ToggleWeapon, 1, 1);
        }

        private void UpdateAction(State state, double now, TargetSnapshot target)
        {
            var actor = state.Actor;
            var actions = state.Actions;

            if (actions == null || now < state.NextAction || actor.Entity.CastingActionId != 0 || actor.HasPendingAction)
                return;

            var distance = Distance(actor.Pos, target.Position) - target.Radius;
            // 定身时保留走位计划，排队的路线不影响当前读条。
            var moving = !actor.MovementLocked && (actor.IsMoving || MustRun(state, now));
            var step = actions.Loop[state.ActionIndex % actions.Loop.Length];
            var skill = actions.Caster && moving ? actions.MovingAction :
                actions.Melee && distance > 3 ? actions.DistantAction : step;

            if (skill.Id == 0 || !GameDataService.Instance.GetSheet<ActionRow>().TryGetRow(skill.Id, out var action))
                return;

            var range = action.Range >= 0 ? action.Range : actions.Melee ? 3 : 25;

            if (distance > range)
                return;

            var castTime = skill.CastTimeOverride ?? SimActor.CastDuration(action.Cast100ms);

            if (castTime > 0 && (moving || !actor.MovementLocked && !CanWait(state, now, castTime + 0.3)))
            {
                if (!actions.Caster)
                    return;

                skill = actions.MovingAction;

                if (!GameDataService.Instance.GetSheet<ActionRow>().TryGetRow(skill.Id, out action) || (action.Cast100ms / 10f) != 0)
                    return;

                castTime = 0;
            }

            if (castTime > 0)
            {
                actor.Cast(skill, target: state.Target);
                state.OwnCast = skill.Id;
            }
            else
                actor.Execute(skill, target: state.Target);

            state.NextAction = now + Math.Max(2.5, castTime) + _random.NextDouble() * 0.12;

            if (skill.Id == step.Id)
                state.ActionIndex = (state.ActionIndex + 1) % actions.Loop.Length;
        }

        private void UpdateIdle(State state, double now, TargetSnapshot target)
        {
            if (state.Move != null || state.ManualMovement || state.Actor.IsMoving || now < state.NextIdle || state.Actor.BehaviorOptions.IdleRadius <= 0)
                return;

            if (state.Actor.RemainingCastTime > 0 || state.Actor.Entity.CastingActionId != 0)
                return;

            state.NextIdle = now + 4 + _random.NextDouble() * 4;
            var heading = π / 2 - _random.NextDouble() * π2;
            var radius = state.Actor.BehaviorOptions.IdleRadius * (0.3 + _random.NextDouble() * 0.7);
            var position = state.Anchor + Polar(radius, heading);

            // 以原站位为锚，不累计漂移；已经在近战范围内时也不因闲逛丢失攻击距离。
            if (target.Targetable && state.Actor.BehaviorOptions.AttackTarget && state.Actions?.Melee == true &&
                Distance(state.Anchor, target.Position) <= target.Radius + 3 &&
                Distance(position, target.Position) > target.Radius + 2.8)
                return;

            var plan = new MovePlan(state.Actor)
            {
                Destination = position,
                HoldUntil = now
            };
            plan.Points.AddRange(CreateRoute(state.Actor.Pos, position, state.Actor.BehaviorOptions.RouteAngleDegrees, _random));

            // 空闲路线也使用角度绕路，但整条折线必须留在原站位的圆形范围内。
            if (plan.Points.Exists(point => Distance(point, state.Anchor) > state.Actor.BehaviorOptions.IdleRadius))
            {
                plan.Points.Clear();
                plan.Points.Add(position);
            }

            plan.Arrival = now + TravelTime(state.Actor.Pos, plan);
            plan.Latest = plan.Arrival + 1;
            state.Move = plan;
        }

        private static void FaceDirection(SimActor actor, Vector2 direction, byte speed, Vector2? position = null)
        {
            if (direction.LengthSquared() < 0.01f)
                return;

            var heading = (float)direction.Heading();
            if (AngleBetween(actor.Heading, heading) > 0.05)
                actor.ActorMove(position.HasValue ? new Vector3(position.Value, actor.Pos3D.Z) : actor.Pos3D, heading, speed);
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

            if (_bossStates.Count != 0 ||
                _states.Values.Any(state => state.Target != null || state.Move != null || state.ManualMovement || state.InCombat ||
                    state.SelectedTarget != 0xE0000000))
                _tick = _scheduler.ScheduleAfter(immediate ? 0 : TickSeconds, _update, "更新模拟战斗与走位");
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
                _defaultTarget = null;
                _targets.Clear();
            }

            foreach (var state in states)
                _sprintEffect?.Invoke(state.Actor, false);
        }
    }
}
