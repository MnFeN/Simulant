using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Simulation.Checks
{
    /// <summary>保存本次判定的站位和参与者，供后续演出直接使用。</summary>
    public sealed class CheckResult
    {
        public PartySnapshot Snapshot { get; }
        public IReadOnlyList<PartyMemberSnapshot> Participants { get; }
        public bool Success { get; }
        public MechanicFailureSeverity FailureSeverity { get; }
        public string Reason { get; }
        /// <summary>详细错误已送达玩家时设为 true，避免中断流程再发送简略提示。</summary>
        public bool FailureReported { get; set; }
        public Vector2 Center { get; }
        public float Heading { get; }
        public IReadOnlyList<CheckResult> Children { get; }
        internal IEnumerable<SimActor> HitActors => Participants.Select(member => member.Actor);

        /// <summary>指定队员是否参与了本次判定。</summary>
        public bool Contains(int slot) => Participants.Any(member => member.Slot == slot);

        /// <summary>使用本次判定的参与者结算技能，演出目标不影响命中名单。</summary>
        internal ActionResult Apply(SimActor caster, ActionDef action, SimActor target = null, float? heading = null)
            => new ActionResult(action, caster, target ?? caster, this).Apply(heading: heading ?? caster.Heading);

        /// <summary>在指定落点播放无目标技能，复用本次判定。</summary>
        internal ActionResult ApplyAt(SimActor caster, ActionDef action, Vector3 position, float heading = 0)
            => new ActionResult(action, caster, null, this).Apply(position, heading);

        internal ActionResult ApplyUntargeted(SimActor caster, ActionDef action, float? heading = null)
            => caster.FinishUntargeted(() => ApplyAt(caster, action, caster.Pos3D, heading ?? caster.Heading));

        internal ActionResult ApplyFrom(SimActor caster, ActionDef action, Vector2 position, float heading)
        {
            caster.ActorSetPos(new Vector3(position, 0), heading);
            return Apply(caster, action, heading: heading);
        }

        /// <summary>从本次判定的实际名单生成固定位置或固定点名描述，不重新读取实体，也不改变成功与否。</summary>
        public MechanicError DescribeFailure(string description, IEnumerable<int> expected, int? target = null)
            => target.HasValue
                ? MechanicError.Targeted(description, expected, Participants.Select(member => member.Slot), target.Value, Reason)
                : MechanicError.Fixed(description, expected, Participants.Select(member => member.Slot), Reason);

        /// <summary>单人引导时，预定引导者也是唯一应受击的队员。</summary>
        public MechanicError DescribeBaitFailure(string description, int expectedTarget, int? actualTarget)
            => DescribeBaitFailure(description, new[] { expectedTarget }, expectedTarget, actualTarget);

        /// <summary>实际引导目标应取自锁定时保存的目标或本次 Snapshot，不能重新查询正在移动的实体。</summary>
        public MechanicError DescribeBaitFailure(string description, IEnumerable<int> expected,
            int expectedTarget, int? actualTarget, int? source = null)
            => MechanicError.Bait(description, expected, Participants.Select(member => member.Slot),
                expectedTarget, actualTarget, source, Reason);

        public CheckResult(PartySnapshot snapshot, IEnumerable<PartyMemberSnapshot> participants, bool success,
            string reason = null, Vector2 center = default(Vector2), float heading = 0,
            IEnumerable<CheckResult> children = null, MechanicFailureSeverity failureSeverity = MechanicFailureSeverity.Fatal)
        {
            if (failureSeverity != MechanicFailureSeverity.Warning && failureSeverity != MechanicFailureSeverity.Fatal)
                throw new ArgumentOutOfRangeException(nameof(failureSeverity), "机制失败级别无效。");

            Snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));

            if (participants == null)
                throw new ArgumentNullException(nameof(participants));

            Participants = participants as System.Collections.ObjectModel.ReadOnlyCollection<PartyMemberSnapshot>
                ?? Array.AsReadOnly(participants.ToArray());
            Success = success;
            FailureSeverity = failureSeverity;
            Reason = reason;
            Center = center;
            Heading = heading;
            Children = Array.AsReadOnly((children ?? Enumerable.Empty<CheckResult>()).ToArray());
        }
    }
}
