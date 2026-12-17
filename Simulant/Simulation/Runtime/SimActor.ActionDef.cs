using Simulant.Simulation.Checks;
using System;
using System.Numerics;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimActor
    {
        /// <summary>按同一份站位锁定范围命中，供多道技能交叉检查后再统一演出。</summary>
        internal ActionResult LockHit(ActionDef action, Vector2 center, float heading, PartySnapshot snapshot)
            => new ActionResult(action, this, this, new Vector3(center, 0), heading, snapshot);

        /// <summary>立即结算，默认以自身为演出目标。省略快照时使用当前站位。</summary>
        public ActionResult Execute(ActionDef action, SimActor target = null, float? heading = null, PartySnapshot snapshot = null)
            => ResolveAction(action, target ?? this, null, heading, snapshot);

        /// <summary>在指定落点结算无目标技能，不移动施法者。</summary>
        public ActionResult ExecuteAt(ActionDef action, Vector3 position, float heading = 0, PartySnapshot snapshot = null)
            => ResolveAction(action, null, position, heading, snapshot);

        /// <summary>中止当前读条，在施法者位置结算无目标技能。</summary>
        public ActionResult ExecuteUntargeted(ActionDef action, float? heading = null, PartySnapshot snapshot = null)
            => FinishUntargeted(() => ResolveAction(action, null, null, heading, snapshot));

        internal ActionResult FinishUntargeted(Func<ActionResult> resolve)
        {
            BehaviorController?.ManualAction(this);
            lock (_castGate)
            {
                if (!CanStartAction)
                    return null;

                CancelCast();
                if (!CanStartAction || _cast != null)
                    return null;
                return resolve();
            }
        }

        /// <summary>先将演出假人移到起点，再结算技能。</summary>
        public ActionResult ExecuteFrom(ActionDef action, Vector2 position, float heading, PartySnapshot snapshot = null)
        {
            ActorSetPos(new Vector3(position, 0), heading);
            return Execute(action, heading: heading, snapshot: snapshot);
        }

        private ActionResult ResolveAction(ActionDef action, SimActor target, Vector3? origin, float? heading,
            PartySnapshot snapshot = null)
            => new ActionResult(action, this, target, origin, heading ?? Heading, snapshot).Apply(origin);
    }
}
