using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Simulation.Mechanics
{
    /// <summary>通用范围判定：可用于塔、分摊和范围伤害；额外规则不改变实际入内人数。</summary>
    public sealed class AreaMechanic : SimMechanic
    {
        public ActionArea Area { get; set; }
        /// <summary>可预先锁定站位，在技能命中时结算；为空时使用结算当时的快照。</summary>
        public PartySnapshot LockedSnapshot { get; set; }
        public Vector2 Center { get; set; }
        public float Heading { get; set; }
        /// <summary>默认失败时中断；设为 Warning 时仍记录失败，但允许后续结算和时间轴继续。</summary>
        public MechanicFailureSeverity FailureSeverity { get; set; } = MechanicFailureSeverity.Fatal;
        public SimActor Exclude { get; set; }
        public int? RequiredPlayers { get; set; }
        public int? MinPlayers { get; set; }
        public int? MaxPlayers { get; set; }
        public Func<PartySnapshot, Vector2> CenterAtResolve { get; set; }
        public Func<PartySnapshot, float> HeadingAtResolve { get; set; }
        /// <summary>返回空值表示满足规则；否则返回失败原因，可检查层数、颜色等条件。</summary>
        public Func<IReadOnlyList<PartyMemberSnapshot>, string> Check { get; set; }

        public AreaMechanic()
        {
        }

        public AreaMechanic(string name, ActionArea area, Vector2 center = default)
        {
            Name = name;
            Area = area;
            Center = center;
        }

        /// <summary>以判定快照中指定队员的位置为中心。</summary>
        public AreaMechanic(string name, ActionArea area, int centerSlot)
            : this(name, area)
        {
            CenterAtResolve = snapshot => snapshot.Get(centerSlot).Position;
        }

        /// <summary>比较实际参与者和预定槽位，忽略名单的排列顺序。</summary>
        public static string CheckPartyAssignment(IReadOnlyList<PartyMemberSnapshot> participants, IEnumerable<int> expected)
            => participants.Select(member => member.Slot).OrderBy(slot => slot).SequenceEqual(expected.OrderBy(slot => slot))
                ? null : "参与者不符合当前点名分工。";

        protected override void Validate()
        {
            if (FailureSeverity != MechanicFailureSeverity.Warning && FailureSeverity != MechanicFailureSeverity.Fatal)
                throw new ArgumentOutOfRangeException(nameof(FailureSeverity), "机制失败级别无效。");

            if (RequiredPlayers.HasValue && (MinPlayers.HasValue || MaxPlayers.HasValue))
                throw new InvalidOperationException("指定人数不能与最少或最多人数同时设置。");

            if (RequiredPlayers < 0 || MinPlayers < 0 || MaxPlayers < 0 || MinPlayers > MaxPlayers)
                throw new InvalidOperationException("机制人数范围无效。");

            // 即使候选列表为空，也应在开始前发现未配置的范围或无效坐标。
            Area.Contains(Center, Center, Heading);
        }

        protected override MechanicResult Evaluate(PartySnapshot snapshot)
        {
            snapshot = LockedSnapshot ?? snapshot;
            var center = CenterAtResolve?.Invoke(snapshot) ?? Center;
            var heading = HeadingAtResolve?.Invoke(snapshot) ?? Heading;
            var participants = snapshot.InArea(Area, center, heading, Exclude);
            var minimum = RequiredPlayers ?? MinPlayers;
            var maximum = RequiredPlayers ?? MaxPlayers;
            string reason = null;

            if (minimum.HasValue && participants.Count < minimum.Value)
                reason = $"需要至少 {minimum.Value} 人，实际 {participants.Count} 人。";
            else if (maximum.HasValue && participants.Count > maximum.Value)
                reason = $"允许最多 {maximum.Value} 人，实际 {participants.Count} 人。";

            // 人数错误与额外规则可以同时发生，例如分散重叠时也击中了场地机关。
            var ruleFailure = Check?.Invoke(participants);

            if (!string.IsNullOrEmpty(ruleFailure))
                reason = reason == null ? ruleFailure : reason + " " + ruleFailure;

            return new MechanicResult(snapshot, participants, reason == null, reason, center, heading,
                failureSeverity: FailureSeverity);
        }
    }
}
