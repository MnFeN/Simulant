using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Simulation.Runtime
{
    /// <summary>一次技能结算。主目标用于演出，实际命中者可以有多名，也可以为空。</summary>
    public sealed class ActionResult
    {
        public ActionDef Action { get; }
        public SimActor Caster { get; }
        public SimActor Target { get; }
        public PartySnapshot Snapshot { get; }
        public Vector2 Center { get; }
        public float Heading { get; }
        public IReadOnlyList<PartyMemberSnapshot> Hits { get; }
        public IReadOnlyList<SimActor> HitActors { get; }
        /// <summary>保留本次筛选受击者时使用的范围，供场地物件判定复用。</summary>
        internal ActionArea Area { get; }
        internal bool HasHitList { get; }

        internal ActionResult(ActionDef action, SimActor caster, SimActor target, Vector3? origin, float facing,
            PartySnapshot snapshot, CheckResult result, IEnumerable<SimActor> hits)
        {
            Action = action;
            Caster = caster;
            Target = target;
            if (result != null)
            {
                // 判定已经完成，演出目标、落点和方向不再参与选人。
                Snapshot = result.Snapshot;
                Center = result.Center;
                Heading = result.Heading;
                Hits = result.Participants;
                HasHitList = true;
            }
            else if (hits != null)
            {
                // 点名或回放已给出有序名单，演出目标和当前站位不再影响命中。
                Snapshot = PartySnapshot.Capture(hits, caster.Manager.Party);
                Center = origin.HasValue ? new Vector2(origin.Value.X, origin.Value.Y) : Snapshot.PositionOf(caster);
                Heading = facing;
                Hits = Snapshot.Members;
                HasHitList = true;
            }
            else
            {
                var mode = action.ResolveTargeting(caster, target);
                Snapshot = snapshot ?? Capture(mode, caster, target);
                Area = mode == ActionTargeting.Auto || mode == ActionTargeting.Gaze ? action.Area : default;
                if (Area.RequiresEndpoint)
                {
                    if (!origin.HasValue && (target == null || target == caster))
                        throw new InvalidOperationException($"冲锋技能 {action.Id} 需要指定目标或落点。");

                    Center = Snapshot.PositionOf(caster);
                    var end = origin.HasValue ? new Vector2(origin.Value.X, origin.Value.Y) : Snapshot.PositionOf(target);
                    (Area, Heading) = Area.Between(Center, end);
                }
                else
                {
                    var anchor = Area.CenteredOnTarget || mode == ActionTargeting.Single ? target ?? caster : caster;
                    Center = origin.HasValue ? new Vector2(origin.Value.X, origin.Value.Y) : Snapshot.PositionOf(anchor);
                    Heading = facing;
                }
                Hits = mode == ActionTargeting.Single
                    ? Array.AsReadOnly(Snapshot.Members.Where(member => member.Actor == target).ToArray())
                    : ActionDef.SelectHits(Snapshot, Area, Center, Heading, mode == ActionTargeting.Gaze ? target : null, mode);
                HasHitList = mode != ActionTargeting.Single && mode != ActionTargeting.None;
            }

            HitActors = Array.AsReadOnly(Hits.Select(hit => hit.Actor).ToArray());
        }

        private static PartySnapshot Capture(ActionTargeting mode, SimActor caster, SimActor target)
        {
            if (mode == ActionTargeting.None)
                return PartySnapshot.Empty;
            var party = caster.Manager.Party;
            if (mode == ActionTargeting.Single && target != null && !party.Contains(target))
                return PartySnapshot.Capture(new[] { target });
            return PartySnapshot.Capture(party);
        }
    }
}
