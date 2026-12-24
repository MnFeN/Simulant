using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Game.Gauge;
using System;
using System.Collections.Generic;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using static Simulant.Simulation.Runtime.PlayerActions.PlayerActionRules;

namespace Simulant.Simulation.Runtime.PlayerActions.Jobs
{
    [DevState(Job.RDM, DevState.Unchecked)]
    internal sealed class RedMageActions : JobActionsBase<RedMageActions, RedMageGauge, RedMageActions.ActionId, RedMageActions.StatusId>
    {
        internal enum ActionId : uint
        {
            摇荡 = 7503,
            回刺 = 7504,
            赤闪雷 = 7505,
            短兵相接 = 7506,
            赤疾风 = 7507,
            散碎 = 7509,
            赤火炎 = 7510,
            赤飞石 = 7511,
            交击斩 = 7512,
            划圆斩 = 7513,
            赤治疗 = 7514,
            移转 = 7515,
            连攻 = 7516,
            飞刺 = 7517,
            促进 = 7518,
            六分反击 = 7519,
            鼓励 = 7520,
            魔元化 = 7521,
            赤复活 = 7523,
            震荡 = 7524,
            赤核爆 = 7525,
            赤神圣 = 7526,
            魔回刺 = 7527,
            魔交击斩 = 7528,
            魔连攻 = 7529,
            魔划圆斩_一段 = 7530,
            赤震雷 = 16524,
            赤烈风 = 16525,
            冲击 = 16526,
            交剑 = 16527,
            魔续斩 = 16528,
            续斩 = 16529,
            焦热 = 16530,
            赤暴雷 = 25855,
            赤暴风 = 25856,
            抗死 = 25857,
            决断 = 25858,
            魔划圆斩_二段 = 37002,
            魔划圆斩_三段 = 37003,
            激荡 = 37004,
            荆棘环绕 = 37005,
            显贵冲击 = 37006,
            光芒四射 = 37007,
            魔回刺_魔元化 = 45960,
            魔交击斩_魔元化 = 45961,
            魔连攻_魔元化 = 45962
        }

        internal enum StatusId : ushort
        {
            赤火炎预备 = 1234,
            赤飞石预备 = 1235,
            促进 = 1238,
            鼓励_自身 = 1239,
            连续咏唱 = 1249,
            鼓励 = 1297,
            魔元化 = 1971,
            抗死 = 2707,
            魔法剑术 = 3875,
            荆棘环绕预备 = 3876,
            显贵冲击预备 = 3877,
            光芒四射预备 = 3878
        }

        private const byte WeaponAttackType = 2;
        private readonly Random _random = new Random();

        protected override IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays { get; } =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.赤闪雷, StatusId.赤火炎预备)] = 0,
                [(ActionId.赤疾风, StatusId.赤飞石预备)] = 0,
                [(ActionId.促进, StatusId.促进)] = 0,
                [(ActionId.促进, StatusId.显贵冲击预备)] = 0,
                [(ActionId.鼓励, StatusId.鼓励)] = true,
                [(ActionId.鼓励, StatusId.荆棘环绕预备)] = 0,
                [(ActionId.魔元化, StatusId.魔元化)] = 0,
                [(ActionId.魔元化, StatusId.魔法剑术)] = 0,
                [(ActionId.魔元化, StatusId.光芒四射预备)] = 0,
                [(ActionId.赤核爆, StatusId.赤火炎预备)] = 0,
                [(ActionId.赤神圣, StatusId.赤飞石预备)] = 0,
                [(ActionId.赤暴雷, StatusId.赤火炎预备)] = 0,
                [(ActionId.赤暴风, StatusId.赤飞石预备)] = 0,
                [(ActionId.抗死, StatusId.抗死)] = 0
            };

        protected override IReadOnlyDictionary<ActionId, float> SpecialAnimationLocks { get; } =
            new Dictionary<ActionId, float>
            {
                [ActionId.移转] = 0.8f,
            };

        private RedMageActions()
        {
        }

        internal override void OnSimStart()
        {
            var gauge = GetGauge();
            gauge.WhiteMana.Set(0);
            gauge.BlackMana.Set(0);
            gauge.ManaStacks.Set(0);
        }

        internal override void OnSimEnd(bool canWritePlayerState)
        {
        }

        internal override bool TryHandleAction(Character player, ActionRequest request)
        {
            var action = (ActionId)request.ActionId;
            if (!Enum.IsDefined(typeof(ActionId), action))
                return false;

            var target = player;
            var effects = new List<ActionEffect>();
            (Character Target, List<ActionEffect> Effects)[] hits = null;
            var category = GetAction(request).ActionCategory.RowId;
            var mpCost = 0;
            if (category == 2 && !TryGetMpCost(player, request, out mpCost))
                return true;

            var continueManaStacks = false;
            switch (action)
            {
                case ActionId.摇荡:
                case ActionId.震荡:
                case ActionId.激荡:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    AddMana(effects, 2, 2);
                    AddWeaponCombo(effects, action);
                    break;
                case ActionId.赤闪雷:
                case ActionId.赤暴雷:
                case ActionId.赤疾风:
                case ActionId.赤暴风:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    var black = action == ActionId.赤闪雷 || action == ActionId.赤暴雷;
                    AddMana(effects, black ? (byte)0 : (byte)6, black ? (byte)6 : (byte)0);
                    if (request.CastProc == ActionManager.CastTimeProc.Acceleration || _random.Next(2) == 0)
                        AddSourceStatus(player, effects, black ? StatusId.赤火炎预备 : StatusId.赤飞石预备, 30);
                    AddWeaponCombo(effects, action);
                    break;
                case ActionId.赤火炎:
                case ActionId.赤飞石:
                    var proc = action == ActionId.赤火炎 ? StatusId.赤火炎预备 : StatusId.赤飞石预备;
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, proc))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    AddMana(effects, action == ActionId.赤飞石 ? (byte)5 : (byte)0,
                        action == ActionId.赤火炎 ? (byte)5 : (byte)0);
                    AddWeaponCombo(effects, action);
                    RemoveStatus(player, proc);
                    break;
                case ActionId.散碎:
                case ActionId.冲击:
                case ActionId.赤震雷:
                case ActionId.赤烈风:
                case ActionId.显贵冲击:
                    if (!TryGetEnemy(player, request, out target) ||
                        action == ActionId.显贵冲击 && !RequireStatus(player, request, StatusId.显贵冲击预备))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType,
                        decayPercent: action == ActionId.显贵冲击 ? (byte)55 : (byte)0, selectedTarget: target);
                    if (hits.Length != 0)
                    {
                        var first = hits[0].Effects;
                        switch (action)
                        {
                            case ActionId.赤震雷:
                                AddMana(first, 0, 7);
                                break;
                            case ActionId.赤烈风:
                                AddMana(first, 7, 0);
                                break;
                            default:
                                AddMana(first, 3, 3);
                                break;
                        }
                        AddWeaponCombo(first, action);
                    }
                    if (action == ActionId.显贵冲击)
                        RemoveStatus(player, StatusId.显贵冲击预备);
                    break;
                case ActionId.回刺:
                case ActionId.交击斩:
                case ActionId.连攻:
                case ActionId.续斩:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    if (action == ActionId.回刺)
                        AddWeaponCombo(effects, action);
                    else if (action == ActionId.交击斩 && HasCombo(ActionId.回刺) ||
                        action == ActionId.连攻 && HasCombo(ActionId.交击斩))
                        AddWeaponCombo(effects, action, comboSucceeded: true);
                    break;
                case ActionId.魔回刺:
                case ActionId.魔回刺_魔元化:
                case ActionId.魔交击斩:
                case ActionId.魔交击斩_魔元化:
                case ActionId.魔连攻:
                case ActionId.魔连攻_魔元化:
                case ActionId.魔续斩:
                    var firstStrike = action == ActionId.魔回刺 || action == ActionId.魔回刺_魔元化;
                    var secondStrike = action == ActionId.魔交击斩 || action == ActionId.魔交击斩_魔元化;
                    var manaCost = firstStrike ? (byte)20 : action == ActionId.魔续斩 ? (byte)5 : (byte)15;
                    if (!TryGetEnemy(player, request, out target) || !SpendMana(player, request, manaCost, action != ActionId.魔续斩))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    if (firstStrike || secondStrike && HasCombo(ActionId.回刺) ||
                        action != ActionId.魔续斩 && !secondStrike && HasCombo(ActionId.交击斩))
                    {
                        AddManaStack(effects);
                        AddWeaponCombo(effects, firstStrike ? ActionId.回刺 : secondStrike ? ActionId.交击斩 : action,
                            comboSucceeded: !firstStrike);
                        continueManaStacks = true;
                    }
                    break;
                case ActionId.划圆斩:
                case ActionId.魔划圆斩_一段:
                case ActionId.魔划圆斩_二段:
                case ActionId.魔划圆斩_三段:
                    var 一段 = action == ActionId.魔划圆斩_一段;
                    if (!TryGetEnemy(player, request, out target) ||
                        action != ActionId.划圆斩 && !SpendMana(player, request, 一段 ? (byte)20 : (byte)15))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target);
                    if (hits.Length != 0 && (一段 ||
                        action == ActionId.魔划圆斩_二段 && HasCombo(ActionId.魔划圆斩_一段) ||
                        action == ActionId.魔划圆斩_三段 && HasCombo(ActionId.魔划圆斩_二段)))
                    {
                        AddManaStack(hits[0].Effects);
                        AddWeaponCombo(hits[0].Effects, action, comboSucceeded: !一段);
                        continueManaStacks = true;
                    }
                    break;
                case ActionId.赤核爆:
                case ActionId.赤神圣:
                    if (!TryGetEnemy(player, request, out target) || !TrySpendGauge(player, request, GetGauge().ManaStacks, 3))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 55, selectedTarget: target);
                    if (hits.Length != 0)
                    {
                        var first = hits[0].Effects;
                        var gauge = GetGauge();
                        var fire = action == ActionId.赤核爆;
                        var weakerMana = fire ? gauge.BlackMana.Get() < gauge.WhiteMana.Get() : gauge.WhiteMana.Get() < gauge.BlackMana.Get();
                        if (weakerMana || _random.Next(5) == 0)
                            AddSourceStatus(player, first, fire ? StatusId.赤火炎预备 : StatusId.赤飞石预备, 30);
                        AddMana(first, fire ? (byte)0 : (byte)11, fire ? (byte)11 : (byte)0);
                    }
                    foreach (var hit in hits)
                        AddWeaponCombo(hit.Effects, action);
                    break;
                case ActionId.焦热:
                case ActionId.决断:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    if (!(action == ActionId.焦热 ? HasCombo(ActionId.赤核爆) || HasCombo(ActionId.赤神圣) : HasCombo(ActionId.焦热)))
                    {
                        player.RejectActionResult(request, 572);
                        return true;
                    }
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 55, selectedTarget: target);
                    if (hits.Length != 0)
                    {
                        AddMana(hits[0].Effects, 4, 4);
                        AddWeaponCombo(hits[0].Effects, action, comboSucceeded: true);
                    }
                    break;
                case ActionId.短兵相接:
                case ActionId.移转:
                case ActionId.交剑:
                case ActionId.飞刺:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    break;
                case ActionId.六分反击:
                case ActionId.荆棘环绕:
                case ActionId.光芒四射:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    if (action != ActionId.六分反击)
                    {
                        var ready = action == ActionId.荆棘环绕 ? StatusId.荆棘环绕预备 : StatusId.光芒四射预备;
                        if (!RequireStatus(player, request, ready))
                            return true;
                        RemoveStatus(player, ready);
                    }
                    hits = AddAreaDamage(player, request, WeaponAttackType,
                        decayPercent: action == ActionId.六分反击 ? (byte)0 : (byte)55, selectedTarget: target);
                    break;
                case ActionId.促进:
                    AddSelfStatus(player, effects, StatusId.促进, 20);
                    if (player.Level >= 96)
                        AddSourceStatus(player, effects, StatusId.显贵冲击预备, 30);
                    break;
                case ActionId.鼓励:
                    hits = CreateHits(GetPartyInRange(player, request));
                    foreach (var hit in hits)
                    {
                        if (hit.Target.Identity == player.Identity)
                        {
                            AddSelfStatus(player, hit.Effects, StatusId.鼓励_自身, 20, effectParam: 10);
                            if (player.Level >= 92)
                                AddSourceStatus(player, hit.Effects, StatusId.荆棘环绕预备, 30);
                        }
                        else
                            AddTargetStatus(player, hit.Target, hit.Effects, StatusId.鼓励, 20, effectParam: 5);
                    }
                    break;
                case ActionId.魔元化:
                    AddSelfStatus(player, effects, StatusId.魔元化, 30);
                    AddSourceStatus(player, effects, StatusId.魔法剑术, 30, param: 3);
                    if (player.Level >= 100)
                        AddSourceStatus(player, effects, StatusId.光芒四射预备, 30);
                    GetGauge().ManaStacks.Set(0);
                    AddWeaponCombo(effects, action);
                    break;
                case ActionId.抗死:
                    hits = CreateHits(GetPartyInRange(player, request));
                    foreach (var hit in hits)
                        AddTargetStatus(player, hit.Target, hit.Effects, StatusId.抗死, 10, effectParam: 0x5F6);
                    break;
                case ActionId.赤治疗:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return true;
                    AddHealing(effects, 8750);
                    AddWeaponCombo(effects, action);
                    break;
                case ActionId.赤复活:
                    if (!TryGetPartyTarget(player, request, out target, dead: true))
                        return true;
                    OfferRaise(player, target, effects, action);
                    break;
            }

            if (category == 2 || category == 3)
            {
                if (!continueManaStacks)
                    GetGauge().ManaStacks.Set(0);
                if (request.RequiresCast)
                    ApplyStatus(player, StatusId.连续咏唱, 15);
                else if (request.CastProc != ActionManager.CastTimeProc.Acceleration && HasStatus(player, StatusId.连续咏唱))
                    RemoveStatus(player, StatusId.连续咏唱);
                if (request.CastProc == ActionManager.CastTimeProc.Acceleration)
                    RemoveStatus(player, StatusId.促进);
            }
            ChangeMp(player, -mpCost);
            ResolvePlayerAction(player, request, target, effects, hits);
            return true;
        }

        private void AddMana(List<ActionEffect> effects, byte white, byte black)
        {
            var gauge = GetGauge();
            var balance = gauge.WhiteMana.Get() - gauge.BlackMana.Get();
            if (balance > 30)
                black /= 2;
            else if (balance < -30)
                white /= 2;
            GainGauge(gauge.WhiteMana, white);
            GainGauge(gauge.BlackMana, black);
            // 7.58 的魔元结算在同一个效果项中携带白魔元、黑魔元。
            AddGaugeEffect(effects, 186, white, secondaryAmount: black);
        }

        private void AddManaStack(List<ActionEffect> effects)
        {
            GainGauge(GetGauge().ManaStacks, 1, 3);
            AddGaugeEffect(effects, 272, 1);
        }

        private bool SpendMana(Character player, ActionRequest request, byte amount, bool allowFree = true)
        {
            if (allowFree && HasStatus(player, StatusId.魔法剑术))
            {
                ConsumeStatusStack(player, StatusId.魔法剑术);
                return true;
            }

            var gauge = GetGauge();
            var white = gauge.WhiteMana.Get();
            var black = gauge.BlackMana.Get();
            if (white < amount || black < amount)
            {
                player.RejectActionResult(request, 572);
                return false;
            }

            gauge.WhiteMana.Set((byte)(white - amount));
            gauge.BlackMana.Set((byte)(black - amount));
            return true;
        }
    }
}
