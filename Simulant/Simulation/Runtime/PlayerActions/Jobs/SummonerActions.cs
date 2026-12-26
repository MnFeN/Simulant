using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.Gauge;
using Simulant.Simulation.Geometry;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using static Simulant.Simulation.Runtime.PlayerActions.PlayerActionRules;

namespace Simulant.Simulation.Runtime.PlayerActions.Jobs
{
    [DevState(Job.SMN, DevState.Unchecked)]
    internal sealed class SummonerActions : JobActionsBase<SummonerActions, SummonerGauge, SummonerActions.ActionId, SummonerActions.StatusId>
    {
        internal enum ActionId : uint
        {
            复生 = 173,
            溃烂爆发 = 181,
            痛苦核爆 = 3578,
            毁荡 = 3579,
            死星核爆 = 3582,
            毁绝 = 7426,
            龙神召唤 = 7427,
            真龙波 = 7428,
            龙神迸发 = 7429,
            死亡轮回 = 7449,
            医术 = 16230,
            能量吸收 = 16508,
            能量抽取 = 16510,
            灵泉之炎 = 16514,
            炼狱之炎 = 16515,
            不死鸟迸发 = 16516,
            不死鸟之翼 = 16517,
            天启 = 16518,
            赤焰 = 16519,
            宝石兽召唤 = 25798,
            守护之光 = 25799,
            灼热之光 = 25801,
            火神召唤 = 25805,
            土神召唤 = 25806,
            风神召唤 = 25807,
            星极脉冲 = 25820,
            星极核爆 = 25821,
            红宝石之仪 = 25823,
            黄宝石之仪 = 25824,
            绿宝石之仪 = 25825,
            三重灾祸 = 25826,
            苏生之炎 = 25830,
            红宝石灾祸 = 25827,
            黄宝石灾祸 = 25828,
            绿宝石灾祸 = 25829,
            不死鸟召唤 = 25831,
            红宝石灾变 = 25832,
            黄宝石灾变 = 25833,
            绿宝石灾变 = 25834,
            深红旋风 = 25835,
            山崩 = 25836,
            螺旋气流 = 25837,
            火神召唤II = 25838,
            土神召唤II = 25839,
            风神召唤II = 25840,
            宝石兽守护之光 = 25841,
            地狱之火炎_灵 = 25849,
            大地之怒_灵 = 25850,
            大气爆发_灵 = 25851,
            地狱之火炎 = 25852,
            大地之怒 = 25853,
            大气爆发 = 25854,
            深红强袭 = 25885,
            坏死爆发 = 36990,
            灼热之闪 = 36991,
            烈日龙神召唤 = 36992,
            光芒 = 36993,
            灵极脉冲 = 36994,
            灵极核爆 = 36995,
            烈日核爆 = 36996,
            日光普照 = 36997,
            烈日龙神迸发 = 36998,
            众生离绝 = 36999
        }

        internal enum StatusId : ushort
        {
            不死鸟之翼 = 1868,
            毁绝预备 = 2701,
            守护之光 = 2702,
            灼热之光 = 2703,
            苏生之炎 = 2704,
            苏生之炎持续 = 2705,
            螺旋气流 = 2706,
            深红旋风预备 = 2724,
            螺旋气流预备 = 2725,
            山崩预备 = 2853,
            灼热之闪预备 = 3873,
            日光普照预备 = 3874,
            深红强袭预备 = 4403
        }

        private enum Attunement : byte
        {
            火 = 1,
            土 = 2,
            风 = 3
        }

        private const byte WeaponAttackType = 3;
        private const byte 宝石兽PetSheetId = 23;
        private const AetherFlags 亚灵神CycleMask = AetherFlags.SolarBahamutSecondPrimed;
        private const AetherFlags ElementalArcanum = AetherFlags.IfritReady | AetherFlags.TitanReady | AetherFlags.GarudaReady;

        private ActionId? _亚灵神Action;
        private Character _lastEnemy;
        private (ActionId Action, Character Target, double ResolveAt)? _pending迸发;
        private int _summonSequence;

        protected override IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays { get; } =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.能量吸收, StatusId.毁绝预备)] = 0,
                [(ActionId.能量抽取, StatusId.毁绝预备)] = 0,
                [(ActionId.不死鸟之翼, StatusId.不死鸟之翼)] = true,
                [(ActionId.灼热之光, StatusId.灼热之光)] = 0,
                [(ActionId.灼热之光, StatusId.灼热之闪预备)] = 0,
                [(ActionId.宝石兽守护之光, StatusId.守护之光)] = 0,
                [(ActionId.烈日龙神召唤, StatusId.日光普照预备)] = 0
            };

        protected override IReadOnlyDictionary<ActionId, float> SpecialAnimationLocks { get; } =
            new Dictionary<ActionId, float>
            {
                [ActionId.深红旋风] = 0.75f,
            };

        private SummonerActions()
        {
        }

        internal override void OnSimStart()
        {
            var provider = PluginHost.Instance.EntityProvider;
            var player = provider.GetMyself();
            ResetGauge(player.Level);
            Entities.Scheduler.ScheduleAfter(0, () =>
            {
                if (Entities.GetOrAdoptPlayerPet(player, provider, 宝石兽PetSheetId) == null)
                    Summon宝石兽(player);
                else
                    GetGauge().ReturnSummon.Set(宝石兽PetSheetId);
            }, "初始化宝石兽");
        }

        internal override void OnSimEnd(bool canWritePlayerState)
        {
            ClearSummon();
            _lastEnemy = null;
            if (canWritePlayerState)
                ResetGauge(PluginHost.Instance.EntityProvider.GetMyself().Level);
        }

        internal override void OnPetDismissed()
        {
            ClearSummon();
            GetGauge().ReturnSummon.Set(0);
        }

        private void ClearSummon()
        {
            _亚灵神Action = null;
            _pending迸发 = null;
            ++_summonSequence;
        }

        protected override bool? BuildAction(ActionEffects main, ActionEffectPackets packets)
        {
            var player = main.Caster;
            var request = main.Request;
            var action = (ActionId)main.ActionId;
            var target = player;
            (Character Target, List<ActionEffect> Effects)[] hits;
            var mpCost = 0;

            switch (action)
            {
                case ActionId.宝石兽召唤:
                    if (!TryGetMpCost(player, request, out mpCost))
                        return false;
                    main.AddGauge(player, 157, 0);
                    main.AddCombo(player);
                    Summon宝石兽(player);
                    break;
                case ActionId.守护之光:
                    if (!Require宝石兽(player, request, out var carbuncle))
                        return false;
                    main.EffectsFor(player).Add(new ActionEffect { Type = 0x3D });
                    // 召唤师结算守护之光后，由宝石兽延迟施加护盾。
                    main.AfterResolution = resolvedAt =>
                        Entities.Scheduler.Schedule(resolvedAt + 0.1405, () => Resolve守护之光(player, carbuncle), "宝石兽发动守护之光");
                    return true;
                case ActionId.灼热之光:
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                        main.AddStatus(hit.Target, StatusId.灼热之光, 20);
                    if (player.Level >= 96)
                        main.AddStatus(hits[0].Target, StatusId.灼热之闪预备, 30, atSource: true);
                    break;
                case ActionId.灼热之闪:
                    if (!RequireStatus(player, request, StatusId.灼热之闪预备) ||
                        !TryGetEnemy(player, request, out target))
                        return false;
                    main.AddHits(AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target));
                    RemoveStatus(player, StatusId.灼热之闪预备);
                    break;
                case ActionId.毁荡:
                case ActionId.星极脉冲:
                case ActionId.灵泉之炎:
                case ActionId.灵极脉冲:
                    if (!TryGetEnemySpell(player, request, out target, out mpCost))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    main.AddCombo(target);
                    break;
                case ActionId.三重灾祸:
                case ActionId.星极核爆:
                case ActionId.炼狱之炎:
                case ActionId.灵极核爆:
                    if (!TryGetEnemySpell(player, request, out target, out mpCost))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target);
                    main.AddHits(hits);
                    foreach (var hit in hits)
                        main.AddCombo(hit.Target);
                    break;
                case ActionId.毁绝:
                    if (!RequireStatus(player, request, StatusId.毁绝预备) ||
                        !TryGetEnemySpell(player, request, out target, out mpCost))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 60, selectedTarget: target);
                    main.AddHits(hits);
                    main.AddCombo(hits[0].Target);
                    RemoveStatus(player, StatusId.毁绝预备);
                    break;
                case ActionId.能量吸收:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    Set以太超流(2);
                    main.AddStatus(target, StatusId.毁绝预备, 60, atSource: true);
                    break;
                case ActionId.能量抽取:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target);
                    main.AddHits(hits);
                    Set以太超流(2);
                    main.AddStatus(hits[0].Target, StatusId.毁绝预备, 60, atSource: true);
                    break;
                case ActionId.溃烂爆发:
                case ActionId.坏死爆发:
                    if (!TryGetEnemy(player, request, out target) || !Spend以太超流(player, request))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    break;
                case ActionId.痛苦核爆:
                    if (!TryGetEnemy(player, request, out target) || !Spend以太超流(player, request))
                        return false;
                    main.AddHits(AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target));
                    break;
                case ActionId.龙神召唤:
                case ActionId.不死鸟召唤:
                case ActionId.烈日龙神召唤:
                    if (!Require宝石兽(player, request, out _) || !TryGetEnemy(player, request, out target))
                        return false;
                    ClearAttunement(player);
                    if (action == ActionId.龙神召唤)
                        main.AddGauge(target, 202, 0);
                    main.AddGauge(target, 157, 0);
                    main.AddGauge(target, 265, 0);
                    if (action == ActionId.烈日龙神召唤)
                        main.AddStatus(target, StatusId.日光普照预备, 30, atSource: true);
                    _lastEnemy = target;
                    main.AnimationTarget = target;
                    main.AfterResolution = resolvedAt => Summon亚灵神(player, target, action, resolvedAt);
                    return true;
                case ActionId.死星核爆:
                case ActionId.烈日核爆:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 50, selectedTarget: target);
                    main.AddHits(hits);
                    main.AddCombo(hits[0].Target);
                    break;
                case ActionId.龙神迸发:
                case ActionId.不死鸟迸发:
                case ActionId.烈日龙神迸发:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    var 迸发Attack = action == ActionId.龙神迸发 ? ActionId.死亡轮回 :
                        action == ActionId.不死鸟迸发 ? ActionId.天启 : ActionId.众生离绝;
                    main.EffectsFor(target).Add(new ActionEffect { Type = 0x3D });
                    main.AddCombo(target);
                    main.AnimationTarget = target;
                    main.AfterResolution = resolvedAt =>
                    {
                        // 宠物在召唤师结算迸发后按当前迸发技能延迟执行。
                        var 迸发延迟 = action == ActionId.龙神迸发 ? 0.7675 : action == ActionId.不死鸟迸发 ? 0.101 : 0.783;
                        var 迸发时刻 = resolvedAt + 迸发延迟;
                        if (_亚灵神Action.HasValue)
                        {
                            var summon = Entities.GetPlayerPet(player).Actor;
                            if (summon != null)
                                Queue迸发(summon, target, 迸发Attack, 迸发时刻);
                            else
                                _pending迸发 = (迸发Attack, target, 迸发时刻);
                        }
                    };
                    return true;
                case ActionId.火神召唤:
                case ActionId.土神召唤:
                                case ActionId.风神召唤:
                                                case ActionId.火神召唤II:
                case ActionId.土神召唤II:
                case ActionId.风神召唤II:
                    if (!Require宝石兽(player, request, out _) || !TryGetEnemy(player, request, out target))
                        return false;
                    var firstSummon = action >= ActionId.火神召唤II ? ActionId.火神召唤II : ActionId.火神召唤;
                    var element = (Attunement)(request.ActionId - (uint)firstSummon + 1);
                    var arcanum = GetArcanum(element);
                    var gauge = GetGauge();
                    if ((gauge.AetherFlags.Get() & arcanum) == 0)
                    {
                        player.RejectActionResult(request, 572);
                        return false;
                    }

                    ClearAttunement(player);
                    gauge.AetherFlags.Set(gauge.AetherFlags.Get() & ~arcanum);
                    gauge.SetAttunement((byte)element, element == Attunement.火 ? (byte)2 : (byte)4);
                    gauge.AttunementTimer.Set(30000);
                    main.AddGauge(target, 157, 0);
                    main.AddGauge(target, 266, (byte)element);
                    if (player.Level >= 86)
                    {
                        if (element == Attunement.火)
                            main.AddStatus(target, StatusId.深红旋风预备, 0, atSource: true);
                        else if (element == Attunement.风)
                            main.AddStatus(target, StatusId.螺旋气流预备, 0, atSource: true);
                    }
                    main.AddCombo(target);
                    _lastEnemy = target;
                    main.AnimationTarget = target;
                    main.AfterResolution = resolvedAt => Summon宝石神(player, target, element, resolvedAt);
                    return true;
                case ActionId.红宝石之仪:
                case ActionId.黄宝石之仪:
                case ActionId.绿宝石之仪:
                case ActionId.红宝石灾祸:
                case ActionId.黄宝石灾祸:
                                case ActionId.绿宝石灾祸:
                                                case ActionId.红宝石灾变:
                case ActionId.黄宝石灾变:
                case ActionId.绿宝石灾变:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    var areaGem = action >= ActionId.红宝石灾祸;
                    var firstGem = action >= ActionId.红宝石灾变 ? ActionId.红宝石灾变 :
                        areaGem ? ActionId.红宝石灾祸 : ActionId.红宝石之仪;
                    var attunement = (Attunement)(request.ActionId - (uint)firstGem + 1);
                    if (!SpendAttunement(player, request, attunement))
                        return false;
                    var gemSlot = target;
                    if (areaGem)
                    {
                        hits = AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target);
                        main.AddHits(hits);
                        gemSlot = hits[0].Target;
                    }
                    else
                        main.AddDamage(target, WeaponAttackType);
                    if (player.Level >= 86 && attunement == Attunement.土)
                        main.AddStatus(gemSlot, StatusId.山崩预备, 0, atSource: true);
                    main.AddCombo(gemSlot);
                    break;
                case ActionId.深红旋风:
                    if (!RequireStatus(player, request, StatusId.深红旋风预备) ||
                        !TryGetEnemy(player, request, out target))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 60, selectedTarget: target);
                    main.AddHits(hits);
                    RemoveStatus(player, StatusId.深红旋风预备);
                    main.AddStatus(hits[0].Target, StatusId.深红强袭预备, 0, atSource: true);
                    main.AddCombo(hits[0].Target);
                    break;
                case ActionId.深红强袭:
                case ActionId.山崩:
                case ActionId.螺旋气流:
                    var ready = action == ActionId.深红强袭 ? StatusId.深红强袭预备 :
                        action == ActionId.山崩 ? StatusId.山崩预备 : StatusId.螺旋气流预备;
                    if (!RequireStatus(player, request, ready) || !TryGetEnemy(player, request, out target))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 60, selectedTarget: target);
                    main.AddHits(hits);
                    RemoveStatus(player, ready);
                    if (action == ActionId.螺旋气流)
                    {
                        main.AddStatus(hits[0].Target, StatusId.螺旋气流, 15, atSource: true);
                        Entities.PlaceGroundAreaEffect(player, request, 15, 691, 5, onTick: area =>
                        {
                            var origin = new Vector2(area.Position.X, area.Position.Y);
                            foreach (var enemy in GetAreaEnemies(area.Area, origin))
                                ApplyPeriodicEffect(player, enemy, StatusId.螺旋气流, 10000, isHealing: false);
                        }, position: target.Pos3D);
                    }
                    if (action != ActionId.山崩)
                        main.AddCombo(hits[0].Target);
                    break;
                case ActionId.日光普照:
                    if (!RequireStatus(player, request, StatusId.日光普照预备))
                        return false;
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                        main.AddHeal(hit.Target, 12500);
                    RemoveStatus(player, StatusId.日光普照预备);
                    break;
                case ActionId.苏生之炎:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return false;
                    main.AddHeal(target, 10000);
                    main.AddStatus(target, StatusId.苏生之炎, 30, effectParam: 75);
                    main.AddCombo(target);
                    break;
                case ActionId.医术:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true) ||
                        !TryGetMpCost(player, request, out mpCost))
                        return false;
                    main.AddHeal(target, 10000);
                    main.AddCombo(target);
                    break;
                case ActionId.复生:
                    if (!TryGetPartyTarget(player, request, out target, dead: true) ||
                        !TryGetMpCost(player, request, out mpCost))
                        return false;
                    OfferRaise(player, target, main.EffectsFor(target), action);
                    break;
                default:
                    return null;
            }

            if (IsEnemy(target))
                _lastEnemy = target;
            ChangeMp(player, -mpCost);
            main.AnimationTarget = target;
            return true;
        }

        protected override void OnStatusTick(Character player, Character holder, StatusId status)
        {
            // 苏生之炎持有者血量低于 75% 时提前转为持续治疗。
            if (status != StatusId.苏生之炎 || holder.Hp * 4L >= holder.MaxHp * 3L)
                return;

            RemoveStatus(holder, StatusId.苏生之炎, player);
            Start苏生之炎Regen(player, holder);
        }

        protected override void OnStatusExpired(Character player, Character holder, StatusId status, uint value)
        {
            if (status == StatusId.苏生之炎)
                Start苏生之炎Regen(player, holder);
        }


        private void ResetGauge(byte level)
        {
            var gauge = GetGauge();
            gauge.SummonTimer.Set(0);
            gauge.AttunementTimer.Set(0);
            gauge.SetAttunement(0, 0);
            gauge.AetherFlags.Set(level >= 100 ? AetherFlags.SolarBahamutFirstPrimed : AetherFlags.None);
            gauge.ReturnSummon.Set(0);
        }

        private static bool Require宝石兽(Character player, ActionRequest request, out SimActor pet)
        {
            var current = Entities.GetPlayerPet(player);
            pet = current.PetId == 宝石兽PetSheetId ? current.Actor : null;
            if (pet != null)
                return true;

            player.RejectActionResult(request, 572);
            return false;
        }

        private void Summon宝石兽(Character player, AetherFlags? next亚灵神 = null)
        {
            _亚灵神Action = null;
            _pending迸发 = null;
            var gauge = GetGauge();
            gauge.SummonTimer.Set(0);
            if (next亚灵神.HasValue)
                gauge.AetherFlags.Set((gauge.AetherFlags.Get() & ~亚灵神CycleMask) | next亚灵神.Value);
            gauge.ReturnSummon.Set(宝石兽PetSheetId);
            ReplacePet(player, 13498, 10261, 宝石兽PetSheetId);
        }

        /// <summary>召唤师结算召唤技能后替换为亚灵神。</summary>
        private void Summon亚灵神(Character player, Character target, ActionId action, double resolvedAt)
        {
            var gauge = GetGauge();
            var flags = gauge.AetherFlags.Get();
            var hasSolarBahamut = player.Level >= 100;
            AetherFlags current;
            AetherFlags next;
            switch (action)
            {
                case ActionId.龙神召唤:
                    current = AetherFlags.None;
                    next = hasSolarBahamut ? AetherFlags.SolarBahamutSecondPrimed :
                        player.Level >= 80 ? AetherFlags.PhoenixPrimed : AetherFlags.None;
                    break;
                case ActionId.不死鸟召唤:
                    current = AetherFlags.PhoenixPrimed;
                    next = hasSolarBahamut ? AetherFlags.SolarBahamutFirstPrimed : AetherFlags.None;
                    break;
                default:
                    var second = (flags & 亚灵神CycleMask) == AetherFlags.SolarBahamutSecondPrimed;
                    current = second ? AetherFlags.SolarBahamutSecondPrimed : AetherFlags.SolarBahamutFirstPrimed;
                    next = second ? AetherFlags.PhoenixPrimed : AetherFlags.None;
                    break;
            }

            // 国服/国际服 7.58。
            // GetAdjustedActionId 查询的替换表由召唤师量谱更新。
            // 毁荡的替换分支检查召唤计时、当前宠物和量谱阶段。本地在宝石兽返回时写入下一轮阶段。
            gauge.AetherFlags.Set((flags & ~亚灵神CycleMask) | current | ElementalArcanum);
            gauge.SummonTimer.Set(15000);
            _亚灵神Action = action;
            var baseId = action == ActionId.龙神召唤 ? 6982u : action == ActionId.不死鸟召唤 ? 10488u : 16926u;
            var nameId = action == ActionId.龙神召唤 ? 6566u : action == ActionId.不死鸟召唤 ? 8228u : 13159u;
            var auto = action == ActionId.龙神召唤 ? ActionId.真龙波 :
                action == ActionId.不死鸟召唤 ? ActionId.赤焰 : ActionId.光芒;
            var petId = action == ActionId.龙神召唤 ? (byte)10 : action == ActionId.不死鸟召唤 ? (byte)14 : (byte)46;
            const double duration = 15;
            ReplacePet(player, baseId, nameId, petId, Start亚灵神, duration, next);

            void Start亚灵神(SimActor pet)
            {
                if (action == ActionId.不死鸟召唤)
                    Entities.Scheduler.Schedule(resolvedAt + 1.034, () => Apply不死鸟之翼(player, pet), "不死鸟发动不死鸟之翼");

                var pending = _pending迸发;
                if (pending.HasValue)
                {
                    _pending迸发 = null;
                    Queue迸发(pet, pending.Value.Target, pending.Value.Action, pending.Value.ResolveAt);
                }

                for (var delay = 1.5; delay < duration; delay += 3)
                {
                    Entities.Scheduler.ScheduleAfter(delay, () =>
                    {
                        var enemy = IsEnemy(_lastEnemy) ? _lastEnemy : target;
                        ResolvePetAttack(pet, enemy, auto, WeaponAttackType);
                    }, "亚灵神自动攻击");
                }
            }
        }

        private static void Queue迸发(SimActor pet, Character target, ActionId action, double time)
            => Entities.Scheduler.Schedule(time, () => ResolvePetAttack(pet, target, action, WeaponAttackType, 50), "结算亚灵神迸发");

        /// <summary>召唤师结算召唤技能后替换为宝石神。</summary>
        private void Summon宝石神(Character player, Character target, Attunement element, double resolvedAt)
        {
            uint baseId;
            uint nameId;
            ActionId attack;
            byte petId;
            if (player.Level >= 90)
            {
                baseId = element == Attunement.火 ? 13505u : element == Attunement.土 ? 13507u : 13506u;
                nameId = element == Attunement.火 ? 10262u : element == Attunement.土 ? 10264u : 10263u;
                attack = element == Attunement.火 ? ActionId.地狱之火炎 :
                    element == Attunement.土 ? ActionId.大地之怒 : ActionId.大气爆发;
                petId = (byte)(29 + (byte)element);
            }
            else
            {
                baseId = element == Attunement.火 ? 13502u : element == Attunement.土 ? 13503u : 13504u;
                nameId = element == Attunement.火 ? 1402u : element == Attunement.土 ? 1403u : 1404u;
                attack = element == Attunement.火 ? ActionId.地狱之火炎_灵 :
                    element == Attunement.土 ? ActionId.大地之怒_灵 : ActionId.大气爆发_灵;
                petId = (byte)(26 + (byte)element);
            }
            // 二阶宝石神以主人包为起点，火神 2101 ms，土神和风神 2102 ms。
            var attackAt = resolvedAt + (element == Attunement.火 ? 2.101 : 2.102);
            ReplacePet(player, baseId, nameId, petId, pet =>
                Entities.Scheduler.Schedule(attackAt, () => ResolvePetAttack(pet, target, attack, WeaponAttackType, 50),
                    "宝石召唤物攻击"), duration: 3);
        }

        private void ReplacePet(Character player, uint baseId, uint nameId, byte petId,
            Action<SimActor> onReady = null, double duration = 0, AetherFlags? next亚灵神 = null)
        {
            var current = Entities.GetPlayerPet(player).Actor;
            if (current != null)
                Entities.DismissPet(current);

            // 生成回调可能尚未就绪。后一次召唤取得归属后，前一次回调只回收自己的实体。
            var sequence = ++_summonSequence;
            if (duration > 0)
            {
                Entities.Scheduler.ScheduleAfter(duration, () =>
                {
                    if (sequence == _summonSequence)
                        Summon宝石兽(player, next亚灵神);
                }, "召回宝石兽");
            }

            SpawnActionPet(player, baseId, nameId, petId, RegisterPet, displayFlags: petId == 宝石兽PetSheetId ? 0x40028u : 0x4002Bu);

            void RegisterPet(SimActor pet)
            {
                if (sequence != _summonSequence)
                {
                    Entities.Delete(pet);
                    return;
                }

                Entities.RegisterPlayerPet(player, pet, petId);
                // 召唤兽以隐藏标志 0x20 生成，0.75 秒后渐显并播放 specialpop（142）。
                Entities.Scheduler.ScheduleAfter(0.75, () =>
                {
                    if (sequence == _summonSequence && pet.IsActive)
                        pet.Entity.ActorControl(ActorControlCategory.PlayEntranceTimeline, a1: 1, a2: 142);
                }, "播放召唤兽入场动画");
                onReady?.Invoke(pet);
            }
        }

        private void Resolve守护之光(Character player, SimActor carbuncle)
        {
            if (!carbuncle.IsActive || !player.IsAlive || player.Hp == 0)
                return;

            var packet = ActionEffects.FromPet(carbuncle, ActionId.宝石兽守护之光, carbuncle.Entity);
            packet.AnimationTarget = player;
            packet.AddStatus(player, StatusId.守护之光, 30, breaksOnDamage: true);
            Entities.ResolvePetAction(carbuncle, packet, this);
        }

        private void Apply不死鸟之翼(Character player, SimActor pet)
        {
            if (!pet.IsActive || !player.IsAlive || player.Hp == 0)
                return;

            var area = ActionArea.Circle(15);
            // 亚灵神在治疗持续时间结束前退场，持续效果由召唤者维持。
            var packet = ActionEffects.FromPet(pet, ActionId.不死鸟之翼, player);
            packet.AnimationTarget = player;
            foreach (var (target, _) in CreateHits(GetPartyInRange(player, area, pet.Pos)))
                packet.AddHoTDoT(target, StatusId.不死鸟之翼, 21, 2500, isHealing: true);
            Entities.ResolvePetAction(pet, packet, this);
        }

        private static void Start苏生之炎Regen(Character player, Character target)
            => ApplyHoTDoT(player, target, StatusId.苏生之炎持续, 15, 5000, isHealing: true);

        private void Set以太超流(byte stacks)
        {
            var flags = GetGauge().AetherFlags;
            flags.Set((flags.Get() & ~AetherFlags.Aetherflow) | (AetherFlags)stacks);
        }

        private bool Spend以太超流(Character player, ActionRequest request)
        {
            var stacks = (byte)(GetGauge().AetherFlags.Get() & AetherFlags.Aetherflow);
            if (stacks == 0)
            {
                player.RejectActionResult(request, 572);
                return false;
            }

            Set以太超流((byte)(stacks - 1));
            return true;
        }

        private bool SpendAttunement(Character player, ActionRequest request, Attunement element)
        {
            var gauge = GetGauge();
            var count = gauge.AttunementCount;
            if (gauge.AttunementTimer.Get() == 0 || gauge.AttunementType != (byte)element || count == 0)
            {
                player.RejectActionResult(request, 572);
                return false;
            }

            gauge.SetAttunement((byte)element, (byte)(count - 1));
            if (count == 1)
                gauge.AttunementTimer.Set(0);
            return true;
        }

        private void ClearAttunement(Character player)
        {
            var gauge = GetGauge();
            gauge.AttunementTimer.Set(0);
            gauge.SetAttunement(0, 0);
            ClearReadyStatus(player, StatusId.深红旋风预备);
            ClearReadyStatus(player, StatusId.深红强袭预备);
            ClearReadyStatus(player, StatusId.山崩预备);
            ClearReadyStatus(player, StatusId.螺旋气流预备);
        }

        private static void ClearReadyStatus(Character player, StatusId status)
        {
            if (HasStatus(player, status))
                RemoveStatus(player, status);
        }

        private static AetherFlags GetArcanum(Attunement element)
        {
            switch (element)
            {
                case Attunement.火:
                    return AetherFlags.IfritReady;
                case Attunement.土:
                    return AetherFlags.TitanReady;
                default:
                    return AetherFlags.GarudaReady;
            }
        }
    }
}
