using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Simulation.Checks
{
    /// <summary>通用范围判定：可用于塔、分摊和范围伤害；额外规则不改变实际入内人数。</summary>
    public sealed class AreaCheck : SimCheck
    {
        private readonly ActionDef? _action;
        private ActionDef Action => _action ?? throw new InvalidOperationException($"判定「{Name}」没有技能定义，无法绑定施法者。");
        private readonly ActionResult _resolved;
        private int[] _expected;
        public ActionArea Area { get; set; }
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
        /// <summary>检查参与者的层数、颜色等附加条件。满足条件时返回空值，否则返回失败原因。</summary>
        public Func<IReadOnlyList<PartyMemberSnapshot>, string> Rule { get; set; }

        public AreaCheck()
        {
        }

        public AreaCheck(string name, ActionArea area, Vector2 center = default)
        {
            Name = name;
            Area = area;
            Center = center;
        }

        /// <summary>以判定快照中指定队员的位置为中心。</summary>
        public AreaCheck(string name, ActionArea area, int centerSlot)
            : this(name, area)
        {
            CenterAtResolve = snapshot => snapshot.Get(centerSlot).Position;
        }

        /// <summary>按给定的起终点锁定冲锋矩形，判定时再读取队员站位。</summary>
        public AreaCheck(string name, ActionArea area, Vector2 start, Vector2 end)
            : this(name, area, start)
        {
            (Area, Heading) = area.Between(start, end);
        }

        public AreaCheck(string name, ActionDef action, Vector2 center = default)
            : this(name, action.Area, center)
        {
            _action = action;
        }

        public AreaCheck(string name, ActionDef action, int centerSlot)
            : this(name, action.Area, centerSlot)
        {
            _action = action;
        }

        /// <summary>按技能表或显式范围确定冲锋宽度及左右侧。</summary>
        public AreaCheck(string name, ActionDef action, Vector2 start, Vector2 end)
            : this(name, action.Area, start, end)
        {
            _action = action;
        }

        /// <summary>复用已结算技能的命中名单和选人时使用的范围，不重新读取站位或筛选队员。</summary>
        public AreaCheck(string name, ActionResult hit)
            : this(name, hit.Area, hit.Center)
        {
            _action = hit.Action;
            _resolved = hit;
            LockedSnapshot = hit.Snapshot;
            Heading = hit.Heading;
        }

        /// <summary>按指定的小队槽位设置所需人数和参与者名单，忽略排列顺序。</summary>
        public AreaCheck RequireSlots(params int[] expected)
        {
            RequiredPlayers = expected.Length;
            _expected = expected;
            return this;
        }

        /// <summary>按 RequireSlots 的名单报告失误，可注明点名者。名单差异不自动归责。</summary>
        internal AreaCheck ReportTo<TScene>(SimPresetBase<TScene> preset, int? target = null) where TScene : SimScene
        {
            Failed = result => preset.Report(result.DescribeFailure(Name, _expected, target), result);
            return this;
        }

        /// <summary>由指定施法者播放本次范围判定的技能。矩形默认沿判定方向播放。</summary>
        internal AreaCheck From(SimActor caster, SimActor target = null, float? heading = null)
        {
            var action = Action;
            Visual = result => caster.Execute(action, target, heading ?? (Area.IsRectangle ? result.Heading : (float?)null), result: result);
            return this;
        }

        /// <summary>播放演出时取用木人，默认使用判定中心和朝向。施法点与判定起点不同时可单独指定。</summary>
        internal AreaCheck FromDummy(SimScene scene, SimActor target = null, Vector2? position = null, float? heading = null)
        {
            var action = Action;
            Visual = result =>
            {
                var facing = heading ?? result.Heading;
                scene.NextDummy(position ?? result.Center, facing).Execute(action, target, facing, result: result);
            };
            return this;
        }

        /// <summary>以施法者当前位置结算无主目标技能。</summary>
        internal AreaCheck Untargeted(SimActor caster)
        {
            var action = Action;
            Visual = result => caster.ExecuteUntargeted(action, result: result);
            return this;
        }

        /// <summary>在指定地面坐标结算，不移动施法者。</summary>
        internal AreaCheck AtGround(SimActor caster, Vector3 position, float? heading = null)
        {
            var action = Action;
            Visual = result => caster.ExecuteAt(action, position, heading ?? result.Heading, result: result);
            return this;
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
                throw new InvalidOperationException("判定人数范围无效。");

            // 已结算的技能只核对名单，直接点名的技能也可以没有几何范围。
            if (_resolved == null)
                Area.Contains(Center, Center, Heading);
        }

        protected override CheckResult Evaluate(PartySnapshot snapshot)
        {
            var center = CenterAtResolve?.Invoke(snapshot) ?? Center;
            var heading = HeadingAtResolve?.Invoke(snapshot) ?? Heading;
            var participants = _resolved?.Hits ?? ActionDef.SelectHits(snapshot, Area, center, heading, Exclude,
                _action?.Targeting ?? ActionTargeting.Auto);
            var minimum = RequiredPlayers ?? MinPlayers;
            var maximum = RequiredPlayers ?? MaxPlayers;
            string reason = null;

            if (minimum.HasValue && participants.Count < minimum.Value)
                reason = $"需要至少 {minimum.Value} 人，实际 {participants.Count} 人。";
            else if (maximum.HasValue && participants.Count > maximum.Value)
                reason = $"允许最多 {maximum.Value} 人，实际 {participants.Count} 人。";

            // 人数、分工和附加条件独立检查，例如分散重叠时也击中了场地机关。
            if (_expected != null)
                AddFailure(CheckPartyAssignment(participants, _expected));
            AddFailure(Rule?.Invoke(participants));

            return new CheckResult(snapshot, participants, reason == null, reason, center, heading,
                failureSeverity: FailureSeverity);

            void AddFailure(string failure)
            {
                if (!string.IsNullOrEmpty(failure))
                    reason = reason == null ? failure : reason + " " + failure;
            }
        }
    }
}
