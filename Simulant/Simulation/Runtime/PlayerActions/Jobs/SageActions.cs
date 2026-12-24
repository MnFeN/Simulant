using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game.FFCS.Client.Game.Gauge;
using Simulant.Simulation.Geometry;
using System;
using System.Collections.Generic;
using System.Linq;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using static Simulant.Simulation.Runtime.PlayerActions.PlayerActionRules;

namespace Simulant.Simulation.Runtime.PlayerActions.Jobs
{
    [DevState(Job.SGE, DevState.Unchecked)]
    internal sealed class SageActions : JobActionsBase<SageActions, SageGauge, SageActions.ActionId, SageActions.StatusId>
    {
        internal enum ActionId : uint
        {
            注药 = 24283,
            诊断 = 24284,
            心关 = 24285,
            预后 = 24286,
            复苏 = 24287,
            自生 = 24288,
            发炎 = 24289,
            均衡 = 24290,
            均衡诊断 = 24291,
            均衡预后 = 24292,
            均衡注药 = 24293,
            拯救 = 24294,
            神翼 = 24295,
            灵橡清汁 = 24296,
            失衡 = 24297,
            坚角清汁 = 24298,
            寄生清汁 = 24299,
            活化 = 24300,
            消化 = 24301,
            自生II = 24302,
            白牛清汁 = 24303,
            箭毒 = 24304,
            输血 = 24305,
            注药II = 24306,
            发炎II = 24307,
            均衡注药II = 24308,
            根素 = 24309,
            整体论 = 24310,
            泛输血 = 24311,
            注药III = 24312,
            发炎III = 24313,
            均衡注药III = 24314,
            失衡II = 24315,
            箭毒II = 24316,
            混合 = 24317,
            魂灵风息 = 24318,
            魂灵风息_治疗 = 27524,
            均衡失衡 = 37032,
            心神风息 = 37033,
            均衡预后II = 37034,
            智慧之爱 = 37035
        }

        internal enum StatusId : ushort
        {
            [KeepOnSimStart]
            心关 = 2604,
            [KeepOnSimStart]
            关心 = 2605,
            均衡 = 2606,
            均衡诊断 = 2607,
            齐衡诊断 = 2608,
            均衡预后 = 2609,
            拯救 = 2610,
            活化 = 2611,
            输血 = 2612,
            泛输血 = 2613,
            均衡注药 = 2614,
            均衡注药II = 2615,
            均衡注药III = 2616,
            自生 = 2617,
            坚角清汁 = 2618,
            白牛清汁 = 2619,
            自生II = 2620,
            催进 = 2621,
            混合 = 2622,
            血印 = 2642,
            泛血印 = 2643,
            坚角清汁_回复 = 2938,
            整体论 = 3003,
            整体盾 = 3365,
            智慧之爱 = 3898,
            幸福 = 3899,
            均衡失衡 = 3897
        }

        private const byte WeaponAttackType = 3;
        private const short AddersgallInterval = 20000;

        protected override IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays { get; } =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.自生, StatusId.自生)] = true,
                [(ActionId.均衡诊断, StatusId.均衡诊断)] = 0,
                [(ActionId.均衡诊断, StatusId.齐衡诊断)] = 0,
                [(ActionId.均衡预后, StatusId.均衡预后)] = 0,
                [(ActionId.坚角清汁, StatusId.坚角清汁)] = true,
                [(ActionId.坚角清汁, StatusId.坚角清汁_回复)] = true,
                [(ActionId.活化, StatusId.活化)] = 0,
                [(ActionId.自生II, StatusId.自生II)] = true,
                [(ActionId.自生II, StatusId.催进)] = true,
                [(ActionId.输血, StatusId.血印)] = 0,
                [(ActionId.整体论, StatusId.整体论)] = 0,
                [(ActionId.整体论, StatusId.整体盾)] = 0,
                [(ActionId.泛输血, StatusId.泛输血)] = true,
                [(ActionId.泛输血, StatusId.泛血印)] = 0,
                [(ActionId.均衡失衡, StatusId.均衡失衡)] = true,
                [(ActionId.均衡预后II, StatusId.均衡预后)] = 0,
                [(ActionId.智慧之爱, StatusId.幸福)] = true,
            };

        protected override IReadOnlyDictionary<ActionId, float> SpecialAnimationLocks { get; } =
            new Dictionary<ActionId, float>
            {
                [ActionId.神翼] = 0.7f,
                // 魂灵风息的附带治疗结算有多种动画锁值。
            };

        private SageActions()
        {
        }

        internal override void OnSimStart()
        {
            var gauge = GetGauge();
            gauge.Eukrasia.Set(0);
            gauge.Addersgall.Set(3);
            gauge.Addersting.Set(3);
            gauge.AddersgallTimer.Set(0);
        }

        internal override void OnSimEnd(bool canWritePlayerState)
        {
            if (canWritePlayerState)
                GetGauge().Eukrasia.Set(0);
        }

        internal override void OnUpdate(Character player)
        {
            var gauge = GetGauge();
            // 蛇胆进度由客户端推进。满 20 秒时结算一层并从零开始下一层。
            if (gauge.AddersgallTimer.Get() >= AddersgallInterval && gauge.Addersgall.Get() < 3)
            {
                gauge.AddersgallTimer.Set(0);
                GainGauge(gauge.Addersgall, 1, 3);
            }
        }

        internal override bool TryHandleAction(Character player, ActionRequest request)
        {
            var action = (ActionId)request.ActionId;
            if (!Enum.IsDefined(typeof(ActionId), action))
                return false;

            var target = player;
            var effects = new List<ActionEffect>();
            (Character Target, List<ActionEffect> Effects)[] hits = null;
            var isSpell = GetAction(request).ActionCategory.RowId == 2;
            var mpCost = 0;
            if (isSpell && !TryGetMpCost(player, request, out mpCost))
                return true;

            var healKardia = false;
            var has魂灵风息治疗 = false;
            switch (action)
            {
                case ActionId.注药:
                case ActionId.注药II:
                case ActionId.注药III:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    AddWeaponCombo(effects, action);
                    healKardia = true;
                    break;
                case ActionId.均衡注药:
                case ActionId.均衡注药II:
                case ActionId.均衡注药III:
                    if (!TryGetEnemy(player, request, out target) || !SpendEukrasia(player, request))
                        return true;
                    var dot = action == ActionId.均衡注药III ? StatusId.均衡注药III :
                        action == ActionId.均衡注药II ? StatusId.均衡注药II : StatusId.均衡注药;
                    AddEukrasianDoT(player, target, effects, dot);
                    AddWeaponCombo(effects, action);
                    healKardia = true;
                    break;
                case ActionId.发炎:
                case ActionId.发炎II:
                case ActionId.发炎III:
                case ActionId.箭毒:
                case ActionId.箭毒II:
                case ActionId.心神风息:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    if ((action == ActionId.箭毒 || action == ActionId.箭毒II) &&
                        !TrySpendGauge(player, request, GetGauge().Addersting, 1))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType,
                        decayPercent: action == ActionId.发炎 ? (byte)30 : (byte)50, selectedTarget: target);
                    healKardia = action != ActionId.心神风息 && hits.Length != 0;
                    break;
                case ActionId.失衡:
                case ActionId.失衡II:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    healKardia = hits.Length != 0;
                    break;
                case ActionId.均衡失衡:
                    if (!SpendEukrasia(player, request))
                        return true;
                    hits = CreateHits(GetAreaEnemyTargets(player, request));
                    foreach (var hit in hits)
                        AddEukrasianDoT(player, hit.Target, hit.Effects, StatusId.均衡失衡);
                    healKardia = hits.Length != 0;
                    break;
                case ActionId.魂灵风息:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 40, selectedTarget: target);
                    healKardia = hits.Length != 0;
                    has魂灵风息治疗 = true;
                    break;
                case ActionId.诊断:
                case ActionId.均衡诊断:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true) ||
                        action == ActionId.均衡诊断 && !SpendEukrasia(player, request))
                        return true;
                    var diagnosis = HealingAmount(player, action == ActionId.诊断 ? 11250u : 7500u);
                    AddHealing(effects, diagnosis);
                    if (action == ActionId.均衡诊断)
                        AddEukrasianShield(player, target, effects, StatusId.均衡诊断, diagnosis * 18 / 10);
                    ConsumeZoe(player);
                    AddWeaponCombo(effects, action);
                    break;
                case ActionId.预后:
                case ActionId.均衡预后:
                case ActionId.均衡预后II:
                    if (action != ActionId.预后 && !SpendEukrasia(player, request))
                        return true;
                    var prognosis = HealingAmount(player, action == ActionId.预后 ? 7500u : 2500u);
                    hits = CreateHits(GetPartyInRange(player, request));
                    foreach (var hit in hits)
                    {
                        AddHealing(hit.Effects, prognosis);
                        if (action != ActionId.预后)
                            AddEukrasianShield(player, hit.Target, hit.Effects, StatusId.均衡预后,
                                prognosis * (action == ActionId.均衡预后II ? 36u : 32u) / 10);
                        AddWeaponCombo(hit.Effects, action);
                    }
                    ConsumeZoe(player);
                    break;
                case ActionId.复苏:
                    if (!TryGetPartyTarget(player, request, out target, dead: true))
                        return true;
                    OfferRaise(player, target, effects, action);
                    break;
                case ActionId.均衡:
                    GetGauge().Eukrasia.Set(1);
                    ApplyStatus(player, StatusId.均衡, 0);
                    AddGaugeEffect(effects, 262, 0);
                    break;
                case ActionId.心关:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return true;
                    var previous = KardiaTarget(player);
                    if (previous != null)
                        RemoveStatus(previous, StatusId.关心, player);
                    AddTargetStatus(player, target, effects, StatusId.关心, 0, effectParam: 170);
                    AddSourceStatus(player, effects, StatusId.心关, 0, effectParam: 0xA900);
                    break;
                case ActionId.自生:
                case ActionId.自生II:
                    hits = CreateHits(GetPartyInRange(player, request));
                    foreach (var hit in hits)
                    {
                        if (action == ActionId.自生II)
                            AddTargetStatus(player, hit.Target, hit.Effects, StatusId.催进, 10, effectParam: 10);
                        AddHoTDoT(player, hit.Target, hit.Effects, action == ActionId.自生II ? StatusId.自生II : StatusId.自生,
                            15, action == ActionId.自生II ? (ushort)3250 : (ushort)2500, isHealing: true);
                    }
                    break;
                case ActionId.拯救:
                    AddSourceStatus(player, effects, StatusId.拯救, 15, param: 4, effectParam: 70);
                    break;
                case ActionId.活化:
                    AddSourceStatus(player, effects, StatusId.活化, 30, effectParam: 50);
                    break;
                case ActionId.灵橡清汁:
                case ActionId.白牛清汁:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true) || !SpendAddersgall(player, request))
                        return true;
                    AddHealing(effects, action == ActionId.白牛清汁 ? 17500u : 15000u);
                    if (action == ActionId.白牛清汁)
                        AddTargetStatus(player, target, effects, StatusId.白牛清汁, 15, effectParam: 0xF6);
                    AddMpRecovery(effects, 700);
                    break;
                case ActionId.坚角清汁:
                case ActionId.寄生清汁:
                    if (!SpendAddersgall(player, request))
                        return true;
                    hits = CreateHits(GetPartyInRange(player, request));
                    foreach (var hit in hits)
                    {
                        if (action == ActionId.坚角清汁)
                        {
                            AddTargetStatus(player, hit.Target, hit.Effects, StatusId.坚角清汁, 15, effectParam: 0xF6);
                            if (player.Level >= 78)
                                AddHoTDoT(player, hit.Target, hit.Effects, StatusId.坚角清汁_回复, 15, 2500, isHealing: true);
                        }
                        else
                            AddHealing(hit.Effects, 10000);
                        if (hit.Target.Identity == player.Identity)
                            AddMpRecovery(hit.Effects, 700);
                    }
                    break;
                case ActionId.根素:
                    GainGauge(GetGauge().Addersgall, 1, 3);
                    AddGaugeEffect(effects, 258, 1);
                    break;
                case ActionId.消化:
                    hits = CreateHits(GetPartyInRange(player, request).Where(member =>
                        TryGetStatus(member, StatusId.均衡诊断, out _, player) || TryGetStatus(member, StatusId.均衡预后, out _, player)));
                    foreach (var hit in hits)
                    {
                        var single = TryGetStatus(hit.Target, StatusId.均衡诊断, out _, player);
                        RemoveStatus(hit.Target, single ? StatusId.均衡诊断 : StatusId.均衡预后, player);
                        AddHealing(hit.Effects, single ? 11250u : 8750u);
                    }
                    break;
                case ActionId.输血:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return true;
                    AddLayeredShield(player, target, effects, StatusId.输血, StatusId.血印, 7500, 3750);
                    AddWeaponCombo(effects, action);
                    break;
                case ActionId.泛输血:
                    hits = CreateHits(GetPartyInRange(player, request));
                    foreach (var hit in hits)
                        AddLayeredShield(player, hit.Target, hit.Effects, StatusId.泛输血, StatusId.泛血印, 5000, 2500);
                    break;
                case ActionId.整体论:
                    hits = CreateHits(GetPartyInRange(player, request));
                    foreach (var hit in hits)
                    {
                        AddHealing(hit.Effects, 7500);
                        AddTargetStatus(player, hit.Target, hit.Effects, StatusId.整体论, 20, effectParam: 0xF6);
                        AddTargetStatus(player, hit.Target, hit.Effects, StatusId.整体盾, 30, effectParam: 7500, breaksOnDamage: true);
                    }
                    break;
                case ActionId.混合:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return true;
                    AddTargetStatus(player, target, effects, StatusId.混合, 10, effectParam: 20);
                    break;
                case ActionId.智慧之爱:
                    hits = CreateHits(GetPartyInRange(player, request));
                    foreach (var hit in hits)
                    {
                        AddTargetStatus(player, hit.Target, hit.Effects, StatusId.幸福, 20, effectParam: 150);
                        ObserveStatus(hit.Target, StatusId.幸福, player, onAction: (member, result) =>
                        {
                            if (result.IsSpell && result.ActionId != (uint)ActionId.均衡 &&
                                (result.Targets.Count != 0 || result.DamagedTargets.Count != 0))
                                ApplyPeriodicEffect(player, member, StatusId.幸福, 3750, isHealing: true);
                        });
                        if (hit.Target.Identity == player.Identity)
                            AddSourceStatus(player, hit.Effects, StatusId.智慧之爱, 20, effectParam: 20);
                    }
                    break;
                case ActionId.神翼:
                    target = FindTarget(request);
                    if (target == null || target.HP == 0)
                    {
                        player.RejectActionResult(request, 582);
                        return true;
                    }
                    break;
                default:
                    return false;
            }

            ChangeMp(player, -mpCost);
            var resolvedAt = ResolvePlayerAction(player, request, target, effects, hits);
            if (has魂灵风息治疗)
            {
                var amount = HealingAmount(player, 15000);
                ConsumeZoe(player);
                // 国服 7.58 的 189 次配对中，治疗包在主包后 584 ms 发出。
                Entities.Scheduler.Schedule(resolvedAt + 0.584, () => Resolve魂灵风息治疗(player, amount), "结算魂灵风息治疗");
            }
            if (healKardia)
                HealKardia(player);
            return true;
        }

        private static void Resolve魂灵风息治疗(Character player, uint amount)
        {
            if (!player.IsAlive || player.HP == 0)
                return;

            var area = ActionArea.FromAction(ActionId.魂灵风息_治疗);
            var center = player.Pos;
            var party = CreateHits(GetPartyInRange(player, area, center));
            foreach (var hit in party)
                AddHealing(hit.Effects, amount);
            Entities.ResolveActionResults(player, null, player, ActionId.魂灵风息_治疗, party);
        }

        private bool SpendEukrasia(Character player, ActionRequest request)
        {
            var eukrasia = GetGauge().Eukrasia;
            if (eukrasia.Get() == 0)
            {
                player.RejectActionResult(request, 572);
                return false;
            }

            eukrasia.Set(0);
            RemoveStatus(player, StatusId.均衡);
            return true;
        }

        private bool SpendAddersgall(Character player, ActionRequest request)
            => TrySpendGauge(player, request, GetGauge().Addersgall, 1);

        private static void AddEukrasianDoT(Character player, Character target, List<ActionEffect> effects, StatusId status)
        {
            var other = status == StatusId.均衡失衡 ? StatusId.均衡注药III : StatusId.均衡失衡;
            if (TryGetStatus(target, other, out _, player))
                RemoveStatus(target, other, player);
            AddHoTDoT(player, target, effects, status, 30, 10000);
        }

        private void AddEukrasianShield(Character player, Character target, List<ActionEffect> effects, StatusId status, uint amount)
        {
            var other = status == StatusId.均衡诊断 ? StatusId.均衡预后 : StatusId.均衡诊断;
            if (TryGetStatus(target, other, out _, player))
                RemoveStatus(target, other, player);
            AddTargetStatus(player, target, effects, status, 30, effectParam: (ushort)Math.Min(ushort.MaxValue, amount),
                breaksOnDamage: true);
            if (player.Level >= 66 && (status == StatusId.均衡诊断 || target.Identity == player.Identity))
                ObserveStatus(target, status, player, onBreak: _ => GainGauge(GetGauge().Addersting, 1, 3));
        }

        private static void AddLayeredShield(Character player, Character target, List<ActionEffect> effects,
            StatusId shield, StatusId stacks, ushort amount, uint healingPerStack)
        {
            byte left = 5;
            AddTargetStatus(player, target, effects, shield, 15, effectParam: amount, breaksOnDamage: true);
            AddTargetStatus(player, target, effects, stacks, 15, effectParam: amount, param: left);
            ObserveStatus(target, stacks, player, onExpire: member =>
            {
                if (member.HP != 0)
                    RestoreHp(member, healingPerStack * left);
            });
            ObserveStatus(target, shield, player, onBreak: RenewShield);

            void RenewShield(Character member)
            {
                if (!TryGetStatus(member, stacks, out var status, player))
                    return;

                var seconds = status.RemainingTime;
                if (left == 0 || seconds <= 0)
                    return;

                left--;
                ApplyStatus(member, stacks, seconds, left, player);
                ApplyStatus(member, shield, seconds, source: player);
                ObserveStatus(member, shield, player, onBreak: RenewShield);
            }
        }

        private static uint HealingAmount(Character player, uint amount)
        {
            if (HasStatus(player, StatusId.活化))
                amount = amount * 15 / 10;
            if (HasStatus(player, StatusId.智慧之爱))
                amount = amount * 12 / 10;
            return amount;
        }

        private static void ConsumeZoe(Character player)
        {
            if (HasStatus(player, StatusId.活化))
                RemoveStatus(player, StatusId.活化);
        }

        private static Character KardiaTarget(Character player)
            => GetPartyCandidates(player).FirstOrDefault(member => TryGetStatus(member, StatusId.关心, out _, player));

        private static void HealKardia(Character player)
        {
            // 自动治疗按心关状态结算。读条技能进入滑步窗口时先确认主技能。
            if (player.Native.CastInfo.IsCasting)
            {
                Entities.Scheduler.ScheduleAfter(0.05, () => HealKardia(player), "读条后结算心关治疗");
                return;
            }

            var target = KardiaTarget(player);
            if (target == null)
                return;

            var soteria = HasStatus(player, StatusId.拯救);
            ApplyPeriodicEffect(player, target, StatusId.心关, (ushort)(soteria ? 7225 : 4250), isHealing: true);
            if (soteria)
                ConsumeStatusStack(player, StatusId.拯救);
        }
    }
}
