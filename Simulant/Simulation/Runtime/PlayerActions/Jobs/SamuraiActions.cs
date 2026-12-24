using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game.FFCS.Client.Game.Gauge;
using System.Collections.Generic;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using static Simulant.Simulation.Runtime.PlayerActions.PlayerActionRules;

namespace Simulant.Simulation.Runtime.PlayerActions.Jobs
{
    [DevState(Job.SAM, DevState.Unchecked)]
    internal sealed class SamuraiActions : JobActionsBase<SamuraiActions, SamuraiGauge, SamuraiActions.ActionId, SamuraiActions.StatusId>
    {
        internal enum ActionId : uint
        {
            刃风 = 7477,
            阵风 = 7478,
            士风 = 7479,
            雪风 = 7480,
            月光 = 7481,
            花车 = 7482,
            风雅 = 7483,
            满月 = 7484,
            樱花 = 7485,
            燕飞 = 7486,
            纷乱雪月花 = 7487,
            天下五剑 = 7488,
            彼岸花 = 7489,
            必杀剑_震天 = 7490,
            必杀剑_九天 = 7491,
            必杀剑_晓天 = 7492,
            必杀剑_夜天 = 7493,
            叶隐 = 7495,
            必杀剑_红莲 = 7496,
            默想 = 7497,
            心眼 = 7498,
            明镜止水 = 7499,
            必杀剑_闪影 = 16481,
            意气冲天 = 16482,
            回返五剑 = 16485,
            回返雪月花 = 16486,
            照破 = 16487,
            风光 = 25780,
            奥义斩浪 = 25781,
            回返斩浪 = 25782,
            天眼通 = 36962,
            晓风 = 36963,
            残心 = 36964,
            天道五剑 = 36965,
            天道雪月花 = 36966,
            天道回返五剑 = 36967,
            天道回返雪月花 = 36968
        }

        internal enum StatusId : ushort
        {
            彼岸花 = 1228,
            默想 = 1231,
            心眼 = 1232,
            明镜止水 = 1233,
            燕飞效果提高 = 1236,
            风月 = 1298,
            风花 = 1299,
            奥义斩浪预备 = 2959,
            燕回返预备_五剑 = 3852,
            天眼通 = 3853,
            通天眼 = 3854,
            残心预备 = 3855,
            天道 = 3856,
            燕回返预备_雪月花 = 4216,
            燕回返预备_天道五剑 = 4217,
            燕回返预备_天道雪月花 = 4218
        }

        private const byte WeaponAttackType = 1;
        private readonly StationaryStatus<StatusId> _默想 = new StationaryStatus<StatusId>(StatusId.默想);
        private readonly PlayerHaste _风花 = new PlayerHaste();

        protected override IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays { get; } =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.纷乱雪月花, StatusId.燕回返预备_雪月花)] = 0,
                [(ActionId.天下五剑, StatusId.燕回返预备_五剑)] = 0,
                [(ActionId.必杀剑_夜天, StatusId.燕飞效果提高)] = 0,
                [(ActionId.心眼, StatusId.心眼)] = 0,
                [(ActionId.明镜止水, StatusId.明镜止水)] = 0,
                [(ActionId.明镜止水, StatusId.天道)] = 0,
                [(ActionId.意气冲天, StatusId.奥义斩浪预备)] = 0,
                [(ActionId.意气冲天, StatusId.残心预备)] = 0,
                [(ActionId.天眼通, StatusId.天眼通)] = 0,
                [(ActionId.天道五剑, StatusId.燕回返预备_天道五剑)] = 0,
                [(ActionId.天道雪月花, StatusId.燕回返预备_天道雪月花)] = 0
            };

        protected override IReadOnlyDictionary<ActionId, float> SpecialAnimationLocks { get; } =
            new Dictionary<ActionId, float>
            {
                [ActionId.必杀剑_夜天] = 0.8f,
            };

        private SamuraiActions()
        {
        }

        internal override void OnSimStart()
        {
            var gauge = GetGauge();
            gauge.Kenki.Set(0);
            gauge.MeditationStacks.Set(0);
            gauge.SenFlags.Set(SenFlags.None);
            gauge.Kaeshi.Set(0);
        }

        internal override void OnSimEnd(bool canWritePlayerState)
        {
            _默想.Reset();
            _风花.Clear();
        }

        internal override void OnUpdate(Character player)
        {
            _默想.Update(player);
            if (_风花.IsApplied && !HasStatus(player, StatusId.风花))
                _风花.Clear();
        }

        internal override bool TryHandleAction(Character player, ActionRequest request)
        {
            var target = player;
            var effects = new List<ActionEffect>();
            (Character Target, List<ActionEffect> Effects)[] hits = null;
            var action = (ActionId)request.ActionId;
            switch (action)
            {
                case ActionId.刃风:
                case ActionId.晓风:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    GainGauge(GetGauge().Kenki, 5);
                    AddWeaponCombo(effects, action);
                    break;
                case ActionId.阵风:
                case ActionId.士风:
                case ActionId.雪风:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    if (HasCombo(ActionId.刃风) || HasCombo(ActionId.晓风) || HasStatus(player, StatusId.明镜止水))
                    {
                        GainGauge(GetGauge().Kenki, action == ActionId.雪风 ? 15 : 5);
                        if (action == ActionId.雪风)
                            AddSen(effects, SenFlags.Setsu);
                        else if (action == ActionId.阵风)
                            AddSourceStatus(player, effects, StatusId.风月, 40, effectParam: 13);
                        else
                            Add风花(player, effects);
                        AddWeaponCombo(effects, action, comboSucceeded: true);
                    }
                    break;
                case ActionId.月光:
                case ActionId.花车:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    _ = GetPositional(player, target); // 暂未实现身位差异
                    AddDamage(effects, request, WeaponAttackType);
                    var 月光 = action == ActionId.月光;
                    var 明镜止水 = HasStatus(player, StatusId.明镜止水);
                    if (HasCombo(月光 ? ActionId.阵风 : ActionId.士风) || 明镜止水)
                    {
                        GainGauge(GetGauge().Kenki, 10);
                        AddSen(effects, 月光 ? SenFlags.Getsu : SenFlags.Ka);
                        if (明镜止水 && 月光)
                            AddSourceStatus(player, effects, StatusId.风月, 40, effectParam: 13);
                        else if (明镜止水)
                            Add风花(player, effects);
                        AddWeaponCombo(effects, action, comboSucceeded: true);
                    }
                    break;
                case ActionId.风雅:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target);
                    if (hits.Length != 0)
                    {
                        GainGauge(GetGauge().Kenki, 5);
                        AddWeaponCombo(hits[0].Effects, action);
                    }
                    break;
                case ActionId.风光:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    if (hits.Length != 0)
                    {
                        GainGauge(GetGauge().Kenki, 10);
                        AddWeaponCombo(hits[0].Effects, action);
                    }
                    break;
                case ActionId.满月:
                case ActionId.樱花:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    if (hits.Length != 0 &&
                        (HasCombo(ActionId.风光) || HasCombo(ActionId.风雅) || HasStatus(player, StatusId.明镜止水)))
                    {
                        GainGauge(GetGauge().Kenki, 10);
                        var first = hits[0].Effects;
                        AddSen(first, action == ActionId.满月 ? SenFlags.Getsu : SenFlags.Ka);
                        if (action == ActionId.满月)
                            AddSourceStatus(player, first, StatusId.风月, 40, effectParam: 13);
                        else
                            Add风花(player, first);
                        AddWeaponCombo(first, action, comboSucceeded: true);
                    }
                    break;
                case ActionId.燕飞:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    GainGauge(GetGauge().Kenki, 10);
                    if (HasStatus(player, StatusId.燕飞效果提高))
                        RemoveStatus(player, StatusId.燕飞效果提高);
                    break;
                case ActionId.明镜止水:
                    AddSourceStatus(player, effects, StatusId.明镜止水, 20, param: 3);
                    ObserveStatus(player, StatusId.明镜止水, onAction: (_, result) =>
                    {
                        switch ((ActionId)result.ActionId)
                        {
                            case ActionId.刃风:
                            case ActionId.晓风:
                            case ActionId.阵风:
                            case ActionId.士风:
                            case ActionId.雪风:
                            case ActionId.月光:
                            case ActionId.花车:
                            case ActionId.风雅:
                            case ActionId.风光:
                            case ActionId.满月:
                            case ActionId.樱花:
                            case ActionId.燕飞:
                                ConsumeStatusStack(player, StatusId.明镜止水);
                                break;
                        }
                    });
                    if (player.Level >= 100)
                        AddSourceStatus(player, effects, StatusId.天道, 30);
                    break;
                case ActionId.彼岸花:
                case ActionId.纷乱雪月花:
                case ActionId.天道雪月花:
                    if (!TryGetEnemy(player, request, out target) || !SpendSen(player, request, action))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    if (action == ActionId.彼岸花)
                        AddHoTDoT(player, target, effects, StatusId.彼岸花, 60, 10000);
                    Add剑压(effects);
                    if (action != ActionId.彼岸花 && player.Level >= 74)
                        Ready燕回返(player, effects, action);
                    break;
                case ActionId.天下五剑:
                case ActionId.天道五剑:
                    if (!SpendSen(player, request, action))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    var iaijutsuEffects = hits.Length == 0 ? effects : hits[0].Effects;
                    Add剑压(iaijutsuEffects);
                    if (player.Level >= 74)
                        Ready燕回返(player, iaijutsuEffects, action);
                    break;
                case ActionId.回返五剑:
                case ActionId.天道回返五剑:
                    if (!RequireStatus(player, request, 回返Status(action)))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    RemoveStatus(player, 回返Status(action));
                    GetGauge().Kaeshi.Set(0);
                    break;
                case ActionId.回返雪月花:
                case ActionId.天道回返雪月花:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, 回返Status(action)))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    RemoveStatus(player, 回返Status(action));
                    GetGauge().Kaeshi.Set(0);
                    break;
                case ActionId.奥义斩浪:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.奥义斩浪预备))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 40, selectedTarget: target);
                    Add剑压(hits.Length == 0 ? effects : hits[0].Effects);
                    RemoveStatus(player, StatusId.奥义斩浪预备);
                    GetGauge().Kaeshi.Set(KaeshiAction.Namikiri);
                    break;
                case ActionId.回返斩浪:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    if (GetGauge().Kaeshi.Get() != KaeshiAction.Namikiri)
                    {
                        player.RejectActionResult(request, 572);
                        return true;
                    }
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 40, selectedTarget: target);
                    GetGauge().Kaeshi.Set(0);
                    break;
                case ActionId.必杀剑_震天:
                case ActionId.必杀剑_闪影:
                case ActionId.必杀剑_晓天:
                case ActionId.必杀剑_夜天:
                    var cost = (byte)(action == ActionId.必杀剑_晓天 || action == ActionId.必杀剑_夜天 ? 10 : 25);
                    if (!TryGetEnemy(player, request, out target) || !TrySpendGauge(player, request, GetGauge().Kenki, cost))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    if (action == ActionId.必杀剑_夜天)
                        AddSourceStatus(player, effects, StatusId.燕飞效果提高, 15);
                    break;
                case ActionId.必杀剑_九天:
                    if (!TrySpendGauge(player, request, GetGauge().Kenki, 25))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    break;
                case ActionId.必杀剑_红莲:
                case ActionId.残心:
                    if (!TryGetEnemy(player, request, out target) ||
                        action == ActionId.残心 && !RequireStatus(player, request, StatusId.残心预备) ||
                        !TrySpendGauge(player, request, GetGauge().Kenki, action == ActionId.残心 ? (byte)50 : (byte)25))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: action == ActionId.残心 ? (byte)40 : (byte)0,
                        selectedTarget: target);
                    if (action == ActionId.残心)
                        RemoveStatus(player, StatusId.残心预备);
                    break;
                case ActionId.意气冲天:
                    GainGauge(GetGauge().Kenki, 50);
                    if (player.Level >= 90)
                        AddSourceStatus(player, effects, StatusId.奥义斩浪预备, 30);
                    if (player.Level >= 96)
                        AddSourceStatus(player, effects, StatusId.残心预备, 30);
                    break;
                case ActionId.叶隐:
                    var gauge = GetGauge();
                    var sen = CountSen(gauge.SenFlags.Get());
                    if (sen == 0)
                    {
                        player.RejectActionResult(request, 572);
                        return true;
                    }
                    gauge.SenFlags.Set(SenFlags.None);
                    GainGauge(gauge.Kenki, sen * 10);
                    AddGaugeEffect(effects, 205, (byte)(sen * 10));
                    break;
                case ActionId.照破:
                    if (!TryGetEnemy(player, request, out target) ||
                        !TrySpendGauge(player, request, GetGauge().MeditationStacks, 3))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 50, selectedTarget: target);
                    break;
                case ActionId.默想:
                    _默想.ApplyAfterAction(player, effects, 15, () =>
                    {
                        if (player.Native.InCombat.Get())
                        {
                            var meditation = GetGauge();
                            GainGauge(meditation.Kenki, 10);
                            if (player.Level >= 80)
                                GainGauge(meditation.MeditationStacks, 1, 3);
                        }
                    }, param: 0x1438, effectParam: 10);
                    break;
                case ActionId.心眼:
                case ActionId.天眼通:
                    var eye = action == ActionId.天眼通 ? StatusId.天眼通 : StatusId.心眼;
                    AddSourceStatus(player, effects, eye, 4, param: 10, effectParam: 0xF6, breaksOnDamage: true);
                    ObserveStatus(player, eye, onBreak: _ =>
                    {
                        GainGauge(GetGauge().Kenki, 10);
                        if (eye == StatusId.天眼通)
                            ApplyHoTDoT(player, player, StatusId.通天眼, 9, 5000, isHealing: true, param: unchecked((ushort)-10));
                    });
                    break;
                default:
                    return false;
            }

            ResolvePlayerAction(player, request, target, effects, hits);
            return true;
        }

        private void Add风花(Character player, List<ActionEffect> effects)
        {
            var haste = player.Level >= 78 ? 13 : 10;
            AddSourceStatus(player, effects, StatusId.风花, 40, effectParam: unchecked((byte)-haste),
                onApply: () => _风花.Apply(player, haste));
        }

        private void AddSen(List<ActionEffect> effects, SenFlags flag)
        {
            var sen = GetGauge().SenFlags;
            sen.Set(sen.Get() | flag);
            AddGaugeEffect(effects, 184, (byte)flag);
        }

        private static int CountSen(SenFlags flags)
        {
            var bits = (byte)flags;
            return (bits & 1) + (bits >> 1 & 1) + (bits >> 2 & 1);
        }

        private bool SpendSen(Character player, ActionRequest request, ActionId action)
        {
            var sen = GetGauge().SenFlags;
            var required = action == ActionId.彼岸花 ? 1 : action == ActionId.天下五剑 || action == ActionId.天道五剑 ? 2 : 3;
            var 天道 = action == ActionId.天道五剑 || action == ActionId.天道雪月花;
            if (CountSen(sen.Get()) != required)
            {
                player.RejectActionResult(request, 572);
                return false;
            }
            if (天道 && !RequireStatus(player, request, StatusId.天道))
                return false;

            sen.Set(SenFlags.None);
            if (天道)
                RemoveStatus(player, StatusId.天道);
            return true;
        }

        private void Add剑压(List<ActionEffect> effects)
        {
            GainGauge(GetGauge().MeditationStacks, 1, 3);
            AddGaugeEffect(effects, 255, 1);
        }

        private void Ready燕回返(Character player, List<ActionEffect> effects, ActionId action)
        {
            var 五剑 = action == ActionId.天下五剑 || action == ActionId.天道五剑;
            var status = 回返Status(action);
            var previous = GetGauge().Kaeshi;
            if (previous.Get() != KaeshiAction.Namikiri)
                previous.Set(五剑 ? KaeshiAction.Goken : KaeshiAction.Setsugekka);
            AddSourceStatus(player, effects, status, 30);
        }

        private static StatusId 回返Status(ActionId action)
        {
            switch (action)
            {
                case ActionId.天下五剑:
                case ActionId.回返五剑:
                    return StatusId.燕回返预备_五剑;
                case ActionId.天道五剑:
                case ActionId.天道回返五剑:
                    return StatusId.燕回返预备_天道五剑;
                case ActionId.天道雪月花:
                case ActionId.天道回返雪月花:
                    return StatusId.燕回返预备_天道雪月花;
                default:
                    return StatusId.燕回返预备_雪月花;
            }
        }
    }
}
