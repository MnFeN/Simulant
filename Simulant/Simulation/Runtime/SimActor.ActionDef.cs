using Simulant.Simulation.Checks;
using System.Linq;
using System.Numerics;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimActor
    {
        /// <summary>
        /// 立即结算，默认以自身为演出目标。传 result 复用判定名单，传 snapshot 按技能重新选人，省略两者则取当前站位。
        /// 瞬发不打断已有读条，需要取消时先调用 StopCasting。
        /// </summary>
        public ActionResult Execute(ActionDef action, SimActor target = null, float? heading = null,
            PartySnapshot snapshot = null, CheckResult result = null)
            => ResolveAction(action, target ?? this, null, heading, snapshot, result);

        /// <summary>在施法者当前位置结算无主目标技能。</summary>
        public ActionResult ExecuteUntargeted(ActionDef action, float? heading = null,
            PartySnapshot snapshot = null, CheckResult result = null)
            => ResolveAction(action, null, null, heading, snapshot, result);

        /// <summary>在指定落点结算无主目标技能，不移动施法者。</summary>
        public ActionResult ExecuteAt(ActionDef action, Vector3 position, float heading = 0,
            PartySnapshot snapshot = null, CheckResult result = null)
            => ResolveAction(action, null, position, heading, snapshot, result);

        private ActionResult ResolveAction(ActionDef action, SimActor target, Vector3? origin, float? heading,
            PartySnapshot snapshot = null, CheckResult result = null)
        {
            var facing = heading ?? Heading;
            var resolved = new ActionResult(action, this, target, origin, facing, snapshot, result);
            var hitTargets = resolved.HitActors.Where(actor => actor?.IsActive == true)
                .Select(actor => actor.Entity).Distinct().ToArray();
            var animationLock = action.AnimationLock;
            if (animationLock > 0)
                BossBehaviorController?.SuspendBoss(this, animationLock);

            if (target != null)
                Entity.ExecuteActionEffect(action.Id, target.Entity, facing, animationLock, hitTargets);
            else
            {
                origin = origin ?? Pos3D;
                Entity.ExecuteActionEffectAt(action.Id, origin.Value, facing, animationLock, hitTargets);
            }

            CombatLog?.Ability(Entity, action.Id, target?.Entity, origin, facing, animationLock, hitTargets, action.PacketCapacity(resolved.IsArea));
            action.ApplyHitStatus(this, resolved.HitActors);
            return resolved;
        }
    }
}
