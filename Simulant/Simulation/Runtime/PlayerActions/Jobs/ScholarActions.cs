using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game.FFCS.Client.Game.Gauge;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using static Simulant.Simulation.Runtime.PlayerActions.PlayerActionRules;

namespace Simulant.Simulation.Runtime.PlayerActions.Jobs
{
    [DevState(Job.SCH, DevState.Unchecked)]
    internal sealed class ScholarActions : JobActionsBase<ScholarActions, ScholarGauge, ScholarActions.ActionId, ScholarActions.StatusId>
    {
        internal enum ActionId : uint
        {
            以太超流 = 166,
            能量吸收 = 167,
            复生 = 173,
            鼓舞激励之策 = 185,
            士气高扬之策 = 186,
            野战治疗阵 = 188,
            生命活性法 = 189,
            医术 = 190,
            仙光的拥抱 = 802,
            仙光的低语_宠物 = 803,
            异想的幻光_宠物 = 805,
            不屈不挠之策 = 3583,
            气炎法 = 3584,
            展开战术 = 3585,
            应急战术 = 3586,
            转化 = 3587,
            深谋远虑之策 = 7434,
            魔炎法 = 7435,
            连环计 = 7436,
            以太契约 = 7437,
            异想的融光 = 7438,
            融光解除 = 7869,
            仙光的低语 = 16537,
            异想的幻光 = 16538,
            破阵法 = 16539,
            蛊毒法 = 16540,
            死炎法 = 16541,
            秘策 = 16542,
            异想的祥光 = 16543,
            异想的祥光_宠物 = 16544,
            炽天召唤 = 16545,
            慰藉 = 16546,
            慰藉_宠物 = 16547,
            炽天的幕帘 = 16548,
            天使的低语 = 16550,
            炽天的幻光 = 16551,
            朝日召唤 = 17215,
            毒菌 = 17864,
            猛毒菌 = 17865,
            毁灭 = 17869,
            毁坏 = 17870,
            极炎法 = 25865,
            裂阵法 = 25866,
            生命回生法 = 25867,
            疾风怒涛之计 = 25868,
            埋伏之毒 = 37012,
            意气轩昂之策 = 37013,
            炽天附体 = 37014,
            显灵之章 = 37015,
            降临之章 = 37016,
            应急战术_炽天附体 = 37037
        }

        internal enum StatusId : ushort
        {
            毒菌 = 179,
            猛毒菌 = 189,
            鼓舞 = 297,
            野战治疗阵_减伤 = 299,
            仙光的低语 = 315,
            异想的幻光 = 317,
            转化 = 791,
            应急战术 = 792,
            深谋远虑之策 = 1220,
            连环计 = 1221,
            异想的融光_宠物 = 1222,
            异想的融光 = 1223,
            天使的低语 = 1874,
            炽天的幻光 = 1875,
            蛊毒法 = 1895,
            秘策 = 1896,
            炽天的幕帘 = 1917,
            激励 = 1918,
            野战治疗阵 = 1944,
            生命回生法 = 2710,
            怒涛之计 = 2711,
            疾风之计 = 2712,
            埋伏之毒预备 = 3882,
            埋伏之毒 = 3883,
            炽天附体 = 3884
        }

        private const byte WeaponAttackType = 3;
        private const byte FairyPet = 6;
        private const byte SeraphPet = 15;
        private const float SoilDuration = 15;
        private Character _契约Target;
        private SimActor _契约Pet;
        private SimScheduledAction _pending契约;
        private double _nextFairyHeal;

        protected override IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays { get; } =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.鼓舞激励之策, StatusId.鼓舞)] = 0,
                [(ActionId.鼓舞激励之策, StatusId.激励)] = 0,
                [(ActionId.士气高扬之策, StatusId.鼓舞)] = 0,
                [(ActionId.仙光的低语_宠物, StatusId.仙光的低语)] = true,
                [(ActionId.异想的幻光_宠物, StatusId.异想的幻光)] = true,
                [(ActionId.展开战术, StatusId.鼓舞)] = true,
                [(ActionId.应急战术, StatusId.应急战术)] = 0,
                [(ActionId.连环计, StatusId.埋伏之毒预备)] = 0,
                [(ActionId.秘策, StatusId.秘策)] = 0,
                [(ActionId.慰藉_宠物, StatusId.炽天的幕帘)] = 0,
                [(ActionId.炽天的幕帘, StatusId.炽天的幕帘)] = 0,
                [(ActionId.天使的低语, StatusId.天使的低语)] = true,
                [(ActionId.炽天的幻光, StatusId.炽天的幻光)] = true,
                [(ActionId.疾风怒涛之计, StatusId.怒涛之计)] = 0,
                [(ActionId.疾风怒涛之计, StatusId.疾风之计)] = 0,
                [(ActionId.埋伏之毒, StatusId.埋伏之毒)] = true,
                [(ActionId.意气轩昂之策, StatusId.鼓舞)] = 0,
                [(ActionId.炽天附体, StatusId.炽天附体)] = 0,
                [(ActionId.显灵之章, StatusId.鼓舞)] = 0,
                [(ActionId.显灵之章, StatusId.激励)] = 0,
                [(ActionId.降临之章, StatusId.鼓舞)] = 0,
                [(ActionId.应急战术_炽天附体, StatusId.应急战术)] = 0
            };

        protected override IReadOnlyDictionary<ActionId, float> SpecialAnimationLocks { get; } =
            new Dictionary<ActionId, float>();

        private ScholarActions()
        {
        }

        internal override void OnSimStart()
        {
            var gauge = GetGauge();
            gauge.Aetherflow.Set(0);
            gauge.FairyGauge.Set(0);
            _nextFairyHeal = 0;
            var player = PluginHost.Instance.EntityProvider.GetMyself();
            Entities.Scheduler.ScheduleAfter(0, () =>
            {
                if (FindPet(player).Actor == null)
                    SummonFairy(player);
            }, "初始化小仙女");
        }

        internal override void OnSimEnd(bool canWritePlayerState)
        {
            _契约Target = null;
            _pending契约?.Cancel();
            _pending契约 = null;
            _nextFairyHeal = 0;
            if (canWritePlayerState)
                GetGauge().SeraphTimer.Set(0);
        }

        internal override void OnPetDismissed()
        {
            var player = PluginHost.Instance.EntityProvider.GetMyself();
            End异想的融光(player);
        }

        internal override void OnUpdate(Character player)
        {
            var now = Entities.Scheduler.ElapsedSeconds;
            if (now < _nextFairyHeal || _契约Target != null)
                return;

            _nextFairyHeal = now + 3;
            var (pet, kind) = Entities.GetPlayerPet(player);
            if (pet == null)
                return;

            var member = GetPartyCandidates(player).Where(target => target.Hp < target.MaxHp &&
                Vector2.DistanceSquared(target.Pos, pet.Pos) <= 40 * 40)
                .OrderBy(target => target.Hp / (double)target.MaxHp).FirstOrDefault();
            if (member == null)
                return;

            var seraph = kind == SeraphPet;
            var action = seraph ? ActionId.炽天的幕帘 : ActionId.仙光的拥抱;
            var packet = ActionEffects.FromPet(pet, action, player);
            packet.AnimationTarget = member;
            ushort heal = player.Level >= 85 ? (ushort)4500 : (ushort)3750;
            packet.AddHeal(member, heal);
            if (seraph)
                packet.AddStatus(member, StatusId.炽天的幕帘, 30, effectParam: heal, breaksOnDamage: true);
            packet.AddCombo(member);
            Entities.ResolvePetAction(pet, packet, this);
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
            var enhancedHealing = player.Level >= 85;
            var recitation = HasStatus(player, StatusId.秘策);
            var free = recitation && (action == ActionId.鼓舞激励之策 || action == ActionId.士气高扬之策 ||
                action == ActionId.意气轩昂之策 || action == ActionId.显灵之章 || action == ActionId.降临之章 ||
                action == ActionId.不屈不挠之策 || action == ActionId.深谋远虑之策);
            var mpCost = 0;
            if (!free && GetAction(request).ActionCategory.RowId == 2 && !TryGetMpCost(player, request, out mpCost))
                return false;

            switch (action)
            {
                case ActionId.毁灭:
                case ActionId.毁坏:
                case ActionId.气炎法:
                case ActionId.魔炎法:
                case ActionId.死炎法:
                case ActionId.极炎法:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    main.AddCombo(target);
                    break;
                case ActionId.毒菌:
                case ActionId.猛毒菌:
                case ActionId.蛊毒法:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddHoTDoT(target, action == ActionId.蛊毒法 ? StatusId.蛊毒法 :
                        action == ActionId.猛毒菌 ? StatusId.猛毒菌 : StatusId.毒菌, action == ActionId.毒菌 ? 24 : 30, 10000);
                    main.AddCombo(target);
                    break;
                case ActionId.破阵法:
                case ActionId.裂阵法:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    main.AddHits(hits);
                    foreach (var hit in hits)
                        main.AddCombo(hit.Target);
                    break;
                case ActionId.连环计:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddStatus(target, StatusId.连环计, 20, effectParam: 0xF6);
                    if (player.Level >= 92)
                        main.AddStatus(target, StatusId.埋伏之毒预备, 30, atSource: true);
                    break;
                case ActionId.埋伏之毒:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.埋伏之毒预备))
                        return false;
                    var area = ActionArea.FromAction((uint)action);
                    var poisonOrigin = target.Pos;
                    hits = CreateHits(GetAreaEnemies(area, poisonOrigin), poisonOrigin);
                    main.AddHits(hits);
                    foreach (var hit in hits)
                        main.AddHoTDoT(hit.Target, StatusId.埋伏之毒, 15, 10000);
                    RemoveStatus(player, StatusId.埋伏之毒预备);
                    break;
                case ActionId.以太超流:
                    GetGauge().Aetherflow.Set(3);
                    main.AddMpRecovery(player, (ushort)(player.MaxMp / 5));
                    break;
                case ActionId.能量吸收:
                    if (!TryGetEnemy(player, request, out target) || !SpendFlow(player, request))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    main.AddHeal(target, 2500, atSource: true);
                    AddFairyGauge(main, target);
                    break;
                case ActionId.生命活性法:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true) || !SpendFlow(player, request))
                        return false;
                    main.AddHeal(target, 15000);
                    AddFairyGauge(main, target);
                    break;
                case ActionId.不屈不挠之策:
                    if (!SpendFlow(player, request, free))
                        return false;
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                    {
                        main.AddHeal(hit.Target, free ? 15000u : 10000u);
                        if (hit.Target.Identity == player.Identity)
                            AddFairyGauge(main, hit.Target);
                    }
                    break;
                case ActionId.深谋远虑之策:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true) || !SpendFlow(player, request, free))
                        return false;
                    // 治疗量随本次施放保存在状态上，生效时已是低血量则立即治疗。
                    var excog = free ? 30000u : 20000u;
                    main.AddStatus(target, StatusId.深谋远虑之策, 45, param: 50, value: excog, onApply: () =>
                    {
                        if (TryConsumeLowHpStatus(player, target, StatusId.深谋远虑之策))
                            ResolveHeal(player, target, ActionId.深谋远虑之策, excog);
                    });
                    AddFairyGauge(main, target);
                    break;
                case ActionId.野战治疗阵:
                    if (!SpendFlow(player, request))
                        return false;

                    AddFairyGauge(main, player);
                    // 状态生效时生成区域并触发首轮治疗。
                    main.AddStatus(player, StatusId.野战治疗阵, SoilDuration, atSource: true, onApply: () =>
                        PlaceGroundHoT(player, request, SoilDuration, 1770, 15,
                            StatusId.野战治疗阵, StatusId.野战治疗阵_减伤, (ushort)(player.Level >= 78 ? 2500 : 0)));
                    break;
                case ActionId.医术:
                case ActionId.鼓舞激励之策:
                case ActionId.显灵之章:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return false;
                    if (action == ActionId.医术)
                        main.AddHeal(target, HealingAmount(player, enhancedHealing ? 11250u : 10000u));
                    else
                    {
                        var amount = HealingAmount(player, action == ActionId.显灵之章 ? 9000u : 7500u, free);
                        var barrier = amount * (enhancedHealing ? 180u : 125u) / 100;
                        AddShieldSpell(main, target, amount, barrier, free);
                    }
                    main.AddCombo(target);
                    break;
                case ActionId.士气高扬之策:
                case ActionId.意气轩昂之策:
                case ActionId.降临之章:
                    var heal = HealingAmount(player, action == ActionId.降临之章 ? 6000u : 5000u, free);
                    var shield = heal * (action == ActionId.降临之章 ? 180u : enhancedHealing ? 160u : 115u) / 100;
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                    {
                        AddShieldSpell(main, hit.Target, heal, shield, criticalShield: false);
                        main.AddCombo(hit.Target);
                    }
                    break;
                case ActionId.展开战术:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return false;
                    if (!TryGetStatus(target, StatusId.鼓舞, out var galv, player))
                    {
                        player.RejectActionResult(request, 572);
                        return false;
                    }
                    var duration = galv.RemainingTime;
                    var center = target;
                    // 原盾目标占首槽，其余目标从下一槽开始附加鼓舞。
                    hits = CreateHits(GetPartyInRange(player, request, center.Pos, firstTarget: center));
                    hits[0].Effects.Add(new ActionEffect { Type = 0x09 });
                    main.AddHits(hits);
                    foreach (var hit in hits.Skip(1))
                        main.AddStatus(hit.Target, StatusId.鼓舞, duration, breaksOnDamage: true);
                    break;
                case ActionId.应急战术:
                case ActionId.应急战术_炽天附体:
                    main.AddStatus(player, StatusId.应急战术, 15);
                    break;
                case ActionId.秘策:
                    main.AddStatus(player, StatusId.秘策, 15);
                    break;
                case ActionId.复生:
                    if (!TryGetPartyTarget(player, request, out target, dead: true))
                        return false;
                    OfferRaise(player, target, main.EffectsFor(target), action);
                    break;
                case ActionId.朝日召唤:
                    if (HasStatus(player, StatusId.转化))
                    {
                        player.RejectActionResult(request, 572);
                        return false;
                    }
                    End异想的融光(player);
                    SummonFairy(player);
                    main.AddGauge(player, 157, 0);
                    main.AddCombo(player);
                    break;
                case ActionId.转化:
                    if (!RequirePet(player, request, out var fairy, FairyPet))
                        return false;
                    End异想的融光(player);
                    Entities.DismissPet(fairy);
                    GetGauge().Aetherflow.Set(3);
                    main.AddStatus(player, StatusId.转化, 30, effectParam: 20);
                    break;
                case ActionId.炽天召唤:
                    if (!RequirePet(player, request, out var currentFairy, FairyPet))
                        return false;
                    End异想的融光(player);
                    Entities.DismissPet(currentFairy);
                    GetGauge().SeraphTimer.Set(22000);
                    SpawnActionPet(player, 10487, 8227, SeraphPet, pet =>
                    {
                        Entities.RegisterPlayerPet(player, pet, SeraphPet);
                        Entities.Scheduler.ScheduleAfter(22, () =>
                        {
                            GetGauge().SeraphTimer.Set(0);
                            SummonFairy(player);
                        }, "炽天使退场");
                    });
                    main.AddGauge(player, 157, 0);
                    break;
                case ActionId.仙光的低语:
                case ActionId.异想的幻光:
                case ActionId.异想的祥光:
                case ActionId.慰藉:
                    if (_契约Target != null)
                    {
                        player.RejectActionResult(request, 572);
                        return false;
                    }
                    var required = action == ActionId.慰藉 ? SeraphPet : action == ActionId.异想的祥光 ? FairyPet : (byte)0;
                    if (!RequirePet(player, request, out var summon, required))
                        return false;
                    main.EffectsFor(player);
                    main.AfterResolution = resolvedAt => Queue仙女技能(player, summon, action, resolvedAt);
                    break;
                case ActionId.以太契约:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true) ||
                        !RequirePet(player, request, out var partner, FairyPet))
                        return false;
                    if (GetGauge().FairyGauge.Get() < 10)
                    {
                        player.RejectActionResult(request, 572);
                        return false;
                    }
                    main.EffectsFor(target);
                    main.AfterResolution = resolvedAt => Start以太契约(player, partner, target, resolvedAt);
                    break;
                case ActionId.融光解除:
                    End异想的融光(player);
                    main.EffectsFor(player);
                    break;
                case ActionId.炽天附体:
                    if (!RequirePet(player, request, out _))
                        return false;
                    main.AddStatus(player, StatusId.炽天附体, 20, atSource: true);
                    RestoreCharges(ActionId.应急战术);
                    break;
                case ActionId.生命回生法:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return false;
                    main.AddStatus(target, StatusId.生命回生法, 10, effectParam: 0x0A0A);
                    main.AddHeal(target, target.MaxHp / 10);
                    break;
                case ActionId.疾风怒涛之计:
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                    {
                        main.AddStatus(hit.Target, StatusId.怒涛之计, 20, effectParam: 0xF6);
                        main.AddStatus(hit.Target, StatusId.疾风之计, 10, param: 30);
                    }
                    break;
                default:
                    return null;
            }

            if (free)
                RemoveStatus(player, StatusId.秘策);
            if ((action == ActionId.鼓舞激励之策 || action == ActionId.士气高扬之策 || action == ActionId.意气轩昂之策 ||
                action == ActionId.显灵之章 || action == ActionId.降临之章) && HasStatus(player, StatusId.应急战术))
                RemoveStatus(player, StatusId.应急战术);
            ChangeMp(player, -mpCost);
            main.AnimationTarget = target;
            return true;
        }

        protected override void OnHolderDamaged(Character player, Character holder, StatusId status, uint value, uint lostHp)
        {
            if (status == StatusId.深谋远虑之策 && TryConsumeLowHpStatus(player, holder, status))
                ResolveHeal(player, holder, ActionId.深谋远虑之策, value);
        }

        protected override void OnStatusTick(Character player, Character holder, StatusId status)
        {
            switch (status)
            {
                case StatusId.炽天附体:
                    var seraphism = ActionArea.Circle(50);
                    foreach (var member in GetPartyCandidates(player).Where(member => seraphism.Contains(member.Pos, player.Pos, 0)))
                        ApplyPeriodicEffect(player, member, StatusId.炽天附体, 2500, isHealing: true);
                    break;
                case StatusId.异想的融光:
                    var gauge = GetGauge().FairyGauge;
                    if (!_契约Pet.IsActive || holder.Hp == 0 || gauge.Get() < 10)
                    {
                        End异想的融光(player);
                        return;
                    }

                    gauge.Set((byte)(gauge.Get() - 10));
                    if (Vector2.DistanceSquared(holder.Pos, _契约Pet.Pos) <= 30 * 30)
                        ApplyPeriodicEffect(player, holder, StatusId.异想的融光, 7500, isHealing: true);
                    if (gauge.Get() == 0)
                        End异想的融光(player);
                    break;
            }
        }

        protected override void OnStatusExpired(Character player, Character holder, StatusId status, uint value)
        {
            switch (status)
            {
                case StatusId.深谋远虑之策:
                    ResolveHeal(player, holder, ActionId.深谋远虑之策, value);
                    break;
                case StatusId.转化:
                    SummonFairy(player);
                    break;
            }
        }


        private bool SpendFlow(Character player, ActionRequest request, bool free = false)
            => free || TrySpendGauge(player, request, GetGauge().Aetherflow, 1);

        private void AddFairyGauge(ActionEffects packet, Character slot)
        {
            var player = packet.Caster;
            if (player.Level < 70 || FindPet(player).Actor == null)
                return;

            GainGauge(GetGauge().FairyGauge, 10);
            packet.AddGauge(slot, 195, 10);
        }

        private static uint HealingAmount(Character player, uint amount, bool critical = false)
        {
            if (HasStatus(player, StatusId.转化))
                amount = amount * 12 / 10;
            return critical ? amount * 15 / 10 : amount;
        }

        private static void AddShieldSpell(ActionEffects packet, Character target, uint amount, uint shield, bool criticalShield)
        {
            if (HasStatus(packet.Caster, StatusId.应急战术))
            {
                packet.AddHeal(target, amount + shield * (criticalShield ? 2u : 1u));
                return;
            }

            packet.AddHeal(target, amount);
            packet.AddStatus(target, StatusId.鼓舞, 30, effectParam: (ushort)shield, breaksOnDamage: true);
            if (criticalShield)
                packet.AddStatus(target, StatusId.激励, 30, effectParam: (ushort)shield, breaksOnDamage: true);
        }

        private static (SimActor Actor, byte Kind) FindPet(Character player)
        {
            var current = Entities.GetPlayerPet(player);
            if (current.Actor != null)
                return (current.Actor, current.PetId);
            var pet = Entities.GetOrAdoptPlayerPet(player, PluginHost.Instance.EntityProvider, FairyPet);
            return (pet, pet == null ? (byte)0 : FairyPet);
        }

        private static bool RequirePet(Character player, ActionRequest request, out SimActor pet, byte required = 0)
        {
            var current = FindPet(player);
            pet = current.Actor;
            if (pet != null && (required == 0 || current.Kind == required))
                return true;

            player.RejectActionResult(request, 572);
            return false;
        }

        private static void SummonFairy(Character player)
        {
            var previous = FindPet(player).Actor;
            if (previous != null)
                Entities.DismissPet(previous);
            SpawnActionPet(player, 1008, 1398, FairyPet,
                pet => Entities.RegisterPlayerPet(player, pet, FairyPet), displayFlags: 0x40008);
        }

        /// <summary>主技能结算后，按仙女指令的延迟安排宠物结算。</summary>
        private void Queue仙女技能(Character player, SimActor pet, ActionId action, double resolvedAt)
        {
            var seraph = Entities.GetPlayerPet(player).PetId == SeraphPet;
            ActionId real;
            double delay;
            switch (action)
            {
                case ActionId.仙光的低语:
                    real = seraph ? ActionId.天使的低语 : ActionId.仙光的低语_宠物;
                    delay = seraph ? 0.130 : 0.101;
                    break;
                case ActionId.异想的幻光:
                    real = seraph ? ActionId.炽天的幻光 : ActionId.异想的幻光_宠物;
                    delay = seraph ? 0.506 : 0.100;
                    break;
                case ActionId.异想的祥光:
                    real = ActionId.异想的祥光_宠物;
                    delay = 0.101;
                    break;
                default:
                    real = ActionId.慰藉_宠物;
                    delay = 0.102;
                    break;
            }

            Entities.Scheduler.Schedule(resolvedAt + delay, () =>
            {
                if (pet.IsActive)
                    Resolve仙女技能(player, pet, real, seraph);
            }, "宠物结算仙女指令");
        }

        private void Resolve仙女技能(Character player, SimActor pet, ActionId real, bool seraph)
        {
            var area = ActionArea.FromAction((uint)real);
            var packet = ActionEffects.FromPet(pet, real, player);
            packet.AnimationTarget = pet.Entity;
            foreach (var (target, _) in CreateHits(GetPartyInRange(player, area, pet.Pos, pet.Heading)))
            {
                switch (real)
                {
                    case ActionId.仙光的低语_宠物:
                    case ActionId.天使的低语:
                        packet.AddHoTDoT(target, seraph ? StatusId.天使的低语 : StatusId.仙光的低语, 21, 2000, isHealing: true);
                        break;
                    case ActionId.异想的幻光_宠物:
                    case ActionId.炽天的幻光:
                        packet.AddStatus(target, seraph ? StatusId.炽天的幻光 : StatusId.异想的幻光, 20, effectParam: 0xFB0A);
                        break;
                    case ActionId.异想的祥光_宠物:
                        packet.AddHeal(target, 8000);
                        break;
                    case ActionId.慰藉_宠物:
                        packet.AddHeal(target, 6250);
                        packet.AddStatus(target, StatusId.炽天的幕帘, 30, effectParam: 6250, breaksOnDamage: true);
                        break;
                }
                packet.AddCombo(target);
            }
            Entities.ResolvePetAction(pet, packet, this);
        }

        /// <summary>主技能结算后，安排仙女发动异想的融光。</summary>
        private void Start以太契约(Character player, SimActor pet, Character target, double resolvedAt)
        {
            End异想的融光(player);
            _契约Target = target;
            _契约Pet = pet;
            _pending契约 = Entities.Scheduler.Schedule(resolvedAt + 0.530, () => Resolve异想的融光(player, pet, target), "仙女发动异想的融光");
        }

        private void Resolve异想的融光(Character player, SimActor pet, Character target)
        {
            _pending契约 = null;
            if (!pet.IsActive || !target.IsAlive || target.Hp == 0)
            {
                End异想的融光(player);
                return;
            }

            var effects = new List<ActionEffect>
            {
                CreateStatusEffect((ushort)StatusId.异想的融光, effectParam: 0xFA0F),
                CreateStatusEffect((ushort)StatusId.异想的融光_宠物, 300, 0xC4F6, atSource: true)
            };
            AddWeaponCombo(effects, ActionId.异想的融光);
            Entities.ResolvePetAction(pet, ActionId.异想的融光, target, new[] { (target, effects) });

            var memberActor = Entities.Attach(target);
            var actionId = (uint)ActionId.异想的融光;
            var delay = GetActionStatusDelay(actionId, (ushort)StatusId.异想的融光) ?? default(StatusDelayInfo);
            var timing = Entities.ResolveStatusTiming(actionId, delay, pet.Entity.Native.ModelContainer.ModelCharaId);
            _pending契约 = Entities.Scheduler.ScheduleAfter(timing.InitDelay, Apply融光, "施加异想的融光");

            void Apply融光()
            {
                _pending契约 = null;
                if (!pet.IsActive || !memberActor.IsActive || target.Hp == 0)
                {
                    End异想的融光(player);
                    return;
                }

                // 融光在目标和小仙女身上同时生效，共用目标状态的延迟。
                ApplyStatus(pet.Entity, StatusId.异想的融光_宠物, 0, param: 300, source: player);
                ApplyStatus(target, StatusId.异想的融光, 0, source: player);
            }
        }

        private void End异想的融光(Character player)
        {
            var target = _契约Target;
            _契约Target = null;
            _契约Pet = null;
            _pending契约?.Cancel();
            _pending契约 = null;
            if (target == null)
                return;

            if (target.IsAlive)
                RemoveStatus(target, StatusId.异想的融光, player);
            var pet = Entities.GetPlayerPet(player).Actor;
            if (pet != null)
                RemoveStatus(pet.Entity, StatusId.异想的融光_宠物, player);
        }

        private static void ResolveHeal(Character player, Character target, ActionId action, uint amount)
        {
            if (target.Hp == 0)
                return;

            var effects = new List<ActionEffect>();
            AddHealing(effects, amount);
            Entities.ResolveActionResults(player, null, target, action, new[] { (target, effects) });
        }
    }
}
