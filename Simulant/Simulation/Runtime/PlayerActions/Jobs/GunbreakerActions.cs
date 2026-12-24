using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game.FFCS.Client.Game.Gauge;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using static Simulant.Simulation.Runtime.PlayerActions.PlayerActionRules;

namespace Simulant.Simulation.Runtime.PlayerActions.Jobs
{
    [DevState(Job.GNB, DevState.Unchecked)]
    internal sealed class GunbreakerActions : JobActionsBase<GunbreakerActions, GunbreakerGauge, GunbreakerActions.ActionId, GunbreakerActions.StatusId>
    {
        internal enum ActionId : uint
        {
            利刃斩 = 16137,
            无情 = 16138,
            残暴弹 = 16139,
            伪装 = 16140,
            恶魔切 = 16141,
            王室亲卫 = 16142,
            闪雷弹 = 16143,
            迅连斩 = 16145,
            烈牙 = 16146,
            猛兽爪 = 16147,
            恶魔杀 = 16149,
            凶禽爪 = 16150,
            极光 = 16151,
            超火流星 = 16152,
            音速破 = 16153,
            撕喉 = 16156,
            裂膛 = 16157,
            穿目 = 16158,
            弓形冲波 = 16159,
            光之心 = 16160,
            爆发击 = 16162,
            命运之环 = 16163,
            血壤 = 16164,
            爆破领域 = 16165,
            刚玉之心 = 25758,
            超高速 = 25759,
            倍攻 = 25760,
            解除王室亲卫 = 32068,
            弹道 = 36934,
            大星云 = 36935,
            命运之印 = 36936,
            崛起之心 = 36937,
            支配之心 = 36938,
            终结之心 = 36939
        }

        internal enum StatusId : ushort
        {
            无情 = 1831,
            伪装 = 1832,
            [KeepOnSimStart]
            王室亲卫 = 1833,
            极光 = 1835,
            超火流星 = 1836,
            音速破 = 1837,
            弓形冲波 = 1838,
            光之心 = 1839,
            撕喉预备 = 1842,
            裂膛预备 = 1843,
            穿目预备 = 1844,
            残暴弹 = 1898,
            刚玉之心 = 2683,
            刚玉之清 = 2684,
            刚玉之净 = 2685,
            超高速预备 = 2686,
            大星云 = 3838,
            命运之印预备 = 3839,
            心有灵狮 = 3840,
            音速破预备 = 3886,
            血壤 = 5051
        }

        private const byte WeaponAttackType = 1;
        private static readonly StatusId[] 续剑预备Statuses =
        {
            StatusId.撕喉预备, StatusId.裂膛预备, StatusId.穿目预备, StatusId.超高速预备, StatusId.命运之印预备
        };
        private SimScheduledAction _comboExpiry;

        protected override IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays { get; } =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.无情, StatusId.音速破预备)] = 0,
                [(ActionId.残暴弹, StatusId.残暴弹)] = 0,
                [(ActionId.烈牙, StatusId.撕喉预备)] = 0,
                [(ActionId.猛兽爪, StatusId.裂膛预备)] = 0,
                [(ActionId.凶禽爪, StatusId.穿目预备)] = 0,
                [(ActionId.超火流星, StatusId.超火流星)] = 0,
                [(ActionId.弓形冲波, StatusId.弓形冲波)] = true,
                [(ActionId.光之心, StatusId.光之心)] = true,
                [(ActionId.爆发击, StatusId.超高速预备)] = 0,
                [(ActionId.血壤, StatusId.血壤)] = 0,
                [(ActionId.血壤, StatusId.心有灵狮)] = 0
            };

        protected override IReadOnlyDictionary<ActionId, float> SpecialAnimationLocks { get; } =
            new Dictionary<ActionId, float>
            {
                [ActionId.烈牙] = 0.70f,
                [ActionId.猛兽爪] = 0.50f,
                [ActionId.凶禽爪] = 0.77f,
            };

        private GunbreakerActions()
        {
        }

        internal override void OnSimStart()
        {
            GetGauge().Ammo.Set(0);
            AdvanceCombo(0);
        }

        internal override void OnSimEnd(bool canWritePlayerState)
        {
            _comboExpiry = null;
            if (canWritePlayerState)
                ClearCombo();
        }

        internal override bool TryHandleAction(Character player, ActionRequest request)
        {
            var target = player;
            var effects = new List<ActionEffect>();
            (Character Target, List<ActionEffect> Effects)[] hits = null;
            StatusId ready = 0;
            var action = (ActionId)request.ActionId;
            switch (action)
            {
                case ActionId.利刃斩:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    AddWeaponCombo(effects, action);
                    break;
                case ActionId.残暴弹:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    if (HasCombo(ActionId.利刃斩))
                    {
                        AddHealing(effects, 5000, atSource: true);
                        AddSourceStatus(player, effects, StatusId.残暴弹, 30, breaksOnDamage: true);
                        AddWeaponCombo(effects, action, comboSucceeded: true);
                    }
                    break;
                case ActionId.迅连斩:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    if (HasCombo(ActionId.残暴弹))
                    {
                        AddAmmo(player, effects);
                        AddWeaponCombo(effects, action, comboSucceeded: true);
                    }
                    break;
                case ActionId.恶魔切:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    if (hits.Length != 0)
                        AddWeaponCombo(hits[0].Effects, action);
                    break;
                case ActionId.恶魔杀:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    if (hits.Length != 0 && HasCombo(ActionId.恶魔切))
                    {
                        AddAmmo(player, hits[0].Effects);
                        AddWeaponCombo(hits[0].Effects, action, comboSucceeded: true);
                    }
                    break;
                case ActionId.无情:
                    AddSelfStatus(player, effects, StatusId.无情, 20);
                    AddSourceStatus(player, effects, StatusId.音速破预备, 30);
                    break;
                case ActionId.音速破:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.音速破预备))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    AddHoTDoT(player, target, effects, StatusId.音速破, 15, 10000);
                    RemoveStatus(player, StatusId.音速破预备);
                    break;
                case ActionId.烈牙:
                    if (!TryGetEnemy(player, request, out target) || !TrySpendGauge(player, request, GetGauge().Ammo, 1))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    ready = StatusId.撕喉预备;
                    AdvanceCombo(1);
                    break;
                case ActionId.猛兽爪:
                    if (!TryGetEnemy(player, request, out target) || !RequireCombo(player, request, 1))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    ready = StatusId.裂膛预备;
                    AdvanceCombo(2);
                    break;
                case ActionId.凶禽爪:
                    if (!TryGetEnemy(player, request, out target) || !RequireCombo(player, request, 2))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    ready = StatusId.穿目预备;
                    AdvanceCombo(0);
                    break;
                case ActionId.爆发击:
                    if (!TryGetEnemy(player, request, out target) || !TrySpendGauge(player, request, GetGauge().Ammo, 1))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    ready = StatusId.超高速预备;
                    break;
                case ActionId.命运之环:
                    if (!TrySpendGauge(player, request, GetGauge().Ammo, 1))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    ready = StatusId.命运之印预备;
                    break;
                case ActionId.撕喉:
                case ActionId.裂膛:
                case ActionId.穿目:
                case ActionId.超高速:
                    var proc = action == ActionId.超高速 ? StatusId.超高速预备 : (StatusId)((uint)StatusId.撕喉预备 + (uint)action - (uint)ActionId.撕喉);
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, proc))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    RemoveStatus(player, proc);
                    break;
                case ActionId.命运之印:
                    if (!RequireStatus(player, request, StatusId.命运之印预备))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    RemoveStatus(player, StatusId.命运之印预备);
                    break;
                case ActionId.倍攻:
                    if (!TrySpendGauge(player, request, GetGauge().Ammo, 2))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 15);
                    break;
                case ActionId.血壤:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddSourceStatus(player, effects, StatusId.血壤, 30);
                    AddAmmo(player, effects, 3);
                    AddSourceStatus(player, effects, StatusId.心有灵狮, 30);
                    ObserveStatus(player, StatusId.血壤, onExpire: _ =>
                    {
                        var ammo = GetGauge().Ammo;
                        ammo.Set(Math.Min((byte)3, ammo.Get()));
                    });
                    break;
                case ActionId.崛起之心:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.心有灵狮))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 60, selectedTarget: target);
                    RemoveStatus(player, StatusId.心有灵狮);
                    AdvanceCombo(3);
                    break;
                case ActionId.支配之心:
                    if (!TryGetEnemy(player, request, out target) || !RequireCombo(player, request, 3))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 60, selectedTarget: target);
                    AdvanceCombo(4);
                    break;
                case ActionId.终结之心:
                    if (!TryGetEnemy(player, request, out target) || !RequireCombo(player, request, 4))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 60, selectedTarget: target);
                    AdvanceCombo(0);
                    break;
                case ActionId.闪雷弹:
                case ActionId.爆破领域:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    break;
                case ActionId.弓形冲波:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    foreach (var hit in hits)
                        AddHoTDoT(player, hit.Target, hit.Effects, StatusId.弓形冲波, 15, 10000);
                    break;
                case ActionId.弹道:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    break;
                case ActionId.王室亲卫:
                    AddSelfStatus(player, effects, StatusId.王室亲卫, 0);
                    break;
                case ActionId.解除王室亲卫:
                    RemoveSourceStatus(player, effects, StatusId.王室亲卫);
                    break;
                case ActionId.伪装:
                    AddSelfStatus(player, effects, StatusId.伪装, 20);
                    break;
                case ActionId.光之心:
                    hits = CreateHits(GetPartyInRange(player, request));
                    foreach (var hit in hits)
                        AddTargetStatus(player, hit.Target, hit.Effects, StatusId.光之心, 15);
                    break;
                case ActionId.大星云:
                    AddSelfStatus(player, effects, StatusId.大星云, 15);
                    AddHealing(effects, (ushort)Math.Min(ushort.MaxValue, player.MaxHP / 5), atSource: true);
                    break;
                case ActionId.超火流星:
                    if (player.HP > 1)
                        player.SetNetworkVitals(1);
                    AddSelfStatus(player, effects, StatusId.超火流星, 10);
                    break;
                case ActionId.极光:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return true;
                    AddHoTDoT(player, target, effects, StatusId.极光, 18, 5000, isHealing: true);
                    break;
                case ActionId.刚玉之心:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return true;
                    AddTargetStatus(player, target, effects, StatusId.刚玉之心, 8);
                    AddTargetStatus(player, target, effects, StatusId.刚玉之清, 4);
                    if (target != player && HasStatus(player, StatusId.残暴弹))
                        AddTargetStatus(player, target, effects, StatusId.残暴弹, 30, breaksOnDamage: true);
                    AddLowHpHeal(player, target, effects, StatusId.刚玉之净, 20, member => RestoreHp(member, 22500));
                    break;
                default:
                    return false;
            }

            if (GetAction(request).ActionCategory.RowId == 3)
                foreach (var 续剑预备Status in 续剑预备Statuses)
                    if (HasStatus(player, 续剑预备Status))
                        RemoveStatus(player, 续剑预备Status);
            if (ready != 0)
            {
                if (hits?.Length == 0)
                    ApplyStatus(player, ready, 10);
                else
                    AddSourceStatus(player, hits == null ? effects : hits[0].Effects, ready, 10);
            }

            ResolvePlayerAction(player, request, target, effects, hits);
            return true;
        }

        private void AddAmmo(Character player, List<ActionEffect> effects, byte amount = 1)
        {
            GainGauge(GetGauge().Ammo, amount, HasStatus(player, StatusId.血壤) ? 6 : 3);
            AddGaugeEffect(effects, 237, amount);
        }

        private bool RequireCombo(Character player, ActionRequest request, byte step)
        {
            if (GetGauge().AmmoComboStep.Get() == step)
                return true;
            player.RejectActionResult(request, 572);
            return false;
        }

        private void AdvanceCombo(byte step)
        {
            _comboExpiry?.Cancel();
            var gauge = GetGauge();
            gauge.AmmoComboStep.Set(step);
            gauge.MaxTimerDuration.Set(step == 0 ? (short)0 : (short)ComboDurationMilliseconds);
            _comboExpiry = step == 0 ? null : Entities.Scheduler.ScheduleAfter(ComboDurationMilliseconds / 1000d,
                ClearCombo, "结束绝枪战士专属连击");
        }

        private void ClearCombo()
        {
            var gauge = GetGauge();
            gauge.AmmoComboStep.Set(0);
            gauge.MaxTimerDuration.Set(0);
        }
    }
}
