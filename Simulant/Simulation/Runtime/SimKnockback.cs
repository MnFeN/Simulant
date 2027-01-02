using Simulant.Game.Data;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using Attract = Lumina.Excel.Sheets.Attract;
using static Simulant.Utils.Maths;

namespace Simulant.Simulation.Runtime
{
    /// <summary>径向或定向击退。调用方指定中心或方向，查表时用总距离除以速度得到位移时长。</summary>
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

        /// <summary>从指定中心向外击退。距离单位为米，位移时长单位为秒。</summary>
        public static KnockbackEffect Radial(Vector2 center, float distance, float duration)
            => new KnockbackEffect(center, 0, distance, duration);

        /// <summary>沿绝对方向击退，方向用弧度表示。距离单位为米，位移时长单位为秒。</summary>
        public static KnockbackEffect Directional(float heading, float distance, float duration)
            => new KnockbackEffect(null, heading, distance, duration);

        /// <summary>从指定中心向外击退。additionalDistance 对应 0x1F 的 Param0，单位为米。</summary>
        public static KnockbackEffect RadialFromRow(Vector2 center, ushort rowId, byte additionalDistance = 0)
            => new KnockbackEffect(center, 0, 0, 0, rowId, additionalDistance);

        /// <summary>沿指定的绝对方向（弧度）击退。additionalDistance 对应 0x1F 的 Param0，单位为米。</summary>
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

    /// <summary>命中时锁定位移名单和免疫，ACT 记录和延迟位移共用这份名单。</summary>
    internal abstract class ForcedMovementRule
    {
        internal ActionEffect Effect { get; }
        internal ushort RowId => Effect.Value;
        protected double? Delay { get; }
        protected bool FromTarget { get; }
        private readonly bool _ignoreImmunity;

        protected ForcedMovementRule(byte type, ushort rowId, double? delay, bool ignoreImmunity, bool fromTarget = false)
        {
            if (delay.HasValue)
                SimTimeline.ValidateSeconds(delay.Value, nameof(delay));
            Effect = new ActionEffect { Type = type, Value = rowId };
            Delay = delay;
            FromTarget = fromTarget;
            _ignoreImmunity = ignoreImmunity;
        }

        internal bool CanMove(SimActor actor)
            => actor.IsActive && (_ignoreImmunity || !actor.IsKnockbackImmune);

        internal SimActor[] SelectTargets(ActionResult hit)
            => hit.HitActors.Where(actor => (!FromTarget || actor != hit.Target) && CanMove(actor)).Distinct().ToArray();

        internal abstract void Apply(ActionResult hit, SimActor[] targets, Vector3? origin);

        protected void Schedule(SimActor caster, uint actionId, Func<bool> tryMove, string name, Action afterMovement)
        {
            var scheduler = caster.Manager.Scheduler;
            var delay = Delay ?? GetDelay(caster, actionId);
            if (delay > 0)
                scheduler.ScheduleRelativeToNode(delay, StartMovement, $"技能 {actionId} {name}", finishOnMechanicFailure: true);
            else
                StartMovement();

            void StartMovement()
            {
                if (tryMove() && !scheduler.IsDrainingFailure)
                    afterMovement?.Invoke();
            }
        }

        private static double GetDelay(SimActor source, uint actionId)
        {
            var data = GameDataService.Instance;
            var caster = source.Entity.Native;
            var delay = data.GetActionEffectTiming(actionId, caster.ModelContainer.ModelCharaId)?.FirstTargetDelay;
            // 欧米茄 M 切换为 F 后仍以原本的 BNpcBase 登记能量放出，两种形态的演出起点一致。
            if (!delay.HasValue && data.GetSheet<Lumina.Excel.Sheets.BNpcBase>().TryGetRow(caster.BaseId, out var npc))
                delay = data.GetActionEffectTiming(actionId, (int)npc.ModelChara.RowId)?.FirstTargetDelay;
            return delay ?? throw new InvalidOperationException($"无法从技能 {actionId} 的演出读取位移延迟，请显式指定 delay。");
        }
    }

    internal sealed class KnockbackRule : ForcedMovementRule
    {
        private readonly Vector2? _networkDestination;

        internal KnockbackRule(ushort rowId, double? delay, bool ignoreImmunity, bool fromTarget, Vector2? networkDestination)
            : base(0x1F, rowId, delay, ignoreImmunity, fromTarget)
        {
            _networkDestination = networkDestination;
        }

        internal override void Apply(ActionResult hit, SimActor[] targets, Vector3? origin)
        {
            var movement = KnockbackEffect.ReadMovement(RowId);
            // 这里用手填延迟模拟 0xE1 的到达时刻，按主目标和受击者当时的位置还原各自的方向。
            if (movement.Direction == 6 && (!Delay.HasValue || !FromTarget || hit.Target == null))
                throw new InvalidOperationException($"技能 {hit.Action.Id} 的 Knockback 行 {RowId} 需要指定延迟并以主目标为击退中心。");

            var source = origin ?? hit.Caster.Pos3D;
            var scheduler = hit.Caster.Manager.Scheduler;
            Schedule(hit.Caster, hit.Action.Id, TryMove, "击退", hit.Action.ForcedMovementCallback);

            bool TryMove()
            {
                // 普通径向击退从结算时的施法源或指定落点向外推，命中范围的中心可能在受击者脚下。
                // 以主目标为源的击退则在位移开始时读取主目标的位置。
                var effect = movement.Direction == 3
                    ? KnockbackEffect.Directional(hit.Heading, movement.Distance, movement.Duration)
                    : KnockbackEffect.Radial(FromTarget ? hit.Target.Pos : new Vector2(source.X, source.Y), movement.Distance, movement.Duration);
                SimKnockback.Resolve(scheduler, targets, effect, ignoreImmunity: true, networkDestination: _networkDestination);
                return true;
            }
        }
    }

    internal sealed class AttractRule : ForcedMovementRule
    {
        internal AttractRule(ushort rowId, double? delay, bool ignoreImmunity = false)
            : base(0x20, rowId, delay, ignoreImmunity)
        {
        }

        internal override void Apply(ActionResult hit, SimActor[] targets, Vector3? origin)
            => Apply(hit.Caster, hit.Action.Id, targets, hit.Action.ForcedMovementCallback);

        internal void Apply(SimActor caster, uint actionId, SimActor[] targets, Action afterMovement = null)
        {
            if (!GameDataService.Instance.GetSheet<Attract>().TryGetRow(RowId, out var row))
                throw new InvalidOperationException($"吸引效果引用的 Attract 行 {RowId} 不存在。");
            if (row.Direction == 6)
                return;
            if (row.Speed == 0)
                throw new InvalidOperationException($"Attract 行 {RowId} 的吸引速度为零。");
            if (row.Direction != 0 && row.Direction != 3 && row.Direction != 4 && row.Direction != 5)
                throw new InvalidOperationException($"不支持 Attract 行 {RowId} 的吸引方向 {row.Direction}。");

            Schedule(caster, actionId, TryMove, "吸引", afterMovement);

            bool TryMove()
            {
                if (!caster.IsActive)
                    return false;
                foreach (var target in targets)
                    Pull(caster, target, row);
                return true;
            }
        }

        private static void Pull(SimActor source, SimActor target, Attract row)
        {
            if (!target.IsActive)
                return;

            var delta = source.Pos - target.Pos;
            double heading;
            float distance;
            if (row.Direction == 0)
            {
                heading = delta.Heading();
                distance = delta.Length();
                if (row.UseDistanceBetweenHitboxes)
                    distance -= source.Entity.HitboxRadius + target.Entity.HitboxRadius;
            }
            else
            {
                var offset = row.Direction == 3 ? π : row.Direction == 4 ? π / 2 : -π / 2;
                heading = NormalizeRad(source.Heading + offset);
                distance = Vector2.Dot(delta, UnitVector(heading));
            }

            distance = Math.Min(distance - row.MinRemainingDistance, row.MaxDistance);
            if (distance > 0)
                target.ApplyKnockback((float)heading, null, distance, distance / row.Speed);
        }
    }

    public static class SimKnockback
    {
        /// <summary>调用时确定受击者和防击退状态，开始位移时读取实际站位。</summary>
        /// <param name="scheduler">当前模拟的调度器。</param>
        /// <param name="hitActors">本次技能实际命中的角色。</param>
        /// <param name="effect">已指定中心或绝对方向的击退效果。</param>
        /// <param name="movementAt">开始位移的会话绝对时间（秒）。省略时立即执行。</param>
        /// <param name="exclude">从受击名单中排除的角色。</param>
        /// <param name="ignoreImmunity">无视防击退状态。</param>
        /// <param name="suspendFor">开始位移时暂停角色行为的秒数，也作用于免疫击退的受击者。</param>
        /// <param name="beforeMovement">开始处理本批位移前调用一次。</param>
        /// <param name="afterMovement">本批位移指令发出后调用一次，无需等到落地。机制失败收尾时跳过。</param>
        /// <param name="name">延迟位移的时间轴节点名称。</param>
        /// <param name="networkDestination">仅替换网络角色的击退终点，保留原速度和行为暂停时长。</param>
        public static void Resolve(SimScheduler scheduler, IEnumerable<SimActor> hitActors, KnockbackEffect effect,
            double? movementAt = null, SimActor exclude = null, bool ignoreImmunity = false, double suspendFor = 0,
            Action beforeMovement = null, Action afterMovement = null, string name = null, Vector2? networkDestination = null)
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
                        hit.Actor.ApplyKnockback(effect.Heading, effect.Center, distance, duration, networkDestination);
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
