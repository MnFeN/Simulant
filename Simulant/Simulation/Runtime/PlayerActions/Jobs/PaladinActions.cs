using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Game.Gauge;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using static Simulant.Simulation.Runtime.PlayerActions.PlayerActionRules;
using static Simulant.Utils.Maths;

namespace Simulant.Simulation.Runtime.PlayerActions.Jobs
{
    [DevState(Job.PLD, DevState.Checked)]
    internal sealed class PaladinActions : JobActionsBase<PaladinActions, PaladinGauge, PaladinActions.ActionId, PaladinActions.StatusId>
    {
        internal enum ActionId : uint
        {
            先锋剑 = 9,
            暴乱剑 = 15,
            盾牌猛击 = 16,
            预警 = 17,
            战逃反应 = 20,
            壁垒 = 22,
            厄运流转 = 23,
            投盾 = 24,
            保护 = 27,
            钢铁信念 = 28,
            深奥之灵 = 29,
            神圣领域 = 30,
            沥血剑 = 3538,
            王权剑 = 3539,
            圣光幕帘 = 3540,
            深仁厚泽 = 3541,
            盾阵 = 3542,
            全蚀斩 = 7381,
            干预 = 7382,
            安魂祈祷 = 7383,
            圣灵 = 7384,
            武装戍卫 = 7385,
            日珥斩 = 16457,
            圣环 = 16458,
            悔罪 = 16459,
            赎罪剑 = 16460,
            调停 = 16461,
            圣盾阵 = 25746,
            偿赎剑 = 25747,
            信念之剑 = 25748,
            真理之剑 = 25749,
            英勇之剑 = 25750,
            解除钢铁信念 = 32065,
            祈告剑 = 36918,
            葬送剑 = 36919,
            极致防御 = 36920,
            绝对统治 = 36921,
            荣耀之剑 = 36922
        }

        internal enum StatusId : ushort
        {
            预警 = 74,
            战逃反应 = 76,
            壁垒 = 77,
            [KeepOnSimStart]
            钢铁信念 = 79,
            保护 = 80,
            被保护 = 81,
            神圣领域 = 82,
            厄运流转 = 248,
            干预 = 1174,
            武装戍卫 = 1175,
            武装 = 1176,
            圣光幕帘 = 1362,
            安魂祈祷 = 1368,
            赎罪剑预备 = 1902,
            神圣魔法效果提高 = 2673,
            盾阵 = 1856,
            圣盾阵 = 2674,
            骑士的坚守 = 2675,
            骑士的加护 = 2676,
            悔罪预备 = 3019,
            祈告剑预备 = 3827,
            葬送剑预备 = 3828,
            极致防御 = 3829,
            极致护盾 = 3830,
            荣耀之剑预备 = 3831,
            沥血剑预备 = 3847
        }

        // 技能表以 -1 表示使用武器伤害类型，骑士剑技使用斩击。
        private const byte WeaponAttackType = 1;
        private const ushort SpellHealing = 10000;
        private const ushort ClemencyHealing = 25000;

        private readonly StationaryStatus<StatusId> _武装戍卫 = new StationaryStatus<StatusId>(StatusId.武装戍卫, interval: 1);
        private ActionArea _武装戍卫Area;
        private SimScheduledAction _悔罪ComboExpiry;

        protected override IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays { get; } =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.战逃反应, StatusId.沥血剑预备)] = 0,
                [(ActionId.壁垒, StatusId.壁垒)] = 0,
                [(ActionId.厄运流转, StatusId.厄运流转)] = true,
                [(ActionId.神圣领域, StatusId.神圣领域)] = 0,
                [(ActionId.王权剑, StatusId.赎罪剑预备)] = 0,
                [(ActionId.王权剑, StatusId.神圣魔法效果提高)] = 0,
                [(ActionId.圣光幕帘, StatusId.圣光幕帘)] = 0,
                [(ActionId.日珥斩, StatusId.神圣魔法效果提高)] = 0,
                [(ActionId.赎罪剑, StatusId.祈告剑预备)] = 0,
                [(ActionId.圣盾阵, StatusId.圣盾阵)] = 0,
                [(ActionId.圣盾阵, StatusId.骑士的坚守)] = 0,
                [(ActionId.圣盾阵, StatusId.骑士的加护)] = 0,
                [(ActionId.英勇之剑, StatusId.荣耀之剑预备)] = 0,
                [(ActionId.祈告剑, StatusId.葬送剑预备)] = 0,
                [(ActionId.安魂祈祷, StatusId.安魂祈祷)] = 0,
                [(ActionId.安魂祈祷, StatusId.悔罪预备)] = 0,
                [(ActionId.绝对统治, StatusId.安魂祈祷)] = 0,
                [(ActionId.绝对统治, StatusId.悔罪预备)] = 0
            };

        private PaladinActions()
        {
        }

        internal override void OnSimStart() => GetGauge().OathGauge.Set(100);

        internal override void OnSimEnd(bool canWritePlayerState)
        {
            _武装戍卫.Reset();
            _悔罪ComboExpiry = null;
            if (canWritePlayerState)
                Clear悔罪Combo(GetGauge());
        }

        internal override void OnUpdate(Character player) => _武装戍卫.Update(player);

        protected override bool? BuildAction(ActionEffects main, ActionEffectPackets packets)
        {
            var player = main.Caster;
            var request = main.Request;
            var target = player;
            var action = (ActionId)main.ActionId;
            switch (action)
            {
                case ActionId.先锋剑:
                    if (!TryGetEnemy(player, request, out target))
                        return false;

                    main.AddDamage(target, WeaponAttackType);
                    main.AddCombo(target);
                    Set悔罪ComboStep(player, 0);
                    break;
                case ActionId.暴乱剑:
                    if (!TryGetEnemy(player, request, out target))
                        return false;

                    main.AddDamage(target, WeaponAttackType);
                    if (HasCombo(ActionId.先锋剑))
                    {
                        main.AddMpRecovery(target, 1000);
                        main.AddCombo(target, succeeded: true);
                    }
                    Set悔罪ComboStep(player, 0);
                    break;
                case ActionId.王权剑:
                    if (!TryGetEnemy(player, request, out target))
                        return false;

                    main.AddDamage(target, WeaponAttackType);
                    if (HasCombo(ActionId.暴乱剑))
                    {
                        main.AddStatus(target, StatusId.赎罪剑预备, 30, atSource: true);
                        main.AddStatus(target, StatusId.神圣魔法效果提高, 30, atSource: true);
                        main.AddCombo(target, succeeded: true);
                    }
                    Set悔罪ComboStep(player, 0);
                    break;
                case ActionId.全蚀斩:
                case ActionId.日珥斩:
                    var comboTargets = GetAreaEnemyTargets(player, request);
                    main.AddDamage(comboTargets, WeaponAttackType);
                    if (comboTargets.Length != 0)
                    {
                        var first = comboTargets[0];
                        if (action == ActionId.全蚀斩)
                            main.AddCombo(first);
                        else if (HasCombo(ActionId.全蚀斩))
                        {
                            main.AddMpRecovery(first, 1000);
                            main.AddStatus(first, StatusId.神圣魔法效果提高, 30, atSource: true);
                            main.AddCombo(first, succeeded: true);
                        }
                    }
                    Set悔罪ComboStep(player, 0);
                    break;
                case ActionId.调停:
                case ActionId.投盾:
                    if (!TryGetEnemy(player, request, out target))
                        return false;

                    main.AddDamage(target, WeaponAttackType);
                    break;
                case ActionId.盾牌猛击:
                    if (!TryGetEnemyInRange(player, request, out target))
                        return false;

                    main.AddDamage(target, WeaponAttackType);
                    GeneralActions.AddControlStatus(main, target, GeneralActions.StatusId.眩晕, 6);
                    var combo = ActionManager.Instance.Combo;
                    combo.Timer.Set(0);
                    combo.Action.Set(0);
                    Set悔罪ComboStep(player, 0);
                    break;
                case ActionId.战逃反应:
                    main.AddStatus(player, StatusId.战逃反应, 20, effectParam: 25);
                    main.AddStatus(player, StatusId.沥血剑预备, 30, atSource: true);
                    break;
                case ActionId.沥血剑:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.沥血剑预备))
                        return false;

                    main.AddDamage(target, WeaponAttackType);
                    main.AfterResolution = _ => RemoveStatus(player, StatusId.沥血剑预备);
                    break;
                case ActionId.赎罪剑:
                    return Build赎罪Combo(main, StatusId.赎罪剑预备, StatusId.祈告剑预备);
                case ActionId.祈告剑:
                    return Build赎罪Combo(main, StatusId.祈告剑预备, StatusId.葬送剑预备);
                case ActionId.葬送剑:
                    return Build赎罪Combo(main, StatusId.葬送剑预备);
                case ActionId.深奥之灵:
                case ActionId.偿赎剑:
                    if (!TryGetEnemy(player, request, out target))
                        return false;

                    if (action == ActionId.深奥之灵)
                        main.AddDamage(target, WeaponAttackType);
                    else
                        main.AddDamage(GetAreaEnemyTargets(player, request, target), WeaponAttackType);
                    main.AddMpRecovery(target, 500);
                    break;
                case ActionId.厄运流转:
                    var dotTargets = GetAreaEnemyTargets(player, request);
                    main.AddDamage(dotTargets, WeaponAttackType);
                    main.AddDamageOverTime(dotTargets, StatusId.厄运流转, 15, 10000);
                    break;
                case ActionId.安魂祈祷:
                case ActionId.绝对统治:
                    if (!TryGetEnemy(player, request, out target))
                        return false;

                    if (action == ActionId.安魂祈祷)
                        main.AddDamage(target, WeaponAttackType);
                    else
                        main.AddDamage(GetAreaEnemyTargets(player, request, target), WeaponAttackType);
                    main.AddStatus(target, StatusId.安魂祈祷, 30, param: 4, atSource: true);
                    main.AddStatus(target, StatusId.悔罪预备, 30, atSource: true);
                    break;
                case ActionId.深仁厚泽:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true) ||
                        !TryGetMpCost(player, request, out var clemencyCost))
                        return false;

                    main.AddHeal(target, ClemencyHealing);
                    if (target.Identity != player.Identity)
                        main.AddHeal(target, ClemencyHealing / 2, atSource: true);
                    ChangeMp(player, -clemencyCost);
                    ConsumeHolySpellProc(player, request);
                    break;
                case ActionId.圣灵:
                    if (!TryGetEnemySpell(player, request, out target, out var spiritCost))
                        return false;

                    main.AddDamage(target, WeaponAttackType);
                    if (player.Level >= 84)
                        main.AddHeal(target, SpellHealing, atSource: true);
                    ChangeMp(player, -spiritCost);
                    ConsumeHolySpellProc(player, request);
                    break;
                case ActionId.圣环:
                    if (!TryGetMpCost(player, request, out var circleCost))
                        return false;

                    var circleTargets = GetAreaEnemyTargets(player, request);
                    main.AddDamage(circleTargets, WeaponAttackType);
                    if (player.Level >= 84 && circleTargets.Length != 0)
                        main.AddHeal(circleTargets[0], SpellHealing, atSource: true);
                    ChangeMp(player, -circleCost);
                    ConsumeHolySpellProc(player, request);
                    break;
                case ActionId.悔罪:
                    return Build悔罪Combo(main, expectedStep: 0, nextStep: player.Level >= 90 ? (byte)1 : (byte)0);
                case ActionId.信念之剑:
                    return Build悔罪Combo(main, expectedStep: 1, nextStep: 2);
                case ActionId.真理之剑:
                    return Build悔罪Combo(main, expectedStep: 2, nextStep: 3);
                case ActionId.英勇之剑:
                    return Build悔罪Combo(main, expectedStep: 3, nextStep: 0);
                case ActionId.荣耀之剑:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.荣耀之剑预备))
                        return false;

                    main.AddDamage(GetAreaEnemyTargets(player, request, target), WeaponAttackType);
                    main.AfterResolution = _ => RemoveStatus(player, StatusId.荣耀之剑预备);
                    break;
                case ActionId.神圣领域:
                    main.AddStatus(player, StatusId.神圣领域, 10);
                    break;
                case ActionId.壁垒:
                    main.AddStatus(player, StatusId.壁垒, 10, effectParam: 100, atSource: true);
                    break;
                case ActionId.武装戍卫:
                    _武装戍卫Area = ActionArea.Cone(GetAction(request).EffectRange, 120);
                    _武装戍卫.ApplyAfterAction(main, player, 18, param: 0x1444, effectParam: 100);
                    break;
                case ActionId.预警:
                    main.AddStatus(player, StatusId.预警, 15, effectParam: 0xE2);
                    break;
                case ActionId.极致防御:
                    main.AddStatus(player, StatusId.极致防御, 15, effectParam: 0xD8);
                    main.AddStatus(player, StatusId.极致护盾, 15, breaksOnDamage: true);
                    break;
                case ActionId.圣光幕帘:
                    var party = GetPartyInRange(player, request).ToArray();
                    main.AddStatus(party, StatusId.圣光幕帘, 30, breaksOnDamage: true);
                    if (player.Level >= 88)
                        main.AddHeal(party, SpellHealing);
                    break;
                case ActionId.钢铁信念:
                    main.AddStatus(player, StatusId.钢铁信念, 0, effectParam: 40);
                    break;
                case ActionId.解除钢铁信念:
                    RemoveSourceStatus(player, main.EffectsFor(player), StatusId.钢铁信念);
                    break;
                case ActionId.盾阵:
                case ActionId.圣盾阵:
                    if (!TrySpendOath(player, request))
                        return false;

                    if (action == ActionId.盾阵)
                    {
                        main.AddStatus(player, StatusId.盾阵, 6, effectParam: 0xF1, atSource: true);
                        break;
                    }
                    main.AddStatus(player, StatusId.圣盾阵, 8, effectParam: 0xF1, atSource: true);
                    main.AddStatus(player, StatusId.骑士的坚守, 4, effectParam: 0xF1, atSource: true);
                    main.AddStatus(player, StatusId.骑士的加护, 12, atSource: true);
                    break;
                case ActionId.干预:
                    if (!TryGetPartyTarget(player, request, out target) || !TrySpendOath(player, request))
                        return false;

                    // 铁壁、预警或极致防御生效时，干预减伤由 10% 增至 20%。
                    var enhanced = HasStatus(player, GeneralActions.StatusId.铁壁) || HasStatus(player, StatusId.预警) ||
                        HasStatus(player, StatusId.极致防御);
                    main.AddStatus(target, StatusId.干预, player.Level >= 82 ? 8 : 6, effectParam: enhanced ? (ushort)0xEC : (ushort)0xF6);
                    if (player.Level < 82)
                        break;
                    main.AddStatus(target, StatusId.骑士的坚守, 4, effectParam: 0xF6);
                    main.AddStatus(target, StatusId.骑士的加护, 12);
                    break;
                case ActionId.保护:
                    if (!TryGetPartyTarget(player, request, out target) || !TrySpendOath(player, request))
                        return false;

                    main.AddStatus(target, StatusId.被保护, 12);
                    main.AddStatus(target, StatusId.保护, 12, atSource: true);
                    break;
                default:
                    return null;
            }

            main.AnimationTarget = target;
            return true;
        }

        protected override void OnStatusApplied(Character player, Character holder, StatusId status)
        {
            if (status != StatusId.武装戍卫)
                return;

            _武装戍卫.OnApplied(player);
            Refresh武装戍卫(player, _武装戍卫Area);
        }

        protected override void OnStatusTick(Character player, Character holder, StatusId status)
        {
            if (status == StatusId.武装戍卫 && _武装戍卫.Tick(player))
                Refresh武装戍卫(player, _武装戍卫Area);
        }

        protected override void OnStatusExpired(Character player, Character holder, StatusId status, uint value)
        {
            if (status == StatusId.武装戍卫)
                _武装戍卫.Reset();
        }

        protected override void OnSourceAction(Character player, Character holder, StatusId status, PlayerActionResult result)
        {
            if (status == StatusId.武装戍卫)
                _武装戍卫.OnSourceAction(player, result);
        }

        private static bool Build赎罪Combo(ActionEffects packet, StatusId required, StatusId next = 0)
        {
            var player = packet.Caster;
            var request = packet.Request;
            if (!TryGetEnemy(player, request, out var target) || !RequireStatus(player, request, required))
                return false;

            packet.AnimationTarget = target;
            packet.AddDamage(target, WeaponAttackType);
            packet.AddMpRecovery(target, 400);
            if (next != 0)
                packet.AddStatus(target, next, 30, atSource: true);
            packet.AfterResolution = _ => RemoveStatus(player, required);
            return true;
        }

        private bool Build悔罪Combo(ActionEffects packet, byte expectedStep, byte nextStep)
        {
            var player = packet.Caster;
            var request = packet.Request;
            if (!TryGetEnemySpell(player, request, out var target, out var mpCost))
                return false;
            if (expectedStep == 0 ? !RequireStatus(player, request, StatusId.悔罪预备)
                : !Require悔罪ComboStep(player, request, expectedStep))
                return false;

            packet.AnimationTarget = target;
            packet.AddDamage(GetAreaEnemyTargets(player, request, target), WeaponAttackType);
            if (player.Level >= 84)
                packet.AddHeal(target, SpellHealing, atSource: true);
            ChangeMp(player, -mpCost);
            ConsumeStatusStack(player, StatusId.安魂祈祷);
            if (expectedStep == 0)
                RemoveStatus(player, StatusId.悔罪预备);
            if (player.Level >= 100 && nextStep == 0)
                packet.AddStatus(target, StatusId.荣耀之剑预备, 30, atSource: true);
            Set悔罪ComboStep(player, nextStep);
            return true;
        }

        private static void Refresh武装戍卫(Character player, ActionArea area)
        {
            var origin = player.Pos;
            var rearHeading = player.Heading + πf;
            foreach (var member in GetPartyCandidates(player))
                if (member.Identity != player.Identity && area.Contains(member.Pos, origin, rearHeading))
                    ApplyStatus(member, StatusId.武装, 5, source: player);
        }

        private static void ConsumeHolySpellProc(Character player, ActionRequest request)
        {
            switch (request.CastProc)
            {
                case ActionManager.CastTimeProc.DivineMight:
                    RemoveStatus(player, StatusId.神圣魔法效果提高);
                    break;
                case ActionManager.CastTimeProc.Requiescat:
                    ConsumeStatusStack(player, StatusId.安魂祈祷);
                    break;
            }
        }

        private bool Require悔罪ComboStep(Character player, ActionRequest request, byte expectedStep)
        {
            if (GetGauge().ConfiteorComboStep.Get() == expectedStep)
                return true;

            player.RejectActionResult(request, 572);
            return false;
        }

        private void Set悔罪ComboStep(Character player, byte next)
        {
            var gauge = GetGauge();
            // 仅有悔罪预备时尚未进入连段，无需更新量谱。
            if (next == 0 && gauge.ConfiteorComboStep == 0)
                return;

            // 悔罪、信念之剑、真理之剑分别同步阶段 1、2、3，并刷新 30 秒计时。英勇之剑清空阶段和计时。
            // 从 JobGaugeManager 的骑士对象沿技能可用性虚函数可见只比较连段阶段，忠义值无需修改。
            gauge.ConfiteorComboTimer.Set(next == 0 ? (ushort)0 : ComboDurationMilliseconds);
            gauge.ConfiteorComboStep.Set(next);
            _悔罪ComboExpiry?.Cancel();
            var connection = GameInterop.Connection;
            _悔罪ComboExpiry = next == 0 ? null : Entities.Scheduler.ScheduleAfter(ComboDurationMilliseconds / 1000d, () =>
            {
                if (!ReferenceEquals(connection, GameInterop.Connection) || !player.IsAlive)
                    return;

                var activeGauge = GetGauge();
                if (activeGauge.ConfiteorComboStep.Get() != next)
                    return;
                Clear悔罪Combo(activeGauge);
            }, "结束悔罪连段");
        }

        private static void Clear悔罪Combo(PaladinGauge gauge)
        {
            gauge.ConfiteorComboStep.Set(0);
            gauge.ConfiteorComboTimer.Set(0);
        }

        private bool TrySpendOath(Character player, ActionRequest request)
        {
            var cost = GetAction(request).PrimaryCostValue;
            var gauge = GetGauge();
            var current = gauge.OathGauge.Get();
            if (current < cost)
            {
                player.RejectActionResult(request, 572);
                return false;
            }

            gauge.OathGauge.Set((byte)(current - cost));
            return true;
        }

        internal override void OnAutoAttack()
        {
            var gauge = GetGauge();
            gauge.OathGauge.Set((byte)Math.Min(100, gauge.OathGauge.Get() + 5));
        }
    }
}
