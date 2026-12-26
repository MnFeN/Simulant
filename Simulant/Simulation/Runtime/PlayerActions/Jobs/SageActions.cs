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

        /// <summary>各目标血印的剩余层数，到期治疗时状态已移除，因此另行记录。</summary>
        private readonly Dictionary<(EntityIdentity Holder, StatusId Stacks), byte> _layeredShieldStacks =
            new Dictionary<(EntityIdentity Holder, StatusId Stacks), byte>();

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
            _layeredShieldStacks.Clear();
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

        protected override bool? BuildAction(ActionEffects main, ActionEffectPackets packets)
        {
            var action = (ActionId)main.ActionId;
            if (!Enum.IsDefined(typeof(ActionId), action))
                return null;

            var player = main.Caster;
            var request = main.Request;
            var target = player;
            (Character Target, List<ActionEffect> Effects)[] hits;
            var isSpell = GetAction(request).ActionCategory.RowId == 2;
            var mpCost = 0;
            if (isSpell && !TryGetMpCost(player, request, out mpCost))
                return false;

            var enhancedHealing = player.Level >= 85;
            var healKardia = false;
            var has魂灵风息治疗 = false;
            switch (action)
            {
                case ActionId.注药:
                case ActionId.注药II:
                case ActionId.注药III:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    main.AddCombo(target);
                    healKardia = true;
                    break;
                case ActionId.均衡注药:
                case ActionId.均衡注药II:
                case ActionId.均衡注药III:
                    if (!TryGetEnemy(player, request, out target) || !SpendEukrasia(player, request))
                        return false;
                    var dot = action == ActionId.均衡注药III ? StatusId.均衡注药III :
                        action == ActionId.均衡注药II ? StatusId.均衡注药II : StatusId.均衡注药;
                    AddEukrasianDoT(main, target, dot);
                    main.AddCombo(target);
                    healKardia = true;
                    break;
                case ActionId.发炎:
                case ActionId.发炎II:
                case ActionId.发炎III:
                case ActionId.箭毒:
                case ActionId.箭毒II:
                case ActionId.心神风息:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    if ((action == ActionId.箭毒 || action == ActionId.箭毒II) &&
                        !TrySpendGauge(player, request, GetGauge().Addersting, 1))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType,
                        decayPercent: action == ActionId.发炎 ? (byte)30 : (byte)50, selectedTarget: target);
                    main.AddHits(hits);
                    healKardia = action != ActionId.心神风息 && hits.Length != 0;
                    break;
                case ActionId.失衡:
                case ActionId.失衡II:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    main.AddHits(hits);
                    healKardia = hits.Length != 0;
                    break;
                case ActionId.均衡失衡:
                    if (!SpendEukrasia(player, request))
                        return false;
                    hits = CreateHits(GetAreaEnemyTargets(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                        AddEukrasianDoT(main, hit.Target, StatusId.均衡失衡);
                    healKardia = hits.Length != 0;
                    break;
                case ActionId.魂灵风息:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 40, selectedTarget: target);
                    main.AddHits(hits);
                    healKardia = hits.Length != 0;
                    has魂灵风息治疗 = true;
                    break;
                case ActionId.诊断:
                case ActionId.均衡诊断:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true) ||
                        action == ActionId.均衡诊断 && !SpendEukrasia(player, request))
                        return false;
                    var diagnosis = HealingAmount(player, action == ActionId.诊断 ? (enhancedHealing ? 11250u : 10000u) : 7500u);
                    main.AddHeal(target, diagnosis);
                    if (action == ActionId.均衡诊断)
                        AddEukrasianShield(main, target, StatusId.均衡诊断, diagnosis * (enhancedHealing ? 180u : 125u) / 100);
                    ConsumeZoe(player);
                    main.AddCombo(target);
                    break;
                case ActionId.预后:
                case ActionId.均衡预后:
                case ActionId.均衡预后II:
                    if (action != ActionId.预后 && !SpendEukrasia(player, request))
                        return false;
                    var prognosis = HealingAmount(player, action == ActionId.预后 ? 7500u : 2500u);
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                    {
                        main.AddHeal(hit.Target, prognosis);
                        if (action != ActionId.预后)
                            AddEukrasianShield(main, hit.Target, StatusId.均衡预后,
                                prognosis * (action == ActionId.均衡预后II ? 36u : enhancedHealing ? 32u : 23u) / 10);
                        main.AddCombo(hit.Target);
                    }
                    ConsumeZoe(player);
                    break;
                case ActionId.复苏:
                    if (!TryGetPartyTarget(player, request, out target, dead: true))
                        return false;
                    OfferRaise(player, target, main.EffectsFor(target), action);
                    break;
                case ActionId.均衡:
                    GetGauge().Eukrasia.Set(1);
                    ApplyStatus(player, StatusId.均衡, 0);
                    main.AddGauge(player, 262, 0);
                    break;
                case ActionId.心关:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return false;
                    var previous = KardiaTarget(player);
                    if (previous != null)
                        RemoveStatus(previous, StatusId.关心, player);
                    main.AddStatus(target, StatusId.关心, 0, effectParam: 170);
                    main.AddStatus(target, StatusId.心关, 0, effectParam: 0xA900, atSource: true);
                    break;
                case ActionId.自生:
                case ActionId.自生II:
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                    {
                        if (action == ActionId.自生II)
                            main.AddStatus(hit.Target, StatusId.催进, player.Level >= 98 ? 15 : 10, effectParam: 10);
                        main.AddHoTDoT(hit.Target, action == ActionId.自生II ? StatusId.自生II : StatusId.自生,
                            15, action == ActionId.自生II ? (ushort)3250 : (ushort)2500, isHealing: true);
                    }
                    break;
                case ActionId.拯救:
                    main.AddStatus(player, StatusId.拯救, 15, effectParam: 70, param: 4, atSource: true);
                    break;
                case ActionId.活化:
                    main.AddStatus(player, StatusId.活化, 30, effectParam: 50, atSource: true);
                    break;
                case ActionId.灵橡清汁:
                case ActionId.白牛清汁:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true) || !SpendAddersgall(player, request))
                        return false;
                    main.AddHeal(target, action == ActionId.白牛清汁 ? 17500u : 15000u);
                    if (action == ActionId.白牛清汁)
                        main.AddStatus(target, StatusId.白牛清汁, 15, effectParam: 0xF6);
                    main.AddMpRecovery(target, 700);
                    break;
                case ActionId.坚角清汁:
                case ActionId.寄生清汁:
                    if (!SpendAddersgall(player, request))
                        return false;
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                    {
                        if (action == ActionId.坚角清汁)
                        {
                            main.AddStatus(hit.Target, StatusId.坚角清汁, 15, effectParam: 0xF6);
                            if (player.Level >= 78)
                                main.AddHoTDoT(hit.Target, StatusId.坚角清汁_回复, 15, 2500, isHealing: true);
                        }
                        else
                            main.AddHeal(hit.Target, 10000);
                        if (hit.Target.Identity == player.Identity)
                            main.AddMpRecovery(hit.Target, 700);
                    }
                    break;
                case ActionId.根素:
                    GainGauge(GetGauge().Addersgall, 1, 3);
                    main.AddGauge(player, 258, 1);
                    break;
                case ActionId.消化:
                    hits = CreateHits(GetPartyInRange(player, request).Where(member =>
                        TryGetStatus(member, StatusId.均衡诊断, out _, player) || TryGetStatus(member, StatusId.均衡预后, out _, player)));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                    {
                        var single = TryGetStatus(hit.Target, StatusId.均衡诊断, out _, player);
                        RemoveStatus(hit.Target, single ? StatusId.均衡诊断 : StatusId.均衡预后, player);
                        main.AddHeal(hit.Target, single ? 11250u : 8750u);
                    }
                    break;
                case ActionId.输血:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return false;
                    AddLayeredShield(main, target, StatusId.输血, StatusId.血印, 7500);
                    main.AddCombo(target);
                    break;
                case ActionId.泛输血:
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                        AddLayeredShield(main, hit.Target, StatusId.泛输血, StatusId.泛血印, 5000);
                    break;
                case ActionId.整体论:
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                    {
                        main.AddHeal(hit.Target, 7500);
                        main.AddStatus(hit.Target, StatusId.整体论, 20, effectParam: 0xF6);
                        main.AddStatus(hit.Target, StatusId.整体盾, 30, effectParam: 7500, breaksOnDamage: true);
                    }
                    break;
                case ActionId.混合:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return false;
                    main.AddStatus(target, StatusId.混合, 10, effectParam: 20);
                    break;
                case ActionId.智慧之爱:
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                    {
                        main.AddStatus(hit.Target, StatusId.幸福, 20, effectParam: 150);
                        if (hit.Target.Identity == player.Identity)
                            main.AddStatus(hit.Target, StatusId.智慧之爱, 20, effectParam: 20, atSource: true);
                    }
                    break;
                case ActionId.神翼:
                    target = FindTarget(request);
                    if (target == null || target.Hp == 0)
                    {
                        player.RejectActionResult(request, 582);
                        return false;
                    }
                    main.EffectsFor(target);
                    break;
                default:
                    return null;
            }

            ChangeMp(player, -mpCost);
            main.AnimationTarget = target;
            main.AfterResolution = resolvedAt =>
            {
                if (has魂灵风息治疗)
                {
                    var amount = HealingAmount(player, 15000);
                    ConsumeZoe(player);
                    // 魂灵风息主效果结算后，再单独结算治疗。
                    Entities.Scheduler.Schedule(resolvedAt + 0.584, () => Resolve魂灵风息治疗(player, amount), "结算魂灵风息治疗");
                }
                if (healKardia)
                    HealKardia(player);
            };
            return true;
        }

        protected override void OnStatusApplied(Character player, Character holder, StatusId status)
        {
            if (status == StatusId.血印 || status == StatusId.泛血印)
                _layeredShieldStacks[(holder.Identity, status)] = 5;
        }

        protected override void OnStatusBroken(Character player, Character holder, StatusId status)
        {
            switch (status)
            {
                case StatusId.均衡诊断:
                case StatusId.均衡预后:
                    // 均衡预后只在施放者自身的护盾破碎时获得蛇刺。
                    if (player.Level >= 66 && (status == StatusId.均衡诊断 || holder.Identity == player.Identity))
                        GainGauge(GetGauge().Addersting, 1, 3);
                    break;
                case StatusId.输血:
                case StatusId.泛输血:
                    RenewLayeredShield(player, holder, status, status == StatusId.输血 ? StatusId.血印 : StatusId.泛血印);
                    break;
            }
        }

        protected override void OnStatusExpired(Character player, Character holder, StatusId status, uint value)
        {
            if (status != StatusId.血印 && status != StatusId.泛血印)
                return;

            // 血印到期时，按剩余层数结算治疗。
            var key = (holder.Identity, status);
            var left = _layeredShieldStacks[key];
            _layeredShieldStacks.Remove(key);
            if (holder.Hp != 0)
                RestoreHp(holder, (status == StatusId.血印 ? 3750u : 2500u) * left);
        }

        protected override void OnSourceAction(Character player, Character holder, StatusId status, PlayerActionResult result)
        {
            if (status == StatusId.幸福 && result.IsSpell && result.ActionId != (uint)ActionId.均衡 &&
                (result.Targets.Count != 0 || result.DamagedTargets.Count != 0))
                ApplyPeriodicEffect(player, holder, StatusId.幸福, 3750, isHealing: true);
        }


        private static void Resolve魂灵风息治疗(Character player, uint amount)
        {
            if (!player.IsAlive || player.Hp == 0)
                return;

            var area = ActionArea.FromAction((uint)ActionId.魂灵风息_治疗);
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

        private static void AddEukrasianDoT(ActionEffects packet, Character target, StatusId status)
        {
            var player = packet.Caster;
            var other = status == StatusId.均衡失衡 ? StatusId.均衡注药III : StatusId.均衡失衡;
            if (TryGetStatus(target, other, out _, player))
                RemoveStatus(target, other, player);
            packet.AddHoTDoT(target, status, 30, 10000);
        }

        private static void AddEukrasianShield(ActionEffects packet, Character target, StatusId status, uint amount)
        {
            var player = packet.Caster;
            var other = status == StatusId.均衡诊断 ? StatusId.均衡预后 : StatusId.均衡诊断;
            if (TryGetStatus(target, other, out _, player))
                RemoveStatus(target, other, player);
            packet.AddStatus(target, status, 30, effectParam: (ushort)Math.Min(ushort.MaxValue, amount), breaksOnDamage: true);
        }

        /// <summary>附加护盾和五层血印。护盾每次破碎消耗一层血印续盾，血印到期时按剩余层数治疗。</summary>
        private static void AddLayeredShield(ActionEffects packet, Character target, StatusId shield, StatusId stacks,
            ushort amount)
        {
            packet.AddStatus(target, shield, 15, effectParam: amount, breaksOnDamage: true);
            packet.AddStatus(target, stacks, 15, effectParam: amount, param: 5);
        }

        private void RenewLayeredShield(Character player, Character holder, StatusId shield, StatusId stacks)
        {
            if (!TryGetStatus(holder, stacks, out var status, player))
                return;

            var key = (holder.Identity, stacks);
            var left = _layeredShieldStacks[key];
            var seconds = status.RemainingTime;
            if (left == 0 || seconds <= 0)
                return;

            left--;
            _layeredShieldStacks[key] = left;
            ApplyStatus(holder, stacks, seconds, left, player);
            ApplyShield(holder, shield, seconds, player);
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
            var healing = player.Level >= 85 ? 4250 : 3250;
            ApplyPeriodicEffect(player, target, StatusId.心关, (ushort)(soteria ? healing * 17 / 10 : healing), isHealing: true);
            if (soteria)
                ConsumeStatusStack(player, StatusId.拯救);
        }
    }
}
