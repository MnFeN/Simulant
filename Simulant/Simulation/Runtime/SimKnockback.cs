using Simulant.Game.Data;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Simulation.Runtime
{
    /// <summary>Defines the direction and movement parameters of a knockback.</summary>
    public readonly struct KnockbackEffect
    {
        internal Vector2? Center { get; }
        internal float Heading { get; }
        private readonly float _distance, _duration;
        private readonly ushort? _rowId;
        private readonly byte _additionalDistance;

        private KnockbackEffect(Vector2? center, float heading, float distance, float duration,
            ushort? rowId = null, byte additionalDistance = 0)
        {
            Center = center;
            Heading = heading;
            _distance = distance;
            _duration = duration;
            _rowId = rowId;
            _additionalDistance = additionalDistance;
        }

        public static KnockbackEffect Radial(Vector2 center, float distance, float duration)
            => new KnockbackEffect(center, 0, distance, duration);

        public static KnockbackEffect Directional(float heading, float distance, float duration)
            => new KnockbackEffect(null, heading, distance, duration);

        public static KnockbackEffect RadialFromRow(Vector2 center, ushort rowId, byte additionalDistance = 0)
            => new KnockbackEffect(center, 0, 0, 0, rowId, additionalDistance);

        public static KnockbackEffect DirectionalFromRow(float heading, ushort rowId, byte additionalDistance = 0)
            => new KnockbackEffect(null, heading, 0, 0, rowId, additionalDistance);

        internal (float Distance, float Duration) GetMovement()
        {
            if (!_rowId.HasValue)
                return (_distance, _duration);

            var movement = ReadMovement(_rowId.Value, _additionalDistance);
            return (movement.Distance, movement.Duration);
        }

        internal static (float Distance, float Duration, byte Direction) ReadMovement(ushort rowId, byte additionalDistance = 0)
        {
            if (!GameDataService.Instance.GetSheet<Lumina.Excel.Sheets.Knockback>().TryGetRow(rowId, out var row))
                throw new InvalidOperationException(FormattableString.Invariant($"击退效果引用的 Knockback 行 {rowId} 不存在。"));

            var distance = row.Distance + additionalDistance;
            if (row.Speed == 0 || distance == 0)
                throw new InvalidOperationException(FormattableString.Invariant($"Knockback 行 {rowId} 的击退距离或速度为零。"));

            return (distance, distance / (float)row.Speed, row.Direction);
        }
    }

    /// <summary>技能附带的径向击退。命中时锁定名单和免疫，ACT 记录和延迟位移共用这份名单。</summary>
    internal sealed class KnockbackRule
    {
        internal ushort RowId { get; }
        private readonly double? _delay;
        private readonly bool _fromTarget;
        private readonly bool _ignoreImmunity;

        internal KnockbackRule(ushort rowId, double? delay, bool fromTarget, bool ignoreImmunity)
        {
            RowId = rowId;
            _delay = delay;
            _fromTarget = fromTarget;
            _ignoreImmunity = ignoreImmunity;
        }

        internal SimActor[] SelectTargets(ActionResult hit)
            => hit.HitActors.Where(actor => actor.IsActive && (!_fromTarget || actor != hit.Target)
                && (_ignoreImmunity || !actor.IsKnockbackImmune)).Distinct().ToArray();

        internal void Apply(ActionResult hit, SimActor[] targets)
        {
            var afterMovement = hit.Action.KnockbackCallback;
            if (targets.Length == 0 && afterMovement == null)
                return;

            var movement = KnockbackEffect.ReadMovement(RowId);
            // Direction 6 的起点和方向由独立的 ActorControl 指令给出，技能演出无法决定它们。
            if (movement.Direction == 6 && (!_delay.HasValue || !_fromTarget || hit.Target == null))
                throw new InvalidOperationException($"技能 {hit.Action.Id} 的 Knockback 行 {RowId} 需要指定延迟并以主目标为击退中心。");

            var scheduler = hit.Caster.Manager.Scheduler;
            var delay = _delay ?? GetDelay(hit);
            if (delay > 0)
                scheduler.ScheduleRelativeToNode(delay, Move, $"技能 {hit.Action.Id} 击退", finishOnMechanicFailure: true);
            else
                Move();

            void Move()
            {
                var center = _fromTarget ? hit.Target.Pos : hit.Center;
                SimKnockback.Resolve(scheduler, targets, KnockbackEffect.Radial(center, movement.Distance, movement.Duration),
                    ignoreImmunity: true, afterMovement: afterMovement);
            }
        }

        private static double GetDelay(ActionResult hit)
        {
            var data = GameDataService.Instance;
            var caster = hit.Caster.Entity.Native;
            var actionId = hit.Action.Id;
            var delay = data.GetActionEffectTiming(actionId, caster.ModelContainer.ModelCharaId)?.FirstTargetDelay;
            // 欧米茄 M 切换为 F 后仍以原本的 BNpcBase 登记能量放出，两种形态的演出起点一致。
            if (!delay.HasValue && data.GetSheet<Lumina.Excel.Sheets.BNpcBase>().TryGetRow(caster.BaseId, out var npc))
                delay = data.GetActionEffectTiming(actionId, (int)npc.ModelChara.RowId)?.FirstTargetDelay;
            return delay ?? throw new InvalidOperationException($"无法从技能 {actionId} 的演出读取击退延迟，请在 Knockback 中指定 delay。");
        }
    }

    public static class SimKnockback
    {
        /// <summary>
        /// Resolves immunity at skill hit time and applies knockback from live positions.<br />
        /// · hitActors: actors hit by the skill, or the whole party for a raid-wide knockback.<br />
        /// · movementAt: absolute session time for movement. Omit to apply immediately.<br />
        /// · ignoreImmunity: enable for effects that bypass knockback immunity.<br />
        /// · suspendFor: optional behavior pause in seconds for all included hit actors.<br />
        /// · beforeMovement / afterMovement: callbacks around the movement step.
        /// </summary>
        public static void Resolve(SimScheduler scheduler, IEnumerable<SimActor> hitActors, KnockbackEffect effect,
            double? movementAt = null, SimActor exclude = null, bool ignoreImmunity = false, double suspendFor = 0,
            Action beforeMovement = null, Action afterMovement = null, string name = null)
        {
            if (scheduler == null)
                throw new ArgumentNullException(nameof(scheduler));
            if (hitActors == null)
                throw new ArgumentNullException(nameof(hitActors));

            SimTimeline.ValidateSeconds(suspendFor, nameof(suspendFor));
            var (distance, duration) = effect.GetMovement();
            var hits = hitActors.Where(actor => actor?.IsActive == true && actor != exclude).Distinct()
                .Select(actor => (Actor: actor, KnockedBack: ignoreImmunity || !actor.IsKnockbackImmune)).ToArray();

            void Apply()
            {
                beforeMovement?.Invoke();
                foreach (var hit in hits)
                {
                    if (!hit.Actor.IsActive)
                        continue;
                    if (suspendFor > 0)
                        hit.Actor.SuspendBehavior(suspendFor);
                    if (hit.KnockedBack)
                        hit.Actor.ApplyKnockback(effect.Heading, effect.Center, distance, duration);
                }
                if (!scheduler.IsDrainingFailure)
                    afterMovement?.Invoke();
            }

            if (movementAt.HasValue)
                scheduler.Schedule(movementAt.Value, Apply, name ?? "击退位移开始", finishOnMechanicFailure: true);
            else
                Apply();
        }
    }
}
