using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Simulation.Checks
{
    /// <summary>某次判定中的角色位置和存活状态。Slot 保留候选列表的原始下标，直接指定受击者时保留其小队槽位。</summary>
    public readonly struct PartyMemberSnapshot
    {
        public SimActor Actor { get; }
        public Vector2 Position { get; }
        public int Slot { get; }
        /// <summary>采样时仍有生命值。离线判定中仅给出坐标的成员视为存活。</summary>
        public bool IsAlive { get; }

        public PartyMemberSnapshot(SimActor actor, Vector2 position, int slot)
        {
            if (slot < 0)
                throw new ArgumentOutOfRangeException(nameof(slot), "候选下标不能为负数。");

            ValidatePosition(position);
            Actor = actor;
            Position = position;
            Slot = slot;
            IsAlive = actor == null || actor.Entity.Hp != 0;
        }

        internal static void ValidatePosition(Vector2 position)
        {
            if (float.IsNaN(position.X) || float.IsInfinity(position.X) || float.IsNaN(position.Y) || float.IsInfinity(position.Y))
                throw new ArgumentOutOfRangeException(nameof(position), "判定坐标必须为有限数。");
        }
    }

    /// <summary>一次读取、重复查询的实际站位；查询期间不会再次访问实体。</summary>
    public sealed class PartySnapshot
    {
        public static PartySnapshot Empty { get; } = new PartySnapshot(Array.Empty<PartyMemberSnapshot>());
        public IReadOnlyList<PartyMemberSnapshot> Members { get; }

        /// <summary>可直接传入纯坐标用于离线测试；此时成员的 Actor 可以为空。</summary>
        public PartySnapshot(IEnumerable<PartyMemberSnapshot> members)
        {
            if (members == null)
                throw new ArgumentNullException(nameof(members));

            var values = members.ToArray();

            if (values.Select(member => member.Slot).Distinct().Count() != values.Length)
                throw new ArgumentException("站位快照不能包含重复的候选下标。", nameof(members));

            Members = Array.AsReadOnly(values);
        }

        public static PartySnapshot Capture(IEnumerable<SimActor> candidates)
            => Capture(candidates, null);

        /// <summary>只保留采样时存活的成员，保持原有槽位和排列顺序。</summary>
        public PartySnapshot Alive()
            => Members.All(member => member.IsAlive) ? this : new PartySnapshot(Members.Where(member => member.IsAlive));

        /// <summary>指定受击名单时按传入顺序取点，保留小队槽位，队外实体的编号排在小队之后。</summary>
        internal static PartySnapshot Capture(IEnumerable<SimActor> candidates, List<SimActor> party)
        {
            if (candidates == null)
                throw new ArgumentNullException(nameof(candidates));

            var actors = candidates.ToArray();
            var members = new List<PartyMemberSnapshot>(actors.Length);

            for (var i = 0; i < actors.Length; i++)
            {
                var actor = actors[i];

                if (actor == null || !actor.IsActive)
                    continue;

                try
                {
                    var slot = party?.IndexOf(actor) ?? i;
                    members.Add(new PartyMemberSnapshot(actor, actor.JudgementPosition, slot < 0 ? party.Count + i : slot));
                }
                catch (InvalidOperationException) when (!actor.IsActive)
                {
                }
            }

            return new PartySnapshot(members);
        }

        public IReadOnlyList<PartyMemberSnapshot> InArea(ActionArea area, Vector2 center, float heading = 0, SimActor exclude = null)
        {
            area.Contains(center, center, heading);
            return Array.AsReadOnly(Members.Where(member => !IsExcluded(member, exclude) && area.Contains(member.Position, center, heading)).ToArray());
        }

        public bool AnyInArea(ActionArea area, Vector2 center, float heading = 0, SimActor exclude = null)
        {
            area.Contains(center, center, heading);
            return Members.Any(member => !IsExcluded(member, exclude) && area.Contains(member.Position, center, heading));
        }

        internal Vector2 PositionOf(SimActor actor)
        {
            foreach (var member in Members)
                if (member.Actor == actor)
                    return member.Position;
            return actor.JudgementPosition;
        }

        public PartyMemberSnapshot Get(int slot)
        {
            foreach (var member in Members)
                if (member.Slot == slot)
                    return member;

            throw new InvalidOperationException($"站位快照中没有候选下标为 {slot} 的有效角色。");
        }

        public PartyMemberSnapshot? Nearest(Vector2 center, SimActor exclude = null)
            => ByDistance(center, exclude, farthest: false).Select(member => (PartyMemberSnapshot?)member).FirstOrDefault();

        public IReadOnlyList<PartyMemberSnapshot> Nearest(Vector2 center, int count, SimActor exclude = null)
            => TakeByDistance(center, count, exclude, farthest: false);

        /// <summary>选择最远一人。距离相同时优先原槽位较小者，无候选时返回空。</summary>
        public PartyMemberSnapshot? Farthest(Vector2 center, SimActor exclude = null)
            => ByDistance(center, exclude, farthest: true).Select(member => (PartyMemberSnapshot?)member).FirstOrDefault();

        /// <summary>从远到近选择至多 count 名不同成员。距离相同时优先原槽位较小者。</summary>
        public IReadOnlyList<PartyMemberSnapshot> Farthest(Vector2 center, int count, SimActor exclude = null)
            => TakeByDistance(center, count, exclude, farthest: true);

        private IReadOnlyList<PartyMemberSnapshot> TakeByDistance(Vector2 center, int count, SimActor exclude, bool farthest)
        {
            if (count < 0)
                throw new ArgumentOutOfRangeException(nameof(count), "选取的成员数量不能为负数。");

            return Array.AsReadOnly(ByDistance(center, exclude, farthest).Take(count).ToArray());
        }

        private IEnumerable<PartyMemberSnapshot> ByDistance(Vector2 center, SimActor exclude, bool farthest)
        {
            PartyMemberSnapshot.ValidatePosition(center);
            var candidates = Members.Where(member => !IsExcluded(member, exclude));
            var ordered = farthest
                ? candidates.OrderByDescending(member => Vector2.DistanceSquared(member.Position, center))
                : candidates.OrderBy(member => Vector2.DistanceSquared(member.Position, center));
            return ordered.ThenBy(member => member.Slot);
        }

        private static bool IsExcluded(PartyMemberSnapshot member, SimActor exclude)
            => exclude != null && member.Actor != null && member.Actor.Entity.Identity == exclude.Entity.Identity;
    }
}
