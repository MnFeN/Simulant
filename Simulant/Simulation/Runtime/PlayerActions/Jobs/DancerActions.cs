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
        private readonly StationaryStatus<StatusId> _即兴表演 = new StationaryStatus<StatusId>(StatusId.即兴表演);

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

        internal override bool TryHandleAction(Character player, ActionRequest request)
        {
            var target = player;
            var effects = new List<ActionEffect>();
            IReadOnlyList<(Character Target, List<ActionEffect> Effects)> hits = null;
            var action = (ActionId)request.ActionId;
            var resolved = action;
            switch (action)
            {
                case ActionId.瀑泻:
                case ActionId.喷泉:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    if (action == ActionId.瀑泻 || HasCombo(ActionId.瀑泻))
                        AddBasicProc(player, effects, action == ActionId.瀑泻);
                    AddEspritFromHit(player, effects, 5);
                    if (action == ActionId.瀑泻 || HasCombo(ActionId.瀑泻))
                        AddWeaponCombo(effects, action, comboSucceeded: action == ActionId.喷泉);
                    break;
                case ActionId.风车:
                case ActionId.落刃雨:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    if (hits.Count != 0)
                    {
                        var first = hits[0].Effects;
                        var combo = action == ActionId.风车 || HasCombo(ActionId.风车);
                        if (combo)
                            AddBasicProc(player, first, action == ActionId.风车);
                        AddEspritFromHit(player, first, 5);
                        if (combo)
                            AddWeaponCombo(first, action, comboSucceeded: action == ActionId.落刃雨);
                    }
                    break;
                case ActionId.逆瀑泻:
                case ActionId.坠喷泉:
                    if (!TryGetEnemy(player, request, out target) || !SpendProc(player, request, action == ActionId.逆瀑泻))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    AddEspritFromHit(player, effects, player.Level >= 84 ? (byte)10 : (byte)5);
                    AddFeather(player, effects);
                    break;
                case ActionId.升风车:
                case ActionId.落血雨:
                    if (!SpendProc(player, request, action == ActionId.升风车))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    if (hits.Count != 0)
                    {
                        AddEspritFromHit(player, hits[0].Effects, player.Level >= 84 ? (byte)10 : (byte)5);
                        AddFeather(player, hits[0].Effects);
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
                    AddSelfStatus(player, effects, dance, 15);
                    ObserveStatus(player, dance, onExpire: _ => ClearDance());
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
                        return true;
                    var stepCount = GetGauge().StepIndex.Get();
                    resolved = FinishAction(isTechnical, stepCount);
                    RemoveStatus(player, activeDance);
                    ClearDance();
                    if (isTechnical)
                    {
                        Resolve技巧舞步结束(player, request, resolved, stepCount);
                        return true;
                    }

                    hits = Build标准舞步结束(player, request, resolved, stepCount);
                    break;
                case ActionId.结束动作:
                    if (!RequireStatus(player, request, StatusId.结束动作预备))
                        return true;
                    hits = Build标准舞步结束(player, request, action, 2);
                    RemoveStatus(player, StatusId.结束动作预备);
                    break;
                case ActionId.提拉纳:
                    if (!RequireStatus(player, request, StatusId.提拉纳预备))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 60);
                    GainGauge(GetGauge().Esprit, 50);
                    if (hits.Count != 0)
                        AddGaugeEffect(hits[0].Effects, 236, 50);
                    RemoveStatus(player, StatusId.提拉纳预备);
                    break;
                case ActionId.剑舞:
                case ActionId.拂晓舞:
                    if (!TryGetEnemy(player, request, out target) ||
                        action == ActionId.拂晓舞 && !RequireStatus(player, request, StatusId.拂晓舞预备) ||
                        !TrySpendGauge(player, request, GetGauge().Esprit, 50))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 60, selectedTarget: target);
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
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType,
                        decayPercent: action == ActionId.流星舞 ? (byte)75 : (byte)60,
                        selectedTarget: target);
                    RemoveStatus(player, ready);
                    break;
                case ActionId.扇舞_序:
                    if (!TryGetEnemy(player, request, out target) || !TrySpendGauge(player, request, GetGauge().Feathers, 1))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    AddFanProc(player, effects);
                    break;
                case ActionId.扇舞_破:
                    if (!TrySpendGauge(player, request, GetGauge().Feathers, 1))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    if (hits.Count != 0)
                        AddFanProc(player, hits[0].Effects);
                    break;
                case ActionId.闭式舞姿:
                    if (!TryGetPartyTarget(player, request, out target))
                        return true;
                    var oldPartner = FindPartner(player);
                    if (oldPartner != null)
                        RemoveStatus(oldPartner, StatusId.舞伴, player);
                    AddTargetStatus(player, target, effects, StatusId.舞伴, 0);
                    AddSourceStatus(player, effects, StatusId.闭式舞姿, 0);
                    break;
                case ActionId.解除闭式舞姿:
                    var partner = FindPartner(player);
                    if (partner != null)
                        RemoveStatus(partner, StatusId.舞伴, player);
                    RemoveStatus(player, StatusId.闭式舞姿);
                    break;
                case ActionId.进攻之探戈:
                    hits = CreateHits(WithPartner(player), player.Pos);
                    foreach (var hit in hits)
                    {
                        AddTargetStatus(player, hit.Target, hit.Effects, StatusId.进攻之探戈, 20, effectParam: 20);
                        if (player.Level >= 90 && hit.Target.Identity == player.Identity)
                            AddSourceStatus(player, hit.Effects, StatusId.流星舞预备, 20);
                    }
                    break;
                case ActionId.防守之桑巴:
                    hits = CreateHits(GetPartyInRange(player, request));
                    foreach (var hit in hits)
                        AddTargetStatus(player, hit.Target, hit.Effects, StatusId.防守之桑巴, 15,
                            effectParam: player.Level >= 98 ? (ushort)0xF1 : (ushort)0xF6);
                    break;
                case ActionId.百花争艳:
                    AddSourceStatus(player, effects, StatusId.对称投掷_百花争艳, 30);
                    AddSourceStatus(player, effects, StatusId.非对称投掷_百花争艳, 30);
                    AddSourceStatus(player, effects, StatusId.扇舞_急预备, 30);
                    if (player.Level >= 86)
                        AddSourceStatus(player, effects, StatusId.扇舞_终, 30);
                    if (player.Level >= 96)
                        AddSourceStatus(player, effects, StatusId.结束动作预备, 30);
                    break;
                case ActionId.治疗之华尔兹:
                    var waltz = ActionArea.Circle(5);
                    var centers = WithPartner(player).ToArray();
                    hits = CreateHits(GetPartyCandidates(player).Where(member =>
                        centers.Any(center => waltz.Contains(member.Pos, center.Pos, 0))), player.Pos);
                    foreach (var hit in hits)
                        foreach (var center in centers)
                            if (waltz.Contains(hit.Target.Pos, center.Pos, 0))
                                AddHealing(hit.Effects, 7500);
                    break;
                case ActionId.即兴表演:
                    SimEntityManager.GroundEffect stage = null;
                    _即兴表演.ApplyAfterAction(player, effects, 15, () =>
                    {
                        if (TryGetStatus(player, StatusId.舞动的热情, out var passion))
                            ApplyStatus(player, StatusId.舞动的热情, passion.RemainingTime,
                                (ushort)Math.Min(4, passion.Param + 1));
                        RefreshImprovHeals(player, stage);
                    }, interval: 3, param: 0x1B59, onApply: () =>
                    {
                        ApplyStatus(player, StatusId.舞动的热情, 15);
                        // 7.58 回放使用 714 号区域，半径 8 米。
                        stage = Entities.PlaceGroundAreaEffect(player, request, 15, 714, 8, onTick: null);
                        RefreshImprovHeals(player, stage);
                    });
                    break;
                case ActionId.即兴表演结束:
                    if (!RequireStatus(player, request, StatusId.即兴表演))
                        return true;
                    var stacks = TryGetStatus(player, StatusId.舞动的热情, out var passionStatus) ? passionStatus.Param : 0;
                    hits = CreateHits(GetPartyInRange(player, request));
                    foreach (var hit in hits)
                    {
                        var shield = (ushort)Math.Min(ushort.MaxValue, hit.Target.MaxHP * (stacks >= 4 ? 10 : 5 + stacks) / 100);
                        AddTargetStatus(player, hit.Target, hit.Effects, StatusId.即兴表演结束, 30, effectParam: shield, breaksOnDamage: true);
                    }
                    _即兴表演.Stop(player);
                    RemoveStatus(player, StatusId.舞动的热情);
                    Entities.RemoveGroundEffect(player, ActionId.即兴表演);
                    break;
                case ActionId.前冲步:
                    break;
                default:
                    return false;
            }

            ResolvePlayerAction(player, request, target, effects, resolved, hits);
            return true;
        }

        private void AddBasicProc(Character player, List<ActionEffect> effects, bool symmetry)
        {
            if (_random.Next(2) == 0)
                AddSourceStatus(player, effects, symmetry ? StatusId.对称投掷 : StatusId.非对称投掷, 30);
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

        private void AddFeather(Character player, List<ActionEffect> effects)
        {
            if (player.Level >= 30 && _random.Next(2) == 0)
            {
                GainGauge(GetGauge().Feathers, 1, 4);
                AddGaugeEffect(effects, 235, 1);
            }
        }

        private void AddFanProc(Character player, List<ActionEffect> effects)
        {
            if (player.Level >= 66 && _random.Next(2) == 0)
                AddSourceStatus(player, effects, StatusId.扇舞_急预备, 30);
        }

        private void AddEspritFromHit(Character player, List<ActionEffect> effects, byte amount)
        {
            if (HasStatus(player, StatusId.伶俐_标准) || HasStatus(player, StatusId.伶俐_技巧))
            {
                GainGauge(GetGauge().Esprit, amount);
                AddGaugeEffect(effects, 236, amount);
            }
        }

        private void Resolve技巧舞步结束(Character player, ActionRequest request, ActionId action, int steps)
        {
            var packets = new ActionEffectPackets(player, request);
            var main = packets.Add(0);
            main.ActionId = (uint)action;
            var origin = player.Pos;
            var sourceEffects = new List<ActionEffect> { new ActionEffect { Type = 0x3D } };
            main.AddHits(CreateMixedAreaDamageHits(GetAreaEnemies(player, request, origin), origin, new[] { (player, sourceEffects) },
                (uint)action, WeaponAttackType, decayPercent: 60));

            // 7.58 回放的预备状态随首槽发送，实际受者仍为施放者。
            var firstEffects = main.Hits[0].Effects;
            if (player.Level >= 82)
                AddSourceStatus(player, firstEffects, StatusId.提拉纳预备, 30);
            if (player.Level >= 100)
                AddSourceStatus(player, firstEffects, StatusId.拂晓舞预备, 30);

            if (steps != 0)
            {
                // 双色的 315 ms 来自一份配对，四色使用 340 次国服 7.58 配对的中位数。
                var delay = steps == 2 ? 0.315 : steps == 4 ? 0.569 :
                    GameDataService.Instance.GetActionEffectTiming((uint)action)?.FirstTargetDelay ?? StatusDelayInfo.DefaultInitDelay;
                var team = packets.Add(delay);
                team.ActionId = (uint)ActionId.单色技巧舞步结束_队伍 + (uint)steps - 1;
                team.Build = packet => packet.AddHits(BuildDanceBuffHits(player, true, steps));
            }

            Entities.ResolveActionEffects(packets, this);
        }

        private (Character Target, List<ActionEffect> Effects)[] Build标准舞步结束(Character player, ActionRequest request,
            ActionId action, int steps)
        {
            var origin = player.Pos;
            var hits = CreateMixedAreaDamageHits(GetAreaEnemies(player, request, origin), origin, BuildDanceBuffHits(player, false, steps),
                (uint)action, WeaponAttackType, decayPercent: 60);
            if (player.Level >= 92)
            {
                // 国服回放落幕舞预备随首槽发送。无伤害和舞步增益时仍需向自身发送预备状态。
                if (hits.Length == 0)
                    hits = CreateHits(new[] { player });
                AddSourceStatus(player, hits[0].Effects, StatusId.落幕舞预备, 30);
            }
            return hits;
        }

        private (Character Target, List<ActionEffect> Effects)[] BuildDanceBuffHits(Character player, bool technical, int steps)
        {
            var bonus = technical ? steps == 4 ? 5 : steps : steps == 2 ? 5 : steps == 1 ? 2 : 0;
            var finish = technical ? StatusId.技巧舞步结束 : StatusId.标准舞步结束;
            var esprit = technical ? StatusId.伶俐_技巧 : StatusId.伶俐_标准;
            var duration = technical ? 20 : 60;
            var range = ActionArea.Circle(30);
            var origin = player.Pos;
            var party = technical ? GetPartyInRange(player, range, origin) :
                WithPartner(player).Where(member => range.Contains(member.Pos, origin, 0));
            var hits = new List<(Character Target, List<ActionEffect> Effects)>();
            foreach (var member in party)
            {
                var effects = new List<ActionEffect>();
                if (bonus > 0)
                {
                    AddTargetStatus(player, member, effects, finish, duration, effectParam: (ushort)bonus);
                    if (player.Level >= 76)
                        AddTargetStatus(player, member, effects, esprit, duration);
                }
                if (effects.Count != 0)
                    hits.Add((member, effects));
            }

            // 模拟队友的演出不统计战技和魔法，队友贡献按三秒刻度固定获得。
            if (bonus > 0 && player.Level >= 76)
                ObserveStatus(player, esprit, onTick: _ =>
                {
                    if (player.Native.InCombat.Get() &&
                        (technical ? GetPartyCandidates(player).Skip(1).Any() :
                            !HasStatus(player, StatusId.伶俐_技巧) && FindPartner(player) != null))
                        GainGauge(GetGauge().Esprit, 10);
                });
            return hits.ToArray();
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
