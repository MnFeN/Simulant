using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game.FFCS.Client.Game.Gauge;
using System;
using System.Collections.Generic;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using static Simulant.Simulation.Runtime.PlayerActions.PlayerActionRules;

namespace Simulant.Simulation.Runtime.PlayerActions.Jobs
{
    [DevState(Job.WAR, DevState.Unchecked)]
    internal sealed class WarriorActions : JobActionsBase<WarriorActions, WarriorGauge, WarriorActions.ActionId, WarriorActions.StatusId>
    {
        internal enum ActionId : uint
        {
            重劈 = 31,
            凶残裂 = 37,
            战栗 = 40,
            超压斧 = 41,
            暴风斩 = 42,
            死斗 = 43,
            复仇 = 44,
            暴风碎 = 45,
            飞斧 = 46,
            守护 = 48,
            战嚎 = 52,
            裂石飞环 = 3549,
            地毁人亡 = 3550,
            原初的直觉 = 3551,
            泰然自若 = 3552,
            猛攻 = 7386,
            动乱 = 7387,
            摆脱 = 7388,
            原初的解放 = 7389,
            秘银暴风 = 16462,
            混沌旋风 = 16463,
            原初的勇猛 = 16464,
            狂魂 = 16465,
            原初的血气 = 25751,
            群山隆起 = 25752,
            蛮荒崩裂 = 25753,
            解除守护 = 32066,
            戮罪 = 36923,
            原初的怒震 = 36924,
            尽毁 = 36925
        }

        internal enum StatusId : ushort
        {
            战栗 = 87,
            复仇 = 89,
            [KeepOnSimStart]
            守护 = 91,
            死斗 = 409,
            原初的解放 = 1177,
            原初的直觉 = 735,
            摆脱 = 1457,
            原初的勇猛 = 1857,
            原初的武猛 = 1858,
            原初的混沌 = 1897,
            持续摆脱 = 2108,
            蛮荒崩裂预备 = 2624,
            原初的觉悟 = 2663,
            战场风暴 = 2677,
            原初的血气 = 2678,
            原初的血潮 = 2679,
            原初的血烟 = 2680,
            泰然自若 = 2681,
            戮罪 = 3832,
            原初的搏动 = 3833,
            尽毁预备 = 3834,
            讨罪 = 3900,
            原初的怒震预备 = 3901
        }

        private const byte WeaponAttackType = 1;

        protected override IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays { get; } =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.战栗, StatusId.战栗)] = 0,
                [(ActionId.死斗, StatusId.死斗)] = 0,
                [(ActionId.暴风碎, StatusId.战场风暴)] = 0,
                [(ActionId.战嚎, StatusId.原初的混沌)] = 0,
                [(ActionId.裂石飞环, StatusId.原初的搏动)] = 0,
                [(ActionId.摆脱, StatusId.摆脱)] = 0,
                [(ActionId.摆脱, StatusId.持续摆脱)] = 0,
                [(ActionId.原初的解放, StatusId.原初的解放)] = 0,
                [(ActionId.原初的解放, StatusId.原初的觉悟)] = 0,
                [(ActionId.原初的解放, StatusId.蛮荒崩裂预备)] = 0,
                [(ActionId.秘银暴风, StatusId.战场风暴)] = 0,
                [(ActionId.蛮荒崩裂, StatusId.尽毁预备)] = 0
            };

        protected override IReadOnlyDictionary<ActionId, float> SpecialAnimationLocks { get; } =
            new Dictionary<ActionId, float>
            {
                [ActionId.蛮荒崩裂] = 1.15f,
            };

        private bool _讨罪Granted;

        private WarriorActions()
        {
        }

        internal override void OnSimStart() => GetGauge().BeastGauge.Set(0);

        protected override bool? BuildAction(ActionEffects main, ActionEffectPackets packets)
        {
            var player = main.Caster;
            var request = main.Request;
            var target = player;
            (Character Target, List<ActionEffect> Effects)[] hits;
            var action = (ActionId)main.ActionId;
            switch (action)
            {
                case ActionId.重劈:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    main.AddCombo(target);
                    break;
                case ActionId.凶残裂:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    if (HasCombo(ActionId.重劈))
                    {
                        AddBeastGauge(main, target, 10);
                        main.AddCombo(target, succeeded: true);
                    }
                    break;
                case ActionId.暴风斩:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    if (HasCombo(ActionId.凶残裂))
                    {
                        AddBeastGauge(main, target, 20);
                        main.AddHeal(target, 6250, atSource: true);
                        main.AddCombo(target, succeeded: true);
                    }
                    break;
                case ActionId.暴风碎:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    if (HasCombo(ActionId.凶残裂))
                    {
                        AddBeastGauge(main, target, 10);
                        Extend战场风暴(main, target, 30);
                        main.AddCombo(target, succeeded: true);
                    }
                    break;
                case ActionId.超压斧:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    main.AddHits(hits);
                    if (hits.Length != 0)
                        main.AddCombo(hits[0].Target);
                    break;
                case ActionId.秘银暴风:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    main.AddHits(hits);
                    if (hits.Length != 0 && HasCombo(ActionId.超压斧))
                    {
                        AddBeastGauge(main, hits[0].Target, 20);
                        Extend战场风暴(main, hits[0].Target, 30);
                        main.AddCombo(hits[0].Target, succeeded: true);
                    }
                    break;
                case ActionId.战嚎:
                    AddBeastGauge(main, player, 50);
                    main.AddStatus(player, StatusId.原初的混沌, 30);
                    break;
                case ActionId.原初的解放:
                    main.AddStatus(player, StatusId.原初的解放, 15, param: 3, atSource: true);
                    if (player.Level >= 90)
                        main.AddStatus(player, StatusId.蛮荒崩裂预备, 30, atSource: true);
                    main.AddStatus(player, StatusId.原初的觉悟, 15, atSource: true);
                    if (HasStatus(player, StatusId.战场风暴))
                        Extend战场风暴(main, player, 10);
                    break;
                case ActionId.裂石飞环:
                case ActionId.狂魂:
                    if (!TryGetEnemy(player, request, out target) || !SpendBeastGauge(player, request, action == ActionId.狂魂))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    ReduceCooldown(ActionId.战嚎, 5);
                    break;
                case ActionId.地毁人亡:
                case ActionId.混沌旋风:
                    if (!SpendBeastGauge(player, request, action == ActionId.混沌旋风))
                        return false;
                    main.AddHits(AddAreaDamage(player, request, WeaponAttackType));
                    ReduceCooldown(ActionId.战嚎, 5);
                    break;
                case ActionId.蛮荒崩裂:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.蛮荒崩裂预备))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 50, selectedTarget: target);
                    main.AddHits(hits);
                    if (player.Level >= 100)
                        main.AddStatus(hits[0].Target, StatusId.尽毁预备, 20, atSource: true);
                    RemoveStatus(player, StatusId.蛮荒崩裂预备);
                    break;
                case ActionId.尽毁:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.尽毁预备))
                        return false;
                    main.AddHits(AddAreaDamage(player, request, WeaponAttackType, decayPercent: 50, selectedTarget: target));
                    RemoveStatus(player, StatusId.尽毁预备);
                    break;
                case ActionId.原初的怒震:
                    if (!RequireStatus(player, request, StatusId.原初的怒震预备))
                        return false;
                    main.AddHits(AddAreaDamage(player, request, WeaponAttackType, decayPercent: 50));
                    RemoveStatus(player, StatusId.原初的怒震预备);
                    break;
                case ActionId.飞斧:
                case ActionId.动乱:
                case ActionId.猛攻:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    break;
                case ActionId.群山隆起:
                    main.AddHits(AddAreaDamage(player, request, WeaponAttackType));
                    break;
                case ActionId.守护:
                    main.AddStatus(player, StatusId.守护, 0);
                    break;
                case ActionId.解除守护:
                    main.RemoveSourceStatus(player, StatusId.守护);
                    break;
                case ActionId.死斗:
                    main.AddStatus(player, StatusId.死斗, 10, atSource: true);
                    break;
                case ActionId.战栗:
                    main.AddHeal(player, (ushort)Math.Min(ushort.MaxValue, player.MaxHp / 5), atSource: true);
                    main.AddStatus(player, StatusId.战栗, 10, atSource: true);
                    break;
                case ActionId.泰然自若:
                    main.AddHeal(player, 30000, atSource: true);
                    if (player.Level >= 84)
                        main.AddHoTDoT(player, StatusId.泰然自若, 15, 5000, isHealing: true);
                    break;
                case ActionId.复仇:
                    main.AddStatus(player, StatusId.复仇, 15, param: 55);
                    break;
                case ActionId.戮罪:
                    main.AddStatus(player, StatusId.戮罪, 15, param: 100);
                    _讨罪Granted = false;
                    break;
                case ActionId.摆脱:
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                    {
                        main.AddStatus(hit.Target, StatusId.摆脱, 30, breaksOnDamage: true);
                        main.AddHoTDoT(hit.Target, StatusId.持续摆脱, 15, 2500, isHealing: true);
                    }
                    RemoveStatus(player, StatusId.战栗);
                    RemoveStatus(player, player.Level >= 92 ? StatusId.戮罪 : StatusId.复仇);
                    break;
                case ActionId.原初的直觉:
                    main.AddStatus(player, StatusId.原初的直觉, 6, param: 400, atSource: true);
                    break;
                case ActionId.原初的血气:
                    main.AddStatus(player, StatusId.原初的血气, 8, param: 400, atSource: true);
                    main.AddStatus(player, StatusId.原初的血潮, 4);
                    main.AddStatus(player, StatusId.原初的血烟, 20, breaksOnDamage: true);
                    break;
                case ActionId.原初的勇猛:
                    if (!TryGetPartyTarget(player, request, out target))
                        return false;
                    var duration = player.Level >= 82 ? 8 : 6;
                    main.AddStatus(target, StatusId.原初的武猛, duration, param: 100);
                    if (player.Level >= 82)
                    {
                        main.AddStatus(target, StatusId.原初的血潮, 4);
                        main.AddStatus(target, StatusId.原初的血烟, 20, breaksOnDamage: true);
                    }
                    main.AddStatus(target, StatusId.原初的勇猛, duration, param: 400, atSource: true);
                    break;
                default:
                    return null;
            }

            main.AnimationTarget = target;
            return true;
        }

        protected override void OnHolderDamaged(Character player, Character holder, StatusId status, uint value, uint lostHp)
        {
            if (status == StatusId.戮罪)
                Grant讨罪(player, holder);
        }

        protected override void OnStatusExpired(Character player, Character holder, StatusId status, uint value)
        {
            if (status == StatusId.戮罪)
                Grant讨罪(player, holder);
        }

        /// <summary>原初的血气、原初的勇猛和原初的武猛期间，每个被战技命中的目标为持有者回复一次。</summary>
        protected override void OnSourceAction(Character player, Character holder, StatusId status, PlayerActionResult result)
        {
            switch (status)
            {
                case StatusId.原初的直觉:
                case StatusId.原初的血气:
                case StatusId.原初的勇猛:
                case StatusId.原初的武猛:
                    if (result.IsWeaponskill)
                        foreach (var _ in result.DamagedTargets)
                            RestoreHp(holder, 10000);
                    break;
            }
        }

        /// <summary>戮罪首次受伤或到期时施加讨罪，每次戮罪只触发一次。</summary>
        private void Grant讨罪(Character player, Character holder)
        {
            if (_讨罪Granted)
                return;

            _讨罪Granted = true;
            ApplyHoTDoT(player, holder, StatusId.讨罪, 15, 7500, isHealing: true);
        }

        private void AddBeastGauge(ActionEffects packet, Character target, byte amount)
        {
            GainGauge(GetGauge().BeastGauge, amount);
            packet.AddGauge(target, 52, amount, atSource: false);
        }

        private bool SpendBeastGauge(Character player, ActionRequest request, bool requires原初的混沌)
        {
            if (requires原初的混沌)
            {
                if (!RequireStatus(player, request, StatusId.原初的混沌) ||
                    !TrySpendGauge(player, request, GetGauge().BeastGauge, 50))
                    return false;
                RemoveStatus(player, StatusId.原初的混沌);
                return true;
            }

            if (!HasStatus(player, StatusId.原初的解放))
                return TrySpendGauge(player, request, GetGauge().BeastGauge, 50);

            ConsumeStatusStack(player, StatusId.原初的解放);
            if (player.Level < 96)
                return true;
            var stack = TryGetStatus(player, StatusId.原初的搏动, out var 原初的搏动Status) ? 原初的搏动Status.Param + 1 : 1;
            if (stack == 3)
            {
                RemoveStatus(player, StatusId.原初的搏动);
                ApplyStatus(player, StatusId.原初的怒震预备, 30);
            }
            else
                ApplyStatus(player, StatusId.原初的搏动, 30, (ushort)stack);
            return true;
        }

        private static void Extend战场风暴(ActionEffects packet, Character target, float seconds)
        {
            var remaining = TryGetStatus(packet.Caster, StatusId.战场风暴, out var 战场风暴Status) ? 战场风暴Status.RemainingTime : 0;
            packet.AddStatus(target, StatusId.战场风暴, Math.Min(60, remaining + seconds), atSource: true);
        }
    }
}
