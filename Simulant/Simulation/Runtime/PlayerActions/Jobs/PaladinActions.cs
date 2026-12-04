using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Game.Gauge;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using static Simulant.Simulation.Runtime.PlayerActions.PlayerActionRules;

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
            战逃反应 = 20,
            壁垒 = 22,
            厄运流转 = 23,
            投盾 = 24,
            保护 = 27,
            钢铁信念 = 28,
            神圣领域 = 30,
            沥血剑 = 3538,
            王权剑 = 3539,
            圣光幕帘 = 3540,
            深仁厚泽 = 3541,
            全蚀斩 = 7381,
            干预 = 7382,
            圣灵 = 7384,
            武装戍卫 = 7385,
            日珥斩 = 16457,
            圣环 = 16458,
            悔罪 = 16459,
            赎罪剑 = 16460,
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

        // 技能表以 -1 表示采用武器伤害类型，国服回放中的骑士剑技为斩击。
        private const byte WeaponAttackType = 1;
        private const ushort SpellHealing = 10000;
        private const ushort ClemencyHealing = 25000;

        private readonly StationaryStatus<StatusId> _武装戍卫 = new StationaryStatus<StatusId>(StatusId.武装戍卫);
        private SimScheduledAction _悔罪ComboExpiry;

        protected override IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays { get; } =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.壁垒, StatusId.壁垒)] = 0.53f,
                [(ActionId.厄运流转, StatusId.厄运流转)] = (1.02f, false),
                [(ActionId.神圣领域, StatusId.神圣领域)] = 0,
                [(ActionId.圣光幕帘, StatusId.圣光幕帘)] = (0, false),
                [(ActionId.干预, StatusId.干预)] = 0.80f,
                [(ActionId.干预, StatusId.骑士的坚守)] = 0.80f,
                [(ActionId.干预, StatusId.骑士的加护)] = 0.80f,
                [(ActionId.赎罪剑, StatusId.祈告剑预备)] = 1.30f,
                [(ActionId.圣盾阵, StatusId.圣盾阵)] = 0,
                [(ActionId.圣盾阵, StatusId.骑士的坚守)] = 0,
                [(ActionId.圣盾阵, StatusId.骑士的加护)] = 0,
                [(ActionId.英勇之剑, StatusId.荣耀之剑预备)] = 0,
                [(ActionId.祈告剑, StatusId.葬送剑预备)] = 1.16f,
                [(ActionId.极致防御, StatusId.极致防御)] = 0.53f,
                [(ActionId.极致防御, StatusId.极致护盾)] = 0.53f,
                [(ActionId.绝对统治, StatusId.安魂祈祷)] = 1.29f,
                [(ActionId.绝对统治, StatusId.悔罪预备)] = 1.29f,

                // 盾牌猛击眩晕未纳入回放统计。
            };

        protected override IReadOnlyDictionary<ActionId, float> SpecialAnimationLocks { get; } =
            new Dictionary<ActionId, float>();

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

        internal override bool TryHandleAction(ActionRequest request)
        {
            var player = PluginHost.Instance.EntityProvider.GetMyself();
            var target = player;
            var effects = new List<ActionEffect>(4);
            (Character Target, List<ActionEffect> Effects)[] areaHits = null;
            StatusId consumeAfterResult = 0;
            int mpCost;
            var action = (ActionId)request.ActionId;
            switch (action)
            {
                case ActionId.先锋剑:
                    if (!TryGetEnemy(player, request, out target))
                        return true;

                    AddDamage(effects, request);
                    AddWeaponCombo(effects, action);
                    Set悔罪ComboStep(player, 0);
                    break;
                case ActionId.暴乱剑:
                    if (!TryGetEnemy(player, request, out target))
                        return true;

                    AddDamage(effects, request);
                    if (HasCombo(ActionId.先锋剑))
                    {
                        AddMpRecovery(player, effects, 1000);
                        AddWeaponCombo(effects, action, comboSucceeded: true);
                    }
                    Set悔罪ComboStep(player, 0);
                    break;
                case ActionId.王权剑:
                    if (!TryGetEnemy(player, request, out target))
                        return true;

                    AddDamage(effects, request);
                    if (HasCombo(ActionId.暴乱剑))
                    {
                        AddSourceStatus(player, effects, StatusId.赎罪剑预备, 30);
                        AddSourceStatus(player, effects, StatusId.神圣魔法效果提高, 30);
                        AddWeaponCombo(effects, action, comboSucceeded: true);
                    }
                    Set悔罪ComboStep(player, 0);
                    break;
                case ActionId.全蚀斩:
                    areaHits = AddAreaDamage(player, request);
                    if (areaHits.Length != 0)
                        AddWeaponCombo(areaHits[0].Effects, action);
                    Set悔罪ComboStep(player, 0);
                    break;
                case ActionId.日珥斩:
                    areaHits = AddAreaDamage(player, request);
                    if (areaHits.Length != 0 && HasCombo(ActionId.全蚀斩))
                    {
                        AddMpRecovery(player, areaHits[0].Effects, 1000);
                        AddSourceStatus(player, areaHits[0].Effects, StatusId.神圣魔法效果提高, 30);
                        AddWeaponCombo(areaHits[0].Effects, action, comboSucceeded: true);
                    }
                    Set悔罪ComboStep(player, 0);
                    break;
                case ActionId.投盾:
                    if (!TryGetEnemy(player, request, out target))
                        return true;

                    AddDamage(effects, request);
                    break;
                case ActionId.盾牌猛击:
                    if (!TryGetEnemyInRange(player, request, out target))
                        return true;

                    AddDamage(effects, request);
                    GeneralActions.AddControlStatus(player, target, effects, GeneralActions.StatusId.眩晕, 6);
                    var combo = ActionManager.Instance.Combo;
                    combo.Timer.Set(0);
                    combo.Action.Set(0);
                    Set悔罪ComboStep(player, 0);
                    break;
                case ActionId.战逃反应:
                    // 国服回放中战逃反应直接对自身附加状态，并以来源效果附加沥血剑预备。
                    AddSelfStatus(player, effects, StatusId.战逃反应, 20, effectParam: 25);
                    AddSourceStatus(player, effects, StatusId.沥血剑预备, 30);
                    break;
                case ActionId.沥血剑:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.沥血剑预备))
                        return true;

                    AddDamage(effects, request);
                    consumeAfterResult = StatusId.沥血剑预备;
                    break;
                case ActionId.赎罪剑:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.赎罪剑预备))
                        return true;

                    AddDamage(effects, request);
                    AddMpRecovery(player, effects, 400);
                    AddSourceStatus(player, effects, StatusId.祈告剑预备, 30);
                    consumeAfterResult = StatusId.赎罪剑预备;
                    break;
                case ActionId.祈告剑:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.祈告剑预备))
                        return true;

                    AddDamage(effects, request);
                    AddMpRecovery(player, effects, 400);
                    AddSourceStatus(player, effects, StatusId.葬送剑预备, 30);
                    consumeAfterResult = StatusId.祈告剑预备;
                    break;
                case ActionId.葬送剑:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.葬送剑预备))
                        return true;

                    AddDamage(effects, request);
                    AddMpRecovery(player, effects, 400);
                    consumeAfterResult = StatusId.葬送剑预备;
                    break;
                case ActionId.偿赎剑:
                    if (!TryGetEnemy(player, request, out target))
                        return true;

                    areaHits = AddAreaDamage(player, request, target);
                    AddMpRecovery(player, areaHits[0].Effects, 500);
                    break;
                case ActionId.厄运流转:
                    areaHits = AddAreaDamage(player, request);
                    foreach (var hit in areaHits)
                        AddHoTDoT(player, hit.Target, hit.Effects, StatusId.厄运流转, 15, 10000);
                    break;
                case ActionId.绝对统治:
                    if (!TryGetEnemy(player, request, out target))
                        return true;

                    areaHits = AddAreaDamage(player, request, target);
                    AddSourceStatus(player, areaHits[0].Effects, StatusId.安魂祈祷, 30, param: 4);
                    AddSourceStatus(player, areaHits[0].Effects, StatusId.悔罪预备, 30);
                    break;
                case ActionId.深仁厚泽:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true) ||
                        !TryGetMpCost(player, request, out mpCost))
                        return true;

                    AddHealing(target, effects, ClemencyHealing);
                    // ACT 结算中，队友满血时也会附加一半治疗量的施法者回血。
                    if (target.Identity != player.Identity)
                        AddSourceHealing(player, effects, ClemencyHealing / 2);
                    ChangeMp(player, -mpCost);
                    ConsumeHolySpellProc(player, request);
                    break;
                case ActionId.圣灵:
                    if (!TryGetEnemySpell(player, request, out target, out mpCost))
                        return true;

                    AddDamage(effects, request);
                    AddSourceHealing(player, effects, SpellHealing);
                    ChangeMp(player, -mpCost);
                    ConsumeHolySpellProc(player, request);
                    break;
                case ActionId.圣环:
                    if (!TryGetMpCost(player, request, out mpCost))
                        return true;

                    areaHits = AddAreaDamage(player, request);
                    if (areaHits.Length != 0)
                        AddSourceHealing(player, areaHits[0].Effects, SpellHealing);
                    ChangeMp(player, -mpCost);
                    ConsumeHolySpellProc(player, request);
                    break;
                case ActionId.悔罪:
                    if (!TryGetEnemySpell(player, request, out target, out mpCost) ||
                        !RequireStatus(player, request, StatusId.悔罪预备))
                        return true;

                    areaHits = AddAreaDamage(player, request, target);
                    AddSourceHealing(player, areaHits[0].Effects, SpellHealing);
                    ChangeMp(player, -mpCost);
                    ConsumeStatusStack(player, StatusId.安魂祈祷);
                    RemoveStatus(player, StatusId.悔罪预备);
                    Set悔罪ComboStep(player, 1);
                    break;
                case ActionId.信念之剑:
                    if (!TryGetEnemySpell(player, request, out target, out mpCost) ||
                        !Require悔罪ComboStep(player, request, 1))
                        return true;

                    areaHits = AddAreaDamage(player, request, target);
                    AddSourceHealing(player, areaHits[0].Effects, SpellHealing);
                    ChangeMp(player, -mpCost);
                    ConsumeStatusStack(player, StatusId.安魂祈祷);
                    Set悔罪ComboStep(player, 2);
                    break;
                case ActionId.真理之剑:
                    if (!TryGetEnemySpell(player, request, out target, out mpCost) ||
                        !Require悔罪ComboStep(player, request, 2))
                        return true;

                    areaHits = AddAreaDamage(player, request, target);
                    AddSourceHealing(player, areaHits[0].Effects, SpellHealing);
                    ChangeMp(player, -mpCost);
                    ConsumeStatusStack(player, StatusId.安魂祈祷);
                    Set悔罪ComboStep(player, 3);
                    break;
                case ActionId.英勇之剑:
                    if (!TryGetEnemySpell(player, request, out target, out mpCost) ||
                        !Require悔罪ComboStep(player, request, 3))
                        return true;

                    areaHits = AddAreaDamage(player, request, target);
                    AddSourceHealing(player, areaHits[0].Effects, SpellHealing);
                    ChangeMp(player, -mpCost);
                    ConsumeStatusStack(player, StatusId.安魂祈祷);
                    AddSourceStatus(player, areaHits[0].Effects, StatusId.荣耀之剑预备, 30);
                    Set悔罪ComboStep(player, 0);
                    break;
                case ActionId.荣耀之剑:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.荣耀之剑预备))
                        return true;

                    areaHits = AddAreaDamage(player, request, target);
                    consumeAfterResult = StatusId.荣耀之剑预备;
                    break;
                case ActionId.神圣领域:
                    AddSelfStatus(player, effects, StatusId.神圣领域, 10);
                    break;
                case ActionId.壁垒:
                    AddSourceStatus(player, effects, StatusId.壁垒, 10, effectParam: 100);
                    break;
                case ActionId.武装戍卫:
                    var passage = ActionArea.Cone(GetAction(request).EffectRange, 120);
                    Action refreshPassage = () => RefreshPassage(player, passage);
                    _武装戍卫.ApplyAfterAction(player, effects, 18, refreshPassage,
                        interval: 1, param: 0x1444, effectParam: 100, onApply: refreshPassage);
                    break;
                case ActionId.极致防御:
                    AddSelfStatus(player, effects, StatusId.极致防御, 15, effectParam: 0xD8);
                    AddSelfStatus(player, effects, StatusId.极致护盾, 15, breaksOnDamage: true);
                    break;
                case ActionId.圣光幕帘:
                    areaHits = CreateHits(GetPartyInRange(player, request));
                    foreach (var hit in areaHits)
                    {
                        AddTargetStatus(player, hit.Target, hit.Effects, StatusId.圣光幕帘, 30, breaksOnDamage: true);
                        AddHealing(hit.Target, hit.Effects, SpellHealing);
                    }
                    break;
                case ActionId.钢铁信念:
                    AddSelfStatus(player, effects, StatusId.钢铁信念, 0, effectParam: 40);
                    break;
                case ActionId.解除钢铁信念:
                    RemoveSourceStatus(player, effects, StatusId.钢铁信念);
                    break;
                case ActionId.圣盾阵:
                    if (!TrySpendOath(player, request))
                        return true;

                    AddSourceStatus(player, effects, StatusId.圣盾阵, 8, effectParam: 0xF1);
                    AddSourceStatus(player, effects, StatusId.骑士的坚守, 4, effectParam: 0xF1);
                    AddSourceStatus(player, effects, StatusId.骑士的加护, 12);
                    break;
                case ActionId.干预:
                    if (!TryGetPartyTarget(player, request, out target) || !TrySpendOath(player, request))
                        return true;

                    // 铁壁或极致防御生效时，干预减伤由 10% 增至 20%。
                    var enhancedIntervention = 
                        HasStatus(player, GeneralActions.StatusId.铁壁) ||
                        HasStatus(player, StatusId.极致防御);
                    AddTargetStatus(player, target, effects, StatusId.干预, 8,
                        effectParam: enhancedIntervention ? (byte)0xEC : (byte)0xF6);
                    AddTargetStatus(player, target, effects, StatusId.骑士的坚守, 4, effectParam: 0xF6);
                    AddTargetStatus(player, target, effects, StatusId.骑士的加护, 12);
                    break;
                case ActionId.保护:
                    if (!TryGetPartyTarget(player, request, out target) || !TrySpendOath(player, request))
                        return true;

                    AddTargetStatus(player, target, effects, StatusId.被保护, 12);
                    AddSourceStatus(player, effects, StatusId.保护, 12);
                    break;
                default:
                    return false;
            }

            ResolvePlayerAction(player, request, target, effects, areaHits);
            if (consumeAfterResult != 0)
                RemoveStatus(player, consumeAfterResult);
            return true;
        }

        private static void AddDamage(List<ActionEffect> effects, ActionRequest request)
            => PlayerActionRules.AddDamage(effects, request, WeaponAttackType);

        private static (Character Target, List<ActionEffect> Effects)[] AddAreaDamage(Character player,
            ActionRequest request, Character selectedTarget = null)
            => PlayerActionRules.AddAreaDamage(player, request, WeaponAttackType, selectedTarget: selectedTarget);

        private static void RefreshPassage(Character player, ActionArea passage)
        {
            var origin = player.Pos;
            var rearHeading = player.Heading + (float)Math.PI;
            foreach (var member in GetPartyCandidates(player))
                if (member.Identity != player.Identity && passage.Contains(member.Pos, origin, rearHeading))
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

            // 国服回放中，悔罪、信念之剑、真理之剑各同步 30 秒及阶段 1、2、3，英勇之剑归零。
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
