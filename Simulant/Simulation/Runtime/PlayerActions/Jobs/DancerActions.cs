using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game.Data;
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
    [DevState(Job.DNC, DevState.Unchecked)]
    internal sealed class DancerActions : JobActionsBase<DancerActions, DancerGauge, DancerActions.ActionId, DancerActions.StatusId>
    {
        internal enum ActionId : uint
        {
            瀑泻 = 15989,
            喷泉 = 15990,
            逆瀑泻 = 15991,
            坠喷泉 = 15992,
            风车 = 15993,
            落刃雨 = 15994,
            升风车 = 15995,
            落血雨 = 15996,
            标准舞步 = 15997,
            技巧舞步 = 15998,
            蔷薇曲脚步 = 15999,
            小鸟交叠跳 = 16000,
            绿叶小踢腿 = 16001,
            金冠趾尖转 = 16002,
            标准舞步结束 = 16003,
            技巧舞步结束 = 16004,
            剑舞 = 16005,
            闭式舞姿 = 16006,
            扇舞_序 = 16007,
            扇舞_破 = 16008,
            扇舞_急 = 16009,
            前冲步 = 16010,
            进攻之探戈 = 16011,
            防守之桑巴 = 16012,
            百花争艳 = 16013,
            即兴表演 = 16014,
            治疗之华尔兹 = 16015,
            单色标准舞步结束 = 16191,
            双色标准舞步结束 = 16192,
            单色技巧舞步结束 = 16193,
            双色技巧舞步结束 = 16194,
            三色技巧舞步结束 = 16195,
            四色技巧舞步结束 = 16196,
            解除闭式舞姿 = 18073,
            即兴表演结束 = 25789,
            提拉纳 = 25790,
            扇舞_终 = 25791,
            流星舞 = 25792,
            单色技巧舞步结束_队伍 = 33215,
            双色技巧舞步结束_队伍 = 33216,
            三色技巧舞步结束_队伍 = 33217,
            四色技巧舞步结束_队伍 = 33218,
            落幕舞 = 36983,
            结束动作 = 36984,
            拂晓舞 = 36985
        }

        internal enum StatusId : ushort
        {
            标准舞步 = 1818,
            技巧舞步 = 1819,
            扇舞_急预备 = 1820,
            标准舞步结束 = 1821,
            技巧舞步结束 = 1822,
            [KeepOnSimStart]
            闭式舞姿 = 1823,
            [KeepOnSimStart]
            舞伴 = 1824,
            进攻之探戈 = 1825,
            防守之桑巴 = 1826,
            即兴表演 = 1827,
            伶俐_标准 = 1847,
            伶俐_技巧 = 1848,
            对称投掷 = 2693,
            非对称投掷 = 2694,
            享受即兴表演 = 2695,
            舞动的热情 = 2696,
            即兴表演结束 = 2697,
            提拉纳预备 = 2698,
            扇舞_终 = 2699,
            流星舞预备 = 2700,
            对称投掷_百花争艳 = 3017,
            非对称投掷_百花争艳 = 3018,
            落幕舞预备 = 3867,
            结束动作预备 = 3868,
            拂晓舞预备 = 3869
        }

        private const byte WeaponAttackType = 2;
        private readonly Random _random = new Random();
        private readonly StationaryStatus<StatusId> _即兴表演 = new StationaryStatus<StatusId>(StatusId.即兴表演, interval: 3);

        protected override IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays { get; } =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.瀑泻, StatusId.对称投掷)] = 0,
                [(ActionId.喷泉, StatusId.非对称投掷)] = 0,
                [(ActionId.风车, StatusId.对称投掷)] = 0,
                [(ActionId.落刃雨, StatusId.非对称投掷)] = 0,
                [(ActionId.标准舞步, StatusId.标准舞步)] = 0,
                [(ActionId.技巧舞步, StatusId.技巧舞步)] = 0,
                [(ActionId.扇舞_序, StatusId.扇舞_急预备)] = 0,
                [(ActionId.扇舞_破, StatusId.扇舞_急预备)] = 0,
                [(ActionId.进攻之探戈, StatusId.进攻之探戈)] = 0,
                [(ActionId.进攻之探戈, StatusId.流星舞预备)] = 0,
                [(ActionId.防守之桑巴, StatusId.防守之桑巴)] = 0,
                [(ActionId.百花争艳, StatusId.对称投掷_百花争艳)] = 0,
                [(ActionId.百花争艳, StatusId.非对称投掷_百花争艳)] = 0,
                [(ActionId.百花争艳, StatusId.扇舞_急预备)] = 0,
                [(ActionId.百花争艳, StatusId.扇舞_终)] = 0,
                [(ActionId.百花争艳, StatusId.结束动作预备)] = 0,
                [(ActionId.单色标准舞步结束, StatusId.标准舞步结束)] = 0,
                [(ActionId.单色标准舞步结束, StatusId.伶俐_标准)] = 0,
                [(ActionId.双色标准舞步结束, StatusId.标准舞步结束)] = 0,
                [(ActionId.双色标准舞步结束, StatusId.伶俐_标准)] = 0,
                [(ActionId.双色标准舞步结束, StatusId.落幕舞预备)] = 0,
                [(ActionId.双色技巧舞步结束, StatusId.提拉纳预备)] = 0,
                [(ActionId.双色技巧舞步结束, StatusId.拂晓舞预备)] = 0,
                [(ActionId.四色技巧舞步结束, StatusId.提拉纳预备)] = 0,
                [(ActionId.四色技巧舞步结束, StatusId.拂晓舞预备)] = 0,
                [(ActionId.即兴表演结束, StatusId.即兴表演结束)] = true,
                [(ActionId.双色技巧舞步结束_队伍, StatusId.技巧舞步结束)] = 0,
                [(ActionId.双色技巧舞步结束_队伍, StatusId.伶俐_技巧)] = 0,
                [(ActionId.四色技巧舞步结束_队伍, StatusId.技巧舞步结束)] = 0,
                [(ActionId.四色技巧舞步结束_队伍, StatusId.伶俐_技巧)] = 0,
                [(ActionId.结束动作, StatusId.标准舞步结束)] = 0,
                [(ActionId.结束动作, StatusId.伶俐_标准)] = 0,
                [(ActionId.结束动作, StatusId.落幕舞预备)] = 0
            };

        protected override IReadOnlyDictionary<ActionId, float> SpecialAnimationLocks { get; } =
            new Dictionary<ActionId, float>();

        private DancerActions()
        {
        }

        internal override void OnSimStart()
        {
            ClearDance();
            var gauge = GetGauge();
            gauge.Feathers.Set(0);
            gauge.Esprit.Set(0);
        }

        internal override void OnSimEnd(bool canWritePlayerState)
        {
            _即兴表演.Reset();
            if (canWritePlayerState)
                ClearDance();
        }

        internal override void OnUpdate(Character player)
        {
            _即兴表演.Update(player);
            if (Entities.TryGetGroundEffect(player, ActionId.即兴表演, out _) && !HasStatus(player, StatusId.即兴表演))
            {
                Entities.RemoveGroundEffect(player, ActionId.即兴表演);
                RemoveStatus(player, StatusId.舞动的热情);
            }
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
                case ActionId.瀑泻:
                case ActionId.喷泉:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    if (action == ActionId.瀑泻 || HasCombo(ActionId.瀑泻))
                        AddBasicProc(main, target, action == ActionId.瀑泻);
                    AddEspritFromHit(main, target, 5);
                    if (action == ActionId.瀑泻 || HasCombo(ActionId.瀑泻))
                        main.AddCombo(target, succeeded: action == ActionId.喷泉);
                    break;
                case ActionId.风车:
                case ActionId.落刃雨:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    main.AddHits(hits);
                    if (hits.Length != 0)
                    {
                        var first = hits[0].Target;
                        var combo = action == ActionId.风车 || HasCombo(ActionId.风车);
                        if (combo)
                            AddBasicProc(main, first, action == ActionId.风车);
                        AddEspritFromHit(main, first, 5);
                        if (combo)
                            main.AddCombo(first, succeeded: action == ActionId.落刃雨);
                    }
                    break;
                case ActionId.逆瀑泻:
                case ActionId.坠喷泉:
                    if (!TryGetEnemy(player, request, out target) || !SpendProc(player, request, action == ActionId.逆瀑泻))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    AddEspritFromHit(main, target, player.Level >= 84 ? (byte)10 : (byte)5);
                    AddFeather(main, target);
                    break;
                case ActionId.升风车:
                case ActionId.落血雨:
                    if (!SpendProc(player, request, action == ActionId.升风车))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    main.AddHits(hits);
                    if (hits.Length != 0)
                    {
                        AddEspritFromHit(main, hits[0].Target, player.Level >= 84 ? (byte)10 : (byte)5);
                        AddFeather(main, hits[0].Target);
                    }
                    break;
                case ActionId.标准舞步:
                case ActionId.技巧舞步:
                    var technical = action == ActionId.技巧舞步;
                    var dance = technical ? StatusId.技巧舞步 : StatusId.标准舞步;
                    var gauge = GetGauge();
                    var steps = new[] { DanceStep.Emboite, DanceStep.Entrechat, DanceStep.Jete, DanceStep.Pirouette }
                        .OrderBy(_ => _random.Next()).ToArray();
                    for (var i = 0; i < steps.Length; i++)
                        gauge.DanceSteps[i].Set(i < (technical ? 4 : 2) ? (byte)steps[i] : (byte)DanceStep.Finish);
                    gauge.StepIndex.Set(0);
                    main.AddStatus(player, dance, 15);
                    break;
                case ActionId.蔷薇曲脚步:
                case ActionId.小鸟交叠跳:
                case ActionId.绿叶小踢腿:
                case ActionId.金冠趾尖转:
                    var current = GetGauge();
                    var stepIndex = current.StepIndex.Get();
                    var step = (byte)((uint)action - (uint)ActionId.蔷薇曲脚步 + (uint)DanceStep.Emboite);
                    if (stepIndex < current.DanceSteps.Length && current.DanceSteps[stepIndex].Get() == step)
                        current.StepIndex.Set((byte)(stepIndex + 1));
                    main.EffectsFor(player);
                    break;
                case ActionId.标准舞步结束:
                case ActionId.单色标准舞步结束:
                case ActionId.双色标准舞步结束:
                case ActionId.技巧舞步结束:
                case ActionId.单色技巧舞步结束:
                case ActionId.双色技巧舞步结束:
                case ActionId.三色技巧舞步结束:
                case ActionId.四色技巧舞步结束:
                    var isTechnical = action == ActionId.技巧舞步结束 ||
                        action >= ActionId.单色技巧舞步结束 && action <= ActionId.四色技巧舞步结束;
                    var activeDance = isTechnical ? StatusId.技巧舞步 : StatusId.标准舞步;
                    if (!RequireStatus(player, request, activeDance))
                        return false;
                    var stepCount = GetGauge().StepIndex.Get();
                    var resolved = FinishAction(isTechnical, stepCount);
                    main.ActionId = (uint)resolved;
                    RemoveStatus(player, activeDance);
                    ClearDance();
                    if (isTechnical)
                        Build技巧舞步结束(main, packets, resolved, stepCount);
                    else
                        Build标准舞步结束(main, resolved, stepCount);
                    break;
                case ActionId.结束动作:
                    if (!RequireStatus(player, request, StatusId.结束动作预备))
                        return false;
                    Build标准舞步结束(main, action, 2);
                    RemoveStatus(player, StatusId.结束动作预备);
                    break;
                case ActionId.提拉纳:
                    if (!RequireStatus(player, request, StatusId.提拉纳预备))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 60);
                    main.AddHits(hits);
                    GainGauge(GetGauge().Esprit, 50);
                    if (hits.Length != 0)
                        main.AddGauge(hits[0].Target, 236, 50);
                    RemoveStatus(player, StatusId.提拉纳预备);
                    break;
                case ActionId.剑舞:
                case ActionId.拂晓舞:
                    if (!TryGetEnemy(player, request, out target) ||
                        action == ActionId.拂晓舞 && !RequireStatus(player, request, StatusId.拂晓舞预备) ||
                        !TrySpendGauge(player, request, GetGauge().Esprit, 50))
                        return false;
                    main.AddHits(AddAreaDamage(player, request, WeaponAttackType, decayPercent: 60, selectedTarget: target));
                    if (action == ActionId.拂晓舞)
                        RemoveStatus(player, StatusId.拂晓舞预备);
                    break;
                case ActionId.落幕舞:
                case ActionId.扇舞_急:
                case ActionId.扇舞_终:
                case ActionId.流星舞:
                    var ready = action == ActionId.落幕舞 ? StatusId.落幕舞预备 : action == ActionId.扇舞_急 ?
                        StatusId.扇舞_急预备 : action == ActionId.扇舞_终 ? StatusId.扇舞_终 : StatusId.流星舞预备;
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, ready))
                        return false;
                    main.AddHits(AddAreaDamage(player, request, WeaponAttackType,
                        decayPercent: action == ActionId.流星舞 ? (byte)75 : (byte)60,
                        selectedTarget: target));
                    RemoveStatus(player, ready);
                    break;
                case ActionId.扇舞_序:
                    if (!TryGetEnemy(player, request, out target) || !TrySpendGauge(player, request, GetGauge().Feathers, 1))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    AddFanProc(main, target);
                    break;
                case ActionId.扇舞_破:
                    if (!TrySpendGauge(player, request, GetGauge().Feathers, 1))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    main.AddHits(hits);
                    if (hits.Length != 0)
                        AddFanProc(main, hits[0].Target);
                    break;
                case ActionId.闭式舞姿:
                    if (!TryGetPartyTarget(player, request, out target))
                        return false;
                    var oldPartner = FindPartner(player);
                    if (oldPartner != null)
                        RemoveStatus(oldPartner, StatusId.舞伴, player);
                    main.AddStatus(target, StatusId.舞伴, 0);
                    main.AddStatus(target, StatusId.闭式舞姿, 0, atSource: true);
                    break;
                case ActionId.解除闭式舞姿:
                    var partner = FindPartner(player);
                    if (partner != null)
                        RemoveStatus(partner, StatusId.舞伴, player);
                    RemoveStatus(player, StatusId.闭式舞姿);
                    main.EffectsFor(player);
                    break;
                case ActionId.进攻之探戈:
                    hits = CreateHits(WithPartner(player), player.Pos);
                    main.AddHits(hits);
                    foreach (var hit in hits)
                    {
                        main.AddStatus(hit.Target, StatusId.进攻之探戈, 20, effectParam: 20);
                        if (player.Level >= 90 && hit.Target.Identity == player.Identity)
                            main.AddStatus(hit.Target, StatusId.流星舞预备, 20, atSource: true);
                    }
                    break;
                case ActionId.防守之桑巴:
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                        main.AddStatus(hit.Target, StatusId.防守之桑巴, 15,
                            effectParam: player.Level >= 98 ? (ushort)0xF1 : (ushort)0xF6);
                    break;
                case ActionId.百花争艳:
                    main.AddStatus(player, StatusId.对称投掷_百花争艳, 30, atSource: true);
                    main.AddStatus(player, StatusId.非对称投掷_百花争艳, 30, atSource: true);
                    main.AddStatus(player, StatusId.扇舞_急预备, 30, atSource: true);
                    if (player.Level >= 86)
                        main.AddStatus(player, StatusId.扇舞_终, 30, atSource: true);
                    if (player.Level >= 96)
                        main.AddStatus(player, StatusId.结束动作预备, 30, atSource: true);
                    break;
                case ActionId.治疗之华尔兹:
                    var waltz = ActionArea.Circle(5);
                    var centers = WithPartner(player).ToArray();
                    hits = CreateHits(GetPartyCandidates(player).Where(member =>
                        centers.Any(center => waltz.Contains(member.Pos, center.Pos, 0))), player.Pos);
                    main.AddHits(hits);
                    foreach (var hit in hits)
                        foreach (var center in centers)
                            if (waltz.Contains(hit.Target.Pos, center.Pos, 0))
                                main.AddHeal(hit.Target, 7500);
                    break;
                case ActionId.即兴表演:
                    _即兴表演.ApplyAfterAction(main, player, 15, param: 0x1B59, onApply: () =>
                        RefreshImprovHeals(player, Entities.PlaceGroundAreaEffect(player, request, 15, 714, 8, onTick: null)));
                    break;
                case ActionId.即兴表演结束:
                    if (!RequireStatus(player, request, StatusId.即兴表演))
                        return false;
                    var stacks = TryGetStatus(player, StatusId.舞动的热情, out var passionStatus) ? passionStatus.Param : 0;
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                    {
                        var shield = (ushort)Math.Min(ushort.MaxValue, hit.Target.MaxHP * (stacks >= 4 ? 10 : 5 + stacks) / 100);
                        main.AddStatus(hit.Target, StatusId.即兴表演结束, 30, effectParam: shield, breaksOnDamage: true);
                    }
                    _即兴表演.Stop(player);
                    RemoveStatus(player, StatusId.舞动的热情);
                    Entities.RemoveGroundEffect(player, ActionId.即兴表演);
                    break;
                case ActionId.前冲步:
                    main.EffectsFor(player);
                    break;
                default:
                    return null;
            }

            main.AnimationTarget = target;
            return true;
        }

        protected override void OnStatusApplied(Character player, Character holder, StatusId status)
        {
            if (status != StatusId.即兴表演)
                return;

            _即兴表演.OnApplied(player);
            ApplyStatus(player, StatusId.舞动的热情, 15);
        }

        protected override void OnStatusTick(Character player, Character holder, StatusId status)
        {
            switch (status)
            {
                case StatusId.即兴表演:
                    if (!_即兴表演.Tick(player))
                        break;
                    if (TryGetStatus(player, StatusId.舞动的热情, out var passion))
                        ApplyStatus(player, StatusId.舞动的热情, passion.RemainingTime,
                            (ushort)Math.Min(4, passion.Param + 1));
                    if (Entities.TryGetGroundEffect(player, ActionId.即兴表演, out var stage))
                        RefreshImprovHeals(player, stage);
                    break;
                case StatusId.伶俐_标准:
                case StatusId.伶俐_技巧:
                    // 模拟队友的演出不统计战技和魔法，队友贡献按三秒刻度固定获得。
                    var technical = status == StatusId.伶俐_技巧;
                    if (holder.Identity == player.Identity && player.Native.InCombat.Get() &&
                        (technical ? GetPartyCandidates(player).Skip(1).Any() :
                            !HasStatus(player, StatusId.伶俐_技巧) && FindPartner(player) != null))
                        GainGauge(GetGauge().Esprit, 10);
                    break;
            }
        }

        protected override void OnStatusExpired(Character player, Character holder, StatusId status, uint value)
        {
            switch (status)
            {
                case StatusId.标准舞步:
                case StatusId.技巧舞步:
                    ClearDance();
                    break;
                case StatusId.即兴表演:
                    _即兴表演.Reset();
                    break;
            }
        }

        protected override void OnSourceAction(Character player, Character holder, StatusId status, PlayerActionResult result)
        {
            if (status == StatusId.即兴表演)
                _即兴表演.OnSourceAction(player, result);
        }

        private void AddBasicProc(ActionEffects packet, Character slot, bool symmetry)
        {
            if (_random.Next(2) == 0)
                packet.AddStatus(slot, symmetry ? StatusId.对称投掷 : StatusId.非对称投掷, 30, atSource: true);
        }

        private static bool SpendProc(Character player, ActionRequest request, bool symmetry)
        {
            var natural = symmetry ? StatusId.对称投掷 : StatusId.非对称投掷;
            var flourish = symmetry ? StatusId.对称投掷_百花争艳 : StatusId.非对称投掷_百花争艳;
            var status = HasStatus(player, natural) ? natural : flourish;
            if (!RequireStatus(player, request, status))
                return false;
            RemoveStatus(player, status);
            return true;
        }

        private void AddFeather(ActionEffects packet, Character slot)
        {
            if (packet.Caster.Level >= 30 && _random.Next(2) == 0)
            {
                GainGauge(GetGauge().Feathers, 1, 4);
                packet.AddGauge(slot, 235, 1);
            }
        }

        private void AddFanProc(ActionEffects packet, Character slot)
        {
            if (packet.Caster.Level >= 66 && _random.Next(2) == 0)
                packet.AddStatus(slot, StatusId.扇舞_急预备, 30, atSource: true);
        }

        private void AddEspritFromHit(ActionEffects packet, Character slot, byte amount)
        {
            var player = packet.Caster;
            if (HasStatus(player, StatusId.伶俐_标准) || HasStatus(player, StatusId.伶俐_技巧))
            {
                GainGauge(GetGauge().Esprit, amount);
                packet.AddGauge(slot, 236, amount);
            }
        }

        private static void Build技巧舞步结束(ActionEffects main, ActionEffectPackets packets, ActionId action, int steps)
        {
            var player = main.Caster;
            var origin = player.Pos;
            var sourceEffects = new List<ActionEffect> { new ActionEffect { Type = 0x3D } };
            main.AddHits(CreateMixedAreaDamageHits(GetAreaEnemies(player, main.Request, origin), origin, new[] { (player, sourceEffects) },
                (uint)action, WeaponAttackType, decayPercent: 60));

            // 预备状态随第一个目标槽发送，实际生效对象是施放者。
            var first = main.Hits[0].Target;
            if (player.Level >= 82)
                main.AddStatus(first, StatusId.提拉纳预备, 30, atSource: true);
            if (player.Level >= 100)
                main.AddStatus(first, StatusId.拂晓舞预备, 30, atSource: true);

            if (steps != 0)
            {
                // 双色和四色舞步的团队增益延迟单独指定，其余情况用技能的效果延迟。
                var delay = steps == 2 ? 0.315 : steps == 4 ? 0.569 :
                    GameDataService.Instance.GetActionEffectTiming((uint)action)?.FirstTargetDelay ?? StatusDelayInfo.DefaultInitDelay;
                var team = packets.Add(delay);
                team.ActionId = (uint)ActionId.单色技巧舞步结束_队伍 + (uint)steps - 1;
                team.Build = packet =>
                {
                    var buffHits = CreateDanceBuffHits(player, true, steps);
                    packet.AddHits(buffHits);
                    AddDanceBuffs(packet, buffHits, true, steps);
                };
            }
        }

        private static void Build标准舞步结束(ActionEffects main, ActionId action, int steps)
        {
            var player = main.Caster;
            var origin = player.Pos;
            var buffHits = CreateDanceBuffHits(player, false, steps);
            main.AddHits(CreateMixedAreaDamageHits(GetAreaEnemies(player, main.Request, origin), origin, buffHits,
                (uint)action, WeaponAttackType, decayPercent: 60));
            AddDanceBuffs(main, buffHits, false, steps);
            // 落幕舞预备随第一个目标槽发送。无伤害和增益目标时，用施放者占据首槽。
            if (player.Level >= 92)
                main.AddStatus(main.Hits.Count == 0 ? player : main.Hits[0].Target, StatusId.落幕舞预备, 30, atSource: true);
        }

        private static int GetDanceBonus(bool technical, int steps)
            => technical ? steps == 4 ? 5 : steps : steps == 2 ? 5 : steps == 1 ? 2 : 0;

        /// <summary>为舞步结束的增益对象建立目标槽。舞步数不足而没有增益时不占用目标槽。</summary>
        private static (Character Target, List<ActionEffect> Effects)[] CreateDanceBuffHits(Character player, bool technical,
            int steps)
        {
            if (GetDanceBonus(technical, steps) == 0)
                return Array.Empty<(Character Target, List<ActionEffect> Effects)>();

            var range = ActionArea.Circle(30);
            var origin = player.Pos;
            var party = technical ? GetPartyInRange(player, range, origin) :
                WithPartner(player).Where(member => range.Contains(member.Pos, origin, 0));
            return CreateHits(party);
        }

        private static void AddDanceBuffs(ActionEffects packet, IEnumerable<(Character Target, List<ActionEffect> Effects)> hits,
            bool technical, int steps)
        {
            var bonus = (ushort)GetDanceBonus(technical, steps);
            var finish = technical ? StatusId.技巧舞步结束 : StatusId.标准舞步结束;
            var esprit = technical ? StatusId.伶俐_技巧 : StatusId.伶俐_标准;
            var duration = technical ? 20 : 60;
            foreach (var hit in hits)
            {
                packet.AddStatus(hit.Target, finish, duration, effectParam: bonus);
                if (packet.Caster.Level >= 76)
                    packet.AddStatus(hit.Target, esprit, duration);
            }
        }

        private void ClearDance()
        {
            var gauge = GetGauge();
            for (var i = 0; i < gauge.DanceSteps.Length; i++)
                gauge.DanceSteps[i].Set((byte)DanceStep.Finish);
            gauge.StepIndex.Set(0);
        }

        private static ActionId FinishAction(bool technical, int steps)
        {
            if (technical)
                return steps == 0 ? ActionId.技巧舞步结束 : (ActionId)((uint)ActionId.单色技巧舞步结束 + steps - 1);
            return steps == 0 ? ActionId.标准舞步结束 : (ActionId)((uint)ActionId.单色标准舞步结束 + steps - 1);
        }

        private static Character FindPartner(Character player)
            => GetPartyCandidates(player).FirstOrDefault(member => TryGetStatus(member, StatusId.舞伴, out _, player));

        private static IEnumerable<Character> WithPartner(Character player)
        {
            yield return player;
            var partner = FindPartner(player);
            if (partner != null)
                yield return partner;
        }

        private static void RefreshImprovHeals(Character player, SimEntityManager.GroundEffect stage)
        {
            foreach (var member in GetPartyCandidates(player).Where(stage.Contains))
                ApplyHoTDoT(player, member, StatusId.享受即兴表演, 15, 2500, isHealing: true);
        }
    }
}
