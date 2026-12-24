using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using ActionEffectHandler = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler;
using ActionRow = Lumina.Excel.Sheets.Action;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;

namespace Simulant.Simulation.Runtime.PlayerActions
{
    /// <summary>本机一次成功结算，目标列表以发给客户端的效果为准。</summary>
    internal readonly struct PlayerActionResult
    {
        internal Character Source { get; }
        internal uint ActionId { get; }
        internal ActionRequest Request { get; }
        internal IReadOnlyList<Character> Targets { get; }
        internal IReadOnlyList<Character> DamagedTargets { get; }
        internal double ResolvedAt { get; }
        internal bool IsAutoAttack => Request == null;
        internal bool IsSpell => !IsAutoAttack && Category == 2;
        internal bool IsWeaponskill => !IsAutoAttack && Category == 3;

        private uint Category => GameDataService.Instance.GetSheet<ActionRow>().GetRowOrDefault(ActionId)?.ActionCategory.RowId ?? 0;

        internal PlayerActionResult(Character source, uint actionId, ActionRequest request,
            IReadOnlyList<Character> targets, IReadOnlyList<Character> damagedTargets, double resolvedAt)
        {
            Source = source;
            ActionId = actionId;
            Request = request;
            Targets = targets;
            DamagedTargets = damagedTargets;
            ResolvedAt = resolvedAt;
        }
    }

    /// <summary>攻击者相对目标朝向所处的水平区域。</summary>
    internal enum Positional
    {
        Front,
        Side,
        Back
    }

    internal static class PlayerActionRules
    {
        internal const ushort ComboDurationMilliseconds = 30000;
        private const ushort DefaultDamage = 10000;

        /// <summary>按结算技能编号汇总的特殊动画锁，单位为秒。</summary>
        private static readonly IReadOnlyDictionary<uint, float> SpecialAnimationLocks =
            JobActionsBase.InitializeSpecialAnimationLocks();

        internal static float GetAnimationLock<TActionEnum>(ActionRequest request, TActionEnum actionId)
            where TActionEnum : struct, Enum
            => GetAnimationLock(request, Convert.ToUInt32(actionId));

        /// <summary>选择技能结算包头中的动画锁值，单位为秒。</summary>
        /// <remarks>
        /// 有请求的读条结算用 0.1 秒，其余结算按实际技能编号查表。
        /// 缺少表项时统一用 0.6 秒，包括无请求的宠物和附带结算。
        /// ActionEffectHandler.Receive 在本机结算分支按请求序号和强制标志更新本机计时器。
        /// </remarks>
        internal static float GetAnimationLock(ActionRequest request, uint actionId)
        {
            if (request?.RequiresCast == true)
                return 0.1f;
            if (SpecialAnimationLocks.TryGetValue(actionId, out var animationLock))
                return animationLock;

            return 0.6f;
        }

        internal static SimEntityManager Entities => PluginHost.Instance.PlayerActions.Entities;

        /// <summary>本机玩家的加速倍率，以百分比表示。</summary>
        internal static MemoryField<int> Haste => PlayerState.Instance().GetAttribute(PlayerAttribute.Haste);

        /// <summary>读取本机当前职业的量谱。职业与量谱类型由调用方对应。</summary>
        internal static TGauge GetGauge<TGauge>(Job job) where TGauge : struct, IMemoryObject
        {
            var manager = JobGaugeManager.Instance().ThrowIfNull("未定位本机职业量谱管理器。");
            var currentJob = (Job)manager.ClassJobId.Get();
            var gauge = manager.CurrentGauge;
            if (currentJob != job || gauge == IntPtr.Zero)
                throw new InvalidOperationException($"未能取得本机职业 {job} 的量谱。当前量谱职业为 {currentJob}。");

            return gauge.As<TGauge>();
        }

        internal static bool HasAstralFire(Character player)
        {
            if (player.Job != Job.BLM || JobGaugeManager.InstancePtr == IntPtr.Zero)
                return false;

            var manager = JobGaugeManager.Instance();
            var gauge = manager.BlackMage;
            // 国服/国际服 7.58。
            // GetActionCost 的黑魔法师分支按有符号数比较 ElementStance，大于零表示星极火。
            return manager.ClassJobId == (byte)Job.BLM && manager.CurrentGauge == gauge.Ptr && gauge.ElementStance > 0;
        }

        internal static double ResolvePlayerAction<TActionEnum>(Character player, ActionRequest request,
            Character animationTarget, List<ActionEffect> effects, TActionEnum actionId,
            IReadOnlyList<(Character Target, List<ActionEffect> Effects)> areaHits = null)
            where TActionEnum : struct, Enum
            => ResolvePlayerAction(player, request, animationTarget, effects, areaHits, Convert.ToUInt32(actionId));

        /// <summary>提交本机结算并返回本包判定时刻。范围打空时传入空的目标列表。</summary>
        internal static double ResolvePlayerAction(Character player, ActionRequest request, Character animationTarget,
            List<ActionEffect> effects, IReadOnlyList<(Character Target, List<ActionEffect> Effects)> areaHits = null,
            uint? actionId = null)
        {
            var resolvedActionId = actionId ?? request.ActionId;
            if (areaHits == null)
            {
                areaHits = animationTarget == null
                    ? Array.Empty<(Character Target, List<ActionEffect> Effects)>()
                    : new[] { (animationTarget, effects) };
                if (animationTarget == null && request.Kind == ActionRequestKind.Normal)
                    animationTarget = player;
            }

            var entities = Entities;
            var resolvedAt = entities.Scheduler.ElapsedSeconds;
            entities.ResolveActionResults(player, request, animationTarget, resolvedActionId, areaHits,
                playerJudgementAt: resolvedAt);
            return resolvedAt;
        }

        internal static ActionRow GetAction(ActionRequest request)
            => GameDataService.Instance.GetSheet<ActionRow>().GetRow(request.ActionId);

        internal static void AddDamage(List<ActionEffect> effects, ActionRequest request, byte weaponAttackType)
            => AddDamage(effects, request.ActionId, weaponAttackType);

        internal static void AddDamage<TActionEnum>(List<ActionEffect> effects, TActionEnum actionId,
            byte weaponAttackType, uint amount = DefaultDamage)
            where TActionEnum : struct, Enum
            => AddDamage(effects, Convert.ToUInt32(actionId), weaponAttackType, amount);

        internal static void AddDamage(List<ActionEffect> effects, uint actionId, byte weaponAttackType,
            uint amount = DefaultDamage)
        {
            var action = GameDataService.Instance.GetSheet<ActionRow>().GetRow(actionId);
            var attackType = unchecked((sbyte)action.AttackType.RowId);
            var damageType = attackType == -1 ? weaponAttackType : (int)attackType;
            // ActionEffect 的 Param1 低四位为伤害类型，高四位为属性。Param0 的直击和暴击位保持为零。
            // Param4 的 0x40 表示伤害高位写入 Param3。
            effects.Add(new ActionEffect
            {
                Type = 0x03,
                Param1 = (byte)(((action.Aspect & 0x0F) << 4) | (damageType & 0x0F)),
                Param3 = (byte)(amount >> 16),
                Param4 = amount > ushort.MaxValue ? (byte)0x40 : (byte)0,
                Value = (ushort)amount
            });
        }

        internal static void AddHealing(List<ActionEffect> effects, uint amount, bool atSource = false)
            => effects.Add(new ActionEffect
            {
                Type = 0x04,
                Param3 = (byte)(amount >> 16),
                Param4 = (byte)((atSource ? 0x80 : 0) | (amount > ushort.MaxValue ? 0x40 : 0)),
                Value = (ushort)amount
            });

        /// <summary>在物理伤害后附加浴血的来源治疗。调用方确认浴血状态已生效。</summary>
        internal static void Add浴血Healing(List<ActionEffect> effects)
        {
            var index = effects.FindIndex(effect => effect.Type == 0x03 &&
                (effect.Param1 & 0x0F) >= 1 && (effect.Param1 & 0x0F) <= 4);
            if (index < 0)
                return;

            var amount = (ushort)(effects[index].Value / 4);
            // 国服浴血的治疗紧随伤害，Param0 为 1，Param4 的来源标志指向施法者。
            if (effects.Count < 8)
            {
                effects.Insert(index + 1, new ActionEffect
                {
                    Type = 0x04,
                    Param0 = 1,
                    Param4 = 0x80,
                    Value = amount
                });
            }
        }

        internal static void RestoreHp(Character recipient, uint amount)
        {
            var current = recipient.HP;
            var limit = PluginHost.Instance?.PlayerActions.EncounterEntities?.PracticeHealCap?.Invoke(recipient) ?? recipient.MaxHP;
            var next = (uint)Math.Min(limit, (ulong)current + amount);
            if (current != 0 && next > current)
                recipient.SetNetworkVitals(next);
        }

        internal static Character FindTarget(ActionRequest request)
            => request.TargetId is ulong id && id <= uint.MaxValue
                ? PluginHost.Instance.EntityProvider.GetCharacters().FirstOrDefault(character => character.Id == id)
                : null;

        internal static bool TryGetEnemy(Character player, ActionRequest request, out Character target)
        {
            target = FindTarget(request);
            if (IsEnemy(target))
                return true;
            player.RejectActionResult(request, 582);
            return false;
        }

        /// <summary>按目标朝向判断攻击者的身位。正面和背面各为 90 度，左右两侧均返回侧面。</summary>
        internal static Positional GetPositional(Character player, Character target)
        {
            var offset = player.Pos - target.Pos;
            var heading = target.Heading;
            var sin = Math.Sin(heading);
            var cos = Math.Cos(heading);
            var forward = offset.X * sin + offset.Y * cos;
            var side = offset.X * cos - offset.Y * sin;
            if (Math.Abs(side) > Math.Abs(forward))
                return Positional.Side;
            return forward >= 0 ? Positional.Front : Positional.Back;
        }

        /// <summary>按原生射程检查敌对目标。技能表中的 -1 表示随武器或职业变化的射程。</summary>
        internal static bool TryGetEnemyInRange(Character player, ActionRequest request, out Character target)
        {
            if (!TryGetEnemy(player, request, out target))
                return false;

            var range = GetAction(request).Range;
            var reach = range < 0 ? ActionManager.GetActionRange(request.ActionId) : range;
            if (Vector2.Distance(player.Pos, target.Pos) <= reach + player.HitboxRadius + target.HitboxRadius)
                return true;

            player.RejectActionResult(request, 566);
            return false;
        }

        internal static bool IsEnemy(Character target)
            => target != null && target.IsAlive && target.HP != 0 && target.Native.IsHostile && target.IsTargetable;

        /// <summary>按指定原点判定敌人。省略原点时使用请求落点或施法者位置。</summary>
        internal static IEnumerable<Character> GetAreaEnemies(Character player, ActionRequest request,
            Vector2? areaOrigin = null, ActionArea? shape = null)
        {
            var area = shape ?? GetPlayerActionArea(request, player.HitboxRadius);
            var origin = areaOrigin ?? GetAreaOrigin(player, request);
            return GetAreaEnemies(area, origin, request.Facing);
        }

        internal static IEnumerable<Character> GetAreaEnemies(ActionArea area, Vector2 origin, float facing = 0)
            => PluginHost.Instance.EntityProvider.GetCharacters().Where(character =>
                IsEnemy(character) && area.IntersectsCircle(character.Pos, character.HitboxRadius, origin, facing));

        /// <summary>范围原点到目标中心的距离。敌人扣除目标圈半径并保留负值。</summary>
        internal static float GetAreaHitDistance(Vector2 origin, Character target)
            => Vector2.Distance(origin, target.Pos) - (target.Native.IsHostile ? target.HitboxRadius : 0);

        /// <summary>按判定原点排本包目标。只有结算规定固定首槽的技能才传入首槽目标。</summary>
        internal static IEnumerable<Character> OrderActionTargets(IEnumerable<Character> targets, Vector2 origin,
            Character firstTarget = null)
            => OrderActionTargets(targets, origin, target => target, firstTarget);

        private static IEnumerable<T> OrderActionTargets<T>(IEnumerable<T> targets, Vector2 origin,
            Func<T, Character> getTarget, Character firstTarget = null)
            => targets.OrderBy(item =>
            {
                var target = getTarget(item);
                return (firstTarget != null && target.Identity != firstTarget.Identity, GetAreaHitDistance(origin, target));
            });

        /// <summary>超出包容量时给已经命中的指定目标保留一个槽，仍按其距离决定位置。</summary>
        internal static Character[] SelectActionTargets(IEnumerable<Character> targets, Vector2 origin, Character requiredTarget = null)
        {
            var ordered = OrderActionTargets(targets, origin).ToArray();
            if (ordered.Length <= ActionEffectHandler.MaxTargets)
                return ordered;

            var requiredIndex = requiredTarget == null ? -1 : Array.FindIndex(ordered, target => target.Identity == requiredTarget.Identity);
            if (requiredIndex >= ActionEffectHandler.MaxTargets)
                ordered[ActionEffectHandler.MaxTargets - 1] = ordered[requiredIndex];
            return ordered.Take(ActionEffectHandler.MaxTargets).ToArray();
        }

        /// <summary>按范围原点判定并排出敌方目标。指向技能可由指定目标确定判定原点。</summary>
        internal static Character[] GetAreaEnemyTargets(Character player, ActionRequest request, Character centerTarget = null)
        {
            var origin = GetAreaOrigin(player, request, centerTarget);
            return SelectActionTargets(GetAreaEnemies(player, request, origin), origin, centerTarget);
        }

        internal static IEnumerable<Character> GetPartyInRange(Character player, ActionRequest request,
            Vector2? areaOrigin = null, ActionArea? shape = null, Character firstTarget = null)
        {
            var area = shape ?? GetPlayerActionArea(request, player.HitboxRadius);
            var origin = areaOrigin ?? GetAreaOrigin(player, request);
            return GetPartyInRange(player, area, origin, request.Facing, firstTarget);
        }

        /// <summary>按到范围原点的距离排友方目标，技能声明的固定首槽随包发送。</summary>
        internal static IEnumerable<Character> GetPartyInRange(Character player, ActionArea area, Vector2 origin, float facing = 0,
            Character firstTarget = null)
            => OrderActionTargets(GetPartyCandidates(player).Where(member =>
                firstTarget != null && member.Identity == firstTarget.Identity || area.Contains(member.Pos, origin, facing)),
                origin, firstTarget);

        private static ActionArea GetPlayerActionArea(ActionRequest request, float hitboxRadius)
        {
            var action = GetAction(request);
            // 玩家技能的扇形通常没有 Omen 行，缺少预兆时按 90 度的完整张角判定。
            var cone = (action.CastType == 3 || action.CastType == 13) && action.Omen.RowId == 0;
            return ActionArea.FromAction(request.ActionId, hitboxRadius, coneAngleDegrees: cone ? (float?)90 : null);
        }

        private static Vector2 GetAreaOrigin(Character player, ActionRequest request, Character selectedTarget = null)
        {
            if (request.GroundPosition is Vector3 point)
                return new Vector2(point.X, point.Y);

            return selectedTarget != null && !IsDirectionalArea(GetAction(request).CastType)
                ? selectedTarget.Pos
                : player.Pos;
        }

        private static bool IsDirectionalArea(byte castType)
            => castType == 3 || castType == 4 || castType == 12 || castType == 13;

        internal static IEnumerable<Character> GetPartyCandidates(Character player, bool includeDead = false)
        {
            yield return player;

            var party = PluginHost.Instance.PlayerActions.EncounterEntities?.GetActivePartyCharacters(includeDead)
                ?? Array.Empty<Character>();
            foreach (var member in party)
                if (member.Identity != player.Identity)
                    yield return member;
        }

        internal static bool TryGetPartyTarget(Character player, ActionRequest request, out Character target,
            bool allowSelf = false, bool dead = false)
        {
            target = FindTarget(request);
            if (target != null && target.IsAlive && (target.HP == 0) == dead &&
                (allowSelf || target.Identity != player.Identity) &&
                Vector2.Distance(player.Pos, target.Pos) <= GetAction(request).Range)
            {
                var identity = target.Identity;
                if (GetPartyCandidates(player, includeDead: dead).Any(member => member.Identity == identity))
                    return true;
            }

            player.RejectActionResult(request, 582);
            return false;
        }

        internal static (Character Target, List<ActionEffect> Effects)[] CreateHits(IEnumerable<Character> targets)
            => targets.Take(ActionEffectHandler.MaxTargets).Select(target => (target, new List<ActionEffect>())).ToArray();

        internal static (Character Target, List<ActionEffect> Effects)[] CreateHits(IEnumerable<Character> targets, Vector2 origin)
            => CreateHits(OrderActionTargets(targets, origin));

        internal static (Character Target, List<ActionEffect> Effects)[] AddAreaDamage<TActionEnum>(Character player,
            ActionRequest request, byte weaponAttackType, TActionEnum damageActionId, Vector2? areaOrigin = null,
            ActionArea? shape = null, byte decayPercent = 0, Character selectedTarget = null)
            where TActionEnum : struct, Enum
            => AddAreaDamage(player, request, weaponAttackType, areaOrigin, shape, decayPercent, selectedTarget,
                Convert.ToUInt32(damageActionId));

        /// <summary>以当刻站位判定范围伤害。指定目标负责确定全额伤害，其所在槽由公共规则排序。</summary>
        internal static (Character Target, List<ActionEffect> Effects)[] AddAreaDamage(Character player,
            ActionRequest request, byte weaponAttackType, Vector2? areaOrigin = null, ActionArea? shape = null,
            byte decayPercent = 0, Character selectedTarget = null, uint? damageActionId = null)
        {
            var origin = areaOrigin ?? GetAreaOrigin(player, request, selectedTarget);
            var targets = GetAreaEnemies(player, request, origin, shape);
            return CreateAreaDamageHits(targets, origin, damageActionId ?? request.ActionId, weaponAttackType,
                decayPercent, selectedTarget);
        }

        private static (Character Target, List<ActionEffect> Effects)[] CreateAreaDamageHits(IEnumerable<Character> targets,
            Vector2 origin, uint actionId, byte weaponAttackType, byte decayPercent, Character selectedTarget)
        {
            var hits = CreateHits(SelectActionTargets(targets, origin, selectedTarget));
            AddAreaDamageEffects(hits, actionId, weaponAttackType, decayPercent, selectedTarget);
            return hits;
        }

        /// <summary>按同一组距离为敌我目标排槽，并给已有友方效果保留容量。</summary>
        internal static (Character Target, List<ActionEffect> Effects)[] CreateMixedAreaDamageHits(IEnumerable<Character> enemyTargets,
            Vector2 origin, (Character Target, List<ActionEffect> Effects)[] friendlyHits,
            uint actionId, byte weaponAttackType, byte decayPercent = 0)
        {
            var candidates = enemyTargets.Select(enemy => (Target: enemy, Effects: (List<ActionEffect>)null)).Concat(friendlyHits);
            var damageLimit = ActionEffectHandler.MaxTargets - friendlyHits.Length;
            var damageHits = new List<(Character Target, List<ActionEffect> Effects)>();
            var hits = new List<(Character Target, List<ActionEffect> Effects)>();
            foreach (var candidate in OrderActionTargets(candidates, origin, hit => hit.Target))
            {
                if (candidate.Effects != null)
                    hits.Add(candidate);
                else if (damageHits.Count < damageLimit)
                {
                    var damageHit = (candidate.Target, new List<ActionEffect>());
                    damageHits.Add(damageHit);
                    hits.Add(damageHit);
                }
            }

            AddAreaDamageEffects(damageHits, actionId, weaponAttackType, decayPercent);
            return hits.ToArray();
        }

        /// <summary>向已排序的敌方槽写入伤害。没有指定目标时使用首个敌方槽作为衰减基准。</summary>
        private static void AddAreaDamageEffects(IReadOnlyList<(Character Target, List<ActionEffect> Effects)> hits,
            uint actionId, byte weaponAttackType, byte decayPercent, Character fullDamageTarget = null)
        {
            var secondaryDamage = checked((ushort)(DefaultDamage * (100 - decayPercent) / 100));
            var fullDamageTargetId = fullDamageTarget?.Id ?? hits.FirstOrDefault().Target?.Id;
            foreach (var hit in hits)
            {
                var damage = fullDamageTargetId == hit.Target.Id ? DefaultDamage : secondaryDamage;
                AddDamage(hit.Effects, actionId, weaponAttackType, damage);
            }
        }

        internal static void SpawnActionPet(Character owner, uint baseId, uint nameId, byte petId,
            Action<SimActor> onReady, double duration = 0, uint displayFlags = 0x4000B, Vector3? position = null)
        {
            Entities.SpawnPet(owner, new NetworkNpcSpawnSpec
            {
                BNpcBaseId = baseId,
                BNpcNameId = nameId,
                PetId = petId,
                Pos = position ?? owner.Pos3D,
                Heading = owner.Heading,
                Level = owner.Level,
                Targetable = false,
                DisplayFlags = displayFlags,
                CharacterDataFlags = 1
            }, onReady, duration);
        }

        internal static void ResolvePetAttack<TActionEnum>(SimActor pet, Character target, TActionEnum action,
            byte weaponAttackType, byte falloffPercent = 0) where TActionEnum : struct, Enum
        {
            if (!pet.IsActive || !IsEnemy(target))
                return;

            var actionId = Convert.ToUInt32(action);
            var row = GameDataService.Instance.GetSheet<ActionRow>().GetRow(actionId);
            IEnumerable<Character> targets = new[] { target };
            var origin = target.Pos;
            if (row.EffectRange > 0)
            {
                if (IsDirectionalArea(row.CastType))
                    origin = pet.Pos;
                var delta = target.Pos - pet.Pos;
                var facing = (float)Math.Atan2(delta.X, delta.Y);
                var area = ActionArea.FromAction(action, pet.Entity.HitboxRadius);
                targets = targets.Concat(GetAreaEnemies(area, origin, facing).Where(enemy => enemy.Identity != target.Identity));
            }

            var hits = CreateAreaDamageHits(targets, origin, actionId, weaponAttackType, falloffPercent, target);
            Entities.ResolvePetAction(pet, action, target, hits);
        }

        internal static bool TryGetEnemySpell(Character player, ActionRequest request, out Character target, out int mpCost)
        {
            mpCost = 0;
            return TryGetEnemy(player, request, out target) && TryGetMpCost(player, request, out mpCost);
        }

        /// <summary>按原生规则检查魔力并给出实际扣费。技能成功结算时用 <see cref="ChangeMp"/> 扣除。</summary>

        // Action.PrimaryCostType 为 3、4、12、51 时查询魔力消耗。
        // 类型 4 单独查询最低魔力，再用当前魔力比较门槛与实际扣费中的较大值。量谱和状态的消耗由职业结算负责。
        // 沿 GetActionCost 的类型 4 分支读取 Action.PrimaryCostValue 和 ParamGrow.MpModifier，
        // 如核爆的 100 级基础门槛为 8 × 10000 ÷ 100 = 800 MP。
        // 
        // 灵极心：原生用整数计算扣去 34% 后的门槛，并按同一比例减少实际消耗，最低仍扣调整后的门槛。
        // 有灵极心时门槛为 528 MP，1000 MP 扣 660，600 MP 扣 528。
        internal static bool TryGetMpCost(Character player, ActionRequest request, out int cost)
        {
            var costType = GetAction(request).PrimaryCostType;
            var minimumMp = costType == 4
                ? ActionManager.GetActionCost(request.ActionType, request.ActionId, 1, 1, 1, 0)
                : 0;
            // 70 是均衡派生魔法的魔力消耗，仍由原生函数按当前技能计算。
            cost = costType == 3 || costType == 4 || costType == 12 || costType == 51 || costType == 70
                ? ActionManager.GetActionCost(request.ActionType, request.ActionId, 1, 0, 1, 0)
                : 0;
            if (player.MP >= Math.Max(minimumMp, cost))
                return true;

            player.RejectActionResult(request, 568);
            return false;
        }

        /// <summary>通过原生角色血蓝更新应用魔力变化，结果限制在零到最大魔力之间。</summary>
        internal static void ChangeMp(Character player, int delta)
        {
            var current = player.MP;
            var next = (uint)Math.Min(player.MaxMp, Math.Max(0L, (long)current + delta));
            if (current == next)
                return;
            player.SetNetworkVitals(player.HP, checked((ushort)next));
        }

        internal static void AddMpRecovery(List<ActionEffect> effects, ushort amount, bool atSource = true)
            => effects.Add(new ActionEffect { Type = 0x0B, Param4 = atSource ? (byte)0x80 : (byte)0, Value = amount });

        internal static void ReduceCooldown<TActionEnum>(TActionEnum action, float seconds)
            where TActionEnum : struct, Enum
            => AdvanceCooldown(Convert.ToUInt32(action), seconds, charges: 0);

        internal static void RestoreCharges<TActionEnum>(TActionEnum action, int count = 1)
            where TActionEnum : struct, Enum
            => AdvanceCooldown(Convert.ToUInt32(action), 0, count);

        private static void AdvanceCooldown(uint actionId, float seconds, int charges)
        {
            var connection = GameInterop.Connection;
            connection.RunInFrame(() =>
            {
                var manager = ActionManager.Instance;
                var group = manager.GetRecastGroup((int)ActionType.Action, actionId);
                var cooldowns = manager._cooldowns;
                if ((uint)group >= (uint)cooldowns.Length)
                    return;

                var recast = (cooldowns.Ptr + group * RecastDetail.Size).Read<RecastDetail>();
                if (!recast.IsActive || recast.Elapsed >= recast.Total)
                    return;

                // 同组动作共享进度。继续使用当前记录的动作，避免覆盖原生冷却组的动作标记。
                var trackedAction = recast.ActionId == 0 ? actionId : recast.ActionId;
                if (charges > 0)
                    seconds += recast.Total / Math.Max(1, (int)ActionManager.GetMaxCharges(trackedAction, 0)) * charges;
                if (seconds > 0)
                    manager.SetCooldown(ActionType.Action, trackedAction, Math.Min(recast.Total, recast.Elapsed + seconds), recast.Total);
            });
        }

        internal static bool TrySpendGauge(Character player, ActionRequest request, MemoryField<byte> gauge, byte cost)
        {
            var value = gauge.Get();
            if (value < cost)
            {
                player.RejectActionResult(request, 572);
                return false;
            }

            gauge.Set((byte)(value - cost));
            return true;
        }

        internal static void GainGauge(MemoryField<byte> gauge, int amount, int maximum = 100)
            => gauge.Set((byte)Math.Min(maximum, gauge.Get() + amount));

        internal static void ApplyStatus<TStatusEnum>(Character target, TStatusEnum status, float seconds,
            ushort param = 0, Character source = null) where TStatusEnum : struct, Enum
            => Entities.Attach(target).SetStatus(status, seconds, param, source == null ? null : Entities.Attach(source));

        internal static bool TryGetStatus<TStatusEnum>(Character target, TStatusEnum status,
            out (ushort Param, float RemainingTime) snapshot, Character source = null) where TStatusEnum : struct, Enum
            => target.TryGetStatus(Convert.ToUInt16(status), out snapshot, source);

        /// <summary>按国服回放的 0x3E 效果项记录量谱变化。调用方负责写入职业量谱字段。</summary>
        internal static void AddGaugeEffect(List<ActionEffect> effects, ushort resource, byte amount,
            bool atSource = true, byte secondaryAmount = 0)
        {
            effects.Add(new ActionEffect
            {
                Type = 0x3E,
                Param0 = amount,
                Param1 = secondaryAmount,
                Param4 = atSource ? (byte)0x80 : (byte)0,
                Value = resource
            });
        }

        internal static bool HasStatus<TStatusEnum>(Character player, TStatusEnum status)
            where TStatusEnum : struct, Enum
            => player.HasStatus(status);

        internal static bool RequireStatus<TStatusEnum>(Character player, ActionRequest request, TStatusEnum status)
            where TStatusEnum : struct, Enum
        {
            if (HasStatus(player, status))
                return true;
            player.RejectActionResult(request, 572);
            return false;
        }

        /// <summary>移除指定来源施加在目标上的状态，并清理本机会话的状态记录。</summary>
        internal static void RemoveStatus<TStatusEnum>(Character target, TStatusEnum status, Character source = null)
            where TStatusEnum : struct, Enum
            => Entities.RemoveStatus(target, Convert.ToUInt16(status), (source ?? target).Id);

        internal static void ConsumeStatusStack<TStatusEnum>(Character target, TStatusEnum status, Character source = null)
            where TStatusEnum : struct, Enum
        {
            var statusId = Convert.ToUInt16(status);
            var actor = Entities.Attach(target);
            if (!Entities.TryConsumeOwnedStatusStack(actor, statusId, source ?? target))
                target.ConsumeStatusStack(statusId, source);
        }

        /// <summary>附加施法者状态。状态表保留完整的 16 位参数，结算效果的 Param2 携带其低字节。</summary>
        internal static void AddSourceStatus<TStatusEnum>(Character player, List<ActionEffect> effects, TStatusEnum status,
            float seconds, ushort param = 0, ushort effectParam = 0, bool breaksOnDamage = false, Action onApply = null,
            Action<SimScheduledAction> onScheduled = null)
            where TStatusEnum : struct, Enum
        {
            var actor = Entities.Attach(player);
            effects.Add(Entities.SetActionStatus(actor, actor, status, seconds, param,
                effectParam, breaksOnDamage, atSource: true, hitEffects: effects, onApply: onApply, onScheduled: onScheduled));
        }

        /// <summary>构造结算中的状态效果项。完整状态参数由实际写入状态时设置。</summary>
        internal static ActionEffect CreateStatusEffect(ushort status, ushort param = 0, ushort effectParam = 0,
            bool atSource = false)
            => new ActionEffect
            {
                Type = atSource ? (byte)0x0F : (byte)0x0E,
                Param0 = (byte)effectParam,
                Param1 = (byte)(effectParam >> 8),
                Param2 = unchecked((byte)param),
                Param4 = atSource ? (byte)0x80 : (byte)0,
                Value = status
            };

        internal static void RemoveSourceStatus<TStatusEnum>(Character player, List<ActionEffect> effects, TStatusEnum status)
            where TStatusEnum : struct, Enum
        {
            RemoveStatus(player, status);
            effects.Add(new ActionEffect
            {
                Type = 0x11,
                Param4 = 0x80,
                Value = Convert.ToUInt16(status)
            });
        }

        internal static void AddTargetStatus<TStatusEnum>(Character player, Character target, List<ActionEffect> effects,
            TStatusEnum status, float seconds, ushort effectParam = 0, ushort param = 0, bool breaksOnDamage = false,
            Action onApply = null) where TStatusEnum : struct, Enum
        {
            var source = Entities.Attach(player);
            effects.Add(Entities.SetActionStatus(source, Entities.Attach(target), status, seconds, param,
                effectParam, breaksOnDamage, hitEffects: effects, onApply: onApply));
        }

        /// <summary>以施法者为目标附加状态，使用目标状态效果。</summary>
        internal static void AddSelfStatus<TStatusEnum>(Character player, List<ActionEffect> effects, TStatusEnum status,
            float seconds, ushort effectParam = 0, ushort param = 0, bool breaksOnDamage = false, Action onApply = null)
            where TStatusEnum : struct, Enum
            => AddTargetStatus(player, player, effects, status, seconds, effectParam, param, breaksOnDamage, onApply);

        /// <summary>移除目标身上一个可驱散的状态并附加净化结算效果。</summary>
        /// <returns>移除了状态时返回 true。</returns>
        internal static bool AddDispel(Character target, List<ActionEffect> effects)
        {
            var playerActions = PluginHost.Instance.PlayerActions;
            var status = (playerActions.EncounterEntities ?? Entities).RemoveDispellableStatus(target);
            if (status == 0)
                return false;

            effects.Add(new ActionEffect { Type = 0x10, Value = status });
            return true;
        }

        /// <summary>观察自己施加的模拟状态。每次成功结算只调用一次 onAction，目标是该状态的持有者。</summary>
        internal static bool ObserveStatus<TStatusEnum>(Character target, TStatusEnum status, Character source = null,
            Action<Character, PlayerActionResult> onAction = null, Action<Character> onBreak = null,
            Action<Character> onExpire = null, Action<Character> onTick = null, Action<Character, uint> onDamage = null)
            where TStatusEnum : struct, Enum
            => Entities.ObserveStatus(source ?? target, target, status, onAction, onBreak, onExpire, onTick, onDamage);

        /// <summary>在状态生效、受击后检查半血条件，到期时结算尚未触发的治疗。</summary>
        internal static void AddLowHpHeal<TStatusEnum>(Character source, Character target, List<ActionEffect> effects,
            TStatusEnum status, float seconds, Action<Character> heal)
            where TStatusEnum : struct, Enum
        {
            AddTargetStatus(source, target, effects, status, seconds, param: 50, onApply: () =>
            {
                ObserveStatus(target, status, source, onDamage: (member, _) => TryHeal(member), onExpire: heal);
                TryHeal(target);
            });

            void TryHeal(Character member)
            {
                var hp = member.HP;
                if (hp == 0 || 2UL * hp >= member.MaxHP)
                    return;

                RemoveStatus(member, status, source);
                heal(member);
            }
        }

        /// <summary>仅模拟指定护盾被击破，可用于不扣本机血量的练习。</summary>
        internal static bool BreakShield<TStatusEnum>(Character target, TStatusEnum status)
            where TStatusEnum : struct, Enum
            => Entities.BreakShields(target, status);

        /// <summary>添加持续伤害或治疗，并记录技能结算的目标状态效果项。</summary>
        internal static void AddHoTDoT<TStatusEnum>(Character source, Character target, List<ActionEffect> effects,
            TStatusEnum status, float seconds, ushort amount, bool isHealing = false)
            where TStatusEnum : struct, Enum
            => AddTargetStatus(source, target, effects, status, seconds,
                onApply: () => ObserveHoTDoT(source, target, status, amount, isHealing));

        /// <summary>施加状态并登记随公共三秒刻度结算的持续伤害或治疗。</summary>
        internal static void ApplyHoTDoT<TStatusEnum>(Character source, Character target, TStatusEnum status,
            float seconds, ushort amount, bool isHealing = false, ushort param = 0) where TStatusEnum : struct, Enum
        {
            ApplyStatus(target, status, seconds, param, source);
            ObserveHoTDoT(source, target, status, amount, isHealing);
        }

        private static void ObserveHoTDoT<TStatusEnum>(Character source, Character target, TStatusEnum status,
            ushort amount, bool isHealing) where TStatusEnum : struct, Enum
            => ObserveStatus(target, status, source,
                onTick: statusTarget => ApplyPeriodicEffect(source, statusTarget, status, amount, isHealing));

        /// <summary>创建地面区域，立即判定一轮，再随公共三秒刻度续状态至五秒。治疗量为零时只施加状态。</summary>
        internal static void PlaceGroundHoT<TStatusEnum>(Character player, ActionRequest request, float seconds,
            uint baseId, float radius, TStatusEnum healingStatus, TStatusEnum memberStatus, ushort healingAmount)
            where TStatusEnum : struct, Enum
        {
            var area = Entities.PlaceGroundAreaEffect(player, request, seconds, baseId, radius, onTick: Tick);
            Tick(area);

            void Tick(SimEntityManager.GroundEffect field)
            {
                foreach (var member in GetPartyCandidates(player).Where(field.Contains))
                {
                    ApplyStatus(member, memberStatus, 5, source: player);
                    if (healingAmount != 0)
                        ApplyPeriodicEffect(player, member, healingStatus, healingAmount, isHealing: true);
                }
            }
        }

        internal static void ApplyPeriodicEffect<TStatusEnum>(Character source, Character target, TStatusEnum statusId, uint amount, bool isHealing)
            where TStatusEnum : struct, Enum
            => ApplyPeriodicEffect(source, target, Convert.ToUInt16(statusId), amount, isHealing);

        /// <summary>向单个目标结算一次持续伤害或治疗，状态和地面效果共用。</summary>
        internal static void ApplyPeriodicEffect(Character source, Character target, ushort statusId, uint amount, bool isHealing)
        {
            if (target.HP == 0)
                return;
            if (isHealing)
                RestoreHp(target, amount);
            else
                PluginHost.Instance?.PlayerActions.EncounterEntities?.PracticeHit?.Invoke(source, target, statusId, amount, true);
            target.ActorControl(ActorControlCategory.HotDot, statusId, isHealing ? 4u : 3u, amount, source.Id);
            Entities.CombatLog?.PeriodicEffect(source, target, statusId, amount, isHealing);
        }

        /// <summary>为倒地目标加复活状态，并按国服结算顺序写入复活与技能确认效果。</summary>
        internal static void OfferRaise<TActionEnum>(Character player, Character target, List<ActionEffect> effects,
            TActionEnum action) where TActionEnum : struct, Enum
        {
            const GeneralActions.StatusId status = GeneralActions.StatusId.复活;
            // 国服复活结算先附加 60 秒状态，效果槽记录 Param1 = 20、Param2 = 8。
            ApplyStatus(target, status, 60, 8, player);
            effects.Add(new ActionEffect
            {
                Type = 0x0E,
                Param1 = 20,
                Param2 = 8,
                Value = (ushort)status
            });
            AddWeaponCombo(effects, action);
        }

        internal static bool HasCombo<TActionEnum>(TActionEnum prerequisite) where TActionEnum : struct, Enum
        {
            var combo = ActionManager.Instance.Combo;
            return combo.Action.Get() == Convert.ToUInt32(prerequisite) && combo.Timer.Get() > 0;
        }

        internal static void AddWeaponCombo<TActionEnum>(List<ActionEffect> effects, TActionEnum action,
            bool comboSucceeded = false) where TActionEnum : struct, Enum
            => AddWeaponCombo(effects, Convert.ToUInt32(action), comboSucceeded);

        internal static void AddWeaponCombo(List<ActionEffect> effects, uint actionId, bool comboSucceeded = false)
        {
            // ActionEffectHandler.Receive 的缓存入口将来源效果 0x1B 的 Value 写到普通连击栏。
            effects.Add(new ActionEffect
            {
                Type = 0x1B,
                Param0 = comboSucceeded ? (byte)1 : (byte)0,
                Param4 = 0x80,
                Value = checked((ushort)actionId)
            });
        }
    }
}
