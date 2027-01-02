using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Simulant.Simulation.Geometry;
using static Simulant.Utils.Maths;

namespace Simulant.Simulation.Runtime
{
    internal sealed partial class SimActorBehaviorController
    {
        private sealed class MovePlan
        {
            public Vector2 Destination;
            public readonly List<Vector2> Points = new List<Vector2>();
            public Queue<Vector2> Route;
            public bool HasWaypoints;
            public int Point;
            public double Arrival, NotBefore, Latest, HoldUntil, StageAt;
            public bool Windowed, Immediate, StageFirst, Arrived, Running, ReturnToMelee, GapClose, GapCloseOnly;
            public byte Speed = RunSpeed;
            public ushort SlowPercent;
            public Func<SimPosition> Follow;
            public double SampleFirst, SampleSecond, NorthHeading;

            public MovePlan(SimActor actor)
            {
                SlowPercent = actor.SlowPercent;
            }

            // ActorMove 的跑速单位为 0.1 米/秒，零表示停止移动。
            public byte EffectiveSpeed => (byte)Math.Max(1, Speed * (100 - SlowPercent) / 100);
            public bool ApproachingMelee => StageFirst && Point == 0;

            public void GoDirect()
            {
                Points.Clear();
                Points.Add(Destination);
                Point = 0;
                Route = null;
                StageFirst = false;
            }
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

                var plan = new MovePlan(actor)
                {
                    Follow = destination,
                    SampleFirst = _movementRandom.NextDouble(),
                    SampleSecond = _movementRandom.NextDouble(),
                    NorthHeading = northHeading,
                    Latest = until,
                    HoldUntil = until,
                    Immediate = true
                };
                plan.Destination = SampleFollowTarget(plan);

                if (CanResumeMovement(state, _scheduler.ElapsedSeconds))
                    _movement.StopVoluntary(actor);

                SetSprintEffect(state, false);
                if (!actor.MovementLocked)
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
                _movement.StopVoluntary(state.Actor);
                SetSprintEffect(state, false);
                state.Move = null;
                state.Anchor = _movement.PositionAfterKnockback(state.Actor);
                state.NextIdle = now + 3;
                return;
            }

            plan.Destination = SampleFollowTarget(plan);
            plan.Points.Clear();
            plan.Points.Add(plan.Destination);
            plan.Point = 0;
            state.Anchor = plan.Destination;
            var position = _movement.PositionAfterKnockback(state.Actor);
            plan.Arrived = Distance(position, plan.Destination) <= SimMovementController.NetworkArrivalTolerance;

            if (plan.Arrived)
            {
                // 已发坐标进入容差时，仍让同一段跟随发完终点并等到回写，避免从旧坐标再次起跑。
                if (!_movement.IsMovingTo(state.Actor, plan.Destination))
                    _movement.StopVoluntary(state.Actor);
                SetSprintEffect(state, false);
                plan.Speed = RunSpeed;
                return;
            }

            // 目标会随玩家改变，尽力追赶即可；是否赶上由机制按实际位置判断。
            TrySprint(plan, position, now);
            CancelOwnCast(state);
            _movement.FollowNetworkTo(state.Actor, plan.Destination, plan.EffectiveSpeed);
            SetSprintEffect(state, plan.Speed > RunSpeed);
        }

        /// <summary>绝对时间均以会话调度器为基准；保持时间覆盖最后一次相关机制判定。</summary>
        internal void MoveForMechanic(SimActor actor, SimPosition area, ArrivalWindow arriveBy, double holdUntil,
            bool urgent, double northHeading, bool gapClose, bool gapCloseOnly = false, IReadOnlyList<Vector2> waypoints = null,
            bool straight = false)
        {
            if (!Finite(arriveBy.Latest) || !Finite(holdUntil) || holdUntil < arriveBy.Latest ||
                arriveBy.Earliest is double first && (!Finite(first) || first > arriveBy.Latest))
                throw new ArgumentException("到达和保持时间必须有效，且最早到达 ≤ 最晚到达 ≤ 结束保持。");

            lock (_gate)
            {
                if (_disposed || !_states.TryGetValue(actor, out var state) || !actor.IsActive)
                    throw new InvalidOperationException("只有本会话生成的有效网络假玩家可以接收机制移动意图。");

                // 取点与相对北只在接收指令时解析一次，后续滑步、转折和截止判断共用同一个终点。
                var destination = area.Sample(_movementRandom, northHeading);

                if (Math.Abs(destination.X) > 1000 || Math.Abs(destination.Y) > 1000)
                    throw new ArgumentOutOfRangeException(nameof(area), "移动目的地必须位于网络坐标范围内。");

                // 暂停期间可以接收下一段走位，但只能从击退落点、暂停结束后开始规划。
                var now = Math.Max(_scheduler.ElapsedSeconds, state.SuspendedUntil);
                var position = _movement.PositionAfterKnockback(actor);
                var hasWaypoints = waypoints?.Count > 0;
                // 关闭延迟与紧急意图都直接就位，不让自动读条、滑步、贪刀或绕路推迟移动。
                var immediate = urgent || !state.Actor.BehaviorOptions.DelayArrival;
                straight |= immediate;
                var fraction = immediate ? 0 : _movementRandom.NextDouble();
                var plan = new MovePlan(actor)
                {
                    Destination = destination,
                    Latest = arriveBy.Latest,
                    HoldUntil = holdUntil,
                    HasWaypoints = hasWaypoints,
                    GapClose = gapClose,
                    GapCloseOnly = gapCloseOnly,
                    Immediate = immediate,
                    Windowed = !immediate && arriveBy.Earliest.HasValue,
                    NotBefore = arriveBy.Earliest ?? arriveBy.Latest - 1
                };

                var earliest = now;
                var returnNow = false;
                if (!immediate && !hasWaypoints && state.Actor.BehaviorOptions.AttackTarget && state.Actions?.Melee == true &&
                    state.Target?.IsActive == true && state.Target.Entity.IsTargetable && state.Target.Entity.Hp != 0)
                {
                    var center = state.Target.Pos;
                    var radius = state.Target.Entity.HitboxRadius + 2;
                    var outside = Distance(center, position) > radius + 1;
                    var leaving = Distance(center, destination) > radius + 1;

                    if (outside || leaving)
                    {
                        var staging = straight
                            ? MeleePointOnLine(position, destination, center, radius)
                            : center + Polar(radius, center.HeadingTo(outside ? position : destination));
                        if (staging.HasValue)
                            PlanMeleeApproach(plan, position, staging.Value, outside, now, fraction);
                    }

                    // 需要离开攻击范围时，把到位时间放在允许区间的最后半秒。
                    if (leaving && (!outside || plan.StageFirst))
                        earliest = plan.Latest - 0.5;

                    // 终点已能攻击，但直线可能停在 R+2 之外。此时直接回到终点，仍遵守最早到达时间。
                    returnNow = outside && !leaving && !plan.StageFirst;
                    if (returnNow)
                        plan.NotBefore = arriveBy.Earliest ?? now;
                }

                // 即使下一次仍站在原点，只要有空闲也可先回近战，随后再回来处理机制。
                if (!gapCloseOnly && (hasWaypoints || plan.StageFirst ||
                    Distance(position, destination) > SimMovementController.NetworkArrivalTolerance))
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
                    }
                    else if (straight || plan.StageFirst || returnNow)
                        plan.Points.Add(destination);
                    else
                        plan.Points.AddRange(CreateRoute(position, destination, state.Actor.BehaviorOptions.RouteAngleDegrees, _movementRandom));

                    if (!hasWaypoints && now + TravelTime(position, plan) > plan.Latest)
                        plan.GoDirect();

                    TrySprint(plan, position, now);

                    var reachable = Math.Max(earliest, now + TravelTime(position, plan));
                    plan.Arrival = immediate || returnNow ? reachable : Math.Max(reachable, arriveBy.Sample(fraction, reachable));
                }
                else
                    plan.Arrived = true;

                if (CanResumeMovement(state, _scheduler.ElapsedSeconds))
                    _movement.StopVoluntary(actor);

                if (plan.Speed == RunSpeed || plan.Arrived)
                    SetSprintEffect(state, false);

                state.Move = plan;
                state.Anchor = destination;
                state.Initialized = true;
                state.ManualMovement = false;

                if (plan.Immediate && !actor.MovementLocked)
                    CancelOwnCast(state);

                QueueTick(plan.Immediate || returnNow || plan.StageFirst && plan.StageAt <= now);
            }
        }

        // 只在原线段上停留。横穿目标圈时取靠近终点的交点。
        private static Vector2? MeleePointOnLine(Vector2 position, Vector2 destination, Vector2 center, float radius)
        {
            var delta = destination - position;
            if (delta.Length() <= SimMovementController.NetworkArrivalTolerance)
                return null;

            var offset = position - center;
            var roots = Utils.EquationHelper.SolveQuadratic(delta.LengthSquared(), 2 * Vector2.Dot(offset, delta),
                offset.LengthSquared() - radius * radius);
            if (!roots.HasValue)
                return null;

            var (enter, exit) = roots.Value;
            var t = exit < 1 ? exit : enter;
            if (t <= 0 || t >= 1)
                return null;
            return position + delta * (float)t;
        }

        // 圈外立即回近战，圈内提前靠向分散方向。两段路程外留 0.5 秒给坐标同步和走位轮询。
        private static void PlanMeleeApproach(MovePlan plan, Vector2 position, Vector2 staging, bool outside, double now, double fraction)
        {
            var approach = Distance(position, staging);
            var spare = plan.Latest - now - (approach + Distance(staging, plan.Destination)) / (plan.EffectiveSpeed / 10.0) - 0.5;
            if (spare <= 0 || approach <= SimMovementController.NetworkArrivalTolerance)
                return;

            plan.Points.Add(staging);
            plan.StageFirst = true;
            // 两段按可用时间分别起跑，避免单时限走位再为两段重复扣除同步余量。
            plan.Windowed = true;
            plan.StageAt = outside ? now : now + Math.Min(spare / 2, 0.5 + fraction * 1.5);
        }

        /// <summary>机制站位约束结束后，近战主动回到可攻击距离；不依赖空闲走动的半径与冷却。</summary>
        private void UpdateMeleeReturn(State state, double now, TargetSnapshot target)
        {
            if (state.Actions?.Melee != true || state.Move != null || state.ManualMovement || state.Actor.IsMoving)
                return;

            var position = _movement.PositionAfterKnockback(state.Actor);
            var radius = target.Radius + 2;

            if (Distance(position, target.Position) <= radius + 1)
                return;

            var destination = target.Position + Polar(radius, target.Position.HeadingTo(position));
            var plan = new MovePlan(state.Actor)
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
            if (plan == null || !plan.ReturnToMelee && !plan.ApproachingMelee)
                return;

            _movement.StopVoluntary(state.Actor);
            SetSprintEffect(state, false);

            if (plan.ReturnToMelee)
            {
                state.Move = null;
                state.Anchor = _movement.PositionAfterKnockback(state.Actor);
                state.NextIdle = now + 3;
                return;
            }

            // 换目标或无法继续攻击时，只取消贪刀绕路，保留机制目的地和期限。
            plan.GoDirect();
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
                    state.Anchor = _movement.PositionAfterKnockback(actor);
                    state.NextIdle = now + 4;
                }

                return;
            }

            if (plan.SlowPercent != actor.SlowPercent)
            {
                plan.SlowPercent = actor.SlowPercent;
                _movement.UpdateRunSpeed(actor, plan.EffectiveSpeed);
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

            var moving = actor.IsMoving;
            // 必经路线和按区间安排的连续移动只在起跑时决定是否冲刺。终点包发出后等待位置同步。
            if (moving && (plan.HasWaypoints || plan.Windowed || _movement.IsMovingTo(actor, plan.Destination, requireSent: true)))
                return;

            // 连续移动与行为层共用剩余点队列。定身打断后，从尚未发出的路段继续。
            if (plan.Route != null)
            {
                plan.Point = plan.Points.Count - plan.Route.Count;
                if (!moving)
                    plan.Route = null;
            }

            var position = _movement.PositionAfterKnockback(actor, plan.Route);
            if (!moving)
            {
                while (!plan.HasWaypoints && plan.Point < plan.Points.Count &&
                    Distance(position, plan.Points[plan.Point]) <= SimMovementController.NetworkArrivalTolerance)
                    plan.Point++;

                if (plan.Point == plan.Points.Count)
                {
                    plan.Arrived = true;
                    SetSprintEffect(state, false);
                    return;
                }
            }

            // 只裁掉可选的绕路，保留指定的必经点。迟到后仍按实际站位判定。
            var shortcut = !plan.HasWaypoints && plan.Points.Count - plan.Point > 1 &&
                now + TravelTime(position, plan) > plan.Latest - 0.1;
            if (shortcut)
                plan.GoDirect();

            if (TrySprint(plan, position, now))
                CancelOwnCast(state);
            else if (moving && !shortcut)
                return;
            else if (moving && !plan.Running)
                _movement.StopVoluntary(actor);

            var casting = actor.RemainingCastTime;
            var run = MustRun(state, now);
            var slide = !run && !plan.HasWaypoints && state.Actions?.Caster == true &&
                state.OwnCast != 0 && casting > 0 && casting <= SlideSeconds;

            if (!run && !slide)
                return;

            var next = plan.Points[plan.Point];

            // 随机绕路按整条折线限制最早到达。必经路线已按完整路程和同步余量安排起跑。
            // 滑步和贪刀可提前移动，但不能因此提前跑到终点。
            if (!plan.Immediate && !plan.HasWaypoints && !plan.ApproachingMelee &&
                (!slide || plan.Point == plan.Points.Count - 1) && now + RunTime(position, plan) < plan.NotBefore)
                return;

            if (casting > 0 && !slide && casting > SlideSeconds)
                CancelOwnCast(state);

            // 显式技能不由自动行为取消；急迫移动仍可出发，避免自动读条占住机制窗口。
            if (slide)
            {
                var delta = next - position;
                var length = delta.Length();
                var step = Math.Min(length, (float)(plan.EffectiveSpeed / 10.0 * SlideSeconds));

                if (step < 0.1)
                    return;

                next = position + delta / length * step;
            }

            if (run && !plan.ApproachingMelee)
                plan.Running = true;

            if (plan.HasWaypoints || plan.Running && plan.Points.Count - plan.Point > 1)
            {
                plan.Route = new Queue<Vector2>(plan.Points.Skip(plan.Point));
                _movement.MoveNetworkPath(actor, plan.Route, plan.EffectiveSpeed);
            }
            else
                _movement.FollowNetworkTo(actor, next, plan.EffectiveSpeed);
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
            if (plan.Speed != RunSpeed)
                return false;

            // 显式区间允许抽到截止时刻，等待起跑的一次行为轮询不应触发冲刺。
            if (now + TravelTime(position, plan) <= plan.Latest + (plan.Windowed ? TickSeconds : 0))
                return false;

            plan.Speed = 78;
            plan.Immediate = plan.Running = true;
            if (!plan.HasWaypoints)
                plan.GoDirect();
            return true;
        }

        private bool MustRun(State state, double now)
        {
            var plan = state.Move;
            return plan != null && !plan.Arrived && (plan.Immediate || plan.Running || plan.ApproachingMelee && now >= plan.StageAt ||
                now + TravelTime(_movement.PositionAfterKnockback(state.Actor), plan) >= plan.Arrival);
        }

        private bool CanWait(State state, double now, double duration)
        {
            var plan = state.Move;
            return plan == null || plan.Arrived || !plan.Immediate && !plan.ApproachingMelee &&
                now + duration + TravelTime(_movement.PositionAfterKnockback(state.Actor), plan) < plan.Arrival;
        }

        private static double TravelTime(Vector2 origin, MovePlan plan)
        {
            var duration = RunTime(origin, plan);
            // 随机拐点连续通过。近战先到攻击位置再择时离开，仍需等第一次到位。
            if (plan.Windowed)
                return duration + (plan.ApproachingMelee ? 0.2 : 0);

            // 单个截止时刻保留终点同步和轮询余量，指定途经点沿用原有的时间安排。
            return duration + (plan.HasWaypoints ? 0.2 * (plan.Points.Count - plan.Point) + 0.2 : 0.4);
        }

        private static double RunTime(Vector2 origin, MovePlan plan)
        {
            double distance = 0;
            for (var i = plan.Point; i < plan.Points.Count; i++)
            {
                distance += Distance(origin, plan.Points[i]);
                origin = plan.Points[i];
            }

            return distance / (plan.EffectiveSpeed / 10.0);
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
            var right = direction.RotateDir(-1, 4);
            var angle = (random.NextDouble() * angleDegrees).Deg();
            var side = random.Next(2) == 0 ? -1 : 1;
            var lead = distance * (0.2 + random.NextDouble() * 0.1);
            var leadOffset = Polar(lead, side * angle);
            var points = new List<Vector2>(4)
            {
                origin + direction * leadOffset.Y + right * leadOffset.X,
            };

            if (distance >= 5)
                points.Add(origin + direction * (distance * 0.65f) + right * (leadOffset.X * 0.75f));

            if (distance >= 12)
                points.Add(origin + direction * (distance * 0.85f) + right * (leadOffset.X * 0.25f));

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
