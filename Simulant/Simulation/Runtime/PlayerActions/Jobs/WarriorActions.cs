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
            暴风碎 = 45,
            飞斧 = 46,
            守护 = 48,
            战嚎 = 52,
            裂石飞环 = 3549,
            地毁人亡 = 3550,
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
            [KeepOnSimStart]
            守护 = 91,
            死斗 = 409,
            原初的解放 = 1177,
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

        private WarriorActions()
        {
        }

        internal override void OnSimStart() => GetGauge().BeastGauge.Set(0);

        internal override void OnSimEnd(bool canWritePlayerState)
        {
        }

        internal override bool TryHandleAction(Character player, ActionRequest request)
        {
            var target = player;
            var effects = new List<ActionEffect>();
            (Character Target, List<ActionEffect> Effects)[] hits = null;
            var action = (ActionId)request.ActionId;
            switch (action)
            {
                case ActionId.重劈:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    AddWeaponCombo(effects, action);
                    break;
                case ActionId.凶残裂:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    if (HasCombo(ActionId.重劈))
                    {
                        AddBeastGauge(effects, 10);
                        AddWeaponCombo(effects, action, comboSucceeded: true);
                    }
                    break;
                case ActionId.暴风斩:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    if (HasCombo(ActionId.凶残裂))
                    {
                        AddBeastGauge(effects, 20);
                        AddHealing(effects, 6250, atSource: true);
                        AddWeaponCombo(effects, action, comboSucceeded: true);
                    }
                    break;
                case ActionId.暴风碎:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    if (HasCombo(ActionId.凶残裂))
                    {
                        AddBeastGauge(effects, 10);
                        Extend战场风暴(player, effects, 30);
                        AddWeaponCombo(effects, action, comboSucceeded: true);
                    }
                    break;
                case ActionId.超压斧:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    if (hits.Length != 0)
                        AddWeaponCombo(hits[0].Effects, action);
                    break;
                case ActionId.秘银暴风:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    if (hits.Length != 0 && HasCombo(ActionId.超压斧))
                    {
                        AddBeastGauge(hits[0].Effects, 20);
                        Extend战场风暴(player, hits[0].Effects, 30);
                        AddWeaponCombo(hits[0].Effects, action, comboSucceeded: true);
                    }
                    break;
                case ActionId.战嚎:
                    AddBeastGauge(effects, 50);
                    AddSelfStatus(player, effects, StatusId.原初的混沌, 30);
                    break;
                case ActionId.原初的解放:
                    AddSourceStatus(player, effects, StatusId.原初的解放, 15, param: 3);
                    AddSourceStatus(player, effects, StatusId.蛮荒崩裂预备, 30);
                    AddSourceStatus(player, effects, StatusId.原初的觉悟, 15);
                    if (HasStatus(player, StatusId.战场风暴))
                        Extend战场风暴(player, effects, 10);
                    break;
                case ActionId.裂石飞环:
                case ActionId.狂魂:
                    if (!TryGetEnemy(player, request, out target) || !SpendBeastGauge(player, request, action == ActionId.狂魂))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    ReduceCooldown(ActionId.战嚎, 5);
                    break;
                case ActionId.地毁人亡:
                case ActionId.混沌旋风:
                    if (!SpendBeastGauge(player, request, action == ActionId.混沌旋风))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    ReduceCooldown(ActionId.战嚎, 5);
                    break;
                case ActionId.蛮荒崩裂:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.蛮荒崩裂预备))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 50, selectedTarget: target);
                    AddSourceStatus(player, hits[0].Effects, StatusId.尽毁预备, 20);
                    RemoveStatus(player, StatusId.蛮荒崩裂预备);
                    break;
                case ActionId.尽毁:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.尽毁预备))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 50, selectedTarget: target);
                    RemoveStatus(player, StatusId.尽毁预备);
                    break;
                case ActionId.原初的怒震:
                    if (!RequireStatus(player, request, StatusId.原初的怒震预备))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 50);
                    RemoveStatus(player, StatusId.原初的怒震预备);
                    break;
                case ActionId.飞斧:
                case ActionId.动乱:
                case ActionId.猛攻:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    break;
                case ActionId.群山隆起:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    break;
                case ActionId.守护:
                    AddSelfStatus(player, effects, StatusId.守护, 0);
                    break;
                case ActionId.解除守护:
                    RemoveSourceStatus(player, effects, StatusId.守护);
                    break;
                case ActionId.死斗:
                    AddSourceStatus(player, effects, StatusId.死斗, 10);
                    break;
                case ActionId.战栗:
                    AddHealing(effects, (ushort)Math.Min(ushort.MaxValue, player.MaxHP / 5), atSource: true);
                    AddSourceStatus(player, effects, StatusId.战栗, 10);
                    break;
                case ActionId.泰然自若:
                    AddHealing(effects, 30000, atSource: true);
                    AddHoTDoT(player, player, effects, StatusId.泰然自若, 15, 5000, isHealing: true);
                    break;
                case ActionId.戮罪:
                    AddSelfStatus(player, effects, StatusId.戮罪, 15, param: 100);
                    var regenGranted = false;
                    Action<Character> grantRegen = member =>
                    {
                        if (regenGranted)
                            return;

                        regenGranted = true;
                        ApplyHoTDoT(player, member, StatusId.讨罪, 15, 7500, isHealing: true);
                    };
                    ObserveStatus(player, StatusId.戮罪, onDamage: (member, _) => grantRegen(member), onExpire: grantRegen);
                    break;
                case ActionId.摆脱:
                    hits = CreateHits(GetPartyInRange(player, request));
                    foreach (var hit in hits)
                    {
                        AddTargetStatus(player, hit.Target, hit.Effects, StatusId.摆脱, 30, breaksOnDamage: true);
                        AddHoTDoT(player, hit.Target, hit.Effects, StatusId.持续摆脱, 15, 2500, isHealing: true);
                    }
                    RemoveStatus(player, StatusId.战栗);
                    RemoveStatus(player, StatusId.戮罪);
                    break;
                case ActionId.原初的血气:
                    AddSourceStatus(player, effects, StatusId.原初的血气, 8, param: 400);
                    AddSelfStatus(player, effects, StatusId.原初的血潮, 4);
                    AddSelfStatus(player, effects, StatusId.原初的血烟, 20, breaksOnDamage: true);
                    ObserveWeaponskillHealing(player, player, StatusId.原初的血气);
                    break;
                case ActionId.原初的勇猛:
                    if (!TryGetPartyTarget(player, request, out target))
                        return true;
                    AddTargetStatus(player, target, effects, StatusId.原初的武猛, 8, param: 100);
                    AddTargetStatus(player, target, effects, StatusId.原初的血潮, 4);
                    AddTargetStatus(player, target, effects, StatusId.原初的血烟, 20, breaksOnDamage: true);
                    AddSourceStatus(player, effects, StatusId.原初的勇猛, 8, param: 400);
                    ObserveWeaponskillHealing(player, player, StatusId.原初的勇猛);
                    ObserveWeaponskillHealing(player, target, StatusId.原初的武猛);
                    break;
                default:
                    return false;
            }

            ResolvePlayerAction(player, request, target, effects, hits);
            return true;
        }

        private void AddBeastGauge(List<ActionEffect> effects, byte amount)
        {
            GainGauge(GetGauge().BeastGauge, amount);
            AddGaugeEffect(effects, 52, amount, atSource: false);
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

        private static void Extend战场风暴(Character player, List<ActionEffect> effects, float seconds)
        {
            var remaining = TryGetStatus(player, StatusId.战场风暴, out var 战场风暴Status) ? 战场风暴Status.RemainingTime : 0;
            AddSourceStatus(player, effects, StatusId.战场风暴, Math.Min(60, remaining + seconds));
        }

        private static void ObserveWeaponskillHealing(Character player, Character target, StatusId status)
        {
            ObserveStatus(target, status, player, onAction: (member, result) =>
            {
                if (result.IsWeaponskill)
                    foreach (var _ in result.DamagedTargets)
                        RestoreHp(member, 10000);
            });
        }
    }
}
