using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Simulation.Timeline;
using Simulant.Simulation.Runtime.PlayerActions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using GeneralActionId = Simulant.Simulation.Runtime.PlayerActions.GeneralActions.ActionId;
using GeneralStatusId = Simulant.Simulation.Runtime.PlayerActions.GeneralActions.StatusId;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimEntityManager
    {
        // Optional observer on the encounter, never on the globally running action scheduler.
        // Only the P1/P2 local practice installs a listener. Effects, not skill requests, are counted.
        internal Action<Character, Character, uint, uint, bool> PracticeHit;
        internal Action<Character, Character, ushort, float> PracticeBuff;
        internal Func<Character,uint> PracticeHealCap;

        private void NotifyPracticeHit(Character source, Character target, uint id, IEnumerable<ActionEffect> effects)
        {
            var observe = PracticeHit;
            if (observe == null || effects == null || target == null) return;
            foreach (var e in effects)
                if (e.Type == 3 && (e.Param4 & 0x80) == 0)
                {
                    uint amount = e.Value;
                    if ((e.Param4 & 0x40) != 0) amount |= (uint)e.Param3 << 16;
                    if (amount != 0) observe(source, target, id, amount, false);
                }
        }

        /// <summary>本会话施加的状态及其到期、结算和清理信息。</summary>
        private sealed class OwnedStatus
        {
            internal Character Actor => Participant.Entity;
            internal Character Source;
            internal ushort StatusId;

            internal bool TryGetParam(out ushort param)
            {
                var found = Actor.TryGetStatus(StatusId, out var status, Source);
                param = status.Param;
                return found;
            }

            /// <summary>状态持有者在本会话中的模拟角色，用于移动限制和小队状态判定。</summary>
            internal SimActor Participant;

            /// <summary>此状态有效时是否限制持有者主动移动。</summary>
            internal bool LockMovement;

            /// <summary>此状态是否作为可被伤害直接击破的护盾处理。</summary>
            internal bool BreaksOnDamage;

            /// <summary>状态有效期间，施加者成功结算本机技能时的回调。参数依次为状态持有者和技能结算结果。</summary>
            internal Action<Character, PlayerActionResult> OnAction;

            /// <summary>护盾被击破后的回调，参数为护盾持有者。</summary>
            internal Action<Character> OnBreak;

            /// <summary>状态持有者受伤后的回调，参数为角色和实际损失的生命值。</summary>
            internal Action<Character, uint> OnDamage;

            /// <summary>模拟状态到期时的回调，参数为状态持有者。</summary>
            internal Action<Character> OnExpire;

            /// <summary>状态有效期间随统一三秒刻度执行的回调，参数为状态持有者。</summary>
            internal Action<Character> OnTick;

            /// <summary>相对会话调度器起点的到期时刻，单位为秒。正无穷表示不会自动到期。</summary>
            internal double ExpiresAt;

            /// <summary>移除到期状态的调度任务。刷新或清理状态时取消旧任务。</summary>
            internal SimScheduledAction Expiry;

            /// <summary>添加状态时登记的 ACT 日志参数，供移除日志复用。未登记时为空。</summary>
            internal ushort? LoggedParam;
        }

        private readonly List<OwnedStatus> _statuses = new List<OwnedStatus>();

        internal Character[] GetActivePartyCharacters(bool includeDead = false)
        {
            lock (_gate)
            {
                return Party.Where(actor => actor.IsActive && (includeDead || actor.Entity.HP != 0))
                    .Select(actor => actor.Entity).ToArray();
            }
        }

        private static bool IsShirkTarget(SimActor actor)
            => actor != null && actor.Entity.Identity.Slot != 0 && actor.IsActive && actor.Entity.HP != 0;

        internal bool TryUseEnmityAction(Character player, ActionRequest request, bool provoke)
        {
            lock (_gate)
            {
                if (!_acceptingEntities || !_scheduler.IsRunning || GetInvulnerability(player.Job).Action == 0 ||
                    !_actors.TryGetValue(player.Identity, out var source) || !source.IsActive || source.Entity.HP == 0 ||
                    !Party.Contains(source))
                    return false;

                if (provoke && Party.Count > 1 && _partyService?.IsOwnedBy(this) != true)
                    return false;

                // 网络战斗角色使用 Type 0 的完整 GameObjectId，按请求当时的目标结算。
                var candidates = provoke
                    ? _partyEnmity.Keys.Where(actor => actor.IsActive && actor.Entity.HP != 0 && actor.Entity.IsTargetable)
                    : Party.Where(IsShirkTarget);
                var target = candidates.FirstOrDefault(actor => actor != source && request.TargetId == actor.Id);
                if (target == null)
                    return false;

                UseEnmityAction(source, provoke, target, request);
                return true;
            }
        }

        internal void UsePartyEnmityAction(SimActor source, bool provoke, SimActor target)
        {
            lock (_gate)
            {
                if (!_acceptingEntities || !source.IsActive || source.Entity.HP == 0 || !target.IsActive || target.Entity.HP == 0)
                    return;

                UseEnmityAction(source, provoke, target);
            }
        }

        private void UseEnmityAction(SimActor source, bool provoke, SimActor target, ActionRequest request = null)
        {
            var bosses = provoke ? new[] { target } : _partyEnmity.Keys.Where(boss => boss.IsActive && boss.Entity.HP != 0).ToArray();
            foreach (var boss in bosses)
            {
                var scores = new Dictionary<SimActor, float>(_partyEnmity[boss]);
                if (provoke)
                {
                    var first = OrderedPartyEnmity(scores).FirstOrDefault(actor => actor.Entity.HP != 0);
                    scores[source] = (first == null ? 0 : scores[first]) + 20;
                }
                else
                {
                    if (!scores.TryGetValue(source, out var before) || before == 0)
                        continue;
                    scores.TryGetValue(target, out var received);
                    var amount = before * 0.25f;
                    scores[source] = before - amount;
                    scores[target] = received + amount;
                }

                var leader = OrderedPartyEnmity(scores).First(actor => actor.Entity.HP != 0);
                var percentages = Party.Select(actor => actor == leader ? 100 : actor.IsActive && actor.Entity.HP != 0 &&
                    scores.TryGetValue(actor, out var value) ? Math.Min(99, (int)(100 * value / scores[leader])) : 0).ToArray();
                PublishPartyEnmity(boss, scores, percentages);
            }

            var action = request?.ActionId ?? (uint)(provoke ? GeneralActionId.挑衅 : GeneralActionId.退避);
            ResolveAction(source.Entity, request, target.Entity, action);
        }

        internal void ResolveAction<TActionEnum>(Character source, ActionRequest request, Character target,
            TActionEnum actionId, params ActionEffect[] requestEffects)
            where TActionEnum : struct, Enum
            => ResolveAction(source, request, target, Convert.ToUInt32(actionId), requestEffects);

        internal void ResolveAction(Character source, ActionRequest request, Character target, uint actionId,
            params ActionEffect[] requestEffects)
        {
            var animationLock = PlayerActionRules.GetAnimationLock(request, actionId);
            var resolvedAt = _scheduler.ElapsedSeconds;
            if (request == null)
                source.ExecuteActionEffect(actionId, target, null, animationLock);
            else
            {
                var position = request.GroundPosition ?? target?.Pos3D ?? source.Pos3D;
                source.ReceiveActionResult(request, actionId, target, position, animationLock, requestEffects);
                var encounter = PluginHost.Instance?.PlayerActions.EncounterEntities ?? this;
                if (encounter.EnterCombatOnHostileAction)
                    encounter.TryEnterCombatFromAction(source, target);
                encounter.NotifyPracticeHit(source, target, actionId, requestEffects);
                ScheduleActionStatuses(request, actionId, null, resolvedAt);
                ConsumeSharedCastProc(source, request);
            }

            var missed = target == null && request?.Kind == ActionRequestKind.Normal;
            CombatLog?.Ability(source, actionId, missed ? source : target, request?.GroundPosition, request?.Facing, animationLock,
                missed ? Array.Empty<SimActor>() : null, null, request == null ? null : requestEffects);

            if (request?.ActionType == ActionType.Action && source.Identity.Slot == 0)
            {
                var targets = target == null ? Array.Empty<Character>() : new[] { target };
                var damaged = requestEffects?.Any(effect => effect.Type == 0x03) == true ? targets : Array.Empty<Character>();
                PluginHost.Instance?.PlayerActions.Entities?.PublishPlayerAction(
                    new PlayerActionResult(source, actionId, request, targets, damaged, resolvedAt));
            }

            // 时间轴触发的本机技能需补播动作，网络假角色由结算演出驱动。
            if (request == null && source.Identity.Slot == 0 &&
                GameDataService.Instance.GetSheet<Lumina.Excel.Sheets.Action>().TryGetRow(actionId, out var action))
                source.PlayBlendTimeline((ushort)action.AnimationEnd.RowId);
        }

        internal void ResolveActionResults<TActionEnum>(Character source, ActionRequest request,
            Character animationTarget, TActionEnum actionId,
            IReadOnlyList<(Character Target, List<ActionEffect> Effects)> hits, float? animationLockOverride = null,
            Vector3? positionOverride = null)
            where TActionEnum : struct, Enum
            => ResolveActionResults(source, request, animationTarget, Convert.ToUInt32(actionId), hits,
                animationLockOverride, positionOverride);

        internal void ResolveActionResults(Character source, ActionRequest request, Character animationTarget, uint actionId,
            IReadOnlyList<(Character Target, List<ActionEffect> Effects)> hits, float? animationLockOverride = null,
            Vector3? positionOverride = null, double? playerJudgementAt = null, float? facingOverride = null, int casterModelId = 0)
        {
            var groundPosition = positionOverride ?? request?.GroundPosition;
            var position = groundPosition ?? animationTarget?.Pos3D ?? source.Pos3D;
            var animationLock = animationLockOverride ?? PlayerActionRules.GetAnimationLock(request, actionId);
            var facing = facingOverride ?? request?.Facing ?? source.Heading;
            var resolvedAt = playerJudgementAt ?? _scheduler.ElapsedSeconds;
            if (request != null && PlayerActionRules.HasStatus(source, GeneralStatusId.浴血))
                foreach (var hit in hits)
                    PlayerActionRules.Add浴血Healing(hit.Effects);

            source.ReceiveActionResults(request, actionId, animationTarget, position, animationLock, hits, facing);
            var encounter = PluginHost.Instance?.PlayerActions.EncounterEntities ?? this;
            if (encounter.EnterCombatOnHostileAction)
                foreach (var hit in hits)
                    if (encounter.TryEnterCombatFromAction(source, hit.Target))
                        break;
            CombatLog?.AbilityResults(source, actionId, animationTarget, groundPosition, facing, animationLock, hits);
            if (encounter.PracticeHit != null)
                foreach (var hit in hits) encounter.NotifyPracticeHit(source, hit.Target, actionId, hit.Effects);
            ScheduleActionStatuses(request, actionId, hits, resolvedAt, casterModelId);
            SchedulePlayerVitals(source, actionId, hits, resolvedAt, casterModelId);
            ConsumeSharedCastProc(source, request);
            if (request?.ActionType == ActionType.Action && source.Identity.Slot == 0)
            {
                var targets = hits.Select(hit => hit.Target).ToArray();
                var damaged = hits.Where(hit => hit.Effects.Any(effect => effect.Type == 0x03)).Select(hit => hit.Target).ToArray();
                PluginHost.Instance?.PlayerActions.Entities?.PublishPlayerAction(
                    new PlayerActionResult(source, actionId, request, targets, damaged, resolvedAt));
            }
        }

        internal void ResolveAutoAttack<TActionEnum>(Character source, Character target, TActionEnum actionId,
            byte weaponAttackType)
            where TActionEnum : struct, Enum
            => ResolveAutoAttack(source, target, Convert.ToUInt32(actionId), weaponAttackType);

        internal void ResolveAutoAttack(Character source, Character target, uint actionId, byte weaponAttackType)
        {
            var targets = new[] { target };
            var hits = PlayerActionRules.CreateHits(targets);
            PlayerActionRules.AddDamage(hits[0].Effects, actionId, weaponAttackType);
            if (source.HasStatus(GeneralStatusId.浴血))
                PlayerActionRules.Add浴血Healing(hits[0].Effects);
            var resolvedAt = _scheduler.ElapsedSeconds;
            ResolveActionResults(source, null, target, actionId, hits, animationLockOverride: 0.5f, playerJudgementAt: resolvedAt);
            PublishPlayerAction(new PlayerActionResult(source, actionId, null, targets, targets, resolvedAt));
        }

        /// <summary>技能结算后按请求记录的咏唱修正消耗即刻咏唱。</summary>
        private static void ConsumeSharedCastProc(Character source, ActionRequest request)
        {
            if (request?.CastProc == ActionManager.CastTimeProc.Swiftcast)
                PlayerActions.PlayerActionRules.RemoveStatus(source, GeneralStatusId.即刻咏唱);
        }

        internal void ResolvePetAction<TActionEnum>(SimActor pet, TActionEnum actionId, Character animationTarget,
            IReadOnlyList<(Character Target, List<ActionEffect> Effects)> hits)
            where TActionEnum : struct, Enum
            => ResolvePetAction(pet, Convert.ToUInt32(actionId), animationTarget, hits);

        /// <summary>以宠物为施法者发送无请求序号的独立结算，动画锁写入宠物自己的结算包头。</summary>
        internal void ResolvePetAction(SimActor pet, uint actionId, Character animationTarget,
            IReadOnlyList<(Character Target, List<ActionEffect> Effects)> hits)
        {
            if (ReferenceEquals(pet.Manager, this) && pet.IsActive && pet.PetOwner.HasValue)
                ResolveActionResults(pet.Entity, null, animationTarget, actionId, hits,
                    casterModelId: pet.Entity.Native.ModelContainer.ModelCharaId);
        }

        internal static (uint Action, ushort Status) GetInvulnerability(Job job)
        {
            switch (job)
            {
                case Job.PLD:
                    return (30, 82);
                case Job.WAR:
                    return (43, 409);
                case Job.DRK:
                    return (3638, 810);
                case Job.GNB:
                    return (16152, 1836);
                default:
                    return default;
            }
        }

        /// <summary>只演出本职业无敌；伤害判定必须显式允许无敌，不能全局免除机制错误。</summary>
        public bool UseInvulnerability(SimActor actor) => UseInvulnerability(actor, null);

        internal bool UseInvulnerability(SimActor actor, ActionRequest request)
        {
            var action = GetInvulnerability(actor.Job);
            return action.Action != 0 && UseStatusAction(actor, action.Action, action.Status, 10, request);
        }

        /// <summary>模拟职能防击退：施加六秒状态和技能演出，不向服务器使用技能。</summary>
        public void UseKnockbackImmunity(SimActor actor, bool? surecast = null)
        {
            if (actor == null)
                throw new ArgumentNullException(nameof(actor));

            if (surecast ?? (SimJobActions.For(actor.Job)?.Caster == true))
                UseStatusAction(actor, GeneralActionId.沉稳咏唱, GeneralStatusId.沉稳咏唱, 6);
            else
                UseStatusAction(actor, GeneralActionId.亲疏自行, GeneralStatusId.亲疏自行, 6);
        }

        internal bool UseStatusAction<TActionEnum, TStatusEnum>(SimActor actor, TActionEnum action, TStatusEnum status,
            float seconds, ActionRequest request = null, byte param = 0)
            where TActionEnum : struct, Enum
            where TStatusEnum : struct, Enum
            => UseStatusAction(actor, Convert.ToUInt32(action), Convert.ToUInt16(status), seconds, request, param);

        internal bool UseStatusAction(SimActor actor, uint action, ushort status, float seconds, ActionRequest request = null,
            byte param = 0)
        {
            if (actor == null)
                throw new ArgumentNullException(nameof(actor));

            lock (_gate)
            {
                EnsureAcceptingEntities();
                EnsureStatusActor(actor);
                if (request == null && actor.Entity.AreActionsLocked())
                    return false;

                var effect = SetActionStatus(actor, actor, status, seconds, param);
                ResolveAction(actor.Entity, request, actor.Entity, action, request == null ? null : new[] { effect });
                return true;
            }
        }

        private void SetSprintEffect(SimActor actor, bool enabled)
        {
            lock (_gate)
            {
                if (enabled)
                {
                    if (_acceptingEntities && actor.IsActive)
                        actor.SetStatus(GeneralStatusId.冲刺, 10);
                }
                else
                    TryCleanup(() => actor.RemoveStatus(GeneralStatusId.冲刺));
            }
        }

        /// <summary>施加本会话的状态。省略来源时由目标自身施加，0 秒表示常驻。</summary>
        internal void SetStatus(SimActor actor, ushort statusId, float seconds, ushort param, SimActor source)
            => ApplyStatus(actor, statusId, seconds, param, source ?? actor);

        internal void SetMovementLockStatus(SimActor actor, ushort statusId, float seconds, ushort param, SimActor source)
            => ApplyStatus(actor, statusId, seconds, param, source, lockMovement: true);

        private void ApplyStatus(SimActor actor, ushort statusId, float seconds, ushort param, SimActor source,
            bool lockMovement = false, bool breaksOnDamage = false, double? expiresAt = null)
        {
            if (actor == null)
                throw new ArgumentNullException(nameof(actor));

            if (statusId == 0)
                throw new ArgumentOutOfRangeException(nameof(statusId), "状态编号不能为零。");

            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0)
                throw new ArgumentOutOfRangeException(nameof(seconds), "状态持续时间必须为非负有限秒数，0 表示常驻。");

            lock (_gate)
            {
                EnsureAcceptingEntities();
                EnsureStatusActor(actor);
                EnsureStatusActor(source);
                var found = GameDataService.Instance.GetSheet<Lumina.Excel.Sheets.Status>().TryGetRow(statusId, out var row);
                var owned = _statuses.FirstOrDefault(status => status.Actor.Identity == actor.Entity.Identity &&
                    status.StatusId == statusId && status.Source.Identity == source.Entity.Identity);
                if (owned == null)
                {
                    owned = new OwnedStatus { Participant = actor, Source = source.Entity, StatusId = statusId };
                    // 原生写入部分成功后抛错时，会话仍能清理。
                    _statuses.Add(owned);
                }
                actor.Entity.SetStatus(statusId, seconds, param, source.Entity);
                if (source.Entity.Identity.Slot == 0)
                    PluginHost.Instance?.PlayerActions.EncounterEntities?.PracticeBuff?.Invoke(source.Entity, actor.Entity, statusId, seconds);

                owned.LockMovement = lockMovement || found && row.LockMovement;
                owned.BreaksOnDamage = breaksOnDamage || owned.OnBreak != null;
                owned.ExpiresAt = expiresAt ?? (seconds > 0 ? _scheduler.ElapsedSeconds + seconds : double.PositiveInfinity);
                owned.Expiry?.Cancel();
                owned.Expiry = seconds > 0 ? ScheduleStatusExpiry(owned, owned.ExpiresAt) : null;

                owned.LoggedParam = null;
                if (CombatLog?.Enabled == true)
                {
                    CombatLog.Status(true, statusId, seconds, param, source.Entity, actor.Entity);
                    owned.LoggedParam = param;
                }
                RefreshMovementLocks();
            }
        }

        internal bool ObserveStatus<TStatusEnum>(Character source, Character target, TStatusEnum statusId,
            Action<Character, PlayerActionResult> onAction, Action<Character> onBreak, Action<Character> onExpire,
            Action<Character> onTick, Action<Character, uint> onDamage = null)
            where TStatusEnum : struct, Enum
            => ObserveStatus(source, target, Convert.ToUInt16(statusId), onAction, onBreak, onExpire, onTick, onDamage);

        internal bool ObserveStatus(Character source, Character target, ushort statusId,
            Action<Character, PlayerActionResult> onAction, Action<Character> onBreak, Action<Character> onExpire,
            Action<Character> onTick, Action<Character, uint> onDamage = null)
        {
            var pending = CollectingActionStatuses?.Statuses.FindLast(status => status.Id == statusId &&
                status.Source.Entity.Identity == source.Identity && status.Target.Entity.Identity == target.Identity);
            if (pending != null)
            {
                pending.OnApply += () => ObserveStatus(source, target, statusId, onAction, onBreak, onExpire, onTick, onDamage);
                return true;
            }

            lock (_gate)
            {
                var owned = _statuses.FirstOrDefault(status => status.Source.Identity == source.Identity &&
                    status.Actor.Identity == target.Identity && status.StatusId == statusId);
                if (owned == null)
                    return false;

                owned.OnAction = onAction;
                owned.OnBreak = onBreak;
                owned.OnExpire = onExpire;
                owned.OnTick = onTick;
                owned.OnDamage = onDamage;
                owned.BreaksOnDamage |= onBreak != null;
                return true;
            }
        }

        internal bool BreakShields<TStatusEnum>(Character target, TStatusEnum statusId)
            where TStatusEnum : struct, Enum
            => BreakShields(target, Convert.ToUInt16(statusId));

        internal bool BreakShields(Character target, ushort? statusId = null)
        {
            lock (_gate)
            {
                var broken = false;
                foreach (var shield in _statuses.Where(status => status.BreaksOnDamage &&
                    status.Actor.Identity == target.Identity && (!statusId.HasValue || status.StatusId == statusId)).ToArray())
                {
                    if (!IsStatusActive(shield))
                        continue;

                    RemoveOwnedStatus(shield);
                    broken = true;
                    if (_acceptingEntities && shield.Source.IsAlive)
                        shield.OnBreak?.Invoke(shield.Actor);
                }
                return broken;
            }
        }

        /// <summary>血量变化确认后击破护盾，并通知监听受伤的状态。</summary>
        internal void NotifyDamage(Character target, uint lostHp)
        {
            lock (_gate)
            {
                BreakShields(target);
                foreach (var owned in _statuses.Where(status => status.OnDamage != null &&
                    status.Actor.Identity == target.Identity).ToArray())
                    if (IsStatusActive(owned))
                        owned.OnDamage(target, lostHp);
            }
        }

        internal void PublishPlayerAction(PlayerActionResult result)
        {
            lock (_gate)
                foreach (var owned in _statuses.Where(status => status.OnAction != null &&
                    status.Source.Identity == result.Source.Identity).ToArray())
                    if (IsStatusActive(owned))
                        owned.OnAction?.Invoke(owned.Actor, result);
        }

        private bool IsStatusActive(OwnedStatus owned)
            => _acceptingEntities && owned.Actor.IsAlive && owned.Source.IsAlive && _statuses.Contains(owned) &&
                _scheduler.ElapsedSeconds < owned.ExpiresAt && owned.TryGetParam(out _);

        /// <summary>结算同一三秒刻度上的持续状态和地面效果。</summary>
        internal void TickPeriodicEffects()
        {
            lock (_gate)
            {
                if (!_acceptingEntities || !_scheduler.IsRunning)
                    return;

                var statuses = _statuses.Where(status => status.OnTick != null).ToArray();
                var groundEffects = _groundEffects.Values.Where(effect => effect.OnTick != null).ToArray();
                foreach (var status in statuses)
                    if (IsStatusActive(status))
                        status.OnTick?.Invoke(status.Actor);
                foreach (var effect in groundEffects)
                    if (TryGetGroundEffect(effect.Source, effect.ActionId, out var current) && ReferenceEquals(current, effect))
                        effect.OnTick(effect);
            }
        }

        private SimScheduledAction ScheduleStatusExpiry(OwnedStatus owned, double expiresAt)
            => _scheduler.Schedule(expiresAt, () =>
            {
                lock (_gate)
                {
                    if (owned.Expiry == null || owned.ExpiresAt != expiresAt)
                        return;

                    var actor = owned.Actor;
                    RemoveOwnedStatus(owned);
                    RefreshMovementLocks();
                    if (_acceptingEntities && actor.IsAlive && owned.Source.IsAlive)
                        owned.OnExpire?.Invoke(actor);
                }
            }, "移除到期模拟状态");

        private void ForgetStatus(OwnedStatus owned)
        {
            _statuses.Remove(owned);
            owned.Expiry?.Cancel();
            owned.Expiry = null;
            if (owned.LoggedParam.HasValue && owned.Actor.IsAlive)
                CombatLog?.Status(false, owned.StatusId, 0, owned.LoggedParam.Value, owned.Source, owned.Actor);
            owned.LoggedParam = null;
        }

        /// <summary>执行原生移除并撤销对应的状态记录。</summary>
        internal void RemoveStatus(Character target, ushort statusId, uint? sourceId)
        {
            lock (_gate)
            {
                target.RemoveStatus(statusId, sourceId);
                ReconcileCancelledStatus(target, statusId, sourceId);
            }
        }

        /// <summary>撤销已从角色身上移除的状态记录及其到期任务。</summary>
        internal void ReconcileCancelledStatus(Character player, uint statusId, uint? sourceId)
        {
            lock (_gate)
            {
                var candidates = _statuses.Where(status => status.Actor.Identity == player.Identity &&
                    status.StatusId == statusId && (!sourceId.HasValue || status.Source.Id == sourceId.Value)).ToArray();
                foreach (var owned in candidates)
                    if (!owned.TryGetParam(out _))
                        ForgetStatus(owned);
                RefreshMovementLocks();
            }
        }

        /// <summary>驱散一个状态，并撤销对应的模拟记录。</summary>
        internal ushort RemoveDispellableStatus(Character target)
        {
            lock (_gate)
            {
                var removed = target.RemoveDispellableStatus();
                if (removed != 0)
                    ReconcileCancelledStatus(target, removed, null);
                return removed;
            }
        }

        /// <summary>清除本机角色身上指定编号的状态，包括会话开始前已经存在的状态。</summary>
        internal void ClearPlayerStatuses(Character player, HashSet<ushort> statusIds)
        {
            lock (_gate)
            {
                foreach (var owned in _statuses.Where(s => s.Actor.Identity == player.Identity && statusIds.Contains(s.StatusId)).ToArray())
                    RemoveOwnedStatus(owned);

                player.RemoveStatuses(statusIds);
                RefreshMovementLocks();
            }
        }

        internal bool TryGetOwnedStatus<TStatusEnum>(SimActor actor, TStatusEnum statusId, out ushort param,
            out float seconds)
            where TStatusEnum : struct, Enum
            => TryGetOwnedStatus(actor, Convert.ToUInt16(statusId), out param, out seconds);

        /// <summary>查询仍由本会话持有的状态层数和剩余时间。</summary>
        internal bool TryGetOwnedStatus(SimActor actor, ushort statusId, out ushort param, out float seconds, Character source = null)
        {
            lock (_gate)
                return GetOwnedStatus(actor, statusId, out param, out seconds, source) != null;
        }

        private OwnedStatus GetOwnedStatus(SimActor actor, ushort statusId, out ushort param, out float seconds, Character source = null)
        {
            var owned = _statuses.FirstOrDefault(status => status.Actor.Identity == actor.Entity.Identity &&
                status.StatusId == statusId && (source == null || status.Source.Identity == source.Identity));
            if (owned != null && actor.Entity.IsAlive)
            {
                var remaining = owned.ExpiresAt - _scheduler.ElapsedSeconds;
                if (remaining > 0 && owned.TryGetParam(out param))
                {
                    seconds = double.IsPositiveInfinity(remaining) ? 0 : (float)remaining;
                    return owned;
                }
            }
            param = 0;
            seconds = 0;
            return null;
        }

        internal int AdjustStatusStacks(SimActor actor, ushort statusId, int delta, float? seconds, SimActor source)
        {
            lock (_gate)
            {
                var owned = GetOwnedStatus(actor, statusId, out var current, out var remaining);
                if (delta == 0 && !seconds.HasValue && source == null)
                    return current;
                var stacks = (ushort)Math.Max(0L, Math.Min(ushort.MaxValue, (long)current + delta));
                if (owned != null && (stacks == 0 || source != null && source.Entity.Identity != owned.Source.Identity))
                {
                    RemoveOwnedStatus(owned);
                    RefreshMovementLocks();
                }
                if (stacks > 0)
                {
                    source = source ?? (owned == null ? actor : _actors[owned.Source.Identity]);
                    ApplyStatus(actor, statusId, seconds ?? remaining, stacks, source,
                        lockMovement: owned?.LockMovement == true, breaksOnDamage: owned?.BreaksOnDamage == true,
                        expiresAt: seconds.HasValue ? null : owned?.ExpiresAt);
                }
                return stacks;
            }
        }

        internal bool TryConsumeOwnedStatusStack(SimActor actor, ushort statusId, Character source)
        {
            lock (_gate)
            {
                var owned = GetOwnedStatus(actor, statusId, out var stacks, out var remaining, source);
                if (owned == null)
                    return false;

                if (stacks <= 1)
                {
                    RemoveOwnedStatus(owned);
                    RefreshMovementLocks();
                }
                else
                    ApplyStatus(actor, statusId, remaining, (ushort)(stacks - 1), _actors[owned.Source.Identity],
                        lockMovement: owned.LockMovement, breaksOnDamage: owned.BreaksOnDamage,
                        expiresAt: owned.ExpiresAt);

                return true;
            }
        }

        private void EnsureStatusActor(SimActor actor)
        {
            if (!actor.IsActive || !_actors.TryGetValue(actor.Entity.Identity, out var current) || !ReferenceEquals(current, actor))
                throw new InvalidOperationException("状态的目标和来源必须是本会话的活动角色。");
        }

        private void RemoveOwnedStatus(OwnedStatus owned)
        {
            if (owned.Actor.IsAlive)
                owned.Actor.RemoveStatus(owned.StatusId, owned.Source.Id);
            ForgetStatus(owned);
        }

        private void ClearStatuses(EntityBase dependency = null)
        {
            lock (_gate)
            {
                List<Exception> errors = null;

                foreach (var owned in _statuses.Where(s => dependency == null ||
                    s.Actor.Identity == dependency.Identity || s.Source.Identity == dependency.Identity).ToArray())
                {
                    try
                    {
                        RemoveOwnedStatus(owned);
                    }
                    catch (Exception error)
                    {
                        if (errors == null)
                            errors = new List<Exception>();

                        errors.Add(error);
                    }
                }

                RefreshMovementLocks();

                if (errors != null)
                    throw new AggregateException("部分模拟点名清理失败，已保留实体与清理责任。", errors);
            }
        }

        private bool HasStatusDependency(EntityBase entity)
            => _statuses.Any(s => s.Actor.Identity == entity.Identity || s.Source.Identity == entity.Identity);
    }
}
