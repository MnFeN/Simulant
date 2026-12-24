using System;
using System.Collections.Generic;
using System.Numerics;
using Simulant.Simulation.Geometry;
using static Simulant.Utils.Maths.Angles;

namespace Simulant.Simulation.Runtime
{
    internal sealed partial class SimActorBehaviorController
    {
        private sealed class MovePlan
        {
            public Vector2 Destination;
            public readonly List<Vector2> Points = new List<Vector2>();
            public Queue<Vector2> RequiredRoute;
            public int Point;
            public double Arrival, NotBefore, Latest, HoldUntil, StageAt;
            public bool Immediate, StageFirst, Arrived, Running, ReturnToMelee, GapClose, GapCloseOnly;
            public byte Speed = RunSpeed;
            public Func<SimPosition> Follow;
            public double SampleFirst, SampleSecond, NorthHeading;
        }

        internal void FollowForMechanic(SimActor actor, Func<SimPosition> destination, double until, double northHeading)
        {
            if (destination == null)
                throw new ArgumentNullException(nameof(destination));

            if (!Finite(until) || until <= _scheduler.ElapsedSeconds)
                throw new ArgumentOutOfRangeException(nameof(until), "跟随结束时间必须为未来的有限时间。");

            lock (_gate)
            {
                if (_disposed || !_states.TryGetValue(actor, out var state) || !actor.IsActive)
                    throw new InvalidOperationException("只有本会话生成的有效网络假玩家可以接收机制跟随意图。");

                var plan = new MovePlan
                {
                    Follow = destination,
                    SampleFirst = _random.NextDouble(),
                    SampleSecond = _random.NextDouble(),
                    NorthHeading = northHeading,
                    Latest = until,
                    HoldUntil = until,
                    Immediate = true
                };
                plan.Destination = SampleFollowTarget(plan);

                if (CanResumeMovement(state, _scheduler.ElapsedSeconds))
                    _movement.Stop(actor);

                SetSprintEffect(state, false);
                CancelOwnCast(state);
                state.Move = plan;
                state.Anchor = plan.Destination;
                state.Initialized = true;
                state.ManualMovement = false;
                QueueTick();
            }
        }

        private static Vector2 SampleFollowTarget(MovePlan plan)
        {
            var target = plan.Follow().Sample(plan.SampleFirst, plan.SampleSecond, plan.NorthHeading);

            if (Math.Abs(target.X) > 1000 || Math.Abs(target.Y) > 1000)
                throw new ArgumentOutOfRangeException(nameof(target), "跟随目的地必须位于网络坐标范围内。");

            return target;
        }

        private void UpdateFollowing(State state, MovePlan plan, double now)
        {
            if (now >= plan.HoldUntil)
            {
                _movement.Stop(state.Actor);
                SetSprintEffect(state, false);
                state.Move = null;
                state.Anchor = state.Actor.Pos;
                state.NextIdle = now + 3;
                return;
            }

            plan.Destination = SampleFollowTarget(plan);
            plan.Points.Clear();
            plan.Points.Add(plan.Destination);
            plan.Point = 0;
            state.Anchor = plan.Destination;
            var position = state.Actor.Pos;
            plan.Arrived = Vector2.Distance(position, plan.Destination) <= SimMovementController.NetworkArrivalTolerance;

            if (plan.Arrived)
            {
                _movement.Stop(state.Actor);
                SetSprintEffect(state, false);
                plan.Speed = RunSpeed;
                return;
            }

            // 目标会随玩家改变，尽力追赶即可；是否赶上由机制按实际位置判断。
            TrySprint(plan, position, now);
            CancelOwnCast(state);
            _movement.FollowNetworkTo(state.Actor, plan.Destination, plan.Speed);
            SetSprintEffect(state, plan.Speed > RunSpeed);
        }

        /// <summary>绝对时间均以会话调度器为基准；保持时间覆盖最后一次相关机制判定。</summary>
        internal void MoveForMechanic(SimActor actor, SimPosition area, double arriveBy, double holdUntil,
            bool urgent, double northHeading, bool gapClose, bool gapCloseOnly = false, IReadOnlyList<Vector2> waypoints = null)
        {
            if (!Finite(arriveBy) || !Finite(holdUntil) || holdUntil < arriveBy)
                throw new ArgumentException("目标时间必须有效，且保持站位的结束时间不能早于目标时间。");

            lock (_gate)
            {
                if (_disposed || !_states.TryGetValue(actor, out var state) || !actor.IsActive)
                    throw new InvalidOperationException("只有本会话生成的有效网络假玩家可以接收机制移动意图。");

                // 取点与相对北只在接收指令时解析一次，后续滑步、转折和截止判断共用同一个终点。
                var destination = area.Sample(_random, northHeading);

                if (Math.Abs(destination.X) > 1000 || Math.Abs(destination.Y) > 1000)
                    throw new ArgumentOutOfRangeException(nameof(area), "移动目的地必须位于网络坐标范围内。");

                // 暂停期间可以接收下一段走位，但只能从击退落点、暂停结束后开始规划。
                var now = Math.Max(_scheduler.ElapsedSeconds, state.SuspendedUntil);
                var position = _movement.PositionAfterKnockback(actor);
                var hasWaypoints = waypoints?.Count > 0;
                // 关闭延迟与紧急意图都直接就位，不让自动读条、滑步、贪刀或绕路推迟移动。
                var immediate = urgent || hasWaypoints || !state.Options.DelayArrival;
                var plan = new MovePlan
                {
                    Destination = destination,
                    Latest = arriveBy,
                    HoldUntil = holdUntil,
                    GapClose = gapClose,
                    GapCloseOnly = gapCloseOnly,
                    Immediate = immediate,
                    NotBefore = immediate ? now : arriveBy - 1,
                    Arrival = immediate ? now : arriveBy - 0.25 - _random.NextDouble() * 0.35
                };
                var origin = position;

                if (!immediate && state.Options.AttackTarget && state.Actions?.Melee == true &&
                    _target != null && _target.IsActive && _target.Entity.IsTargetable && _target.Entity.HP != 0)
                {
                    var center = _target.Pos;
                    var offset = position - center;
                    var destinationOffset = destination - center;
                    var radius = _target.Entity.HitboxRadius + 2;
                    var outside = offset.Length() > radius + 1;

                    if (outside || destinationOffset.Length() > radius + 1)
                    {
                        // 远处先沿当前方向返回最近的近战边缘；圈内则提前靠近下一站位的方向。
                        var staging = center + Vector2.Normalize(outside ? offset : destinationOffset) * radius;

                        // 往返路程、两段更新余量之外，至少留一秒输出，避免刚回来就折返。
                        if (Vector2.Distance(origin, staging) > 0.3f &&
                            now + (Vector2.Distance(origin, staging) + Vector2.Distance(staging, destination)) / 6 + 1.6 < plan.Arrival)
                        {
                            plan.Points.Add(staging);
                            plan.StageFirst = true;
                            origin = staging;
                        }
                    }
                }

                // 即使下一次仍站在原点，只要有空闲也可先回近战，随后再回来处理机制。
                if (!gapCloseOnly && (hasWaypoints || plan.StageFirst ||
                    Vector2.Distance(position, destination) > SimMovementController.NetworkArrivalTolerance))
                {
                    if (hasWaypoints)
                    {
                        foreach (var waypoint in waypoints)
                        {
                            if (!Finite(waypoint.X) || !Finite(waypoint.Y) || Math.Abs(waypoint.X) > 1000 || Math.Abs(waypoint.Y) > 1000)
                                throw new ArgumentOutOfRangeException(nameof(waypoints), "途经点必须位于网络坐标范围内。");
                            plan.Points.Add(waypoint);
                        }
                        plan.Points.Add(destination);
                        plan.RequiredRoute = new Queue<Vector2>(plan.Points);
                    }
                    else
                        plan.Points.AddRange(CreateRoute(origin, destination, immediate ? 0 : state.Options.RouteAngleDegrees, _random));

                    if (plan.StageFirst && now + TravelTime(position, plan) + 1 > plan.Arrival)
                    {
                        plan.Points.Clear();
                        plan.StageFirst = false;
                        plan.Points.AddRange(CreateRoute(position, destination, state.Options.RouteAngleDegrees, _random));
                    }

                    if (!hasWaypoints && now + TravelTime(position, plan) > arriveBy)
                    {
                        plan.Points.Clear();
                        plan.Points.Add(destination);
                        plan.StageFirst = false;
                    }

                    TrySprint(plan, position, now);

                    if (plan.StageFirst)
                    {
                        // 贪刀前也留出各自的反应时间；只使用往返和输出之外的空闲，不挤占机制走位。
                        var spare = Math.Max(0, plan.Arrival - now - TravelTime(position, plan) - 1);
                        plan.StageAt = now + Math.Min(spare, 0.5 + _random.NextDouble() * 1.5);
                    }

                    // 延迟到达只推迟实体自己的出发安排，仍预留更新余量；关闭或紧急时尽早出发。
                    var earliest = now + TravelTime(position, plan);
                    plan.Arrival = Math.Max(earliest, plan.Arrival);
                }
                else
                    plan.Arrived = true;

                if (CanResumeMovement(state, _scheduler.ElapsedSeconds))
                    _movement.Stop(actor);

                if (plan.Speed == RunSpeed || plan.Arrived)
                    SetSprintEffect(state, false);

                state.Move = plan;
                state.Anchor = destination;
                state.Initialized = true;
                state.ManualMovement = false;

                if (plan.Immediate)
                    CancelOwnCast(state);

                QueueTick(plan.Immediate);
            }
        }

        /// <summary>机制站位约束结束后，近战主动回到可攻击距离；不依赖空闲走动的半径与冷却。</summary>
        private void UpdateMeleeReturn(State state, double now)
        {
            if (state.Actions?.Melee != true || state.Move != null || state.ManualMovement || state.Actor.IsMoving)
                return;

            var position = state.Actor.Pos;
            var offset = position - _targetPosition;
            var radius = _targetRadius + 2;

            if (offset.Length() <= radius + 1)
                return;

            var destination = _targetPosition + Vector2.Normalize(offset) * radius;
            var plan = new MovePlan
            {
                Destination = destination,
                Immediate = true,
                ReturnToMelee = true,
                HoldUntil = now
            };
            plan.Points.Add(destination);
            plan.Arrival = now + TravelTime(position, plan);
            plan.Latest = plan.Arrival + 1;
            state.Move = plan;
            // 后续闲逛以新的近战位置为中心，不再回到已经结束的远处机制点。
            state.Anchor = destination;
        }

        private void CancelMeleeApproach(State state, double now)
        {
            var plan = state.Move;
            if (plan == null || !plan.ReturnToMelee && !(plan.StageFirst && plan.Point == 0))
                return;

            _movement.Stop(state.Actor);
            SetSprintEffect(state, false);

            if (plan.ReturnToMelee)
            {
                state.Move = null;
                state.Anchor = state.Actor.Pos;
                state.NextIdle = now + 3;
                return;
            }

            // Boss 已不可攻击，只取消可选的贪刀绕路，保留真正的机制目的地和期限。
            plan.Points.Clear();
            plan.Points.Add(plan.Destination);
            plan.Point = 0;
            plan.StageFirst = false;
        }

        private void UpdateMovement(State state, double now)
        {
            var actor = state.Actor;
            var plan = state.Move;

            if (plan == null)
            {
                if (state.ManualMovement && !actor.IsMoving)
                {
                    state.ManualMovement = false;
                    state.Anchor = actor.Pos;
                    state.NextIdle = now + 4;
                }

                return;
            }

            if (plan.Follow != null)
            {
                UpdateFollowing(state, plan, now);
                return;
            }

            if (TryGapClose(state, plan, now))
                return;

            if (plan.Arrived)
            {
                if (now >= plan.HoldUntil)
                {
                    state.Move = null;
                    state.NextIdle = now + 3 + _random.NextDouble() * 3;
                }

                return;
            }

            if (plan.RequiredRoute != null)
            {
                if (actor.IsMoving)
                    return;
                if (plan.RequiredRoute.Count == 0)
                {
                    plan.Arrived = true;
                    SetSprintEffect(state, false);
                    return;
                }

                // 移动控制器沿路推进队列。被定身打断后，从剩余路线继续。
                plan.Point = plan.Points.Count - plan.RequiredRoute.Count;
                TrySprint(plan, actor.Pos, now);
                _movement.MoveNetworkPath(actor, plan.RequiredRoute, plan.Speed);
                plan.Running = true;
                SetSprintEffect(state, plan.Speed > RunSpeed);
                return;
            }

            var position = actor.Pos;
            if (!actor.IsMoving)
            {
                while (plan.Point < plan.Points.Count && Vector2.Distance(position, plan.Points[plan.Point]) <=
                    SimMovementController.NetworkArrivalTolerance)
                    plan.Point++;

                if (plan.Point == plan.Points.Count)
                {
                    plan.Arrived = true;
                    SetSprintEffect(state, false);
                    return;
                }
            }

            // 到位时间只用于规划和冲刺，迟到也继续赶路；机制是否成功按判定时的实际位置决定。
            // 延迟或原生插值较慢时，先删去可选绕路，再按需要开启冲刺。
            if (plan.Points.Count - plan.Point > 1 && now + TravelTime(position, plan) > plan.Latest - 0.1)
            {
                _movement.Stop(actor);
                plan.Points.Clear();
                plan.Points.Add(plan.Destination);
                plan.Point = 0;
                plan.StageFirst = false;
            }

            if (TrySprint(plan, position, now))
            {
                _movement.Stop(actor);
                CancelOwnCast(state);
            }

            if (actor.IsMoving)
                return;

            var casting = actor.RemainingCastTime;
            var run = MustRun(state, now);
            var slide = !run && state.Actions?.Caster == true &&
                state.OwnCast != 0 && casting > 0 && casting <= SlideSeconds;

            if (!run && !slide)
                return;

            var next = plan.Points[plan.Point];

            // 滑步与提前接近不能绕过延迟到达；最后一段仍由实体等待到合理时刻再完成。
            if (!plan.Immediate && plan.Point == plan.Points.Count - 1 && now + Vector2.Distance(position, next) / (plan.Speed / 10.0) < plan.NotBefore)
                return;

            if (casting > 0 && !slide && casting > SlideSeconds)
                CancelOwnCast(state);

            // 显式技能不由自动行为取消；急迫移动仍可出发，避免自动读条占住机制窗口。
            if (slide)
            {
                var delta = next - position;
                var length = delta.Length();
                var step = Math.Min(length, (float)(6 * SlideSeconds));

                if (step < 0.1)
                    return;

                next = position + delta / length * step;
            }

            if (run && !(plan.StageFirst && plan.Point == 0))
                plan.Running = true;

            _movement.MoveNetworkTo(actor, next, plan.Speed);
            SetSprintEffect(state, plan.Speed > RunSpeed);
        }

        private void SetSprintEffect(State state, bool enabled)
        {
            if (state.Sprinting == enabled)
                return;

            state.Sprinting = enabled;
            state.SprintEffect?.Cancel();

            if (_sprintEffect == null)
                return;

            // 在同一调度线程应用状态，离开行为锁后再进入实体管理，避免锁顺序反转。
            state.SprintEffect = _scheduler.ScheduleAfter(0, () =>
            {
                lock (_gate)
                    if (_disposed || !_states.ContainsKey(state.Actor) || state.Sprinting != enabled)
                        return;

                _sprintEffect(state.Actor, enabled);
            }, enabled ? "显示模拟队员冲刺状态" : "移除模拟队员冲刺状态");
        }

        // 每段移动最多开启一次冲刺；下一条移动指令重新从正常跑速开始。
        private static bool TrySprint(MovePlan plan, Vector2 position, double now)
        {
            if (plan.Speed != RunSpeed || now + TravelTime(position, plan) <= plan.Latest)
                return false;

            plan.Speed = 78;
            plan.Immediate = plan.Running = true;
            plan.StageFirst = false;
            if (plan.RequiredRoute == null)
            {
                plan.Points.Clear();
                plan.Points.Add(plan.Destination);
                plan.Point = 0;
            }
            return true;
        }

        private bool MustRun(State state, double now)
        {
            var plan = state.Move;
            return plan != null && !plan.Arrived && (plan.Immediate || plan.Running || plan.StageFirst && plan.Point == 0 && now >= plan.StageAt ||
                now + TravelTime(state.Actor.Pos, plan) >= plan.Arrival);
        }

        private bool CanWait(State state, double now, double duration)
        {
            var plan = state.Move;
            return plan == null || plan.Arrived || !plan.Immediate && !(plan.StageFirst && plan.Point == 0) &&
                now + duration + TravelTime(state.Actor.Pos, plan) < plan.Arrival;
        }

        private static double TravelTime(Vector2 origin, MovePlan plan)
        {
            double distance = 0;

            for (var i = plan.Point; i < plan.Points.Count; i++)
            {
                distance += Vector2.Distance(origin, plan.Points[i]);
                origin = plan.Points[i];
            }

            // 留出共享更新节点和原生插值的时间；每增加一个转折都多留一次轮询。
            return distance / (plan.Speed / 10.0) + 0.2 * (plan.Points.Count - plan.Point) + 0.2;
        }

        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        /// <summary>先随机初始偏角和左右方向，再逐步回到直达路线；拐点数量随路程增加，偏移始终随距离缩放。</summary>
        internal static Vector2[] CreateRoute(Vector2 origin, Vector2 destination, double angleDegrees, Random random)
        {
            var delta = destination - origin;
            var distance = delta.Length();

            if (angleDegrees <= 0 || distance < 0.5f)
                return new[]
                {
                    destination
                };

            var direction = delta / distance;
            var perpendicular = new Vector2(-direction.Y, direction.X);
            var angle = Deg(random.NextDouble() * angleDegrees);
            var side = random.Next(2) == 0 ? -1 : 1;
            var lead = distance * (0.2 + random.NextDouble() * 0.1);
            var lateral = (float)(lead * Math.Sin(angle) * side);
            var points = new List<Vector2>(4)
            {
                origin + direction * (float)(lead * Math.Cos(angle)) + perpendicular * lateral,
            };

            if (distance >= 5)
                points.Add(origin + direction * (distance * 0.65f) + perpendicular * (lateral * 0.75f));

            if (distance >= 12)
                points.Add(origin + direction * (distance * 0.85f) + perpendicular * (lateral * 0.25f));

            points.Add(destination);

            // 场地边缘不能因为演出绕路超出网络坐标可表达的范围。
            if (points.Exists(point => Math.Abs(point.X) > 1000 || Math.Abs(point.Y) > 1000))
                return new[]
                {
                    destination
                };

            return points.ToArray();
        }
    }
}
