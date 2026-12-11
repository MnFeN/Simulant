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

        protected override bool? BuildAction(ActionEffects main, ActionEffectPackets packets)
        {
            var player = main.Caster;
            var request = main.Request;
            var target = player;
            (Character Target, List<ActionEffect> Effects)[] hits;
            var action = (ActionId)main.ActionId;
            switch (action)
            {
                case ActionId.刃风:
                case ActionId.晓风:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    GainGauge(GetGauge().Kenki, 5);
                    main.AddCombo(target);
                    break;
                case ActionId.阵风:
                case ActionId.士风:
                case ActionId.雪风:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    if (HasCombo(ActionId.刃风) || HasCombo(ActionId.晓风) || HasStatus(player, StatusId.明镜止水))
                    {
                        GainGauge(GetGauge().Kenki, action == ActionId.雪风 ? 15 : 5);
                        if (action == ActionId.雪风)
                            AddSen(main, target, SenFlags.Setsu);
                        else if (action == ActionId.阵风)
                            main.AddStatus(target, StatusId.风月, 40, effectParam: 13, atSource: true);
                        else
                            Add风花(main, target);
                        main.AddCombo(target, succeeded: true);
                    }
                    break;
                case ActionId.月光:
                case ActionId.花车:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    _ = GetPositional(player, target); // 暂未实现身位差异
                    main.AddDamage(target, WeaponAttackType);
                    var 月光 = action == ActionId.月光;
                    var 明镜止水 = HasStatus(player, StatusId.明镜止水);
                    if (HasCombo(月光 ? ActionId.阵风 : ActionId.士风) || 明镜止水)
                    {
                        GainGauge(GetGauge().Kenki, 10);
                        AddSen(main, target, 月光 ? SenFlags.Getsu : SenFlags.Ka);
                        if (明镜止水 && 月光)
                            main.AddStatus(target, StatusId.风月, 40, effectParam: 13, atSource: true);
                        else if (明镜止水)
                            Add风花(main, target);
                        main.AddCombo(target, succeeded: true);
                    }
                    break;
                case ActionId.风雅:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target);
                    main.AddHits(hits);
                    if (hits.Length != 0)
                    {
                        GainGauge(GetGauge().Kenki, 5);
                        main.AddCombo(hits[0].Target);
                    }
                    break;
                case ActionId.风光:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    main.AddHits(hits);
                    if (hits.Length != 0)
                    {
                        GainGauge(GetGauge().Kenki, 10);
                        main.AddCombo(hits[0].Target);
                    }
                    break;
                case ActionId.满月:
                case ActionId.樱花:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    main.AddHits(hits);
                    if (hits.Length != 0 &&
                        (HasCombo(ActionId.风光) || HasCombo(ActionId.风雅) || HasStatus(player, StatusId.明镜止水)))
                    {
                        GainGauge(GetGauge().Kenki, 10);
                        var first = hits[0].Target;
                        AddSen(main, first, action == ActionId.满月 ? SenFlags.Getsu : SenFlags.Ka);
                        if (action == ActionId.满月)
                            main.AddStatus(first, StatusId.风月, 40, effectParam: 13, atSource: true);
                        else
                            Add风花(main, first);
                        main.AddCombo(first, succeeded: true);
                    }
                    break;
                case ActionId.燕飞:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    GainGauge(GetGauge().Kenki, 10);
                    if (HasStatus(player, StatusId.燕飞效果提高))
                        RemoveStatus(player, StatusId.燕飞效果提高);
                    break;
                case ActionId.明镜止水:
                    main.AddStatus(player, StatusId.明镜止水, 20, param: 3, atSource: true);
                    if (player.Level >= 100)
                        main.AddStatus(player, StatusId.天道, 30, atSource: true);
                    break;
                case ActionId.彼岸花:
                case ActionId.纷乱雪月花:
                case ActionId.天道雪月花:
                    if (!TryGetEnemy(player, request, out target) || !SpendSen(player, request, action))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    if (action == ActionId.彼岸花)
                        main.AddHoTDoT(target, StatusId.彼岸花, 60, 10000);
                    Add剑压(main, target);
                    if (action != ActionId.彼岸花 && player.Level >= 74)
                        Ready燕回返(main, target, action);
                    break;
                case ActionId.天下五剑:
                case ActionId.天道五剑:
                    if (!SpendSen(player, request, action))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    main.AddHits(hits);
                    // 剑压和燕回返随首槽发送，范围打空时不获得。
                    if (hits.Length != 0)
                    {
                        Add剑压(main, hits[0].Target);
                        if (player.Level >= 74)
                            Ready燕回返(main, hits[0].Target, action);
                    }
                    break;
                case ActionId.回返五剑:
                case ActionId.天道回返五剑:
                    if (!RequireStatus(player, request, 回返Status(action)))
                        return false;
                    main.AddHits(AddAreaDamage(player, request, WeaponAttackType));
                    RemoveStatus(player, 回返Status(action));
                    GetGauge().Kaeshi.Set(0);
                    break;
                case ActionId.回返雪月花:
                case ActionId.天道回返雪月花:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, 回返Status(action)))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    RemoveStatus(player, 回返Status(action));
                    GetGauge().Kaeshi.Set(0);
                    break;
                case ActionId.奥义斩浪:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.奥义斩浪预备))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 40, selectedTarget: target);
                    main.AddHits(hits);
                    if (hits.Length != 0)
                        Add剑压(main, hits[0].Target);
                    RemoveStatus(player, StatusId.奥义斩浪预备);
                    GetGauge().Kaeshi.Set(KaeshiAction.Namikiri);
                    break;
                case ActionId.回返斩浪:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    if (GetGauge().Kaeshi.Get() != KaeshiAction.Namikiri)
                    {
                        player.RejectActionResult(request, 572);
                        return false;
                    }
                    main.AddHits(AddAreaDamage(player, request, WeaponAttackType, decayPercent: 40, selectedTarget: target));
                    GetGauge().Kaeshi.Set(0);
                    break;
                case ActionId.必杀剑_震天:
                case ActionId.必杀剑_闪影:
                case ActionId.必杀剑_晓天:
                case ActionId.必杀剑_夜天:
                    var cost = (byte)(action == ActionId.必杀剑_晓天 || action == ActionId.必杀剑_夜天 ? 10 : 25);
                    if (!TryGetEnemy(player, request, out target) || !TrySpendGauge(player, request, GetGauge().Kenki, cost))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    if (action == ActionId.必杀剑_夜天)
                        main.AddStatus(target, StatusId.燕飞效果提高, 15, atSource: true);
                    break;
                case ActionId.必杀剑_九天:
                    if (!TrySpendGauge(player, request, GetGauge().Kenki, 25))
                        return false;
                    main.AddHits(AddAreaDamage(player, request, WeaponAttackType));
                    break;
                case ActionId.必杀剑_红莲:
                case ActionId.残心:
                    if (!TryGetEnemy(player, request, out target) ||
                        action == ActionId.残心 && !RequireStatus(player, request, StatusId.残心预备) ||
                        !TrySpendGauge(player, request, GetGauge().Kenki, action == ActionId.残心 ? (byte)50 : (byte)25))
                        return false;
                    main.AddHits(AddAreaDamage(player, request, WeaponAttackType, decayPercent: action == ActionId.残心 ? (byte)40 : (byte)0,
                        selectedTarget: target));
                    if (action == ActionId.残心)
                        RemoveStatus(player, StatusId.残心预备);
                    break;
                case ActionId.意气冲天:
                    GainGauge(GetGauge().Kenki, 50);
                    main.EffectsFor(player);
                    if (player.Level >= 90)
                        main.AddStatus(player, StatusId.奥义斩浪预备, 30, atSource: true);
                    if (player.Level >= 96)
                        main.AddStatus(player, StatusId.残心预备, 30, atSource: true);
                    break;
                case ActionId.叶隐:
                    var gauge = GetGauge();
                    var sen = CountSen(gauge.SenFlags.Get());
                    if (sen == 0)
                    {
                        player.RejectActionResult(request, 572);
                        return false;
                    }
                    gauge.SenFlags.Set(SenFlags.None);
                    GainGauge(gauge.Kenki, sen * 10);
                    main.AddGauge(player, 205, (byte)(sen * 10));
                    break;
                case ActionId.照破:
                    if (!TryGetEnemy(player, request, out target) ||
                        !TrySpendGauge(player, request, GetGauge().MeditationStacks, 3))
                        return false;
                    main.AddHits(AddAreaDamage(player, request, WeaponAttackType, decayPercent: 50, selectedTarget: target));
                    break;
                case ActionId.默想:
                    _默想.ApplyAfterAction(main, player, 15, param: 0x1438, effectParam: 10);
                    break;
                case ActionId.心眼:
                case ActionId.天眼通:
                    var eye = action == ActionId.天眼通 ? StatusId.天眼通 : StatusId.心眼;
                    main.AddStatus(player, eye, 4, effectParam: 0xF6, param: 10, atSource: true, breaksOnDamage: true);
                    break;
                default:
                    return null;
            }

            main.AnimationTarget = target;
            return true;
        }

        protected override void OnStatusApplied(Character player, Character holder, StatusId status)
        {
            switch (status)
            {
                case StatusId.默想:
                    _默想.OnApplied(player);
                    break;
                case StatusId.风花:
                    _风花.Apply(player, 风花Haste(player));
                    break;
            }
        }

        /// <summary>默想期间每个公共刻度在战斗中获得剑气和剑压。</summary>
        protected override void OnStatusTick(Character player, Character holder, StatusId status)
        {
            if (status != StatusId.默想 || !_默想.Tick(player) || !player.Native.InCombat.Get())
                return;

            var meditation = GetGauge();
            GainGauge(meditation.Kenki, 10);
            if (player.Level >= 80)
                GainGauge(meditation.MeditationStacks, 1, 3);
        }

        protected override void OnStatusExpired(Character player, Character holder, StatusId status, uint value)
        {
            if (status == StatusId.默想)
                _默想.Reset();
        }

        /// <summary>心眼和天眼通被击破时获得剑气，天眼通另附通天眼。</summary>
        protected override void OnStatusBroken(Character player, Character holder, StatusId status)
        {
            if (status != StatusId.心眼 && status != StatusId.天眼通)
                return;

            GainGauge(GetGauge().Kenki, 10);
            if (status == StatusId.天眼通)
                ApplyHoTDoT(player, player, StatusId.通天眼, 9, 5000, isHealing: true, param: unchecked((ushort)-10));
        }

        protected override void OnSourceAction(Character player, Character holder, StatusId status, PlayerActionResult result)
        {
            switch (status)
            {
                case StatusId.默想:
                    _默想.OnSourceAction(player, result);
                    break;
                case StatusId.明镜止水:
                    // 明镜止水由连击战技逐层消耗。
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
                    break;
            }
        }

        private static int 风花Haste(Character player) => player.Level >= 78 ? 13 : 10;

        private static void Add风花(ActionEffects packet, Character target)
            => packet.AddStatus(target, StatusId.风花, 40, effectParam: unchecked((byte)-风花Haste(packet.Caster)), atSource: true);

        private void AddSen(ActionEffects packet, Character target, SenFlags flag)
        {
            var sen = GetGauge().SenFlags;
            sen.Set(sen.Get() | flag);
            packet.AddGauge(target, 184, (byte)flag);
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

        /// <summary>获得剑压，记录在目标槽。</summary>
        private void Add剑压(ActionEffects packet, Character slot)
        {
            GainGauge(GetGauge().MeditationStacks, 1, 3);
            packet.AddGauge(slot, 255, 1);
        }

        /// <summary>准备燕回返，状态记录在目标槽。</summary>
        private void Ready燕回返(ActionEffects packet, Character slot, ActionId action)
        {
            var 五剑 = action == ActionId.天下五剑 || action == ActionId.天道五剑;
            var status = 回返Status(action);
            var previous = GetGauge().Kaeshi;
            if (previous.Get() != KaeshiAction.Namikiri)
                previous.Set(五剑 ? KaeshiAction.Goken : KaeshiAction.Setsugekka);
            packet.AddStatus(slot, status, 30, atSource: true);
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
