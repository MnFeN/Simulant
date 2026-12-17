using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game;
using System;
using System.Collections.Generic;
using System.Linq;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using static Simulant.Simulation.Runtime.PlayerActions.PlayerActionRules;
using static Simulant.Utils.Maths;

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

        // 营救的吸引效果类型为 0x20，Value 为 Attract 表行号。
        private const ushort 营救AttractId = 72;

        private static readonly IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.雪仇, StatusId.雪仇)] = true,
                [(ActionId.真北, StatusId.真北)] = 0,
                [(ActionId.速行, StatusId.速行)] = true,
                [(ActionId.沉稳咏唱, StatusId.沉稳咏唱)] = 0,
                [(ActionId.即刻咏唱, StatusId.即刻咏唱)] = 0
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

            var packets = new ActionEffectPackets(player, request);
            var main = packets.Add(0);
            main.ActionId = (uint)action;
            var result = BuildAction(main, action);
            if (result == true)
            {
                Entities.ResolveActionEffects(packets, JobActionsBase.For(player.Job));
                if (action == ActionId.营救)
                    PullToPlayer(player, main.AnimationTarget);
            }
            return result.HasValue;
        }

        /// <summary>填写职能技能的结算包。返回空值表示未处理，返回 false 表示已拒绝本次请求。</summary>
        private static bool? BuildAction(ActionEffects main, ActionId action)
        {
            var player = main.Caster;
            var request = main.Request;
            var target = player;
            switch (action)
            {
                case ActionId.冲刺:
                    // 状态参数 30 表示冲刺的加速百分比。
                    main.AddStatus(player, StatusId.冲刺, 10, param: 30);
                    break;
                case ActionId.亲疏自行:
                    main.AddStatus(player, StatusId.亲疏自行, 6, effectParam: 67, param: 100, atSource: true);
                    break;
                case ActionId.沉稳咏唱:
                    main.AddStatus(player, StatusId.沉稳咏唱, 6);
                    break;
                case ActionId.即刻咏唱:
                    main.AddStatus(player, StatusId.即刻咏唱, 10);
                    break;
                case ActionId.醒梦:
                    main.AddStatus(player, StatusId.醒梦, 21, effectParam: 38);
                    break;
                case ActionId.铁壁:
                    // 状态参数的低字节为减伤 -20。94 级特性将高字节的受治疗提高量设为 15。
                    main.AddStatus(player, StatusId.铁壁, 20, effectParam: player.Level >= 94 ? (ushort)0x0FEC : (ushort)0x00EC);
                    break;
                case ActionId.雪仇:
                    foreach (var enemy in GetAreaEnemyTargets(player, request))
                        main.AddStatus(enemy, StatusId.雪仇, player.Level >= 98 ? 15 : 10, effectParam: 0xF6);
                    break;
                case ActionId.下踢:
                case ActionId.扫腿:
                    if (!TryGetEnemyInRange(player, request, out target))
                        return false;
                    AddControlStatus(main, target, StatusId.眩晕, action == ActionId.下踢 ? 5 : 3);
                    break;
                case ActionId.插言:
                case ActionId.伤头:
                    if (!TryGetEnemyInRange(player, request, out target))
                        return false;
                    var interrupted = FindEncounterActor(target)?.StopActiveCast(interruptibleOnly: true) == true;
                    main.EffectsFor(target).Add(new ActionEffect { Type = interrupted ? (byte)0x4C : (byte)0x08 });
                    break;
                case ActionId.内丹:
                    main.AddHeal(player, player.Level >= 94 ? 10000u : 6250u);
                    break;
                case ActionId.浴血:
                    main.AddStatus(player, StatusId.浴血, 20, effectParam: 25);
                    break;
                case ActionId.真北:
                    main.AddStatus(player, StatusId.真北, 10);
                    break;
                case ActionId.牵制:
                case ActionId.昏乱:
                    if (!TryGetEnemyInRange(player, request, out target))
                        return false;
                    var physical = action == ActionId.牵制;
                    // 参数的低字节为物理减伤，高字节为魔法减伤。两者均按有符号数解释。
                    main.AddStatus(target, physical ? StatusId.牵制 : StatusId.昏乱,
                        player.Level >= 98 ? 15 : 10, effectParam: physical ? (ushort)0xFBF6 : (ushort)0xF6FB);
                    break;
                case ActionId.伤腿:
                case ActionId.伤足:
                    if (!TryGetEnemyInRange(player, request, out target))
                        return false;
                    if (action == ActionId.伤腿)
                        AddControlStatus(main, target, StatusId.加重, 10, param: 40);
                    else
                    {
                        AddControlStatus(main, target, StatusId.止步, 10);
                        player.ActorControl(ActorControlCategory.AutoAttack, 0);
                    }
                    break;
                case ActionId.速行:
                    // 战斗中使用时只发送施放者的空目标槽。
                    if (player.Native.InCombat.Get())
                    {
                        main.EffectsFor(player);
                        break;
                    }
                    var hasteHits = CreateHits(GetPartyInRange(player, request).Where(member => !member.Native.InCombat.Get()));
                    main.AddHits(hasteHits);
                    foreach (var hit in hasteHits)
                        main.AddStatus(hit.Target, StatusId.速行, 30, param: 20);
                    break;
                case ActionId.沉静:
                case ActionId.催眠:
                    if (!TryGetEnemyInRange(player, request, out target) || !TryGetMpCost(player, request, out var sleepCost))
                        return false;
                    if (action == ActionId.催眠)
                    {
                        foreach (var enemy in GetAreaEnemyTargets(player, request, target))
                            AddControlStatus(main, enemy, StatusId.睡眠, 30);
                    }
                    else
                        AddControlStatus(main, target, StatusId.睡眠, 30);
                    ChangeMp(player, -sleepCost);
                    player.ActorControl(ActorControlCategory.AutoAttack, 0);
                    break;
                case ActionId.康复:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true) ||
                        !TryGetMpCost(player, request, out var dispelCost))
                        return false;
                    var dispelEffects = main.EffectsFor(target);
                    if (!AddDispel(target, dispelEffects))
                        dispelEffects.Add(new ActionEffect { Type = 0x08 });
                    main.AddCombo(target);
                    ChangeMp(player, -dispelCost);
                    break;
                case ActionId.营救:
                    if (!TryGetPartyTarget(player, request, out target))
                        return false;
                    // 假队友的客户端战斗位由行为更新同步，营救按其所在会话是否入战结算。
                    if (!player.Native.InCombat.Get() || PluginHost.Instance.PlayerActions.EncounterEntities?.InCombat != true)
                    {
                        player.RejectActionResult(request, 572);
                        return false;
                    }
                    main.EffectsFor(target).Add(new ActionEffect
                    {
                        Type = 0x20,
                        Value = 营救AttractId
                    });
                    break;
                case ActionId.挑衅:
                    UseEnmityAction(player, request, is挑衅: true);
                    return false;
                case ActionId.退避:
                    UseEnmityAction(player, request, is挑衅: false);
                    return false;
                default:
                    return null;
            }

            main.AnimationTarget = target;
            return true;
        }

        private static SimActor FindEncounterActor(Character target)
            => PluginHost.Instance.PlayerActions.EncounterEntities?.FindActor(target);

        internal static void AddControlStatus(ActionEffects packet, Character target, StatusId status, float duration,
            byte param = 0)
        {
            if (FindEncounterActor(target)?.BossBehaviorController != null)
            {
                // 首领免疫控制，结算时记录对应状态的抵抗效果。
                packet.EffectsFor(target).Add(new ActionEffect
                {
                    Type = 0x37,
                    Value = (ushort)status
                });
                return;
            }

            packet.AddStatus(target, status, duration, param: param);
        }

        /// <summary>处理本机玩家施加的控制和职能状态。</summary>
        internal static void HandleStatusEvent(StatusEvent kind, Character player, Character holder, StatusId status,
            PlayerActionResult result)
        {
            switch (kind)
            {
                case StatusEvent.Applied:
                    // 睡眠和眩晕生效时打断非首领的读条。首领免疫时不会施加这两个状态。
                    if (status == StatusId.睡眠 || status == StatusId.眩晕)
                    {
                        var actor = FindEncounterActor(holder);
                        if (actor != null && actor.BossBehaviorController == null)
                            actor.StopActiveCast();
                    }
                    break;
                case StatusEvent.Tick:
                    if (status == StatusId.醒梦 && !HasAstralFire(holder))
                        ChangeMp(holder, 550);
                    else if (status == StatusId.速行 && holder.Native.InCombat.Get())
                        RemoveStatus(holder, StatusId.速行, player);
                    break;
                case StatusEvent.SourceAction:
                    // 施放者的伤害解除睡眠和止步。
                    if ((status == StatusId.睡眠 || status == StatusId.止步) &&
                        result.DamagedTargets.Any(damaged => damaged.Identity == holder.Identity))
                        RemoveStatus(holder, status, player);
                    break;
            }
        }

        private static void PullToPlayer(Character player, Character target)
        {
            var actor = FindEncounterActor(target);
            if (actor == null)
                return;

            // 营救结算后延迟启动目标的吸引位移。
            actor.Manager.Scheduler.ScheduleAfter(0.5, ApplyPull, "营救移动");

            void ApplyPull()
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
                    actor.ApplyKnockback((float)delta.Heading(), null, distance, distance / row.Speed);
            }
        }

        private static void UseEnmityAction(Character player, ActionRequest request, bool is挑衅)
        {
            if (PluginHost.Instance.PlayerActions.EncounterEntities?.TryUseEnmityAction(player, request, is挑衅) != true)
                player.RejectActionResult(request, 582);
        }
    }
}
