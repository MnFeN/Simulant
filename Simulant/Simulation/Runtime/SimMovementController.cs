using Simulant.Simulation.Timeline;
using Simulant.Game.FFCS.Client.Game.Network;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using static Simulant.Utils.Maths;

namespace Simulant.Simulation.Runtime
{
    /// <summary>通过一个调度节点更新所有移动中的角色。没有角色移动时不安排更新。</summary>
    internal sealed class SimMovementController : IDisposable
    {
        private sealed class Movement
        {
            public SimActor Actor;
            public Vector2 Target;
            public float Speed;
            public bool FaceMovement;
            public double UpdatedAt;
            public ushort? AnimationId;
            public long AnimationVersion;
            public bool AnimationFinished;
            public bool Arrived;
            public Action OnArrived;
            public bool Network;
            public byte SpeedParam;
            public bool NetworkStarted;
            public Vector2 NetworkOrigin;
            public Vector2 NetworkLastSent;
            public double NetworkLastSentAt;
            public double NetworkDuration;
            public bool NetworkDestinationSent;
            public double NextPollAt;
            public bool Stopping;
            public bool Knockback;
            public bool FromKnockback;
            public bool EnmityPursuit;
            public float? FixedHeading;
            public Queue<Vector2> Route;
            public bool Landed => Knockback && NetworkDestinationSent;
        }

        private const double TickIntervalSeconds = 0.016;
        private const double NetworkPollIntervalSeconds = 0.1;
        // 远端角色的击退位置按每秒三次的频率同步。
        private const double KnockbackPacketIntervalSeconds = 1.0 / 3;
        // 坐标量化在水平面的误差小于 2.2 厘米；不得用十厘米的提前完成吞掉机制边界余量。
        internal const float NetworkArrivalTolerance = 0.025f;
        private readonly object _gate = new object();
        private readonly SimScheduler _scheduler;
        private readonly Action _onTick;
        private readonly List<Movement> _moving = new List<Movement>();
        private SimScheduledAction _tick;
        private double _tickDueAt;
        private readonly double _networkTimeoutSeconds;
        private bool _disposed;

        internal bool HasPendingCleanup
        {
            get
            {
                lock (_gate)
                {
                    foreach (var movement in _moving)
                        if (_disposed || movement.Stopping)
                            return true;

                    return false;
                }
            }
        }

        public SimMovementController(SimScheduler scheduler, double networkTimeoutSeconds = 30)
        {
            _scheduler = scheduler ?? throw new ArgumentNullException(nameof(scheduler));

            if (double.IsNaN(networkTimeoutSeconds) || double.IsInfinity(networkTimeoutSeconds) || networkTimeoutSeconds <= 0)
                throw new ArgumentOutOfRangeException(nameof(networkTimeoutSeconds));

            _networkTimeoutSeconds = networkTimeoutSeconds;
            _onTick = Tick;
        }

        public void MoveTo(SimActor actor, Vector2 target, float speed = 6, bool faceMovement = true,
            ushort? animationId = null, Action onArrived = null)
        {
            if (actor == null)
                throw new ArgumentNullException(nameof(actor));

            ValidatePosition(target, nameof(target));
            ValidateSpeed(speed);

            if (animationId == 0)
                throw new ArgumentOutOfRangeException(nameof(animationId), "移动动画编号必须为正数；不控制动画时请省略该参数。");

            ValidateCallback(onArrived);

            lock (_gate)
            {
                if (_disposed)
                    throw new ObjectDisposedException(nameof(SimMovementController));

                if (actor.MovementLocked)
                    return;

                StopCore(actor);

                if (!actor.IsActive)
                {
                    CancelIdleTick();
                    return;
                }

                var movement = new Movement
                {
                    Actor = actor,
                    Target = target,
                    Speed = speed,
                    FaceMovement = faceMovement,
                    UpdatedAt = _scheduler.ElapsedSeconds,
                    AnimationId = animationId,
                    OnArrived = onArrived
                };
                _moving.Add(movement);

                try
                {
                    QueueTick();
                }
                catch
                {
                    _moving.Remove(movement);
                    throw;
                }
            }
        }

        public void MoveNetworkTo(SimActor actor, Vector2 target, byte speedParam = 30, Action onArrived = null)
            => StartNetworkMovement(actor, target, speedParam / 10f, speedParam, false, onArrived);

        internal void MoveNetworkPath(SimActor actor, Queue<Vector2> route, byte speedParam)
            => StartNetworkMovement(actor, route.Peek(), speedParam / 10f, speedParam, false, null, route: route);

        internal void FollowNetworkTo(SimActor actor, Vector2 target, byte speedParam)
            => StartNetworkMovement(actor, target, speedParam / 10f, speedParam, false, null, retarget: true);

        /// <summary>途中变速从上次发出的位置接续，保留尚未经过的途经点。</summary>
        internal void UpdateRunSpeed(SimActor actor, byte speedParam)
        {
            lock (_gate)
            {
                var index = Find(actor);
                if (index < 0)
                    return;

                var movement = _moving[index];
                if (movement.NetworkDestinationSent || movement.Knockback)
                    return;
                movement.SpeedParam = speedParam;
                movement.Speed = speedParam / 10f;
                if (movement.NetworkStarted)
                    BeginNetworkLeg(movement, movement.NetworkLastSent, movement.NetworkLastSentAt);
            }
        }

        internal void PursueEnmity(SimActor actor, Vector2 target, byte speedParam, float heading)
            => StartNetworkMovement(actor, target, speedParam / 10f, speedParam, false, null,
                retarget: true, enmityPursuit: true, fixedHeading: heading);

        internal bool CanPursueEnmity(SimActor actor)
        {
            lock (_gate)
            {
                var index = Find(actor);
                return index < 0 || _moving[index].EnmityPursuit;
            }
        }

        internal void StopEnmityPursuit(SimActor actor)
        {
            lock (_gate)
            {
                var index = Find(actor);
                if (index >= 0 && _moving[index].EnmityPursuit)
                    Stop(actor);
            }
        }

        /// <summary>技能突进单独按演出时长同步位移，不使用普通跑步的冲刺速度上限。</summary>
        internal void DashTo(SimActor actor, Vector2 target, float duration)
        {
            ValidateSpeed(duration);
            var speed = Distance(PositionAfterKnockback(actor), target) / duration;
            ValidateSpeed(speed);
            StartNetworkMovement(actor, target, speed, (byte)Math.Max(1, Math.Min(255, speed * 10)), false, null);
        }

        internal void Knockback(SimActor actor, float heading, float distance, float duration,
            Vector2? center, Vector2? networkDestination)
        {
            if (actor == null)
                throw new ArgumentNullException(nameof(actor));

            if (float.IsNaN(heading) || float.IsInfinity(heading))
                throw new ArgumentOutOfRangeException(nameof(heading), "击退方向必须为有限数。");

            ValidateSpeed(distance);
            ValidateSpeed(duration);
            var speed = distance / duration;
            ValidateSpeed(speed);
            var slot = actor.Entity.Identity.Slot;
            var network = slot >= 2 && slot < 200 && (slot & 1) == 0;
            // 所有击退只在应用时读取一次当前位置；径向方向与终点共用，禁止使用历史判定快照。
            var position = actor.Pos;
            if (center.HasValue)
            {
                ValidatePosition(center.Value, nameof(center));
                var direction = position - center.Value;
                heading = (float)direction.Heading();
            }
            var target = network && networkDestination.HasValue ? networkDestination.Value : position + Polar(distance, heading);
            ValidatePosition(target, nameof(target));

            if (network && (Math.Abs(target.X) > 1000 || Math.Abs(target.Y) > 1000))
                throw new ArgumentOutOfRangeException(nameof(distance), "击退落点超出了移动包的坐标范围。");

            // 保留已有的更长眩晕；新走位可在暂停期间排队，但不能覆盖击退轨迹。
            actor.SuspendBehavior(duration);

            if (network)
                StartNetworkMovement(actor, target, speed, (byte)Math.Max(1, Math.Min(255, speed * 10)), true, null);
            else
            {
                actor.Entity.Knockback(heading, distance, duration);
                _scheduler.TrackNativePresentation(duration);
            }
        }

        private void StartNetworkMovement(SimActor actor, Vector2 target, float speed, byte speedParam,
            bool knockback, Action onArrived, bool retarget = false, bool enmityPursuit = false, float? fixedHeading = null,
            Queue<Vector2> route = null)
        {
            if (actor == null)
                throw new ArgumentNullException(nameof(actor));

            ValidatePosition(target, nameof(target));

            if (Math.Abs(target.X) > 1000 || Math.Abs(target.Y) > 1000)
                throw new ArgumentOutOfRangeException(nameof(target), "网络移动目标必须位于移动包可表示的坐标范围内（-1000 至 1000）。");

            if (speedParam == 0)
                throw new ArgumentOutOfRangeException(nameof(speedParam), "网络移动速度参数不能为零；停止移动请调用 StopMoving。");

            ValidateCallback(onArrived);
            var slot = actor.Entity.Identity.Slot;

            if (slot < 2 || slot >= 200 || (slot & 1) != 0)
                throw new InvalidOperationException("网络移动只支持网络角色表中的角色，不能用于自身玩家或本地备用实体。");

            lock (_gate)
            {
                if (_disposed)
                    throw new ObjectDisposedException(nameof(SimMovementController));

                if (!actor.IsActive)
                    throw new InvalidOperationException("不能移动已经失效或解除关联的角色。");

                if (actor.MovementLocked && !knockback)
                    return;

                var index = Find(actor);
                if (enmityPursuit && index >= 0 && !_moving[index].EnmityPursuit)
                    return;

                if (retarget && index >= 0)
                {
                    var current = _moving[index];

                    if (current.Network && current.EnmityPursuit == enmityPursuit && !current.Knockback &&
                        !current.Stopping && !current.Arrived && current.OnArrived == null)
                    {
                        // 绕路中途改为直达或冲刺时，从最后发出的位置接续，舍弃原来的后续拐点。
                        current.Route = null;
                        current.FixedHeading = fixedHeading;
                        if (current.Target == target && current.SpeedParam == speedParam)
                            return;

                        if (current.NetworkStarted)
                        {
                            // 沿最后已发位置继续，保留尚未发出的行走时间；不能每次更新目标都停下重启首包。
                            current.NetworkOrigin = current.NetworkLastSent;
                            current.UpdatedAt = current.NetworkDestinationSent ? _scheduler.ElapsedSeconds : current.NetworkLastSentAt;
                            current.NetworkDuration = Distance(current.NetworkOrigin, target) / speed;
                            current.NetworkDestinationSent = false;
                        }

                        current.Target = target;
                        current.Speed = speed;
                        current.SpeedParam = speedParam;
                        return;
                    }
                }

                // 击退终点已发出时，直接从落点接下一段。此时客户端可能还停在半空，不能用它的坐标发停止包。
                var landing = index >= 0 && _moving[index].Landed ? _moving[index] : null;
                if (landing == null)
                    StopCore(actor);
                else
                    _moving.RemoveAt(index);

                var movement = new Movement
                {
                    Actor = actor,
                    Target = target,
                    Network = true,
                    Speed = speed,
                    SpeedParam = speedParam,
                    Knockback = knockback,
                    EnmityPursuit = enmityPursuit,
                    FixedHeading = knockback ? actor.Heading : fixedHeading,
                    OnArrived = onArrived,
                    Route = route
                };
                if (landing != null)
                {
                    movement.FromKnockback = true;
                    BeginNetworkLeg(movement, landing.Target, _scheduler.ElapsedSeconds);
                    movement.NextPollAt = movement.UpdatedAt + Math.Min(NetworkPollIntervalSeconds, movement.NetworkDuration);
                }
                _moving.Add(movement);

                try
                {
                    QueueTick();
                }
                catch
                {
                    _moving.Remove(movement);
                    throw;
                }
            }
        }

        public bool IsMoving(SimActor actor)
        {
            if (actor == null)
                return false;

            lock (_gate)
            {
                var index = Find(actor);
                return !_disposed && actor.IsActive && index >= 0 && !_moving[index].Arrived && !_moving[index].Landed;
            }
        }

        /// <summary>检查当前移动的目标，可要求该终点包已经发出。</summary>
        internal bool IsMovingTo(SimActor actor, Vector2 destination, bool requireSent = false)
        {
            lock (_gate)
            {
                var index = Find(actor);
                return index >= 0 && _moving[index].Target == destination
                    && (!requireSent || _moving[index].NetworkDestinationSent);
            }
        }

        internal bool IsKnockingBack(SimActor actor)
        {
            lock (_gate)
            {
                var index = Find(actor);
                return index >= 0 && _moving[index].Knockback && !_moving[index].NetworkDestinationSent && !_moving[index].Stopping;
            }
        }

        /// <summary>走位按预计击退落点或当前路线已发坐标规划，避免因客户端同步滞后误判需要冲刺。</summary>
        internal Vector2 PositionAfterKnockback(SimActor actor, Queue<Vector2> route = null)
        {
            lock (_gate)
            {
                var index = Find(actor);
                if (index < 0 || _moving[index].Stopping)
                    return actor.Pos;

                var movement = _moving[index];
                if (movement.Knockback)
                    return movement.Target;

                // 途经点在发包时出队，剩余路程也从同一条路线最后发出的位置算起。
                if (movement.FromKnockback || route != null && movement.Route == route && movement.NetworkStarted)
                    return movement.NetworkLastSent;
                return actor.Pos;
            }
        }

        public void Stop(SimActor actor)
        {
            if (actor == null)
                return;

            lock (_gate)
            {
                try
                {
                    StopCore(actor);
                }
                finally
                {
                    CancelIdleTick();
                }
            }
        }

        internal void StopVoluntary(SimActor actor)
        {
            lock (_gate)
            {
                var index = Find(actor);

                if (index >= 0 && !_moving[index].Knockback)
                    Stop(actor);
            }
        }

        private void StopCore(SimActor actor)
        {
            var index = Find(actor);

            if (index < 0)
                return;

            var movement = _moving[index];
            movement.OnArrived = null;
            movement.Stopping = true;
            StopNetworkMovement(movement);
            FinishAnimation(movement);
            // 原生停止失败时保留记录；后续 Stop 或 Dispose 仍能重试，不能丢失回收责任。
            _moving.Remove(movement);
        }

        private void Tick()
        {
            List<Movement> completed = null;
            SimActorBehaviorController landed = null;

            lock (_gate)
            {
                _tick = null;

                if (_disposed)
                    return;

                var now = _scheduler.ElapsedSeconds;
                var drainingFailure = _scheduler.IsDrainingFailure;

                for (var i = _moving.Count - 1; i >= 0; --i)
                {
                    var movement = _moving[i];

                    if (movement.Arrived || (drainingFailure && !movement.Knockback))
                        continue;

                    // 混用本地插值时，网络角色仍只每 100 ms 读取一次状态和位置。
                    if (movement.Network && movement.NetworkStarted && now < movement.NextPollAt && !movement.Stopping)
                        continue;

                    if (movement.Stopping || !movement.Actor.IsActive)
                    {
                        StopCore(movement.Actor);
                        continue;
                    }

                    try
                    {
                        var entity = movement.Actor.Entity;
                        bool arrived;

                        if (movement.Network)
                        {
                            var knockingBack = movement.Knockback && !movement.Landed;
                            arrived = UpdateNetworkMovement(movement, now);
                            if (knockingBack && movement.Landed)
                                landed = movement.Actor.BehaviorController ?? landed;
                        }
                        else
                        {
                            UpdateAnimation(movement);
                            var current = entity.Pos;
                            var next = Advance(current, movement.Target, movement.Speed,
                                Math.Max(0, now - movement.UpdatedAt), out arrived);
                            movement.UpdatedAt = now;

                            if (next != current)
                            {
                                if (movement.FaceMovement)
                                    entity.Heading = (float)current.HeadingTo(movement.Target);

                                entity.Pos = next;
                            }
                        }

                        if (arrived && _moving.Contains(movement))
                        {
                            movement.Arrived = true;
                            FinishAnimation(movement);

                            if (completed == null)
                                completed = new List<Movement>();

                            completed.Add(movement);
                        }
                    }
                    catch (InvalidOperationException) when (!movement.Actor.Entity.IsAlive)
                    {
                        // 首次检查有效性后、执行原生操作前，实体仍可能消失。
                        _moving.Remove(movement);
                        movement.OnArrived = null;
                        FinishAnimation(movement);
                    }
                }

                // 以实际时间为基准：更新迟到时按真实经过的时长推进，不补排追赶帧。
                if (HasMovingActors())
                    QueueTick();
            }

            // 同一会话的假队员共用行为节点。释放移动锁后再唤醒，避免反向取锁。
            landed?.ResumeAfterKnockback();

            if (completed == null)
                return;

            foreach (var movement in completed)
            {
                Action callback;

                lock (_gate)
                {
                    // 保留完成候选的身份直到领取回调；前一个回调可以取消、换目标或删除其他角色。
                    if (!_moving.Remove(movement))
                        continue;

                    callback = !_disposed && movement.Actor.IsActive && _scheduler.IsRunning
                        ? movement.OnArrived : null;
                    movement.OnArrived = null;
                }

                // 用户代码可继续移动、读条或回收实体，不能持有移动锁调用。
                callback?.Invoke();
            }
        }

        private static void BeginNetworkLeg(Movement movement, Vector2 origin, double now)
        {
            movement.NetworkStarted = true;
            movement.UpdatedAt = movement.NetworkLastSentAt = now;
            movement.NetworkOrigin = movement.NetworkLastSent = origin;
            movement.NetworkDuration = Distance(origin, movement.Target) / movement.Speed;
        }

        private bool UpdateNetworkMovement(Movement movement, double now)
        {
            var entity = movement.Actor.Entity;
            var current = entity.Pos3D;
            ValidatePosition(new Vector2(current.X, current.Y), "当前位置");

            if (float.IsNaN(current.Z) || float.IsInfinity(current.Z))
                throw new InvalidOperationException("网络角色当前高度不是有限数，无法发送移动包。");

            var dx = (double)movement.Target.X - current.X;
            var dy = (double)movement.Target.Y - current.Y;
            var withinTolerance = dx * dx + dy * dy <= NetworkArrivalTolerance * NetworkArrivalTolerance;
            var hasNext = movement.Route?.Count > 1;

            // 原生位置可能已经追上前一个包；路程未按时间走完时，不能提前宣布到达。
            if (!hasNext && withinTolerance && (!movement.NetworkStarted || movement.NetworkDestinationSent))
            {
                if (movement.Knockback && movement.NetworkStarted)
                    movement.Actor.ActorMove(current, movement.FixedHeading.Value, 0);

                movement.Route?.Dequeue();
                return true;
            }

            if (!movement.NetworkStarted)
            {
                // 首包也在共享调度线程发送；此前取消无需发送停止包。
                // 先记录已尝试发送，确保原生调用部分成功后抛错仍能被清理。
                BeginNetworkLeg(movement, new Vector2(current.X, current.Y), now);
                movement.Actor.ActorMove(current,
                    movement.FixedHeading ?? (float)movement.NetworkOrigin.HeadingTo(movement.Target), movement.SpeedParam,
                    movement.Knockback ? ActorMoveFlags.Knockback : ActorMoveFlags.None);
            }
            else if (now - movement.UpdatedAt >= _networkTimeoutSeconds)
            {
                var timeout = new TimeoutException(FormattableString.Invariant($"网络角色 #{entity.Id:X8} 在 {_networkTimeoutSeconds} 秒内未到达目标位置。"));

                try
                {
                    StopCore(movement.Actor);
                }
                catch (Exception cleanupError)
                {
                    throw new AggregateException("网络移动超时且停止失败。", timeout, cleanupError);
                }

                throw timeout;
            }
            else if (!movement.NetworkDestinationSent)
            {
                // ActorMove 报告的是服务器当前位置，不是导航终点；远端终点会让客户端追赶加速。
                // 按真实经过时间发沿途位置，丢帧时跳过过时中间包，仍由客户端平滑移动模型。
                // https://github.com/anomek/AnoMech/blob/1646a7068c2071a3d1fd9e3c84550dfd3f1b6ade/AnoMech/Core/Game/Motion/ModelSync.cs
                var elapsed = Math.Max(0, now - movement.UpdatedAt);
                var next = Advance(movement.NetworkOrigin, movement.Target, movement.Speed, elapsed, out var final);

                if (movement.Knockback)
                {
                    // 击退先快后慢，保留原来的朝向；不把轨迹当作一次普通跑步。
                    var fraction = Math.Min(1, elapsed / movement.NetworkDuration);
                    next = Vector2.Lerp(movement.NetworkOrigin, movement.Target, (float)(fraction * (2 - fraction)));
                }

                if (next != movement.NetworkLastSent || final)
                {
                    movement.Actor.ActorMove(new Vector3(next.X, next.Y, current.Z),
                        movement.FixedHeading ?? (float)movement.NetworkOrigin.HeadingTo(movement.Target), movement.SpeedParam,
                        movement.Knockback ? ActorMoveFlags.Knockback : ActorMoveFlags.None);
                    movement.NetworkLastSent = next;
                    movement.NetworkLastSentAt = now;
                    if (final && hasNext)
                    {
                        // 发完途经点的位置包就继续下一段；只在整条路线的终点等待客户端位置追上。
                        movement.Route.Dequeue();
                        movement.Target = movement.Route.Peek();
                        BeginNetworkLeg(movement, next, now);
                    }
                    else
                        movement.NetworkDestinationSent = final;
                }
            }

            // 终点包只发送一次。击退发完即可接续走位，无后续指令时等客户端追上再清除击退姿态。
            var interval = movement.Knockback ? KnockbackPacketIntervalSeconds : NetworkPollIntervalSeconds;
            movement.NextPollAt = movement.NetworkDestinationSent
                ? now + NetworkPollIntervalSeconds
                : Math.Min(now + interval, movement.UpdatedAt + movement.NetworkDuration);
            return false;
        }

        private static void StopNetworkMovement(Movement movement)
        {
            if (!movement.Network || !movement.NetworkStarted || movement.Arrived)
                return;

            var entity = movement.Actor.Entity;

            try
            {
                // Detach 已将 actor 标记为不活动，但仍应停止本次拥有的原生移动。
                if (entity.IsAlive)
                {
                    var position = entity.Pos3D;
                    if (movement.Landed || movement.FromKnockback)
                        position = new Vector3(movement.NetworkLastSent, position.Z);
                    movement.Actor.ActorMove(position, entity.Heading, movement.SpeedParam);
                }

                movement.NetworkStarted = false;
            }
            catch (InvalidOperationException) when (!entity.IsAlive)
            {
                // 实体失效后不能向复用该槽位的新对象发送停止包。
                movement.NetworkStarted = false;
            }
        }

        private static void UpdateAnimation(Movement movement)
        {
            if (!movement.AnimationId.HasValue || movement.AnimationFinished)
                return;

            if (movement.Actor.Entity.CastingActionId != 0)
            {
                // 读条接管动画后，本次移动不再抢回覆盖；下一次 MoveTo 可重新指定移动动画。
                FinishAnimation(movement);
                return;
            }

            if (movement.AnimationVersion == 0)
                movement.AnimationVersion = movement.Actor.Entity.PlayOwnedBaseTimeline(movement.AnimationId.Value);
        }

        private static void FinishAnimation(Movement movement)
        {
            movement.AnimationFinished = true;

            if (!movement.AnimationId.HasValue || movement.AnimationVersion == 0)
                return;

            var version = movement.AnimationVersion;
            movement.AnimationVersion = 0;
            var entity = movement.Actor.Entity;

            try
            {
                if (entity.IsAlive)
                    entity.ResetOwnedBaseTimeline(movement.AnimationId.Value, version);
            }
            catch (InvalidOperationException) when (!entity.IsAlive)
            {
                // 世界切换或实体回收可能发生在有效性检查之后。
            }
        }

        internal static Vector2 Advance(Vector2 current, Vector2 target, float speed, double elapsed, out bool arrived)
        {
            ValidatePosition(current, nameof(current));
            ValidatePosition(target, nameof(target));
            ValidateSpeed(speed);

            if (double.IsNaN(elapsed) || double.IsInfinity(elapsed) || elapsed < 0)
                throw new ArgumentOutOfRangeException(nameof(elapsed));

            // 使用双精度，避免两个有限的单精度坐标相减时溢出。
            var dx = (double)target.X - current.X;
            var dy = (double)target.Y - current.Y;
            var distance = Math.Sqrt(dx * dx + dy * dy);
            var step = speed * elapsed;
            arrived = step >= distance;

            if (arrived)
                return target;

            var fraction = step / distance;
            return new Vector2((float)(current.X + dx * fraction), (float)(current.Y + dy * fraction));
        }

        private static void ValidatePosition(Vector2 position, string name)
        {
            if (float.IsNaN(position.X) || float.IsInfinity(position.X) ||
                float.IsNaN(position.Y) || float.IsInfinity(position.Y))
                throw new ArgumentOutOfRangeException(name, "位置的各坐标分量必须为有限数。");
        }

        private static void ValidateSpeed(float speed)
        {
            if (float.IsNaN(speed) || float.IsInfinity(speed) || speed <= 0)
                throw new ArgumentOutOfRangeException(nameof(speed), "速度必须为有限的正数。");
        }

        private static void ValidateCallback(Action onArrived)
        {
            if (onArrived == null)
                return;

            foreach (var callback in onArrived.GetInvocationList())
                if (callback.Method.IsDefined(typeof(AsyncStateMachineAttribute), false))
                    throw new ArgumentException("到达回调必须同步执行，延迟动作请添加到调度器。", nameof(onArrived));
        }

        private int Find(SimActor actor)
        {
            for (var i = 0; i < _moving.Count; ++i)
                if (ReferenceEquals(_moving[i].Actor, actor))
                    return i;

            return -1;
        }

        private void QueueTick()
        {
            if (_tick != null && _tick.IsCompleted)
                _tick = null;

            var now = _scheduler.ElapsedSeconds;
            var drainingFailure = _scheduler.IsDrainingFailure;
            var dueAt = double.PositiveInfinity;

            foreach (var movement in _moving)
            {
                if (movement.Arrived || (drainingFailure && !movement.Knockback))
                    continue;

                var next = !movement.Network ? now + TickIntervalSeconds :
                    movement.NetworkStarted ? movement.NextPollAt : now;

                if (movement.Stopping)
                    next = now;

                dueAt = Math.Min(dueAt, next);
            }

            if (double.IsPositiveInfinity(dueAt))
                return;

            // 新的本地插值或网络首包无需等待已有的低频网络轮询。
            if (_tick != null && dueAt < _tickDueAt && _tick.Cancel())
                _tick = null;

            if (_tick == null)
            {
                _tickDueAt = dueAt;
                // 击退与普通移动共用此节点，失败期间只推进已经提交的击退。
                _tick = _scheduler.ScheduleAfter(Math.Max(0, dueAt - now), _onTick, "更新实体移动",
                    finishOnMechanicFailure: true);
            }
        }

        private void CancelIdleTick()
        {
            if (HasMovingActors())
                return;

            // 已取出的回调可能正在等待此锁，保留其句柄直到回调进入 Tick，
            // 防止并发调用 MoveTo 在该回调执行前再安排一个更新节点。
            if (_tick != null && _tick.Cancel())
                _tick = null;
        }

        private bool HasMovingActors()
        {
            foreach (var movement in _moving)
                if (!movement.Arrived)
                    return true;

            return false;
        }

        public void Dispose()
        {
            lock (_gate)
            {
                _disposed = true;
                var movements = _moving.ToArray();

                if (_tick != null && _tick.Cancel())
                    _tick = null;

                List<Exception> errors = null;

                foreach (var movement in movements)
                {
                    movement.OnArrived = null;

                    try
                    {
                        StopCore(movement.Actor);
                    }
                    catch (Exception error)
                    {
                        if (errors == null)
                            errors = new List<Exception>();

                        errors.Add(error);
                    }
                }

                if (errors != null)
                    throw new AggregateException("清理模拟移动失败。", errors);
            }
        }
    }
}
