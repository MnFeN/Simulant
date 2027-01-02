using Simulant.Game.Data;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ActionRow = Lumina.Excel.Sheets.Action;

namespace Simulant.Simulation.Runtime
{
    /// <summary>技能结算时选取受击者的规则。已指定受击名单或传入判定结果时，直接沿用该名单。</summary>
    public enum ActionTargeting
    {
        /// <summary>
        /// 显式指定 <see cref="ActionDef.Area"/> 时按该范围判定，否则查技能表。
        /// <c>CastType = 1</c> 只命中主目标，可以命中自身，无主目标时无人命中。
        /// 冲锋矩形（8、16、17）按表中宽度和实际起终点判定，其余范围要求 <c>CastType &gt; 1</c> 且 <c>EffectRange &gt; 0</c>。
        /// 范围判定默认候选为小队成员，不额外排除施法者。
        /// 其余技能仅在主目标存在且为其他实体时命中该目标。
        /// </summary>
        Auto,

        /// <summary>只播放演出，即使指定了主目标也无人受击。</summary>
        None,

        /// <summary>仅命中主目标，允许命中施法者自身。没有主目标时无人受击。</summary>
        Single,

        /// <summary>只命中技能范围内面向凝视源的队员（正前方左右各 45°），主目标除外。</summary>
        Gaze
    }

    /// <summary>一个读条或结算包的共享定义。目标、落点和受击名单在每次施放时确定。</summary>
    public struct ActionDef
    {
        private ActionArea? _area;

        public ActionDef(uint id, int? targetCapacity = null, bool packetByHitCount = false, bool interruptible = false,
            ActionTargeting targeting = ActionTargeting.Auto, double animationLock = 0, bool lockedWhenCasting = true) : this()
        {
            Id = id;
            TargetCapacity = targetCapacity;
            PacketByHitCount = packetByHitCount;
            Interruptible = interruptible;
            Targeting = targeting;
            AnimationLock = (float)animationLock;
            SimTimeline.ValidateSeconds(AnimationLock, nameof(animationLock));
            LockDuringCast = lockedWhenCasting;
        }

        public uint Id { get; }
        public ActionTargeting Targeting { get; }
        internal ActionRow Row => GameDataService.Instance.GetSheet<ActionRow>().GetRow(Id);

        /// <summary>实际读条秒数。只有读条与技能表扣除结算间隔后的时长不符时才指定。</summary>
        public float CastTime
        {
            get => CastTimeOverride ?? SimActor.CastDuration(Row.Cast100ms);
            set => CastTimeOverride = value;
        }

        internal float? CastTimeOverride { get; private set; }

        /// <summary>从起读到显示预兆的秒数。施法时显式指定的延迟优先。</summary>
        public float OmenDelay { get; set; }

        /// <summary>为本次读条覆写实际咏唱时长，单位为秒。</summary>
        public ActionDef Duration(float seconds)
        {
            var copy = this;
            copy.CastTime = seconds;
            return copy;
        }

        /// <summary>结算包和日志中的动画锁秒数，同时限制施法者自动追仇。</summary>
        /// <remarks>
        /// 此值实战无意义，客户端不会自动对 Boss 应用动画锁。<br />
        /// 但绝大多数技能通常在动画锁结束后服务器才继续发送 ActorMove，模拟器需要做出类似的调度。
        /// </remarks>
        public float AnimationLock { get; private set; }

        /// <summary>读条期间及正常读完后的 0.4 秒内是否暂停自动追击和转向。</summary>
        /// <remarks>极个别技能咏唱时 Boss 依然跟随一仇旋转或移动，比如绝伊甸 P1 连锁爆印铭刻死刑点名。</remarks>
        public bool LockDuringCast { get; private set; }

        /// <summary>指定结算后的动画锁时长，单位为秒。</summary>
        public ActionDef Lock(double seconds)
        {
            var copy = this;
            copy.AnimationLock = (float)seconds;
            SimTimeline.ValidateSeconds(copy.AnimationLock, nameof(seconds));
            return copy;
        }

        /// <summary>指定读条期间是否暂停自动追仇，不改变结算后的动画锁。</summary>
        public ActionDef LockedWhenCasting(bool locked)
        {
            var copy = this;
            copy.LockDuringCast = locked;
            return copy;
        }

        /// <summary>读条能否被插言、伤头打断。</summary>
        public bool Interruptible { get; }

        /// <summary>实战结算包的目标容量，只影响 ACT 日志。为空时按 <see cref="PacketByHitCount"/> 选择。</summary>
        public int? TargetCapacity { get; }

        /// <summary>
        /// 未指定容量时，是否按命中人数选择结算包：不超过一人记 1，否则记 8。
        /// 不开启时，有命中名单记 8，否则记 1。死刑等通常只命中一人的技能开启。
        /// </summary>
        public bool PacketByHitCount { get; }

        /// <summary>扇形的完整张角（度），预兆名称无法解析时填写。</summary>
        public float? ConeAngle { get; set; }

        /// <summary>圆环的内半径（米），预兆名称无法解析时填写。</summary>
        public float? InnerRadius { get; set; }

        /// <summary>判定范围。未指定时按技能表和上面两项计算，冲锋矩形在结算时确定长度和朝向。</summary>
        public ActionArea Area
        {
            get => _area ?? ActionArea.FromAction(Id, 0, ConeAngle, InnerRadius);
            set => _area = value;
        }

        internal bool IsCharge(ActionRow row)
            => _area?.RequiresEndpoint ?? (row.XAxisModifier > 0 && ActionArea.ChargeSide(row.CastType).HasValue);

        /// <summary>由施法者对每个实际命中者施加的状态。</summary>
        public StatusDef? HitStatus { get; set; }

        /// <summary>已有同编号状态时保留其来源和剩余时间。</summary>
        public bool KeepExistingHitStatus { get; set; }

        internal ForcedMovementRule HitMovement { get; private set; }
        internal KnockbackRule HitKnockback => HitMovement as KnockbackRule;
        internal Action ForcedMovementCallback { get; private set; }

        /// <summary>对实际命中者施加击退，按 Knockback 表选择径向或施法者面向。</summary>
        /// <remarks>
        /// 客户端应用 ActionEffect 的 0x1F 效果时，按 Knockback 表的 Direction 确定方向。<br />
        /// 0 从技能结算时的施法者位置（ExecuteAt 使用指定落点）指向位移开始时的受击者位置，与命中名单无关。<br />
        /// 1 使用 DirectionArg 指定的绝对角度，单位为度。<br />
        /// 2 随机方向。<br />
        /// 3 沿效果来源的面向。<br />
        /// 4 向来源右侧，面向减 90°。<br />
        /// 5 向来源左侧，面向加 90°。<br />
        /// 6 跳过 0x1F 的位移处理。黑暗暴风和碎灵一击由 ActorControlSelf 的 0xE1 指定每名受击者的绝对方向。<br />
        /// 本方法支持类型 0、3 和从主目标向外击退的类型 6。类型 3 使用本次技能结算时的面向。<br />
        /// 类型 6 本身不指定中心，也不决定主目标是否被击退。<br />
        /// 类型 1、2、4、5 需另行确定方向，用 <see cref="KnockbackEffect.DirectionalFromRow"/> 创建效果后交给 <see cref="SimKnockback.Resolve"/>。
        /// </remarks>
        /// <param name="rowId">0x1F 效果的 Value，指向 Knockback 表的行号。</param>
        /// <param name="delay">从结算到开始位移的秒数。省略时读取施法者的技能演出，显式传 0 立即击退。</param>
        /// <param name="ignoreImmunity">无视命中时的防击退状态。</param>
        /// <param name="fromTarget">开启后仅击退被波及者，以位移开始时主目标的位置为中心。类型 6 须开启并指定延迟。</param>
        /// <param name="networkDestination">指定后，假队友直接击退至此点。本机始终由客户端处理碰撞。</param>
        public ActionDef Knockback(ushort rowId, double? delay = null, bool ignoreImmunity = false,
            bool fromTarget = false, Vector2? networkDestination = null)
        {
            var copy = this;
            copy.HitMovement = new KnockbackRule(rowId, delay, ignoreImmunity, fromTarget, networkDestination);
            return copy;
        }

        /// <summary>对实际命中者施加吸引，位移开始时读取施法者和受击者的实际位置。</summary>
        /// <remarks>
        /// Attract 方向 0 朝施法者吸引，按表决定是否扣除双方目标圈半径。
        /// 方向 3、4、5 分别沿施法者的后、左、右方向吸引，距离取该轴上的投影。
        /// 方向 6 的 0x20 只记录效果，不直接位移。与 Knockback 共用一个位移配置，后设置的生效。
        /// </remarks>
        /// <param name="rowId">0x20 效果的 Value，指向 Attract 表的行号。</param>
        /// <param name="delay">从结算到开始位移的秒数。省略时读取施法者的技能演出，显式传 0 立即吸引。</param>
        /// <param name="ignoreImmunity">无视命中时的防击退状态。</param>
        public ActionDef Attract(ushort rowId, double? delay = null, bool ignoreImmunity = false)
        {
            var copy = this;
            copy.HitMovement = new AttractRule(rowId, delay, ignoreImmunity);
            return copy;
        }

        /// <summary>击退或吸引开始时，发出本批位移指令后回调一次，可在此安排落地后的走位。</summary>
        /// <remarks>全员免疫时仍在位移节点回调。机制失败收尾时跳过回调。</remarks>
        public ActionDef OnForcedMovement(Action callback)
        {
            var copy = this;
            copy.ForcedMovementCallback = callback;
            return copy;
        }

        /// <summary>
        /// 未传入判定结果或命中名单时确定选人方式。返回 Auto 表示后续仍需按范围筛选。
        /// 此处的 target 已由施法入口确定，null 表示无主目标。
        /// </summary>
        internal ActionTargeting ResolveTargeting(SimActor caster, SimActor target)
        {
            if (Targeting != ActionTargeting.Auto || _area.HasValue)
                return Targeting;

            var row = Row;
            if (row.CastType == 1)
                return ActionTargeting.Single;
            if (row.CastType > 1 && row.EffectRange > 0 || IsCharge(row))
                return ActionTargeting.Auto;
            return target == null || target == caster ? ActionTargeting.None : ActionTargeting.Single;
        }

        /// <summary>范围技能和独立范围判定共用同一份站位。凝视还要求队员正面 90° 内存在凝视源。</summary>
        internal static IReadOnlyList<PartyMemberSnapshot> SelectHits(PartySnapshot snapshot, ActionArea area,
            Vector2 center, float heading, SimActor exclude, ActionTargeting targeting)
        {
            if (targeting == ActionTargeting.None)
                return Array.Empty<PartyMemberSnapshot>();

            var hits = snapshot.InArea(area, center, heading, exclude);
            if (targeting != ActionTargeting.Gaze)
                return hits;

            var facing = ActionArea.Cone(100, 90);
            return Array.AsReadOnly(hits.Where(hit => facing.Contains(center, hit.Position, hit.Actor.JudgementHeading)).ToArray());
        }

        internal int? PacketCapacity(bool hasHitList)
            => TargetCapacity ?? (hasHitList && !PacketByHitCount ? 8 : (int?)null);

        internal void ApplyHitStatus(SimActor caster, IReadOnlyList<SimActor> hits)
        {
            if (!HitStatus.HasValue || hits.Count == 0)
                return;

            var status = HitStatus.Value;
            var keepExisting = KeepExistingHitStatus;
            var scheduler = caster.Manager.Scheduler;
            if (status.TargetInterval == 0)
            {
                status.Apply(scheduler, ApplyHits);
                return;
            }

            for (var i = 0; i < hits.Count; i++)
            {
                var hit = hits[i];
                status.Apply(scheduler, () => ApplyHit(hit), i);
            }

            void ApplyHits()
            {
                foreach (var hit in hits)
                    ApplyHit(hit);
            }

            void ApplyHit(SimActor hit)
            {
                if (!keepExisting || !hit.HasStatus(status))
                    hit.RefreshStatusNow(status, null, caster);
            }
        }
    }
}
