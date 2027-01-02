using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;
using GeneralStatusId = Simulant.Simulation.Runtime.PlayerActions.GeneralActions.StatusId;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using static Simulant.Utils.Maths;

namespace Simulant.Simulation.Runtime
{
    /// <summary>参与一次模拟的角色。释放时停止其行为，原生实体的回收由资源所有者负责。</summary>
    public sealed partial class SimActor : IDisposable
    {
        private readonly SimMovementController _movement;
        private int _detached;
        internal SimEntityManager Manager { get; }
        internal EntityIdentity? PetOwner { get; set; }
        internal SimActorBehaviorController BehaviorController { get; set; }
        internal SimActorBehaviorOptions BehaviorOptions { get; set; }
        internal SimActorBehaviorController BossBehaviorController { get; set; }
        internal bool MovementLocked { get; set; }
        internal bool ActionsLocked { get; set; }
        internal ushort SlowPercent { get; set; }
        internal SimScheduledAction HpUpdate { get; set; }

        internal SimActor(Character entity, SimEntityManager manager, SimMovementController movement)
        {
            Entity = entity ?? throw new ArgumentNullException(nameof(entity));
            Manager = manager ?? throw new ArgumentNullException(nameof(manager));
            _movement = movement ?? throw new ArgumentNullException(nameof(movement));
        }

        public Character Entity { get; }
        public bool IsActive => Volatile.Read(ref _detached) == 0 && Entity.IsAlive;
        /// <summary>是否有本会话管理的本地或网络移动；不反映直接调用 Entity.ActorMove 后的状态。</summary>
        public bool IsMoving => _movement.IsMoving(this);
        public bool IsKnockbackImmune => IsActive && Entity.IsKnockbackImmune;
        public bool IsInvulnerable => IsActive && Entity.IsInvulnerable;
        public uint Id => Entity.Id;
        public IntPtr Address => Entity.Address;

        /// <summary>按定义的延迟和持续时间施加状态。省略 param 时使用定义的 ExtraParam，省略来源表示无来源。</summary>
        public void SetStatus(StatusDef status, ushort? param = null, SimActor source = null)
            => status.Apply(Manager.Scheduler, () => Manager.SetStatus(this, status, param, source));

        /// <summary>生效时原位刷新同编号、同来源的状态。找不到同来源时，替换首条同编号状态或直接新增。</summary>
        public void RefreshStatus(StatusDef status, ushort? param = null, SimActor source = null)
            => status.Apply(Manager.Scheduler, () => RefreshStatusNow(status, param, source));

        internal void RefreshStatusNow(StatusDef status, ushort? param, SimActor source)
        {
            if (!Entity.TryGetStatus(status.Id, out _, source?.Id ?? SimCombatLog.NoTarget))
                RemoveStatus(status.Id);
            Manager.SetStatus(this, status, param, source);
        }

        /// <summary>检查当前模拟会话施加且仍然生效的状态。</summary>
        public bool HasStatus(StatusDef status)
            => Manager.TryGetOwnedStatus(this, status.Id, out _, out _);

        /// <summary>读取本次模拟施加的状态层数，状态消失时为零。</summary>
        public ushort StatusStacks(StatusDef status)
            => Manager.TryGetOwnedStatus(this, status.Id, out var stacks, out _) ? stacks : (ushort)0;

        public void RemoveStatus(StatusDef status, SimActor source = null) => RemoveStatus(status.Id, source);

        /// <summary>增减层数并按定义刷新持续时间。</summary>
        public int AdjustStatusStacks(StatusDef status, int delta, SimActor source = null)
            => Manager.AdjustStatusStacks(this, status, delta, status.Seconds, source);

        /// <inheritdoc cref="SetStatus(ushort, float, ushort, SimActor)"/>
        public void SetStatus<TStatusEnum>(TStatusEnum statusId, float seconds, ushort param = 0, SimActor source = null)
            where TStatusEnum : struct, Enum
            => SetStatus(Convert.ToUInt16(statusId), seconds, param, source);

        /// <summary>
        /// 施加或刷新本会话的状态。同编号、同来源时，覆盖已有状态的时长和参数。
        /// 同编号状态需要同时存在并独立计时时，通过 <paramref name="source"/> 分别指定各自的施加者。
        /// 省略来源时写入 E0000000，自身施加时显式传入自身。<paramref name="seconds"/> 为 0 时常驻。
        /// 对层数型状态，<paramref name="param"/> 是写入后的层数。
        /// </summary>
        public void SetStatus(ushort statusId, float seconds, ushort param = 0, SimActor source = null)
            => Manager.SetStatus(this, new StatusDef(statusId).Duration(seconds), param, source);

        /// <inheritdoc cref="AdjustStatusStacks(ushort, int, float?, SimActor)"/>
        public int AdjustStatusStacks<TStatusEnum>(TStatusEnum statusId, int delta, float? seconds = null, SimActor source = null)
            where TStatusEnum : struct, Enum
            => AdjustStatusStacks(Convert.ToUInt16(statusId), delta, seconds, source);

        /// <summary>
        /// 按 <paramref name="delta"/> 增减单份机制状态的层数，返回新层数。
        /// 首次加层会施加状态，减至零时移除。传入时长会刷新计时。
        /// 省略时长或来源时沿用已有状态的值。首次施加时默认常驻且无来源。
        /// </summary>
        public int AdjustStatusStacks(ushort statusId, int delta, float? seconds = null, SimActor source = null)
            => Manager.AdjustStatusStacks(this, new StatusDef(statusId), delta, seconds, source);

        /// <inheritdoc cref="RemoveStatus(ushort, SimActor)"/>
        public void RemoveStatus<TStatusEnum>(TStatusEnum statusId, SimActor source = null) where TStatusEnum : struct, Enum
            => RemoveStatus(Convert.ToUInt16(statusId), source);

        /// <summary>
        /// 移除一条状态。省略来源时，按客户端状态表的顺序移除首条同编号状态。
        /// 同编号状态并存时，通过 <paramref name="source"/> 指定要移除的状态的施加者。
        /// </summary>
        public void RemoveStatus(ushort statusId, SimActor source = null)
            => Manager.RemoveStatus(Entity, statusId, source?.Id);

        /// <summary>扣除已经判定的伤害，返回实际损失的生命值。</summary>
        public uint TakeDamage(uint damage) => ChangeHp(-(long)damage);

        /// <summary>恢复存活角色的生命值，返回实际恢复量。</summary>
        public uint Heal(uint amount) => ChangeHp(amount);

        /// <summary>按结算顺序增减当前血量，返回实际变化量的绝对值。</summary>
        internal uint ChangeHp(long delta)
        {
            EnsureActive();
            var hp = Entity.Hp;
            if (hp == 0)
                return 0;

            var change = delta < 0 ? Math.Max(delta, -(long)hp) : Math.Min(delta, (long)Entity.MaxHp - hp);
            if (change == 0)
                return 0;

            var next = (uint)(hp + change);
            WriteHp(hp, next);
            if (next == 0)
            {
                HpUpdate?.Cancel();
                StopCasting();
                StopMoving();
                ActorControl(ActorControlCategory.DeathAnimation);
            }

            return (uint)Math.Abs(change);
        }

        /// <summary>为已接受复活的模拟角色恢复血蓝并播放原生复活动画。</summary>
        public bool Revive(uint hp, ushort? mp = null)
        {
            EnsureActive();
            if (Entity.Hp != 0 || hp == 0)
                return false;

            Entity.SetNetworkVitals(hp, mp);
            ActorControl(ActorControlCategory.RaiseAnimation);
            RemoveStatus(GeneralStatusId.复活);

            var playerActions = PluginHost.Instance?.PlayerActions.Entities;
            if (!ReferenceEquals(playerActions, Manager))
                playerActions?.ReconcileCancelledStatus(Entity, (ushort)GeneralStatusId.复活, null);
            return true;
        }

        /// <summary>强制设定阶段血量，停止上一段模拟输出。</summary>
        internal void SetHp(uint hp)
        {
            HpUpdate?.Cancel();
            WriteHp(Entity.Hp, hp);
        }

        private void WriteHp(uint previous, uint hp)
        {
            Entity.SetNetworkVitals(hp);
            if (hp >= previous)
                return;

            var lostHp = previous - hp;
            Manager?.NotifyDamage(Entity, lostHp);
            var playerActions = PluginHost.Instance?.PlayerActions.Entities;
            if (!ReferenceEquals(playerActions, Manager))
                playerActions?.NotifyDamage(Entity, lostHp);
        }

        /// <summary>设置此敌人是否显示在敌对列表。</summary>
        public void SetEnemyListVisibility(bool visible) => Manager.SetEnemyListVisibility(this, visible);

        /// <summary>回收本会话生成的角色；借用的实体保留。</summary>
        public void Despawn() => Manager.Delete(this);

        /// <summary>从当前实际时刻起延迟回收。</summary>
        public void Despawn(double delaySeconds, string name = null)
            => Manager.Scheduler.ScheduleAfter(delaySeconds, Despawn, name);

        /// <summary>设置全队对此角色的仇恨值，并将该角色设为战斗目标。</summary>
        internal void SetPartyEnmity(params int[] enmity) => Manager.SetPartyEnmity(this, enmity);

        internal void SetPartyEnmity(bool alsoSetCombatTarget, params int[] enmity)
            => Manager.SetPartyEnmity(this, alsoSetCombatTarget, enmity);

        /// <summary>按此角色的仇恨顺序取得存活队员。</summary>
        internal SimActor[] GetPartyEnmityOrder() => Manager.GetPartyEnmityOrder(this);

        internal void Provoke(SimActor target) => Manager.UsePartyEnmityAction(this, provoke: true, target: target);
        internal void Shirk(SimActor target) => Manager.UsePartyEnmityAction(this, provoke: false, target: target);

        /// <inheritdoc cref="SimEntityManager.UseInvulnerability(SimActor)"/>
        public bool UseInvulnerability() => Manager.UseInvulnerability(this);

        /// <inheritdoc cref="SimEntityManager.UseKnockbackImmunity(SimActor, bool?)"/>
        public void UseKnockbackImmunity(bool? surecast = null) => Manager.UseKnockbackImmunity(this, surecast);

        // 按会话秒数记录，技能结算可以早于首次设置仇恨。
        internal double EnmitySuspendedUntil { get; set; }

        /// <summary>控制首领是否转向或追击一仇，默认关闭。当前目标始终按仇恨同步。</summary>
        public EnmityFollowMode FollowTopEnmity
        {
            get => BossBehaviorController?.GetEnmityFollowMode(this) ?? EnmityFollowMode.Disabled;
            set
            {
                EnsureActive();
                if (BossBehaviorController == null)
                    throw new InvalidOperationException("只有本会话生成的网络战斗 NPC 可以跟随一仇。");

                BossBehaviorController.SetEnmityFollowMode(this, value);
            }
        }

        private PositionHistory _judgementHistory;
        private SimScheduledAction _judgementSample;
        private SimScheduler _judgementClock;
        internal double JudgementAdvance { get; private set; }

        /// <summary>判定专用坐标；仅自身使用历史位置，移动和演出仍读取 Pos。</summary>
        public Vector2 JudgementPosition => _judgementHistory?.At(_judgementClock.ElapsedSeconds - JudgementAdvance) ?? Pos;
        public Vector3 JudgementPosition3D => _judgementHistory?.PositionAt(_judgementClock.ElapsedSeconds - JudgementAdvance) ?? Pos3D;
        public bool JudgementInvulnerable => _judgementHistory?.InvulnerabilityAt(_judgementClock.ElapsedSeconds - JudgementAdvance) ?? IsInvulnerable;
        public float JudgementHeading => _judgementHistory?.HeadingAt(_judgementClock.ElapsedSeconds - JudgementAdvance) ?? Heading;

        internal void StartJudgementSampling(SimScheduler scheduler, double advance)
        {
            _judgementClock = scheduler;
            JudgementAdvance = advance;
            _judgementHistory = new PositionHistory();
            SampleJudgementPosition();
        }

        private void SampleJudgementPosition()
        {
            if (!IsActive)
                return;

            // 状态表一次读取，不在高频采样中调用原生 HasStatus 函数。
            var position = Entity.Pos3D;
            _judgementHistory.Add(_judgementClock.ElapsedSeconds, position, Entity.ReadInvulnerability(), Entity.Heading);
            _judgementSample = _judgementClock.ScheduleAfter(0.02, SampleJudgementPosition, "记录自身判定位置");
        }

        public Vector2 Pos
        {
            get
            {
                EnsureActive();
                return Entity.Pos;
            }

            set
            {
                EnsureActive();
                Entity.Pos = value;
            }
        }

        public Vector3 Pos3D
        {
            get
            {
                EnsureActive();
                return Entity.Pos3D;
            }

            set
            {
                EnsureActive();
                Entity.Pos3D = value;
            }
        }

        /// <summary>直接读取或初始化朝向；网络角色在机制中转向应使用 FaceNetwork，由客户端更新模型。</summary>
        public float Heading
        {
            get
            {
                EnsureActive();
                return Entity.Heading;
            }

            set
            {
                EnsureActive();
                Entity.Heading = value;
            }
        }

        public Job Job
        {
            get
            {
                EnsureActive();
                return Entity.Job;
            }

            set
            {
                EnsureActive();
                Entity.Job = value;
            }
        }

        public void ConfigureBehavior(SimActorBehaviorOptions options)
        {
            EnsureActive();

            if (BehaviorController == null)
                throw new InvalidOperationException("该角色不是本会话生成的网络假玩家。");

            BehaviorController.Configure(this, options);
        }

        /// <summary>
        /// 按会话绝对秒数指定到达时限或（最早，最晚）区间。允许延迟时，队员在可达区间内独立随机。
        /// holdUntil 指定保持站位的结束时刻，省略时保持至最晚到达时刻。
        /// northHeading 是本机制相对北的场地朝向；接收指令时固定下来，不随其他机制改变。
        /// 紧急移动立即直达，不绕路、贪刀或等待读条；Vector2 可直接作为零容差点位传入。
        /// straight 禁止绕路，近战仍可在直线上停留输出。
        /// 目标时间仅用于规划和冲刺，赶不上时继续移动；机制是否成功由实际参与情况判定。
        /// gapClose 允许 T 和近战先突进当前 Boss，再前往安全范围；会等待击退等强制移动结束。
        /// </summary>
        public void MoveForMechanic(SimPosition destination, ArrivalWindow arriveBy, double? holdUntil = null,
            bool urgent = false, double northHeading = π, bool gapClose = false, bool straight = false)
            => MoveForMechanic(destination, arriveBy, holdUntil, urgent, northHeading, gapClose, null, straight);

        /// <summary>依次经过指定的绝对坐标。默认立即出发，非紧急时按整条路线安排出发时间，赶路仍保留途经点。</summary>
        public void MoveForMechanic(SimPosition destination, IReadOnlyList<Vector2> waypoints, ArrivalWindow arriveBy,
            double? holdUntil = null, double northHeading = π, bool urgent = true)
            => MoveForMechanic(destination, arriveBy, holdUntil, urgent, northHeading, false, waypoints, false);

        private void MoveForMechanic(SimPosition destination, ArrivalWindow arriveBy, double? holdUntil, bool urgent,
            double northHeading, bool gapClose, IReadOnlyList<Vector2> waypoints, bool straight)
        {
            EnsureActive();

            if (BehaviorController == null)
                throw new InvalidOperationException("机制走位只支持本会话生成的网络假玩家。");

            BehaviorController.MoveForMechanic(this, destination, arriveBy, holdUntil ?? arriveBy.Latest, urgent, northHeading, gapClose,
                waypoints: waypoints, straight: straight);
        }

        /// <summary>等当前首领可选中后执行职业突进，并保持在实际落点直到指定会话时刻。</summary>
        internal void GapCloseForMechanic(double holdUntil)
        {
            EnsureActive();

            if (BehaviorController == null)
                throw new InvalidOperationException("机制突进只支持本会话生成的网络假玩家。");

            BehaviorController.MoveForMechanic(this, Pos, holdUntil, holdUntil, urgent: true,
                northHeading: π, gapClose: true, gapCloseOnly: true);
        }

        /// <summary>
        /// 持续追随动态站位范围，until 为会话绝对秒数；范围内的随机偏移只选一次。
        /// 立即移动，来不及时最多使用 1.3 倍速；不因目标临时改变而抛出到位超时，交由机制判定。
        /// 新移动指令、强制移动或停止会取消跟随。
        /// </summary>
        public void FollowForMechanic(Func<SimPosition> destination, double until, double northHeading = π)
        {
            EnsureActive();

            if (BehaviorController == null)
                throw new InvalidOperationException("机制跟随只支持本会话生成的网络假玩家。");

            BehaviorController.FollowForMechanic(this, destination, until, northHeading);
        }

        /// <summary>暂停自动攻击和移动，让原生击退、眩晕等强制动作完整执行。</summary>
        public void SuspendBehavior(double seconds)
        {
            EnsureActive();

            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0)
                throw new ArgumentOutOfRangeException(nameof(seconds), "行为暂停时间必须为非负有限数。");

            BehaviorController?.Suspend(this, seconds);
            BossBehaviorController?.SuspendBoss(this, seconds);
            StopCasting();
            _movement.Stop(this);
        }

        internal void ApplyKnockback(float heading, Vector2? center, float distance, float duration,
            Vector2? networkDestination = null)
        {
            EnsureActive();
            _movement.Knockback(this, heading, distance, duration, center, networkDestination);
        }

        /// <summary>
        /// 在 ACT 的 X/Y 平面内移动，速度单位为世界单位每秒，并保持当前高度。
        /// 可指定模型适用的移动动画；正常到达后在调度线程执行同步回调，停止或换目标时取消旧回调。
        /// 调度线程已经领取的回调可以执行完毕。
        /// </summary>
        public void MoveTo(Vector2 target, float speed = 6, bool faceMovement = true,
            ushort? animationId = null, Action onArrived = null)
        {
            BehaviorController?.ManualMove(this);
            _movement.MoveTo(this, target, speed, faceMovement, animationId, onArrived);
        }

        /// <summary>
        /// 控制网络角色表中的角色向 ACT 的 X/Y 目标移动，沿用当前高度；原生客户端管理移动动画。
        /// 首包在调度线程发送，随后每 100 毫秒按经过时间发送沿途位置并检查实际到达，30 秒未到达则报告超时。
        /// speedParam 是每秒距离乘以 10 后的包内速度参数，默认 30；替换或停止会取消旧的同步到达回调。
        /// </summary>
        public void MoveNetworkTo(Vector2 target, byte speedParam = 30, Action onArrived = null)
        {
            BehaviorController?.ManualMove(this);
            _movement.MoveNetworkTo(this, target, speedParam, onArrived);
        }

        /// <summary>面向目标当前的判定位置，返回本次转向用的目标坐标和角度，供同刻读条锁定。</summary>
        public (Vector3 Position, float Heading) FaceNetwork(SimActor target)
        {
            var position = target.JudgementPosition3D;
            var heading = (float)Pos.HeadingTo(new Vector2(position.X, position.Y));
            FaceNetwork(heading);
            return (position, heading);
        }

        /// <summary>停止本会话的移动，再通过 ActorMove 在当前位置转向，同时更新模型与目标圈。</summary>
        public void FaceNetwork(float heading)
        {
            EnsureActive();

            if (float.IsNaN(heading) || float.IsInfinity(heading))
                throw new ArgumentOutOfRangeException(nameof(heading), "朝向必须为有限数。");

            var slot = Entity.Identity.Slot;

            if (slot < 2 || slot >= 200 || (slot & 1) != 0)
                throw new InvalidOperationException("网络转向只支持网络角色，不能用于自身玩家或本地备用实体。");

            StopMoving();
            ActorMove(Entity.Pos3D, heading);
        }

        /// <summary>停止本会话的本地或网络移动；不会接管直接调用 Entity.ActorMove 产生的移动。</summary>
        public void StopMoving()
        {
            BehaviorController?.ManualMove(this);
            _movement.Stop(this);
        }

        public void SetReadyToDraw()
        {
            if (IsActive)
                Entity.SetReadyToDraw();
        }

        public void EnableDraw()
        {
            if (IsActive)
                Entity.EnableDraw();
        }

        public void Redraw()
        {
            if (IsActive)
                Entity.Redraw();
        }

        /// <summary>解除关联并停止本会话的读条、本地及网络移动；保留实体及直接 ActorMove 产生的移动。</summary>
        internal void Detach()
        {
            HpUpdate?.Cancel();
            _judgementSample?.Cancel();
            BehaviorController?.Remove(this);
            BossBehaviorController?.RemoveBoss(this);

            if (Interlocked.Exchange(ref _detached, 1) != 0)
            {
                // 首次解除关联时原生停止可能失败，仍允许重试本次移动的清理。
                _movement.Stop(this);
                return;
            }

            // 读条收尾失败时也要停止移动。
            try
            {
                StopCasting();
            }
            finally
            {
                _movement.Stop(this);
            }
        }

        /// <summary>解除关联并停止本会话的行为；不回收实体，也不接管直接调用 Entity.ActorMove 产生的移动。</summary>
        public void Dispose() => Detach();

        private void EnsureActive()
        {
            if (!IsActive)
                throw new InvalidOperationException("该角色已不再参与本次模拟。");
        }
    }
}
