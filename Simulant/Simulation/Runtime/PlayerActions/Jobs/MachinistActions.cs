using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game.FFCS.Client.Game.Control;
using Simulant.Game.FFCS.Client.Game.Gauge;
using Simulant.Simulation.Geometry;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using static Simulant.Simulation.Runtime.PlayerActions.PlayerActionRules;
using static Simulant.Utils.Maths;

namespace Simulant.Simulation.Runtime.PlayerActions.Jobs
{
    [DevState(Job.MCH, DevState.Unchecked)]
    internal sealed class MachinistActions : JobActionsBase<MachinistActions, MachinistGauge, MachinistActions.ActionId, MachinistActions.StatusId>
    {
        internal enum ActionId : uint
        {
            车式浮空炮塔 = 2864,
            齐射 = 2891,
            分裂弹 = 2866,
            独头弹 = 2868,
            散射 = 2870,
            热弹 = 2872,
            狙击弹 = 2873,
            虹吸弹 = 2874,
            整备 = 2876,
            野火 = 2878,
            武装解除 = 2887,
            弹射 = 2890,
            热冲击 = 7410,
            热分裂弹 = 7411,
            热独头弹 = 7412,
            热狙击弹 = 7413,
            枪管加热 = 7414,
            超档车式炮塔 = 7415,
            超负荷车式炮塔 = 7416,
            火焰喷射器 = 7418,
            自动弩 = 16497,
            钻头 = 16498,
            毒菌冲击 = 16499,
            空气锚 = 16500,
            后式自走人偶 = 16501,
            超档后式人偶 = 16502,
            打桩枪 = 16503,
            铁臂拳 = 16504,
            起爆 = 16766,
            策动 = 16889,
            滚轮冲 = 17206,
            超荷 = 17209,
            霰弹枪 = 25786,
            王室对撞机 = 25787,
            回转飞锯 = 25788,
            烈焰弹 = 36978,
            双将 = 36979,
            将死 = 36980,
            掘地飞轮 = 36981,
            全金属爆发 = 36982
        }

        internal enum StatusId : ushort
        {
            整备 = 851,
            武装解除 = 860,
            野火_目标 = 861,
            火焰喷射器 = 1205,
            毒菌冲击 = 1866,
            野火 = 1946,
            策动 = 1951,
            过热 = 2688,
            超荷预备 = 3864,
            掘地飞轮预备 = 3865,
            全金属爆发预备 = 3866
        }

        private const byte WeaponAttackType = 2;
        // Dalamud 的 MCHGauge.IsOverheated 和 IsRobotActive 使用 TimerActive 的下面两位。
        private const byte OverheatTimer = 1;
        private const byte SummonTimer = 2;
        private readonly StationaryStatus<StatusId> _火焰喷射器 = new StationaryStatus<StatusId>(StatusId.火焰喷射器, interval: 1);
        private Character _野火Target;
        private int _野火Hits;
        private SimActor _人偶;
        private bool _超档;

        protected override IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays { get; } =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.整备, StatusId.整备)] = 0,
                [(ActionId.枪管加热, StatusId.超荷预备)] = 0,
                [(ActionId.枪管加热, StatusId.全金属爆发预备)] = 0,
                [(ActionId.毒菌冲击, StatusId.毒菌冲击)] = true,
                [(ActionId.策动, StatusId.策动)] = true,
                [(ActionId.超荷, StatusId.过热)] = 0,
                [(ActionId.回转飞锯, StatusId.掘地飞轮预备)] = 0
            };

        protected override IReadOnlyDictionary<ActionId, float> SpecialAnimationLocks { get; } =
            new Dictionary<ActionId, float>();

        private MachinistActions()
        {
        }

        internal override void OnSimStart()
        {
            var gauge = GetGauge();
            gauge.Heat.Set(0);
            gauge.Battery.Set(0);
            gauge.LastSummonBatteryPower.Set(0);
            ClearOverheat();
            ClearSummonTimer();
        }

        internal override void OnSimEnd(bool canWritePlayerState)
        {
            _火焰喷射器.Reset();
            _野火Target = null;
            _野火Hits = 0;
            _人偶 = null;
            _超档 = false;
            if (canWritePlayerState)
            {
                ClearOverheat();
                ClearSummonTimer();
            }
        }

        internal override void OnUpdate(Character player) => _火焰喷射器.Update(player);

        protected override bool? BuildAction(ActionEffects main, ActionEffectPackets packets)
        {
            var player = main.Caster;
            var request = main.Request;
            var target = player;
            (Character Target, List<ActionEffect> Effects)[] hits;
            var action = (ActionId)main.ActionId;
            switch (action)
            {
                case ActionId.分裂弹:
                case ActionId.热分裂弹:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    AddHeat(main, target, 5);
                    main.AddCombo(target, ActionId.分裂弹);
                    break;
                case ActionId.独头弹:
                case ActionId.热独头弹:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    if (HasCombo(ActionId.分裂弹))
                    {
                        AddHeat(main, target, 5);
                        main.AddCombo(target, ActionId.独头弹, succeeded: true);
                    }
                    break;
                case ActionId.狙击弹:
                case ActionId.热狙击弹:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    if (HasCombo(ActionId.独头弹))
                    {
                        AddHeat(main, target, 5);
                        AddBattery(main, target, 10);
                        main.AddCombo(target, ActionId.狙击弹, succeeded: true);
                    }
                    break;
                case ActionId.散射:
                case ActionId.霰弹枪:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target);
                    main.AddHits(hits);
                    if (hits.Length != 0)
                        AddHeat(main, hits[0].Target, action == ActionId.霰弹枪 ? (byte)10 : (byte)5);
                    break;
                case ActionId.整备:
                    main.AddStatus(player, StatusId.整备, 5);
                    break;
                case ActionId.热弹:
                case ActionId.空气锚:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    AddBattery(main, target, 20);
                    break;
                case ActionId.钻头:
                case ActionId.虹吸弹:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    break;
                case ActionId.回转飞锯:
                case ActionId.掘地飞轮:
                case ActionId.全金属爆发:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    if (action == ActionId.掘地飞轮 && !RequireStatus(player, request, StatusId.掘地飞轮预备) ||
                        action == ActionId.全金属爆发 && !RequireStatus(player, request, StatusId.全金属爆发预备))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType,
                        decayPercent: action == ActionId.全金属爆发 ? (byte)50 : (byte)65, selectedTarget: target);
                    main.AddHits(hits);
                    // 电能和掘地飞轮预备随首槽发送，范围打空时都不获得。
                    if (hits.Length != 0 && action != ActionId.全金属爆发)
                        AddBattery(main, hits[0].Target, 20);
                    if (action == ActionId.回转飞锯 && player.Level >= 96)
                    {
                        if (hits.Length != 0)
                            main.AddStatus(hits[0].Target, StatusId.掘地飞轮预备, 30, atSource: true);
                    }
                    else if (action == ActionId.掘地飞轮)
                        RemoveStatus(player, StatusId.掘地飞轮预备);
                    else if (action == ActionId.全金属爆发)
                        RemoveStatus(player, StatusId.全金属爆发预备);
                    break;
                case ActionId.弹射:
                case ActionId.双将:
                case ActionId.将死:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddHits(AddAreaDamage(player, request, WeaponAttackType, decayPercent: 30, selectedTarget: target));
                    break;
                case ActionId.毒菌冲击:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target);
                    main.AddHits(hits);
                    foreach (var hit in hits)
                        main.AddHoTDoT(hit.Target, StatusId.毒菌冲击, 15, 10000);
                    break;
                case ActionId.枪管加热:
                    main.AddStatus(player, StatusId.超荷预备, 30, atSource: true);
                    if (player.Level >= 100)
                        main.AddStatus(player, StatusId.全金属爆发预备, 30, atSource: true);
                    break;
                case ActionId.超荷:
                    var gauge = GetGauge();
                    if (HasStatus(player, StatusId.超荷预备))
                        RemoveStatus(player, StatusId.超荷预备);
                    else if (!TrySpendGauge(player, request, gauge.Heat, 50))
                        return false;
                    gauge.OverheatTimeRemaining.Set(10000);
                    gauge.TimerActive.Set((byte)(gauge.TimerActive.Get() | OverheatTimer));
                    main.AddStatus(player, StatusId.过热, 10, param: 5, atSource: true);
                    break;
                case ActionId.热冲击:
                case ActionId.烈焰弹:
                case ActionId.自动弩:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.过热))
                        return false;
                    if (action == ActionId.自动弩)
                        main.AddHits(AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target));
                    else
                    {
                        main.AddDamage(target, WeaponAttackType);
                        ReduceCooldown(player.Level >= 92 ? ActionId.双将 : ActionId.虹吸弹, 15);
                        ReduceCooldown(player.Level >= 92 ? ActionId.将死 : ActionId.弹射, 15);
                    }
                    ConsumeStatusStack(player, StatusId.过热);
                    if (!HasStatus(player, StatusId.过热))
                        ClearOverheat();
                    break;
                case ActionId.野火:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    _野火Target = target;
                    _野火Hits = 0;
                    main.AddStatus(target, StatusId.野火_目标, 10);
                    main.AddStatus(target, StatusId.野火, 10, effectParam: 0xE800, atSource: true);
                    break;
                case ActionId.起爆:
                    if (!RequireStatus(player, request, StatusId.野火))
                        return false;
                    target = _野火Target;
                    if (target != null)
                    {
                        RemoveStatus(target, StatusId.野火_目标, player);
                        Detonate(player, target, main.EffectsFor(target));
                    }
                    else
                    {
                        RemoveStatus(player, StatusId.野火);
                        target = player;
                    }
                    break;
                case ActionId.车式浮空炮塔:
                case ActionId.后式自走人偶:
                    if (!TryDeployPet(player, request, action == ActionId.后式自走人偶))
                        return false;
                    main.EffectsFor(player);
                    break;
                case ActionId.超档车式炮塔:
                case ActionId.超档后式人偶:
                    _超档 = true;
                    if (_人偶 != null)
                        FinishPet(player, _人偶, action == ActionId.超档后式人偶);
                    main.EffectsFor(player);
                    break;
                case ActionId.火焰喷射器:
                    _火焰喷射器.ApplyAfterAction(main, player, 10, effectParam: 0xCE4);
                    break;
                case ActionId.武装解除:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddStatus(target, StatusId.武装解除, 10, effectParam: 0xF6);
                    break;
                case ActionId.策动:
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                        main.AddStatus(hit.Target, StatusId.策动, 15, effectParam: player.Level >= 98 ? (ushort)0xF1 : (ushort)0xF6);
                    break;
                default:
                    return null;
            }

            if (GetAction(request).ActionCategory.RowId == 3 && action != ActionId.全金属爆发 &&
                HasStatus(player, StatusId.整备))
                RemoveStatus(player, StatusId.整备);
            main.AnimationTarget = target;
            return true;
        }

        protected override void OnStatusApplied(Character player, Character holder, StatusId status)
        {
            if (status == StatusId.火焰喷射器)
                _火焰喷射器.OnApplied(player);
        }

        /// <summary>火焰喷射器每秒以当前位置和朝向判定一次扇形伤害。</summary>
        protected override void OnStatusTick(Character player, Character holder, StatusId status)
        {
            if (status != StatusId.火焰喷射器 || !_火焰喷射器.Tick(player))
                return;

            var origin = player.Pos;
            var targets = CreateHits(GetAreaEnemies(ActionArea.Cone(12, 90), origin, player.Heading), origin);
            foreach (var hit in targets)
                AddDamage(hit.Effects, ActionId.火焰喷射器, WeaponAttackType);
            Entities.ResolveActionResults(player, null, player, ActionId.火焰喷射器, targets);
        }

        protected override void OnStatusExpired(Character player, Character holder, StatusId status, uint value)
        {
            switch (status)
            {
                case StatusId.火焰喷射器:
                    _火焰喷射器.Reset();
                    break;
                case StatusId.过热:
                    ClearOverheat();
                    break;
                case StatusId.野火_目标:
                    // 野火到期时按期间命中的战技数引爆。
                    var detonation = new List<ActionEffect>();
                    Detonate(player, holder, detonation);
                    Entities.ResolveActionResults(player, null, holder, ActionId.起爆, new[] { (holder, detonation) });
                    break;
            }
        }

        protected override void OnSourceAction(Character player, Character holder, StatusId status, PlayerActionResult result)
        {
            switch (status)
            {
                case StatusId.火焰喷射器:
                    _火焰喷射器.OnSourceAction(player, result);
                    break;
                case StatusId.野火_目标:
                    if (result.IsWeaponskill && result.DamagedTargets.Any(enemy => enemy.Identity == holder.Identity))
                        _野火Hits = Math.Min(_野火Hits + 1, 6);
                    break;
            }
        }

        private void AddHeat(ActionEffects packet, Character target, byte amount)
        {
            GainGauge(GetGauge().Heat, amount);
            packet.AddGauge(target, 169, amount);
        }

        private void AddBattery(ActionEffects packet, Character target, byte amount)
        {
            GainGauge(GetGauge().Battery, amount);
            packet.AddGauge(target, 245, amount);
        }

        private void Detonate(Character player, Character target, List<ActionEffect> effects)
        {
            if (_野火Hits != 0 && IsEnemy(target))
                AddDamage(effects, ActionId.野火, WeaponAttackType, (ushort)(_野火Hits * 10000));
            _野火Target = null;
            _野火Hits = 0;
            RemoveStatus(player, StatusId.野火);
        }

        private void ClearOverheat()
        {
            var gauge = GetGauge();
            gauge.OverheatTimeRemaining.Set(0);
            gauge.TimerActive.Set((byte)(gauge.TimerActive.Get() & ~OverheatTimer));
        }

        private void ClearSummonTimer()
        {
            var gauge = GetGauge();
            gauge.SummonTimeRemaining.Set(0);
            gauge.TimerActive.Set((byte)(gauge.TimerActive.Get() & ~SummonTimer));
        }

        private bool TryDeployPet(Character player, ActionRequest request, bool queen)
        {
            var gauge = GetGauge();
            var power = gauge.Battery.Get();
            if (power < 50)
            {
                player.RejectActionResult(request, 572);
                return false;
            }

            gauge.Battery.Set(0);
            gauge.LastSummonBatteryPower.Set(power);
            var duration = queen ? 12 : 9;
            gauge.SummonTimeRemaining.Set((short)(duration * 1000));
            gauge.TimerActive.Set((byte)(gauge.TimerActive.Get() | SummonTimer));
            _超档 = false;
            var petId = queen ? (byte)18 : (byte)8;
            SpawnActionPet(player, queen ? 10490u : 3256u, queen ? 8230u : 3666u, petId, StartPetAttacks);
            return true;

            void StartPetAttacks(SimActor pet)
            {
                _人偶 = pet;
                Entities.RegisterPlayerPet(player, pet, petId);
                if (_超档)
                {
                    FinishPet(player, pet, queen);
                    return;
                }

                var firstAttack = queen ? 4.8 : 1.5;
                var interval = queen ? 1.6 : 3;
                for (var time = firstAttack; time < duration; time += interval)
                {
                    var initial = time == firstAttack;
                    Entities.Scheduler.ScheduleAfter(time, ResolveAttack, "机工士召唤物攻击");

                    void ResolveAttack()
                    {
                        if (!ReferenceEquals(_人偶, pet))
                            return;
                        var enemy = SelectedEnemy();
                        if (enemy == null)
                            return;
                        var attack = queen ? ActionId.铁臂拳 : ActionId.齐射;
                        if (queen && initial && Distance(pet.Pos, enemy.Pos) > 5)
                            attack = ActionId.滚轮冲;
                        ResolvePetAttack(pet, enemy, attack, WeaponAttackType);
                    }
                }
                Entities.Scheduler.ScheduleAfter(duration, () => FinishPet(player, pet, queen), "机工士召唤物终结");
            }
        }

        private void FinishPet(Character player, SimActor pet, bool queen)
        {
            if (!ReferenceEquals(_人偶, pet))
                return;

            _人偶 = null;
            _超档 = false;
            ClearSummonTimer();
            var enemy = SelectedEnemy();
            if (enemy != null)
                ResolvePetAttack(pet, enemy, queen ? ActionId.打桩枪 : ActionId.超负荷车式炮塔, WeaponAttackType);
            if (queen && player.Level >= 86 && enemy != null)
                Entities.Scheduler.ScheduleAfter(2.1, () => ResolvePetAttack(pet, enemy, ActionId.王室对撞机, WeaponAttackType),
                    "播放王室对撞机");
            Entities.Scheduler.ScheduleAfter(queen ? 4 : 1.6, () => Entities.Delete(pet), "回收机工士召唤物");
        }

        private static Character SelectedEnemy()
        {
            var address = TargetSystem.Instance().Target.Get();
            return PluginHost.Instance.EntityProvider.GetCharacters()
                .FirstOrDefault(actor => actor.Address == address && IsEnemy(actor));
        }
    }
}
