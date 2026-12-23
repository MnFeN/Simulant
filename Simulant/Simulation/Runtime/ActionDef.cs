using Simulant.Game.Data;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ActionRow = Lumina.Excel.Sheets.Action;

namespace Simulant.Simulation.Runtime
{
    /// <summary>默认按技能表选取目标。纯演出、单体、全队和凝视可在技能定义中指定。</summary>
    public enum ActionTargeting
    {
        Auto,
        None,
        Single,
        Party,
        Gaze
    }

    /// <summary>一个读条或结算包的共享定义。目标、落点和受击名单在每次施放时确定。</summary>
    public struct ActionDef
    {
        private ActionArea? _area;

        public ActionDef(uint id, int? targetCapacity = null, bool packetByHitCount = false, bool interruptible = false,
            ActionTargeting targeting = ActionTargeting.Auto) : this()
        {
            Id = id;
            TargetCapacity = targetCapacity;
            PacketByHitCount = packetByHitCount;
            Interruptible = interruptible;
            Targeting = targeting;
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

        /// <summary>为本次读条覆写实际咏唱时长，单位为秒。</summary>
        public ActionDef Duration(float seconds)
        {
            var copy = this;
            copy.CastTime = seconds;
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

        /// <summary>判定范围。未指定时按技能表的 CastType、EffectRange 和上面两项计算。</summary>
        public ActionArea Area
        {
            get => _area ?? ActionArea.FromAction(Id, 0, ConeAngle, InnerRadius);
            set => _area = value;
        }

        /// <summary>由施法者对每个实际命中者施加的状态。</summary>
        public StatusDef? HitStatus { get; set; }

        /// <summary>已有同编号状态时保留其来源和剩余时间。</summary>
        public bool KeepExistingHitStatus { get; set; }

        internal ActionTargeting ResolveTargeting(SimActor caster, SimActor target)
        {
            if (Targeting != ActionTargeting.Auto || _area.HasValue)
                return Targeting;

            var row = Row;
            if (row.CastType > 1 && row.EffectRange > 0)
                return ActionTargeting.Auto;
            return target == null || target == caster ? ActionTargeting.None : ActionTargeting.Single;
        }

        /// <summary>范围技能和独立范围判定共用同一份站位。凝视还要求队员正面 90° 内存在凝视源。</summary>
        internal static IReadOnlyList<PartyMemberSnapshot> SelectHits(PartySnapshot snapshot, ActionArea area,
            Vector2 center, float heading, SimActor exclude, ActionTargeting targeting)
        {
            if (targeting == ActionTargeting.Party)
                return snapshot.Members;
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
            status.Apply(caster.Manager.Scheduler, ApplyHits);

            void ApplyHits()
            {
                foreach (var hit in hits)
                    if (!keepExisting || !hit.HasStatus(status))
                        hit.RefreshStatusNow(status, 0, caster);
            }
        }
    }
}
