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
        /// <summary>本会话施加的状态及其到期、结算和清理信息。</summary>
        private sealed class OwnedStatus
        {
            internal Character Actor => Participant.Entity;
            internal SimActor SourceActor;
            internal Character Source => SourceActor?.Entity;
            internal uint SourceId => Source?.Id ?? SimCombatLog.NoTarget;
            internal StatusDef Definition;
            internal ushort StatusId => Definition.Id;

            internal bool TryGetParam(out ushort param)
            {
                var found = Actor.TryGetStatus(StatusId, out var status, SourceId);
                param = status.Param;
                return found;
            }

            /// <summary>状态持有者在本会话中的模拟角色，用于移动限制和小队状态判定。</summary>
            internal SimActor Participant;

            /// <summary>施加时随本次施放保存的数值，状态事件经钩子参数读出。</summary>
            internal uint Value;

            /// <summary>此状态有效时是否限制持有者主动移动。</summary>
            internal bool LockMovement;

            /// <summary>此状态是否作为可被伤害直接击破的护盾处理。</summary>
            internal bool BreaksOnDamage;

            /// <summary>每次刻度结算的持续伤害或治疗量。0 表示没有持续效果。</summary>
            internal uint PeriodicAmount;

            /// <summary>持续效果是否为治疗。</summary>
            internal bool PeriodicHealing;

            /// <summary>状态自行计时的刻度间隔，单位为秒。0 表示随公共三秒刻度。</summary>
            internal double TickInterval;

            /// <summary>按 <see cref="TickInterval"/> 安排的下一次刻度。</summary>
            internal SimScheduledAction IntervalTick;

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
                return Party.Where(actor => actor.IsActive && (includeDead || actor.Entity.Hp != 0))
                    .Select(actor => actor.Entity).ToArray();
            }
        }

        private static bool IsShirkTarget(SimActor actor)
            => actor != null && actor.Entity.Identity.Slot != 0 && actor.IsActive && actor.Entity.Hp != 0;

        internal bool TryUseEnmityAction(Character player, ActionRequest request, bool provoke)
        {
            lock (_gate)
            {
                if (!_acceptingEntities || !_scheduler.IsRunning || GetInvulnerability(player.Job).Action == 0 ||
                    !_actors.TryGetValue(player.Identity, out var source) || !source.IsActive || source.Entity.Hp == 0 ||
                    !Party.Contains(source))
                    return false;

                if (provoke && Party.Count > 1 && _partyService?.IsOwnedBy(this) != true)
                    return false;

                // 网络战斗角色使用 Type 0 的完整 GameObjectId，按请求当时的目标结算。
                var candidates = provoke
                    ? _partyEnmity.Keys.Where(actor => actor.IsActive && actor.Entity.Hp != 0 && actor.Entity.IsTargetable)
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
                if (!_acceptingEntities || !source.IsActive || source.Entity.Hp == 0 || !target.IsActive || target.Entity.Hp == 0)
                    return;

                UseEnmityAction(source, provoke, target);
            }
        }

        private void UseEnmityAction(SimActor source, bool provoke, SimActor target, ActionRequest request = null)
        {
            var bosses = provoke ? new[] { target } : _partyEnmity.Keys.Where(boss => boss.IsActive && boss.Entity.Hp != 0).ToArray();
            foreach (var boss in bosses)
            {
                var scores = new Dictionary<SimActor, float>(_partyEnmity[boss]);
                if (provoke)
                {
                    var first = OrderedPartyEnmity(scores).FirstOrDefault(actor => actor.Entity.Hp != 0);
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

                var leader = OrderedPartyEnmity(scores).First(actor => actor.Entity.Hp != 0);
                var percentages = Party.Select(actor => actor == leader ? 100 : actor.IsActive && actor.Entity.Hp != 0 &&
                    scores.TryGetValue(actor, out var value) ? Math.Min(99, (int)(100 * value / scores[leader])) : 0).ToArray();
                PublishPartyEnmity(boss, scores, percentages);
            }

            var action = request?.ActionId ?? (uint)(provoke ? GeneralActionId.挑衅 : GeneralActionId.退避);
            ResolveAction(source.Entity, request, target.Entity, action, Array.Empty<ActionEffect>());
        }

        /// <summary>按副本中的实际角色逐目标判定，宠物按主人判定，结算包仍以宠物为施法者。</summary>
        internal PlayerAbilityResolution ResolvePlayerAbility(Character source, Character target, uint actionId,
            bool isAutoAttack = false, ushort statusId = 0)
        {
            var encounter = PluginHost.Instance?.PlayerActions.EncounterEntities ?? this;
            var attacker = FindActor(source)?.PetOwner ?? source.Identity;
            lock (encounter._gate)
            {
                if (!encounter._mechanicUpdatesEnabled || !encounter._actors.TryGetValue(attacker, out var from) ||
                    !encounter._actors.TryGetValue(target.Identity, out var to))
                    return PlayerAbilityResolution.Normal;

                var context = new PlayerAbilityContext(from, to, actionId, isAutoAttack, statusId);
                var resolution = encounter.BeforePlayerAbilityResolve(context, outgoing: true);
                return resolution == PlayerAbilityResolution.Normal
                    ? encounter.BeforePlayerAbilityResolve(context, outgoing: false) : resolution;
            }
        }

        /// <summary>按状态登记顺序同步查询首个非 Normal 结果。回调只读现场，提示由预设在结算后处理。</summary>
        private PlayerAbilityResolution BeforePlayerAbilityResolve(PlayerAbilityContext context, bool outgoing)
        {
            var holder = outgoing ? context.Source : context.Target;
            foreach (var status in _statuses)
            {
                if (status.Participant != holder)
                    continue;
                var resolve = outgoing ? status.Definition.OutgoingAbility : status.Definition.IncomingAbility;
                if (resolve == null || !IsStatusActive(status))
                    continue;

                var resolution = resolve(context);
                if (resolution != PlayerAbilityResolution.Normal)
                    return resolution;
            }
            return PlayerAbilityResolution.Normal;
        }

        /// <summary>只在目标效果有变化时生成副本。零伤害保护允许独立状态生效，此时效果不变，仍要保留判定结果。</summary>
        private List<ActionEffect> ResolveAbilityEffects(Character source, Character target, uint actionId,
            bool isAutoAttack, IReadOnlyList<ActionEffect> effects, ref IReadOnlyList<ActionStatus> statuses,
            out PlayerAbilityResolution resolution)
        {
            resolution = PlayerAbilityResolution.Normal;
            var damage = effects.Any(effect => effect.Type == 0x03);
            var targetStatus = effects.Any(effect => effect.Type == 0x0E);
            if (!damage && !targetStatus)
                return null;

            resolution = ResolvePlayerAbility(source, target, actionId, isAutoAttack);
            if (resolution == PlayerAbilityResolution.Normal || !damage && resolution == PlayerAbilityResolution.ZeroDamage)
                return null;

            // 直伤附带的目标状态随伤害失效。独立施加的状态仅在技能无效时被挡住，来源效果照常生效。
            if (targetStatus && statuses != null)
                statuses = statuses.Where(status => status.Target.Entity.Identity != target.Identity).ToArray();

            var result = new List<ActionEffect>(effects.Count);
            foreach (var original in effects)
            {
                var effect = original;
                if (effect.Type == 0x0E)
                {
                    if (damage)
                        continue;
                    effect = new ActionEffect { Type = 0x07, Value = original.Value };
                }
                else if (effect.Type == 0x03)
                {
                    if (resolution == PlayerAbilityResolution.Ineffective)
                        effect = new ActionEffect { Type = 0x07 };
                    else
                    {
                        // 零伤害保留属性和伤害类型，标记无敌，同时清空伤害高位及其标志。
                        effect.Param0 |= 1;
                        effect.Param3 = 0;
                        effect.Param4 &= 0xBF;
                        effect.Value = 0;
                    }
                }
                result.Add(effect);
            }
            return result;
        }

        internal void ResolveAction(Character source, ActionRequest request, Character target, uint actionId,
            ActionEffect[] requestEffects = null, IReadOnlyList<ActionStatus> statuses = null, JobActionsBase job = null)
        {
            var animationLock = PlayerActionRules.GetAnimationLock(request, actionId);
            var resolvedAt = _scheduler.ElapsedSeconds;
            var effects = requestEffects;
            var resolution = PlayerAbilityResolution.Normal;
            if (request == null)
                source.ExecuteActionEffect(actionId, target, null, animationLock);
            else
            {
                var position = request.GroundPosition ?? target?.Pos3D ?? source.Pos3D;
                // 只过滤实际施加的状态。结算通知仍需识别被挡下的纯持续伤害技能。
                var pendingStatuses = statuses;
                if (target != null && effects != null)
                    effects = ResolveAbilityEffects(source, target, actionId, false, effects, ref pendingStatuses,
                        out resolution)?.ToArray() ?? effects;
                source.ReceiveActionResult(request, actionId, target, position, animationLock, effects);
                if (pendingStatuses != null)
                    ScheduleActionStatuses(pendingStatuses, job, actionId, null, resolvedAt, 0);
                ConsumeSharedCastProc(source, request);
            }

            var missed = target == null && request?.Kind == ActionRequestKind.Normal;
            CombatLog?.Ability(source, actionId, missed ? source : target, request?.GroundPosition, request?.Facing, animationLock,
                missed ? Array.Empty<Character>() : null, null, request == null ? null : effects);

            if (request?.ActionType == ActionType.Action && source.Identity.Slot == 0)
            {
                var targets = target == null ? Array.Empty<Character>() : new[] { target };
                var damaged = requestEffects?.Any(effect => effect.Type == 0x03) == true ? targets : Array.Empty<Character>();
                PluginHost.Instance?.PlayerActions.Entities?.PublishPlayerAction(
                    new PlayerActionResult(source, actionId, request, targets, damaged, resolvedAt, resolution, statuses));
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
            Vector3? positionOverride = null, double? playerJudgementAt = null, float? facingOverride = null, int casterModelId = 0,
            IReadOnlyList<ActionStatus> statuses = null, JobActionsBase job = null, bool isAutoAttack = false)
        {
            var groundPosition = positionOverride ?? request?.GroundPosition;
            var position = groundPosition ?? animationTarget?.Pos3D ?? source.Pos3D;
            var animationLock = animationLockOverride ?? PlayerActionRules.GetAnimationLock(request, actionId);
            var facing = facingOverride ?? request?.Facing ?? source.Heading;
            var resolvedAt = playerJudgementAt ?? _scheduler.ElapsedSeconds;
            if (request != null && PlayerActionRules.HasStatus(source, GeneralStatusId.浴血))
                foreach (var hit in hits)
                    PlayerActionRules.Add浴血Healing(hit.Effects);

            var pendingStatuses = statuses;
            var results = ResolveAbilityHits(source, actionId, isAutoAttack, request?.TargetId, hits,
                ref pendingStatuses, out var primaryResolution);
            source.ReceiveActionResults(request, actionId, animationTarget, position, animationLock, results, facing);
            CombatLog?.AbilityResults(source, actionId, animationTarget, groundPosition, facing, animationLock, results);
            if (pendingStatuses != null)
                ScheduleActionStatuses(pendingStatuses, job, actionId, hits, resolvedAt, casterModelId);
            SchedulePlayerVitals(source, actionId, hits, resolvedAt, casterModelId);
            ConsumeSharedCastProc(source, request);
            if (isAutoAttack || request?.ActionType == ActionType.Action && source.Identity.Slot == 0)
            {
                var targets = hits.Select(hit => hit.Target).ToArray();
                var damaged = isAutoAttack ? targets : hits.Where(hit => hit.Effects.Any(effect => effect.Type == 0x03))
                    .Select(hit => hit.Target).ToArray();
                var playerActions = isAutoAttack ? this : PluginHost.Instance?.PlayerActions.Entities;
                playerActions?.PublishPlayerAction(
                    new PlayerActionResult(source, actionId, request, targets, damaged, resolvedAt, primaryResolution, statuses));
            }
        }

        /// <summary>保留原目标顺序，客户端和 ACT 共用逐目标判定后的效果。</summary>
        private IReadOnlyList<(Character Target, List<ActionEffect> Effects)> ResolveAbilityHits(Character source,
            uint actionId, bool isAutoAttack, ulong? primaryTargetId,
            IReadOnlyList<(Character Target, List<ActionEffect> Effects)> hits,
            ref IReadOnlyList<ActionStatus> statuses, out PlayerAbilityResolution primaryResolution)
        {
            primaryResolution = PlayerAbilityResolution.Normal;
            (Character Target, List<ActionEffect> Effects)[] results = null;
            for (var i = 0; i < hits.Count; i++)
            {
                var hit = hits[i];
                var effects = ResolveAbilityEffects(source, hit.Target, actionId, isAutoAttack, hit.Effects,
                    ref statuses, out var resolution);
                // 平 A 只有一个目标。主动技能按请求中的主目标记录，避免溅射到受保护的敌人时误报。
                if (isAutoAttack || hit.Target.Id == primaryTargetId)
                    primaryResolution = resolution;
                if (effects == null)
                    continue;

                if (results == null)
                    results = hits.ToArray();
                results[i] = (hit.Target, effects);
            }
            return results ?? hits;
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
            ResolveActionResults(source, null, target, actionId, hits, animationLockOverride: 0.5f,
                playerJudgementAt: resolvedAt, isAutoAttack: true);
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

        /// <summary>提交宠物结算包，包内状态按宠物技能的命中时机和所属职业的延迟表调度。</summary>
        internal void ResolvePetAction(SimActor pet, ActionEffects packet, JobActionsBase job)
        {
            if (ReferenceEquals(pet.Manager, this) && pet.IsActive && pet.PetOwner.HasValue)
                ResolveActionResults(pet.Entity, null, packet.AnimationTarget, packet.ActionId, packet.Hits,
                    casterModelId: pet.Entity.Native.ModelContainer.ModelCharaId, statuses: packet.Statuses, job: job);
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

                var actionStatus = new ActionStatus
                {
                    Source = actor,
                    Target = actor,
                    Id = status,
                    Seconds = seconds,
                    Param = param
                };
                // 时间轴角色立即获得状态；本机请求随结算按职业延迟表施加。
                if (request == null)
                {
                    ApplyActionStatusCore(actionStatus);
                    ResolveAction(actor.Entity, null, actor.Entity, action);
                }
                else
                    ResolveAction(actor.Entity, request, actor.Entity, action,
                        new[] { PlayerActionRules.CreateStatusEffect(status, param) }, new[] { actionStatus },
                        JobActionsBase.For(actor.Job));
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
                        actor.SetStatus(GeneralStatusId.冲刺, 10, source: actor);
                }
                else
                    TryCleanup(() => actor.RemoveStatus(GeneralStatusId.冲刺));
            }
        }

        /// <summary>施加本会话的状态。来源为空表示没有施加者，0 秒表示常驻。</summary>
        internal void SetStatus(SimActor actor, StatusDef status, ushort param, SimActor source)
            => ApplyStatus(actor, status, param, source);

        internal void SetMovementLockStatus(SimActor actor, ushort statusId, float seconds, ushort param, SimActor source)
            => ApplyStatus(actor, new StatusDef(statusId).Duration(seconds), param, source, lockMovement: true);

        /// <summary>施加可被伤害直接击破的护盾状态。</summary>
        internal void SetShieldStatus(SimActor actor, ushort statusId, float seconds, ushort param, SimActor source)
            => ApplyStatus(actor, new StatusDef(statusId).Duration(seconds), param, source, breaksOnDamage: true);

        /// <summary>施加并登记本会话的状态。</summary>
        /// <param name="periodicAmount">每次刻度结算的持续伤害或治疗量。0 表示保留已登记的持续效果。</param>
        /// <param name="tickInterval">状态自行计时的刻度间隔。0 表示保留已登记的间隔。</param>
        /// <param name="remaining">沿用原到期时刻时，单独传入剩余秒数，保留定义中的完整时长供后续传递使用。</param>
        private void ApplyStatus(SimActor actor, StatusDef definition, ushort param, SimActor source,
            bool lockMovement = false, bool breaksOnDamage = false, (float Seconds, double ExpiresAt)? remaining = null,
            uint periodicAmount = 0, bool periodicHealing = false, double tickInterval = 0, uint value = 0)
        {
            if (actor == null)
                throw new ArgumentNullException(nameof(actor));

            var statusId = definition.Id;
            if (statusId == 0)
                throw new ArgumentOutOfRangeException(nameof(statusId), "状态编号不能为零。");

            var seconds = remaining?.Seconds ?? definition.Seconds;
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0)
                throw new ArgumentOutOfRangeException(nameof(seconds), "状态持续时间必须为非负有限秒数，0 表示常驻。");

            lock (_gate)
            {
                EnsureAcceptingEntities();
                EnsureStatusActor(actor);
                if (source != null)
                    EnsureStatusActor(source);
                var found = GameDataService.Instance.GetSheet<Lumina.Excel.Sheets.Status>().TryGetRow(statusId, out var row);
                var owned = _statuses.FirstOrDefault(status => status.Actor.Identity == actor.Entity.Identity &&
                    status.StatusId == statusId && status.Source?.Identity == source?.Entity.Identity);
                if (owned == null)
                {
                    owned = new OwnedStatus { Participant = actor, SourceActor = source, Definition = new StatusDef(statusId) };
                    // 原生写入部分成功后抛错时，会话仍能清理。
                    _statuses.Add(owned);
                }
                actor.Entity.SetStatus(statusId, seconds, param, owned.SourceId);

                owned.LockMovement = lockMovement || found && row.LockMovement;
                owned.BreaksOnDamage = breaksOnDamage;
                owned.Value = value;
                if (periodicAmount != 0)
                {
                    owned.PeriodicAmount = periodicAmount;
                    owned.PeriodicHealing = periodicHealing;
                }
                owned.ExpiresAt = remaining?.ExpiresAt ?? (seconds > 0 ? _scheduler.ElapsedSeconds + seconds : double.PositiveInfinity);
                owned.Expiry?.Cancel();
                owned.Expiry = seconds > 0 ? ScheduleStatusExpiry(owned, owned.ExpiresAt) : null;
                var hadTransferRule = owned.Definition.TransferRule != null;
                owned.Definition = definition;
                if (hadTransferRule != (definition.TransferRule != null))
                    RefreshContactSchedule();
                if (tickInterval > 0)
                {
                    owned.TickInterval = tickInterval;
                    owned.IntervalTick?.Cancel();
                    owned.IntervalTick = ScheduleStatusTick(owned);
                }

                owned.LoggedParam = null;
                if (CombatLog?.Enabled == true)
                {
                    CombatLog.Status(true, statusId, seconds, param, owned.Source, actor.Entity);
                    owned.LoggedParam = param;
                }
                RefreshMovementLocks();
            }
        }

        /// <summary>施加随刻度结算持续伤害或治疗的状态。</summary>
        internal void SetPeriodicStatus(SimActor actor, ushort statusId, float seconds, ushort param, SimActor source,
            uint amount, bool isHealing)
            => ApplyStatus(actor, new StatusDef(statusId).Duration(seconds), param, source, periodicAmount: amount, periodicHealing: isHealing);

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
                        RaiseStatusEvent(StatusEvent.Broken, shield);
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
                foreach (var owned in _statuses.Where(status => IsFromPlayer(status) &&
                    status.Actor.Identity == target.Identity).ToArray())
                    if (IsStatusActive(owned))
                        RaiseStatusEvent(StatusEvent.HolderDamaged, owned, lostHp: lostHp);
            }
        }

        internal Action<PlayerActionResult> PlayerAbility { get; set; }

        internal void PublishPlayerAction(PlayerActionResult result)
        {
            lock (_gate)
                foreach (var owned in _statuses.Where(status => IsFromPlayer(status) &&
                    status.Source.Identity == result.Source.Identity).ToArray())
                    if (IsStatusActive(owned))
                        RaiseStatusEvent(StatusEvent.SourceAction, owned, result);

            PluginHost.Instance?.PlayerActions.EncounterEntities?.QueuePlayerAbility(result);
        }

        // 副本收到通知时防护状态可能已变化，随通知传递结算当时的结果。入队后若已结束战斗，就不再调用预设。
        private void QueuePlayerAbility(PlayerActionResult result)
        {
            var scheduler = _scheduler;
            if (PlayerAbility == null)
                return;

            try
            {
                scheduler.ScheduleAfter(0, () => PlayerAbility?.Invoke(result), "本机技能结算");
            }
            catch (InvalidOperationException) when (!scheduler.IsRunning)
            {
                // 停止模拟时先关闭副本调度器，再断开本机技能与副本的关联。
            }
        }

        private static bool IsFromPlayer(OwnedStatus owned) => owned.Source?.Identity.Slot == 0;

        /// <summary>按状态来源的职业分发本机玩家施加的状态事件。</summary>
        private static void RaiseStatusEvent(StatusEvent kind, OwnedStatus owned, PlayerActionResult result = default,
            uint lostHp = 0)
        {
            if (IsFromPlayer(owned))
                JobActionsBase.DispatchStatusEvent(kind, owned.Source, owned.Actor, owned.StatusId, result, lostHp, owned.Value);
        }

        private bool IsStatusActive(OwnedStatus owned)
            => _acceptingEntities && owned.Actor.IsAlive && owned.Source?.IsAlive != false && _statuses.Contains(owned) &&
                _scheduler.ElapsedSeconds < owned.ExpiresAt && owned.TryGetParam(out _);

        /// <summary>结算同一三秒刻度上的持续状态和地面效果。</summary>
        internal void TickPeriodicEffects()
        {
            lock (_gate)
            {
                if (!_acceptingEntities || !_scheduler.IsRunning)
                    return;

                var statuses = _statuses.Where(status => status.TickInterval == 0 &&
                    (status.PeriodicAmount != 0 || IsFromPlayer(status))).ToArray();
                var groundEffects = _groundEffects.Values.Where(effect => effect.OnTick != null).ToArray();
                foreach (var status in statuses)
                {
                    if (!IsStatusActive(status))
                        continue;

                    if (status.PeriodicAmount != 0)
                        PlayerActionRules.ApplyPeriodicEffect(status.Source, status.Actor, status.StatusId,
                            status.PeriodicAmount, status.PeriodicHealing, fromStatus: true);
                    RaiseStatusEvent(StatusEvent.Tick, status);
                }
                foreach (var effect in groundEffects)
                    if (TryGetGroundEffect(effect.Source, effect.ActionId, out var current) && ReferenceEquals(current, effect))
                        effect.OnTick(effect);
            }
        }

        private SimScheduledAction ScheduleStatusExpiry(OwnedStatus owned, double expiresAt)
            => _scheduler.Schedule(expiresAt, () => ExpireStatus(owned, expiresAt), "移除到期模拟状态");

        private void ExpireStatus(OwnedStatus owned, double expiresAt)
        {
            lock (_gate)
            {
                if (owned.Expiry == null || owned.ExpiresAt != expiresAt)
                    return;

                var actor = owned.Actor;
                RemoveOwnedStatus(owned);
                RefreshMovementLocks();
                if (_acceptingEntities && actor.IsAlive && owned.Source?.IsAlive == true)
                    RaiseStatusEvent(StatusEvent.Expired, owned);
            }

            var onExpire = owned.Definition.ExpiryCallback;
            if (onExpire != null && _mechanicUpdatesEnabled && owned.Participant.IsActive)
                onExpire(owned.Participant);
        }

        /// <summary>按状态自身的间隔安排下一次刻度。先安排下一次，刻度中移除状态时一并取消。</summary>
        private SimScheduledAction ScheduleStatusTick(OwnedStatus owned)
            => _scheduler.ScheduleAfter(owned.TickInterval, () => TickStatus(owned), "结算持续状态刻度");

        private void TickStatus(OwnedStatus owned)
        {
            lock (_gate)
            {
                if (!IsStatusActive(owned))
                    return;

                owned.IntervalTick = ScheduleStatusTick(owned);
                RaiseStatusEvent(StatusEvent.Tick, owned);
            }
        }

        private void ForgetStatus(OwnedStatus owned)
        {
            _statuses.Remove(owned);
            if (owned.Definition.TransferRule != null)
                RefreshContactSchedule();
            owned.Expiry?.Cancel();
            owned.Expiry = null;
            owned.IntervalTick?.Cancel();
            owned.IntervalTick = null;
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
                    status.StatusId == statusId && (!sourceId.HasValue || status.SourceId == sourceId.Value)).ToArray();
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

        /// <summary>查询仍由本会话持有的状态层数和剩余时间。</summary>
        internal bool TryGetOwnedStatus(SimActor actor, ushort statusId, out ushort param, out float seconds, Character source = null)
        {
            lock (_gate)
                return GetOwnedStatus(actor, statusId, out param, out seconds, source) != null;
        }

        private OwnedStatus GetOwnedStatus(SimActor actor, ushort statusId, out ushort param, out float seconds, Character source = null)
        {
            var owned = _statuses.FirstOrDefault(status => status.Actor.Identity == actor.Entity.Identity &&
                status.StatusId == statusId && (source == null || status.Source?.Identity == source.Identity));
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

        internal int AdjustStatusStacks(SimActor actor, StatusDef definition, int delta, float? seconds, SimActor source)
        {
            lock (_gate)
            {
                var owned = GetOwnedStatus(actor, definition.Id, out var current, out var remaining);
                if (delta == 0 && !seconds.HasValue && source == null)
                    return current;
                var stacks = (ushort)Math.Max(0L, Math.Min(ushort.MaxValue, (long)current + delta));
                if (owned != null && (stacks == 0 || source != null && source.Entity.Identity != owned.Source?.Identity))
                {
                    RemoveOwnedStatus(owned);
                    RefreshMovementLocks();
                }
                if (stacks > 0)
                {
                    definition.Seconds = seconds ?? owned?.Definition.Seconds ?? 0;
                    definition.TransferRule = definition.TransferRule ?? owned?.Definition.TransferRule;
                    definition.ExpiryCallback = definition.ExpiryCallback ?? owned?.Definition.ExpiryCallback;
                    (float Seconds, double ExpiresAt)? expiry = null;
                    if (!seconds.HasValue && owned != null)
                        expiry = (remaining, owned.ExpiresAt);
                    ApplyStatus(actor, definition, stacks, source ?? owned?.SourceActor,
                        lockMovement: owned?.LockMovement == true, breaksOnDamage: owned?.BreaksOnDamage == true,
                        remaining: expiry);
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
                    ApplyStatus(actor, owned.Definition, (ushort)(stacks - 1), owned.SourceActor,
                        lockMovement: owned.LockMovement, breaksOnDamage: owned.BreaksOnDamage,
                        remaining: (remaining, owned.ExpiresAt));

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
            if (owned == null)
                return;

            if (owned.Actor.IsAlive)
            {
                owned.Actor.RemoveStatus(owned.StatusId, owned.SourceId);
                ForgetStatus(owned);
                return;
            }

            if (owned.Actor.Identity.Slot == 0 && GameInterop.IsReady)
            {
                var current = PluginHost.Instance?.EntityProvider?.GetMyself();
                if (current != null && current.IsAlive && current.Id == owned.Actor.Id)
                {
                    current.RemoveStatus(owned.StatusId, owned.SourceId);
                    ForgetStatus(owned);
                    return;
                }

                if (current == null)
                    return;
            }

            ForgetStatus(owned);
        }

        private void ClearStatuses(EntityBase dependency = null)
        {
            lock (_gate)
            {
                List<Exception> errors = null;

                foreach (var owned in _statuses.Where(s => dependency == null ||
                    s.Actor.Identity == dependency.Identity || s.Source?.Identity == dependency.Identity).ToArray())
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
            => _statuses.Any(s => s.Actor.Identity == entity.Identity || s.Source?.Identity == entity.Identity);
    }
}
