using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game.FFCS.Client.Game.Gauge;
using System.Collections.Generic;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using static Simulant.Simulation.Runtime.PlayerActions.PlayerActionRules;

namespace Simulant.Simulation.Runtime.PlayerActions.Jobs
{
    [DevState(Job.VPR, DevState.Unchecked)]
    internal sealed class ViperActions : JobActionsBase<ViperActions, ViperGauge, ViperActions.ActionId, ViperActions.StatusId>
    {
        internal enum ActionId : uint
        {
            咬噬尖齿 = 34606,
            穿裂尖齿 = 34607,
            猛袭利齿 = 34608,
            疾速利齿 = 34609,
            侧击獠齿 = 34610,
            侧裂獠齿 = 34611,
            背击獠齿 = 34612,
            背裂獠齿 = 34613,
            咬噬尖牙 = 34614,
            穿裂尖牙 = 34615,
            猛袭利牙 = 34616,
            疾速利牙 = 34617,
            乱击獠牙 = 34618,
            乱裂獠牙 = 34619,
            强碎灵蛇 = 34620,
            猛袭盘蛇 = 34621,
            疾速盘蛇 = 34622,
            强碎灵蝰 = 34623,
            猛袭盘蝰 = 34624,
            疾速盘蝰 = 34625,
            祖灵降临 = 34626,
            祖灵之牙一式 = 34627,
            祖灵之牙二式 = 34628,
            祖灵之牙三式 = 34629,
            祖灵之牙四式 = 34630,
            祖灵大蛇牙 = 34631,
            飞蛇之牙 = 34632,
            飞蛇之尾 = 34633,
            蛇尾击 = 34634,
            蛇尾闪 = 34635,
            双牙连击 = 34636,
            双牙乱击 = 34637,
            双牙连闪 = 34638,
            双牙乱闪 = 34639,
            祖灵之蛇一式 = 34640,
            祖灵之蛇二式 = 34641,
            祖灵之蛇三式 = 34642,
            祖灵之蛇四式 = 34643,
            飞蛇连尾击 = 34644,
            飞蛇乱尾击 = 34645,
            蛇行 = 34646,
            蛇灵气 = 34647
        }

        internal enum StatusId : ushort
        {
            侧击锐牙 = 3645,
            侧裂锐牙 = 3646,
            背击锐牙 = 3647,
            背裂锐牙 = 3648,
            乱击锐牙 = 3649,
            乱裂锐牙 = 3650,
            连击双锐牙 = 3657,
            乱击双锐牙 = 3658,
            连闪双锐牙 = 3659,
            乱闪双锐牙 = 3660,
            连尾锐尾 = 3665,
            乱尾锐尾 = 3666,
            猛袭 = 3668,
            疾速 = 3669,
            祖灵降临 = 3670,
            祖灵降临预备 = 3671,
            咬噬锐牙 = 3672,
            穿裂锐牙 = 3772
        }

        private const byte WeaponAttackType = 1;
        private readonly PlayerHaste _疾速 = new PlayerHaste();
        private StatusId _finisher;

        protected override IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays { get; } =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.咬噬尖齿, StatusId.穿裂锐牙)] = 0,
                [(ActionId.穿裂尖齿, StatusId.咬噬锐牙)] = 0,
                [(ActionId.猛袭利齿, StatusId.猛袭)] = 0,
                [(ActionId.疾速利齿, StatusId.疾速)] = 0,
                [(ActionId.侧击獠齿, StatusId.背击锐牙)] = 0,
                [(ActionId.侧裂獠齿, StatusId.背裂锐牙)] = 0,
                [(ActionId.背击獠齿, StatusId.侧裂锐牙)] = 0,
                [(ActionId.背裂獠齿, StatusId.侧击锐牙)] = 0,
                [(ActionId.咬噬尖牙, StatusId.穿裂锐牙)] = 0,
                [(ActionId.穿裂尖牙, StatusId.咬噬锐牙)] = 0,
                [(ActionId.猛袭利牙, StatusId.猛袭)] = 0,
                [(ActionId.疾速利牙, StatusId.疾速)] = 0,
                [(ActionId.乱击獠牙, StatusId.乱裂锐牙)] = 0,
                [(ActionId.乱裂獠牙, StatusId.乱击锐牙)] = 0,
                [(ActionId.猛袭盘蛇, StatusId.猛袭)] = 0,
                [(ActionId.猛袭盘蛇, StatusId.连击双锐牙)] = 0,
                [(ActionId.疾速盘蛇, StatusId.疾速)] = 0,
                [(ActionId.疾速盘蛇, StatusId.乱击双锐牙)] = 0,
                [(ActionId.猛袭盘蝰, StatusId.猛袭)] = 0,
                [(ActionId.猛袭盘蝰, StatusId.连闪双锐牙)] = 0,
                [(ActionId.疾速盘蝰, StatusId.疾速)] = 0,
                [(ActionId.疾速盘蝰, StatusId.乱闪双锐牙)] = 0,
                [(ActionId.飞蛇之尾, StatusId.连尾锐尾)] = 0,
                [(ActionId.双牙连击, StatusId.乱击双锐牙)] = 0,
                [(ActionId.双牙乱击, StatusId.连击双锐牙)] = 0,
                [(ActionId.双牙连闪, StatusId.乱闪双锐牙)] = 0,
                [(ActionId.双牙乱闪, StatusId.连闪双锐牙)] = 0,
                [(ActionId.飞蛇连尾击, StatusId.乱尾锐尾)] = 0,
                [(ActionId.蛇灵气, StatusId.祖灵降临预备)] = 0
            };

        protected override IReadOnlyDictionary<ActionId, float> SpecialAnimationLocks { get; } =
            new Dictionary<ActionId, float>();

        private ViperActions()
        {
        }

        internal override void OnSimStart()
        {
            var gauge = GetGauge();
            gauge.RattlingCoilStacks.Set(0);
            gauge.SerpentOffering.Set(0);
            gauge.DreadCombo.Set(0);
            gauge.SerpentComboState.Set(0);
            ClearReawakened(gauge);
            _finisher = 0;
        }

        internal override void OnSimEnd(bool canWritePlayerState)
        {
            _疾速.Clear();
            if (canWritePlayerState)
                OnSimStart();
        }

        internal override void OnUpdate(Character player)
        {
            if (_疾速.IsApplied && !HasStatus(player, StatusId.疾速))
                _疾速.Clear();
        }

        internal override double GetAutoAttackInterval(Character player, double interval)
            => _疾速.IsApplied ? interval * 0.85 : interval;

        protected override bool? BuildAction(ActionEffects main, ActionEffectPackets packets)
        {
            var player = main.Caster;
            var request = main.Request;
            var action = (ActionId)main.ActionId;
            var target = player;
            (Character Target, List<ActionEffect> Effects)[] hits;
            var gauge = GetGauge();
            switch (action)
            {
                case ActionId.咬噬尖齿:
                case ActionId.穿裂尖齿:
                case ActionId.猛袭利齿:
                case ActionId.疾速利齿:
                case ActionId.侧击獠齿:
                case ActionId.侧裂獠齿:
                case ActionId.背击獠齿:
                case ActionId.背裂獠齿:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    AdvanceFangs(main, target, action, gauge);
                    break;
                case ActionId.咬噬尖牙:
                case ActionId.穿裂尖牙:
                case ActionId.猛袭利牙:
                case ActionId.疾速利牙:
                case ActionId.乱击獠牙:
                case ActionId.乱裂獠牙:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    main.AddHits(hits);
                    if (hits.Length != 0)
                        AdvanceFangs(main, hits[0].Target, action, gauge);
                    break;
                case ActionId.强碎灵蛇:
                case ActionId.猛袭盘蛇:
                case ActionId.疾速盘蛇:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    AdvanceCoils(main, target, action, gauge);
                    break;
                case ActionId.强碎灵蝰:
                case ActionId.猛袭盘蝰:
                case ActionId.疾速盘蝰:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    main.AddHits(hits);
                    if (hits.Length != 0)
                        AdvanceCoils(main, hits[0].Target, action, gauge);
                    break;
                case ActionId.蛇尾击:
                case ActionId.双牙连击:
                case ActionId.双牙乱击:
                case ActionId.飞蛇之牙:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    ResolveFollowUp(main, target, action, gauge);
                    break;
                case ActionId.蛇尾闪:
                case ActionId.双牙连闪:
                case ActionId.双牙乱闪:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    main.AddHits(hits);
                    ResolveFollowUp(main, hits.Length == 0 ? null : hits[0].Target, action, gauge);
                    break;
                case ActionId.飞蛇之尾:
                case ActionId.飞蛇连尾击:
                case ActionId.飞蛇乱尾击:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    if (action == ActionId.飞蛇之尾 && !TrySpendGauge(player, request, gauge.RattlingCoilStacks, 1))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 75, selectedTarget: target);
                    main.AddHits(hits);
                    var slot = hits.Length == 0 ? null : hits[0].Target;
                    if (action == ActionId.飞蛇之尾 && player.Level >= 92)
                    {
                        // 派生编号和连尾锐尾随首槽发送，范围打空时不获得。
                        if (slot != null)
                        {
                            ReadyFollowUp(main, slot, gauge, 9);
                            main.AddStatus(slot, StatusId.连尾锐尾, 60, atSource: true);
                        }
                    }
                    else
                        ResolveFollowUp(main, slot, action, gauge);
                    break;
                case ActionId.蛇灵气:
                    GainCoil(main, player, gauge);
                    main.AddStatus(player, StatusId.祖灵降临预备, 30, atSource: true);
                    break;
                case ActionId.祖灵降临:
                    if (HasStatus(player, StatusId.祖灵降临预备))
                        RemoveStatus(player, StatusId.祖灵降临预备);
                    else if (!TrySpendGauge(player, request, gauge.SerpentOffering, 50))
                        return false;
                    main.AddHits(AddAreaDamage(player, request, WeaponAttackType, decayPercent: 75));
                    gauge.AnguineTribute.Set(player.Level >= 96 ? (byte)5 : (byte)4);
                    gauge.ReawakenedTimer.Set(30000);
                    gauge.SerpentComboState.Set(0);
                    ApplyStatus(player, StatusId.祖灵降临, 30);
                    break;
                case ActionId.祖灵之牙一式:
                case ActionId.祖灵之牙二式:
                case ActionId.祖灵之牙三式:
                case ActionId.祖灵之牙四式:
                case ActionId.祖灵大蛇牙:
                    if (!TryGetEnemy(player, request, out target) ||
                        !TrySpendGauge(player, request, gauge.AnguineTribute, 1))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 75, selectedTarget: target);
                    main.AddHits(hits);
                    if (action == ActionId.祖灵大蛇牙 || (byte)gauge.AnguineTribute == 0)
                    {
                        ClearReawakened(gauge);
                        RemoveStatus(player, StatusId.祖灵降临);
                    }
                    if (player.Level >= 100 && action != ActionId.祖灵大蛇牙 && hits.Length != 0)
                        ReadyFollowUp(main, hits[0].Target, gauge, (byte)((uint)action - (uint)ActionId.祖灵之牙一式 + (byte)SerpentCombo.FirstLegacy));
                    break;
                case ActionId.祖灵之蛇一式:
                case ActionId.祖灵之蛇二式:
                case ActionId.祖灵之蛇三式:
                case ActionId.祖灵之蛇四式:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddHits(AddAreaDamage(player, request, WeaponAttackType, decayPercent: 75, selectedTarget: target));
                    gauge.SerpentComboState.Set(0);
                    break;
                case ActionId.蛇行:
                    target = FindTarget(request);
                    if (!IsEnemy(target) && !TryGetPartyTarget(player, request, out target))
                        return false;
                    main.EffectsFor(target);
                    break;
                default:
                    return null;
            }

            main.AnimationTarget = target;
            return true;
        }

        protected override void OnStatusExpired(Character player, Character holder, StatusId status, uint value)
        {
            if (status == StatusId.祖灵降临)
                ClearReawakened(GetGauge());
        }

        private void AdvanceFangs(ActionEffects packet, Character slot, ActionId action, ViperGauge gauge)
        {
            var player = packet.Caster;
            switch (action)
            {
                case ActionId.咬噬尖齿:
                case ActionId.咬噬尖牙:
                case ActionId.穿裂尖齿:
                case ActionId.穿裂尖牙:
                    var steel = action == ActionId.咬噬尖齿 || action == ActionId.咬噬尖牙;
                    RemoveStatus(player, steel ? StatusId.咬噬锐牙 : StatusId.穿裂锐牙);
                    packet.AddStatus(slot, steel ? StatusId.穿裂锐牙 : StatusId.咬噬锐牙, 60, atSource: true);
                    packet.AddCombo(slot);
                    return;
                case ActionId.猛袭利齿:
                case ActionId.猛袭利牙:
                case ActionId.疾速利齿:
                case ActionId.疾速利牙:
                    AddCoilBuff(packet, slot, action == ActionId.猛袭利齿 || action == ActionId.猛袭利牙);
                    break;
                default:
                    if (_finisher != 0)
                        RemoveStatus(player, _finisher);
                    _finisher = GetFinisher(action);
                    packet.AddStatus(slot, _finisher, 60, atSource: true);
                    if (player.Level >= 55)
                        ReadyFollowUp(packet, slot, gauge, (byte)(action >= ActionId.乱击獠牙 ? SerpentCombo.LastLash : SerpentCombo.DeathRattle));
                    AddOffering(packet, slot, gauge, 10);
                    break;
            }
            packet.AddCombo(slot, succeeded: true);
        }

        private void AdvanceCoils(ActionEffects packet, Character slot, ActionId action, ViperGauge gauge)
        {
            var player = packet.Caster;
            if (action == ActionId.强碎灵蛇 || action == ActionId.强碎灵蝰)
            {
                gauge.DreadCombo.Set(action == ActionId.强碎灵蛇 ? DreadCombo.Dreadwinder : DreadCombo.PitOfDread);
                if (player.Level >= 82)
                    GainCoil(packet, slot, gauge);
                return;
            }

            var single = action == ActionId.猛袭盘蛇 || action == ActionId.疾速盘蛇;
            var hunter = action == ActionId.猛袭盘蛇 || action == ActionId.猛袭盘蝰;
            var first = (DreadCombo)gauge.DreadCombo == (single ? DreadCombo.Dreadwinder : DreadCombo.PitOfDread);
            var next = single
                ? (hunter ? DreadCombo.HuntersCoil : DreadCombo.SwiftskinsCoil)
                : (hunter ? DreadCombo.HuntersDen : DreadCombo.SwiftskinsDen);
            gauge.DreadCombo.Set(first ? next : (DreadCombo)0);
            AddCoilBuff(packet, slot, hunter);
            AddOffering(packet, slot, gauge, 5);
            if (player.Level < (single ? 75 : 80))
                return;

            ReadyFollowUp(packet, slot, gauge, single ? (byte)7 : (byte)8);
            var twin = single
                ? (hunter ? StatusId.连击双锐牙 : StatusId.乱击双锐牙)
                : (hunter ? StatusId.连闪双锐牙 : StatusId.乱闪双锐牙);
            packet.AddStatus(slot, twin, 30, atSource: true);
        }

        private void AddCoilBuff(ActionEffects packet, Character slot, bool hunter)
        {
            if (hunter)
                packet.AddStatus(slot, StatusId.猛袭, 40, effectParam: 10, atSource: true);
            else
            {
                packet.AddStatus(slot, StatusId.疾速, 40, effectParam: 241, atSource: true);
                _疾速.Apply(packet.Caster, 15);
            }
        }

        /// <summary>结算双牙和飞蛇追击的连段，下一追击预备随目标槽发送。范围打空时不获得。</summary>
        private static void ResolveFollowUp(ActionEffects packet, Character slot, ActionId action, ViperGauge gauge)
        {
            var player = packet.Caster;
            if (action == ActionId.蛇尾击 || action == ActionId.蛇尾闪)
                gauge.SerpentComboState.Set(0);
            else if (action >= ActionId.双牙连击 && action <= ActionId.双牙乱闪 ||
                action == ActionId.飞蛇连尾击 || action == ActionId.飞蛇乱尾击)
            {
                var left = action == ActionId.双牙连击 || action == ActionId.双牙连闪 || action == ActionId.飞蛇连尾击;
                var state = (byte)(gauge.SerpentComboState | (left ? 1 : 2));
                gauge.SerpentComboState.Set((state & 3) == 3 ? (byte)0 : state);

                var used = action == ActionId.飞蛇连尾击 ? StatusId.连尾锐尾
                    : action == ActionId.飞蛇乱尾击 ? StatusId.乱尾锐尾
                    : (StatusId)((ushort)StatusId.连击双锐牙 + (uint)action - (uint)ActionId.双牙连击);
                if (HasStatus(player, used))
                {
                    RemoveStatus(player, used);
                    if (action != ActionId.飞蛇乱尾击 && (state & 3) != 3)
                    {
                        var next = (StatusId)((ushort)used + (left ? 1 : -1));
                        var seconds = action == ActionId.飞蛇连尾击 ? 60 : 30;
                        if (slot != null)
                            packet.AddStatus(slot, next, seconds, effectParam: 256, atSource: true);
                    }
                }
            }
        }

        /// <summary>用 0x3E / 332 效果项同步蛇尾术、双牙和飞蛇之尾的派生编号。</summary>
        private static void ReadyFollowUp(ActionEffects packet, Character slot, ViperGauge gauge, byte combo)
        {
            gauge.SerpentComboState.Set((byte)(combo << 2));
            packet.AddGauge(slot, 332, combo);
        }

        private static void GainCoil(ActionEffects packet, Character slot, ViperGauge gauge)
        {
            GainGauge(gauge.RattlingCoilStacks, 1, packet.Caster.Level >= 88 ? 3 : 2);
            packet.AddGauge(slot, 302, 1);
        }

        private static void AddOffering(ActionEffects packet, Character slot, ViperGauge gauge, byte amount)
        {
            if (packet.Caster.Level < 90)
                return;

            GainGauge(gauge.SerpentOffering, amount);
            packet.AddGauge(slot, 303, amount);
        }

        private static void ClearReawakened(ViperGauge gauge)
        {
            gauge.AnguineTribute.Set(0);
            gauge.ReawakenedTimer.Set(0);
        }

        private static StatusId GetFinisher(ActionId action)
        {
            switch (action)
            {
                case ActionId.侧击獠齿: return StatusId.背击锐牙;
                case ActionId.侧裂獠齿: return StatusId.背裂锐牙;
                case ActionId.背击獠齿: return StatusId.侧裂锐牙;
                case ActionId.背裂獠齿: return StatusId.侧击锐牙;
                case ActionId.乱击獠牙: return StatusId.乱裂锐牙;
                default: return StatusId.乱击锐牙;
            }
        }
    }
}
