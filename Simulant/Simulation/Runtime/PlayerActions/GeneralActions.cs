using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using static Simulant.Simulation.Runtime.PlayerActions.PlayerActionRules;

namespace Simulant.Simulation.Runtime.PlayerActions
{
    internal static class GeneralActions
    {
        internal enum ActionId : uint
        {
            冲刺 = 3,
            近战自动攻击 = 7,
            远程自动攻击 = 8,
            铁壁 = 7531,
            挑衅 = 7533,
            雪仇 = 7535,
            退避 = 7537,
            插言 = 7538,
            下踢 = 7540,
            内丹 = 7541,
            浴血 = 7542,
            真北 = 7546,
            亲疏自行 = 7548,
            牵制 = 7549,
            伤头 = 7551,
            伤足 = 7553,
            伤腿 = 7554,
            速行 = 7557,
            沉稳咏唱 = 7559,
            昏乱 = 7560,
            即刻咏唱 = 7561,
            醒梦 = 7562,
            康复 = 7568,
            营救 = 7571,
            扫腿 = 7863,
            沉静 = 16560,
            催眠 = 25880
        }

        private enum GeneralActionId : uint
        {
            冲刺 = 4
        }

        internal enum StatusId : ushort
        {
            眩晕 = 2,
            睡眠 = 3,
            止步 = 13,
            加重 = 14,
            冲刺 = 50,
            浴血 = 84,
            复活 = 148,
            沉稳咏唱 = 160,
            即刻咏唱 = 167,
            铁壁 = 1191,
            雪仇 = 1193,
            牵制 = 1195,
            速行 = 1199,
            昏乱 = 1203,
            醒梦 = 1204,
            亲疏自行 = 1209,
            真北 = 1250
        }

        // 国服营救的 ActionEffect 使用 0x20，Value 指向 Attract 表的第 72 行。
        private const ushort 营救AttractId = 72;

        private static readonly IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.冲刺, StatusId.冲刺)] = 0.13f,
                [(ActionId.雪仇, StatusId.雪仇)] = (0.63f, false),
                [(ActionId.真北, StatusId.真北)] = 0.53f,
                [(ActionId.牵制, StatusId.牵制)] = 0.53f,
                [(ActionId.速行, StatusId.速行)] = (0.63f, true),
                [(ActionId.沉稳咏唱, StatusId.沉稳咏唱)] = 0.54f,
                [(ActionId.即刻咏唱, StatusId.即刻咏唱)] = 0.13f,

                // 下踢眩晕未纳入回放统计。
                // 伤足暂无可配对的状态生效样本。
                // 伤腿暂无可配对的状态生效样本。
                // 扫腿眩晕未纳入回放统计。
                // 沉静暂无可配对的状态生效样本。
                // 催眠暂无可配对的状态生效样本。
            };

        internal static bool TryGetActionStatusDelay(uint actionId, ushort statusId, out StatusDelayInfo delay)
            => ActionStatusDelays.TryGetValue(((ActionId)actionId, (StatusId)statusId), out delay);

        internal static bool TryHandleAction(ActionRequest request)
        {
            var player = PluginHost.Instance?.EntityProvider?.GetMyself();
            if (player == null)
                return false;

            var action = (ActionId)request.ActionId;
            if (request.ActionType == ActionType.GeneralAction)
            {
                if ((GeneralActionId)request.ActionId != GeneralActionId.冲刺)
                    return false;
                action = ActionId.冲刺;
            }

            var effects = new List<ActionEffect>();
            var target = player;
            (Character Target, List<ActionEffect> Effects)[] hits = null;
            switch (action)
            {
                case ActionId.冲刺:
                    // 状态参数 30 表示冲刺的加速百分比。
                    AddSelfStatus(player, effects, StatusId.冲刺, 10, param: 30);
                    break;
                case ActionId.亲疏自行:
                    AddSourceStatus(player, effects, StatusId.亲疏自行, 6, param: 100, effectParam: 67);
                    break;
                case ActionId.沉稳咏唱:
                    AddSelfStatus(player, effects, StatusId.沉稳咏唱, 6);
                    break;
                case ActionId.即刻咏唱:
                    AddSelfStatus(player, effects, StatusId.即刻咏唱, 10);
                    break;
                case ActionId.醒梦:
                    AddSelfStatus(player, effects, StatusId.醒梦, 21);
                    ObserveStatus(player, StatusId.醒梦, onTick: member =>
                    {
                        if (!HasAstralFire(member))
                            ChangeMp(member, 550);
                    });
                    break;
                case ActionId.铁壁:
                    // 国服效果参数低字节为减伤 -20。94 级特性把高字节的受治疗提高量设为 15。
                    AddSelfStatus(player, effects, StatusId.铁壁, 20, effectParam: player.Level >= 94 ? (ushort)0x0FEC : (ushort)0x00EC);
                    break;
                case ActionId.雪仇:
                    hits = GetEnemyAreaHits(player, request, player.Pos);
                    foreach (var hit in hits)
                        AddTargetStatus(player, hit.Target, hit.Effects, StatusId.雪仇, player.Level >= 98 ? 15 : 10, effectParam: 0xF6);
                    break;
                case ActionId.下踢:
                case ActionId.扫腿:
                    if (!TryGetEnemyInRange(player, request, out target))
                        return true;
                    AddControlStatus(player, target, effects, StatusId.眩晕, action == ActionId.下踢 ? 5 : 3);
                    break;
                case ActionId.插言:
                case ActionId.伤头:
                    if (!TryGetEnemyInRange(player, request, out target))
                        return true;
                    effects.Add(new ActionEffect { Type = 0x4C });
                    FindEncounterActor(target)?.StopActiveCast(interruptibleOnly: true);
                    break;
                case ActionId.内丹:
                    AddHealing(player, effects, player.Level >= 94 ? 10000u : 6250u);
                    break;
                case ActionId.浴血:
                    AddSelfStatus(player, effects, StatusId.浴血, 20, effectParam: 25);
                    break;
                case ActionId.真北:
                    AddSelfStatus(player, effects, StatusId.真北, 10);
                    break;
                case ActionId.牵制:
                case ActionId.昏乱:
                    if (!TryGetEnemyInRange(player, request, out target))
                        return true;
                    var physical = action == ActionId.牵制;
                    // 国服效果参数低字节是物理减伤，高字节是魔法减伤，按有符号数解释。
                    AddTargetStatus(player, target, effects, physical ? StatusId.牵制 : StatusId.昏乱,
                        player.Level >= 98 ? 15 : 10, effectParam: physical ? (ushort)0xFBF6 : (ushort)0xF6FB);
                    break;
                case ActionId.伤腿:
                case ActionId.伤足:
                    if (!TryGetEnemyInRange(player, request, out target))
                        return true;
                    if (action == ActionId.伤腿)
                        AddControlStatus(player, target, effects, StatusId.加重, 10, param: 40);
                    else
                    {
                        AddControlStatus(player, target, effects, StatusId.止步, 10);
                        player.ActorControl(ActorControlCategory.AutoAttack, 0);
                    }
                    break;
                case ActionId.速行:
                    if (player.Native.InCombat.Get())
                        break;
                    hits = CreateHits(GetPartyInRange(player, request).Where(member => !member.Native.InCombat.Get()));
                    foreach (var hit in hits)
                    {
                        AddTargetStatus(player, hit.Target, hit.Effects, StatusId.速行, 30, param: 20);
                        ObserveStatus(hit.Target, StatusId.速行, player, onTick: member =>
                        {
                            if (member.Native.InCombat.Get())
                                RemoveStatus(member, StatusId.速行, player);
                        });
                    }
                    break;
                case ActionId.沉静:
                case ActionId.催眠:
                    if (!TryGetEnemyInRange(player, request, out target) || !TryGetMpCost(player, request, out var sleepCost))
                        return true;
                    if (action == ActionId.催眠)
                    {
                        hits = GetEnemyAreaHits(player, request, target.Pos);
                        foreach (var hit in hits)
                            AddControlStatus(player, hit.Target, hit.Effects, StatusId.睡眠, 30);
                    }
                    else
                        AddControlStatus(player, target, effects, StatusId.睡眠, 30);
                    ChangeMp(player, -sleepCost);
                    player.ActorControl(ActorControlCategory.AutoAttack, 0);
                    break;
                case ActionId.康复:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true) ||
                        !TryGetMpCost(player, request, out var dispelCost))
                        return true;
                    AddDispel(target, effects);
                    AddWeaponCombo(effects, action);
                    ChangeMp(player, -dispelCost);
                    break;
                case ActionId.营救:
                    if (!TryGetPartyTarget(player, request, out target))
                        return true;
                    // 假队友的客户端战斗位由行为更新同步，营救按其所在会话是否入战结算。
                    if (!player.Native.InCombat.Get() || PluginHost.Instance.PlayerActions.EncounterEntities?.InCombat != true)
                    {
                        player.RejectActionResult(request, 572);
                        return true;
                    }
                    effects.Add(new ActionEffect
                    {
                        Type = 0x20,
                        Value = 营救AttractId
                    });
                    break;
                case ActionId.挑衅:
                    UseEnmityAction(player, request, is挑衅: true);
                    return true;
                case ActionId.退避:
                    UseEnmityAction(player, request, is挑衅: false);
                    return true;
                default:
                    return false;
            }

            ResolvePlayerAction(player, request, target, effects, action, hits);
            if (action == ActionId.营救)
                PullToPlayer(player, target);
            return true;
        }

        private static (Character Target, List<ActionEffect> Effects)[] GetEnemyAreaHits(
            Character player, ActionRequest request, Vector2 origin)
            => CreateHits(GetAreaEnemies(player, request, origin)
                .OrderBy(enemy => Vector2.DistanceSquared(enemy.Pos, origin)));

        private static SimActor FindEncounterActor(Character target)
            => PluginHost.Instance.PlayerActions.EncounterEntities?.FindActor(target);

        internal static void AddControlStatus(Character player, Character target, List<ActionEffect> effects,
            StatusId status, float duration, byte param = 0)
        {
            var actor = FindEncounterActor(target);
            if (actor?.BossBehaviorController != null)
            {
                // 首领的控制免疫沿用国服下踢结算中的状态抵抗效果。
                effects.Add(new ActionEffect
                {
                    Type = 0x37,
                    Value = (ushort)status
                });
                return;
            }

            AddTargetStatus(player, target, effects, status, duration, param: param);
            if (status == StatusId.睡眠 || status == StatusId.眩晕)
                actor?.StopActiveCast();

            if (status == StatusId.睡眠 || status == StatusId.止步)
                ObserveStatus(target, status, player, onAction: (member, result) =>
                {
                    if (result.DamagedTargets.Any(damaged => damaged.Identity == member.Identity))
                        RemoveStatus(member, status, player);
                });
        }

        private static void PullToPlayer(Character player, Character target)
        {
            var actor = FindEncounterActor(target);
            if (actor == null)
                return;

            // 国服三个样本的远端移动包将起步夹在结算后的 0.493 至 0.527 秒之间。
            actor.Manager.Scheduler.ScheduleAfter(0.5, () =>
            {
                if (!actor.IsActive || actor.IsKnockbackImmune)
                    return;

                var row = GameDataService.Instance.GetSheet<Lumina.Excel.Sheets.Attract>().GetRow(营救AttractId);
                var delta = player.Pos - target.Pos;
                var distance = delta.Length() - row.MinRemainingDistance;
                if (row.UseDistanceBetweenHitboxes)
                    distance -= player.HitboxRadius + target.HitboxRadius;
                distance = Math.Min(distance, row.MaxDistance);
                if (distance > 0)
                    actor.ApplyKnockback((float)Math.Atan2(delta.X, delta.Y), null, distance, distance / row.Speed);
            }, "营救移动");
        }

        private static void UseEnmityAction(Character player, ActionRequest request, bool is挑衅)
        {
            if (PluginHost.Instance.PlayerActions.EncounterEntities?.TryUseEnmityAction(player, request, is挑衅) != true)
                player.RejectActionResult(request, 582);
        }
    }
}
