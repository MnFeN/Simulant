using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game.FFCS.Client.Game.Gauge;
using Simulant.Simulation.Timeline;
using System.Collections.Generic;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using static Simulant.Simulation.Runtime.PlayerActions.PlayerActionRules;

namespace Simulant.Simulation.Runtime.PlayerActions.Jobs
{
    [DevState(Job.DRG, DevState.Unchecked)]
    internal sealed class DragoonActions : JobActionsBase<DragoonActions, DragoonGauge, DragoonActions.ActionId, DragoonActions.StatusId>
    {
        internal enum ActionId : uint
        {
            精准刺 = 75,
            贯通刺 = 78,
            龙剑 = 83,
            直刺 = 84,
            猛枪 = 85,
            死天枪 = 86,
            开膛枪 = 87,
            樱花怒放 = 88,
            贯穿尖 = 90,
            回避跳跃 = 94,
            龙炎冲 = 96,
            龙牙龙爪 = 3554,
            武神枪 = 3555,
            龙尾大回旋 = 3556,
            战斗连祷 = 3557,
            音速刺 = 7397,
            幻象冲 = 7399,
            死者之岸 = 7400,
            山境酷刑 = 16477,
            高跳 = 16478,
            龙眼雷电 = 16479,
            坠星冲 = 16480,
            龙眼苍穹 = 25770,
            苍穹刺 = 25771,
            樱花缭乱 = 25772,
            天龙点睛 = 25773,
            龙翼滑翔 = 36951,
            云蒸龙变 = 36952,
            龙炎升 = 36953,
            前冲刺 = 36954,
            螺旋击 = 36955,
            渡星冲 = 36956
        }

        internal enum StatusId : ushort
        {
            龙剑 = 116,
            樱花怒放 = 118,
            战斗连祷 = 786,
            幻象冲预备 = 1243,
            龙眼 = 1863,
            猛枪 = 1864,
            贯穿尖效果提高 = 1870,
            樱花缭乱 = 2719,
            龙枪 = 2720,
            死者之岸预备 = 3844,
            龙炎升预备 = 3845,
            渡星冲预备 = 3846
        }

        private const byte WeaponAttackType = 2;
        private SimScheduledAction _红莲龙血Expiry;

        protected override IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays { get; } =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.龙剑, StatusId.龙剑)] = 0,
                [(ActionId.回避跳跃, StatusId.贯穿尖效果提高)] = 0,
                [(ActionId.龙炎冲, StatusId.龙炎升预备)] = 0,
                [(ActionId.武神枪, StatusId.死者之岸预备)] = 0,
                [(ActionId.战斗连祷, StatusId.战斗连祷)] = true,
                [(ActionId.音速刺, StatusId.龙枪)] = 0,
                [(ActionId.高跳, StatusId.幻象冲预备)] = 0,
                [(ActionId.坠星冲, StatusId.渡星冲预备)] = 0,
                [(ActionId.云蒸龙变, StatusId.龙眼)] = 0,
                [(ActionId.开膛枪, StatusId.龙枪)] = 0,
                [(ActionId.螺旋击, StatusId.龙枪)] = 0
            };

        protected override IReadOnlyDictionary<ActionId, float> SpecialAnimationLocks { get; } =
            new Dictionary<ActionId, float>
            {
                [ActionId.回避跳跃] = 0.8f,
                [ActionId.高跳] = 0.8f,
                [ActionId.龙炎冲] = 0.8f,
                [ActionId.坠星冲] = 1.5f,
            };

        private DragoonActions()
        {
        }

        internal override void OnSimStart()
        {
            GetGauge().FirstmindsFocusCount.Set(0);
            Clear红莲龙血();
        }

        internal override void OnSimEnd(bool canWritePlayerState)
        {
            _红莲龙血Expiry = null;
            if (canWritePlayerState)
                Clear红莲龙血();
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
                case ActionId.精准刺:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    main.AddCombo(target);
                    break;
                case ActionId.龙眼雷电:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.龙眼))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    AddFocus(main, target);
                    main.AddCombo(target);
                    RemoveStatus(player, StatusId.龙眼);
                    break;
                case ActionId.贯通刺:
                case ActionId.前冲刺:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    if (HasCombo(ActionId.精准刺) || HasCombo(ActionId.龙眼雷电))
                        main.AddCombo(target, succeeded: true);
                    break;
                case ActionId.开膛枪:
                case ActionId.螺旋击:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    if (HasCombo(ActionId.精准刺) || HasCombo(ActionId.龙眼雷电))
                    {
                        main.AddStatus(target, StatusId.龙枪, 30, atSource: true);
                        main.AddCombo(target, succeeded: true);
                    }
                    break;
                case ActionId.直刺:
                case ActionId.苍穹刺:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    if (HasCombo(ActionId.贯通刺) || HasCombo(ActionId.前冲刺))
                        main.AddCombo(target, succeeded: true);
                    break;
                case ActionId.樱花怒放:
                case ActionId.樱花缭乱:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    _ = GetPositional(player, target); // 暂未实现身位差异
                    main.AddDamage(target, WeaponAttackType);
                    if (HasCombo(ActionId.开膛枪) || HasCombo(ActionId.螺旋击))
                    {
                        main.AddHoTDoT(target, action == ActionId.樱花怒放 ? StatusId.樱花怒放 : StatusId.樱花缭乱, 24, 10000);
                        main.AddCombo(target, succeeded: true);
                    }
                    break;
                case ActionId.龙牙龙爪:
                case ActionId.龙尾大回旋:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    _ = GetPositional(player, target); // 暂未实现身位差异
                    main.AddDamage(target, WeaponAttackType);
                    if (action == ActionId.龙牙龙爪
                        ? HasCombo(ActionId.直刺) || HasCombo(ActionId.苍穹刺)
                        : HasCombo(ActionId.樱花怒放) || HasCombo(ActionId.樱花缭乱))
                        main.AddCombo(target, succeeded: true);
                    break;
                case ActionId.云蒸龙变:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    if (HasCombo(ActionId.龙尾大回旋) || HasCombo(ActionId.龙牙龙爪))
                    {
                        main.AddStatus(target, StatusId.龙眼, 30, atSource: true);
                        main.AddCombo(target, succeeded: true);
                    }
                    break;
                case ActionId.死天枪:
                case ActionId.龙眼苍穹:
                    if (!TryGetEnemy(player, request, out target) ||
                        action == ActionId.龙眼苍穹 && !RequireStatus(player, request, StatusId.龙眼))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target);
                    main.AddHits(hits);
                    if (hits.Length != 0)
                    {
                        if (action == ActionId.龙眼苍穹)
                        {
                            AddFocus(main, hits[0].Target);
                            RemoveStatus(player, StatusId.龙眼);
                        }
                        main.AddCombo(hits[0].Target);
                    }
                    break;
                case ActionId.音速刺:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target);
                    main.AddHits(hits);
                    if (hits.Length != 0 && (HasCombo(ActionId.死天枪) || HasCombo(ActionId.龙眼苍穹)))
                    {
                        main.AddStatus(hits[0].Target, StatusId.龙枪, 30, atSource: true);
                        main.AddCombo(hits[0].Target, succeeded: true);
                    }
                    break;
                case ActionId.山境酷刑:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target);
                    main.AddHits(hits);
                    if (hits.Length != 0 && HasCombo(ActionId.音速刺))
                    {
                        if (player.Level >= 82)
                            main.AddStatus(hits[0].Target, StatusId.龙眼, 30, atSource: true);
                        main.AddCombo(hits[0].Target, succeeded: true);
                    }
                    break;
                case ActionId.武神枪:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 50, selectedTarget: target);
                    main.AddHits(hits);
                    if (hits.Length != 0)
                    {
                        var gauge = GetGauge();
                        gauge.LotdTimer.Set(20000);
                        gauge.LotdState.Set(2);
                        _红莲龙血Expiry?.Cancel();
                        _红莲龙血Expiry = Entities.Scheduler.ScheduleAfter(20, Clear红莲龙血, "结束红莲龙血");
                        main.AddGauge(hits[0].Target, 189, 2);
                        main.AddStatus(hits[0].Target, StatusId.死者之岸预备, 20, atSource: true);
                    }
                    break;
                case ActionId.死者之岸:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.死者之岸预备))
                        return false;
                    main.AddHits(AddAreaDamage(player, request, WeaponAttackType, decayPercent: 50, selectedTarget: target));
                    RemoveStatus(player, StatusId.死者之岸预备);
                    break;
                case ActionId.天龙点睛:
                    if (!TryGetEnemy(player, request, out target) || !TrySpendGauge(player, request, GetGauge().FirstmindsFocusCount, 2))
                        return false;
                    main.AddHits(AddAreaDamage(player, request, WeaponAttackType, decayPercent: 50, selectedTarget: target));
                    break;
                case ActionId.龙炎冲:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 50, selectedTarget: target);
                    main.AddHits(hits);
                    if (player.Level >= 92)
                        main.AddStatus(hits[0].Target, StatusId.龙炎升预备, 30, atSource: true);
                    break;
                case ActionId.龙炎升:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.龙炎升预备))
                        return false;
                    main.AddHits(AddAreaDamage(player, request, WeaponAttackType, decayPercent: 50, selectedTarget: target));
                    RemoveStatus(player, StatusId.龙炎升预备);
                    break;
                case ActionId.坠星冲:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    if (GetGauge().LotdState.Get() == 0)
                    {
                        player.RejectActionResult(request, 572);
                        return false;
                    }
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 40, selectedTarget: target);
                    main.AddHits(hits);
                    if (player.Level >= 100)
                        main.AddStatus(hits[0].Target, StatusId.渡星冲预备, 20, atSource: true);
                    break;
                case ActionId.渡星冲:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.渡星冲预备))
                        return false;
                    main.AddHits(AddAreaDamage(player, request, WeaponAttackType, decayPercent: 40, selectedTarget: target));
                    RemoveStatus(player, StatusId.渡星冲预备);
                    break;
                case ActionId.高跳:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    main.AddStatus(target, StatusId.幻象冲预备, 15, atSource: true);
                    break;
                case ActionId.幻象冲:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.幻象冲预备))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    RemoveStatus(player, StatusId.幻象冲预备);
                    break;
                case ActionId.回避跳跃:
                    main.AddStatus(player, StatusId.贯穿尖效果提高, 15, atSource: true);
                    break;
                case ActionId.贯穿尖:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    if (HasStatus(player, StatusId.贯穿尖效果提高))
                        RemoveStatus(player, StatusId.贯穿尖效果提高);
                    break;
                case ActionId.龙翼滑翔:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.EffectsFor(target);
                    break;
                case ActionId.猛枪:
                    main.AddStatus(player, StatusId.猛枪, 20);
                    break;
                case ActionId.战斗连祷:
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                        main.AddStatus(hit.Target, StatusId.战斗连祷, 20);
                    break;
                case ActionId.龙剑:
                    main.AddStatus(player, StatusId.龙剑, 5);
                    break;
                default:
                    return null;
            }

            main.AnimationTarget = target;
            return true;
        }

        /// <summary>龙剑期间首个命中目标的战技回复生命并消耗龙剑。</summary>
        protected override void OnSourceAction(Character player, Character holder, StatusId status, PlayerActionResult result)
        {
            if (status == StatusId.龙剑 && result.IsWeaponskill && result.DamagedTargets.Count != 0)
            {
                RestoreHp(holder, 10000);
                RemoveStatus(player, StatusId.龙剑);
            }
        }

        private void AddFocus(ActionEffects packet, Character target)
        {
            if (packet.Caster.Level < 90)
                return;
            GainGauge(GetGauge().FirstmindsFocusCount, 1, 2);
            packet.AddGauge(target, 158, 1);
        }

        private void Clear红莲龙血()
        {
            var gauge = GetGauge();
            gauge.LotdTimer.Set(0);
            gauge.LotdState.Set(0);
        }
    }
}
