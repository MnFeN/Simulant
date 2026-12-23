using Simulant.Simulation.Checks;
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
        private bool IsArea { get; }

        internal ActionResult(ActionDef action, SimActor caster, SimActor target, CheckResult check)
        {
            Action = action;
            Caster = caster;
            Target = target;
            Snapshot = check.Snapshot;
            Center = check.Center;
            Heading = check.Heading;
            Hits = check.Participants;
            IsArea = true;
            HitActors = Array.AsReadOnly(Hits.Select(hit => hit.Actor).ToArray());
        }

        internal ActionResult(ActionDef action, SimActor caster, SimActor target, Vector3? origin, float heading,
            PartySnapshot snapshot)
        {
            Action = action;
            Caster = caster;
            Target = target;
            var mode = action.ResolveTargeting(caster, target);
            Heading = heading;
            Snapshot = snapshot ?? Capture(mode, caster, target);
            var area = mode == ActionTargeting.Auto || mode == ActionTargeting.Gaze ? action.Area : default;
            var anchor = area.CenteredOnTarget || mode == ActionTargeting.Single ? target ?? caster : caster;
            Center = origin.HasValue ? new Vector2(origin.Value.X, origin.Value.Y) : Snapshot.PositionOf(anchor);
            IsArea = mode != ActionTargeting.Single && mode != ActionTargeting.None;
            Hits = mode == ActionTargeting.Single
                ? Array.AsReadOnly(Snapshot.Members.Where(member => member.Actor == target).ToArray())
                : ActionDef.SelectHits(Snapshot, area, Center, heading, mode == ActionTargeting.Gaze ? target : null, mode);
            HitActors = Array.AsReadOnly(Hits.Select(hit => hit.Actor).ToArray());
        }

        /// <summary>按已锁定的名单播放演出、记录日志并施加状态。演出落点和方向可以与判定不同。</summary>
        internal ActionResult Apply(Vector3? origin = null, float? heading = null)
        {
            var facing = heading ?? Heading;
            var hitTargets = HitActors.Where(actor => actor?.IsActive == true)
                .Select(actor => actor.Entity).Distinct().ToArray();
            var animationLock = Action.AnimationLock;
            if (animationLock > 0)
                Caster.BossBehaviorController?.SuspendBoss(Caster, animationLock);

            if (Target != null)
                Caster.Entity.ExecuteActionEffect(Action.Id, Target.Entity, facing, animationLock, hitTargets);
            else
            {
                origin = origin ?? Caster.Pos3D;
                Caster.Entity.ExecuteActionEffectAt(Action.Id, origin.Value, facing, animationLock, hitTargets);
            }

            Caster.CombatLog?.Ability(Caster.Entity, Action.Id, Target?.Entity, origin, facing, animationLock, hitTargets, Action.PacketCapacity(IsArea));
            Action.ApplyHitStatus(Caster, HitActors);
            return this;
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
