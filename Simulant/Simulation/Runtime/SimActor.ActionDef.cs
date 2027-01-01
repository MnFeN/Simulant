using Simulant.Simulation.Checks;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimActor
    {
        private double _animationLockUntil;

        // 普通技能和极限技可能在不同线程结算。按副本时钟计算，重叠的动画锁只保留较晚的截止时刻。
        internal void RecordAnimationLock(float seconds)
        {
            var until = Manager.Scheduler.ElapsedSeconds + seconds;
            var current = Volatile.Read(ref _animationLockUntil);
            while (until > current)
            {
                var previous = Interlocked.CompareExchange(ref _animationLockUntil, until, current);
                if (previous == current)
                    return;
                current = previous;
            }
        }

        internal bool IsAnimationLocked => Manager.Scheduler.ElapsedSeconds < Volatile.Read(ref _animationLockUntil);

        /// <summary>
        /// 立即结算。省略 target 或传 null 时以自身为主目标，单体技能默认命中自身。
        /// 无主目标时用 <see cref="ExecuteUntargeted"/> 或 <see cref="ExecuteAt"/>。
        /// 优先复用 result，其次采用 hits 指定的名单（空名单表示无人受击）。
        /// 两者均省略时按技能选人，snapshot 只提供候选者及其站位。
        /// 瞬发不打断已有读条，需要取消时先调用 StopCasting。
        /// </summary>
        public ActionResult Execute(ActionDef action, SimActor target = null, float? heading = null,
            PartySnapshot snapshot = null, CheckResult result = null, IEnumerable<SimActor> hits = null)
            => ResolveAction(action, target ?? this, null, heading, snapshot, result, hits);

        /// <summary>无主目标，在施法者当前位置结算。默认单体技能无人命中，范围技能仍按范围选人。</summary>
        public ActionResult ExecuteUntargeted(ActionDef action, float? heading = null,
            PartySnapshot snapshot = null, CheckResult result = null, IEnumerable<SimActor> hits = null)
            => ResolveAction(action, null, null, heading, snapshot, result, hits);

        /// <summary>无主目标，在指定落点结算，不移动施法者。默认单体技能无人命中，范围技能以该落点为中心判定。</summary>
        public ActionResult ExecuteAt(ActionDef action, Vector3 position, float heading = 0,
            PartySnapshot snapshot = null, CheckResult result = null, IEnumerable<SimActor> hits = null)
            => ResolveAction(action, null, position, heading, snapshot, result, hits);

        private ActionResult ResolveAction(ActionDef action, SimActor target, Vector3? origin, float? heading,
            PartySnapshot snapshot = null, CheckResult result = null, IEnumerable<SimActor> hits = null)
        {
            var facing = heading ?? Heading;
            var resolved = new ActionResult(action, this, target, origin, facing, snapshot, result, hits);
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

            // 原生演出只传命中名单。击退由公共位移流程执行，避免本机再消费一次 0x1F。
            var knockback = action.HitKnockback;
            var knockedBack = knockback?.SelectTargets(resolved);
            CombatLog?.Ability(Entity, action.Id, target?.Entity, origin, facing, animationLock, hitTargets,
                action.PacketCapacity(resolved.HasHitList),
                knockback == null ? null : new[] { new ActionEffect { Type = 0x1F, Value = knockback.RowId } }, knockedBack);
            knockback?.Apply(resolved, knockedBack, origin ?? Pos3D);
            action.ApplyHitStatus(this, resolved.HitActors);
            return resolved;
        }
    }
}
