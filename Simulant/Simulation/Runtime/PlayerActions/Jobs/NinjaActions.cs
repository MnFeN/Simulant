using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.Gauge;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using static Simulant.Simulation.Runtime.PlayerActions.PlayerActionRules;

namespace Simulant.Simulation.Runtime.PlayerActions.Jobs
{
    [DevState(Job.NIN, DevState.Unchecked)]
    internal sealed class NinjaActions : JobActionsBase<NinjaActions, NinjaGauge, NinjaActions.ActionId, NinjaActions.StatusId>
    {
        internal enum ActionId : uint
        {
            双刃旋 = 2240,
            残影 = 2241,
            绝风 = 2242,
            隐遁 = 2245,
            断绝 = 2246,
            飞刀 = 2247,
            夺取 = 2248,
            血雨飞花 = 2254,
            旋风刃 = 2255,
            攻其不备 = 2258,
            天之印 = 2259,
            忍术 = 2260,
            地之印 = 2261,
            缩地 = 2262,
            人之印 = 2263,
            生杀予夺 = 2264,
            风魔手里剑 = 2265,
            火遁之术 = 2266,
            雷遁之术 = 2267,
            冰遁之术 = 2268,
            风遁之术 = 2269,
            土遁之术 = 2270,
            水遁之术 = 2271,
            通灵之术 = 2272,
            强甲破点突 = 3563,
            梦幻三段 = 3566,
            大虾蟆 = 7401,
            六道轮回 = 7402,
            天地人 = 7403,
            八卦无刃杀 = 16488,
            命水 = 16489,
            劫火灭却之术 = 16491,
            冰晶乱流之术 = 16492,
            分身之术 = 16493,
            分身双刃旋 = 17413,
            分身绝风 = 17414,
            分身旋风刃 = 17415,
            分身强甲破点突 = 17417,
            分身飞刀 = 17418,
            分身血雨飞花 = 17419,
            分身八卦无刃杀 = 17420,
            后续天之印 = 18805,
            后续地之印 = 18806,
            后续人之印 = 18807,
            天地人风魔天 = 18873,
            天地人风魔地 = 18874,
            天地人风魔人 = 18875,
            天地人火遁 = 18876,
            天地人雷遁 = 18877,
            天地人冰遁 = 18878,
            天地人风遁 = 18879,
            天地人土遁 = 18880,
            天地人水遁 = 18881,
            残影镰鼬 = 25774,
            分身残影镰鼬 = 25775,
            幻影野槌 = 25776,
            月影雷兽爪 = 25777,
            月影雷兽牙 = 25778,
            分身月影雷兽爪 = 25878,
            分身月影雷兽牙 = 25879,
            介毒之术 = 36957,
            百雷铳 = 36958,
            虾蟆仙 = 36959,
            是生灭法 = 36960,
            天理人道 = 36961
        }

        internal enum StatusId : ushort
        {
            残影 = 488,
            结印 = 496,
            生杀予夺 = 497,
            土遁之术 = 501,
            隐遁 = 614,
            天地人 = 1186,
            分身之术 = 1954,
            命水 = 2689,
            月影雷兽预备 = 2690,
            残影镰鼬预备 = 2723,
            忍隐 = 3848,
            介毒之术 = 3849,
            秘技预备 = 3850,
            天理人道预备 = 3851,
            百雷铳 = 3906,
            攻其不备 = 3254,
            夺取 = 638
        }

        private const byte WeaponAttackType = 1;
        private SimActor _clone;
        private SimScheduledAction _cloneFade;

        // 从忍者技能结算到分身技能结算的延迟，单位为秒。
        private static readonly IReadOnlyDictionary<ActionId, double> 分身结算延迟 = new Dictionary<ActionId, double>
        {
            [ActionId.分身双刃旋] = 0.094,
            [ActionId.分身绝风] = 0.093,
            [ActionId.分身飞刀] = 0.101,
            [ActionId.分身旋风刃] = 0.068,
            [ActionId.分身强甲破点突] = 0.085,
            [ActionId.分身残影镰鼬] = 0.095,
            [ActionId.分身月影雷兽爪] = 0.074,
            [ActionId.分身月影雷兽牙] = 0.0875
        };
        private Vector2? _tenChiJinOrigin;

        protected override IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays { get; } =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.夺取, StatusId.夺取)] = 0,
                [(ActionId.天之印, StatusId.结印)] = 0,
                [(ActionId.地之印, StatusId.结印)] = 0,
                [(ActionId.人之印, StatusId.结印)] = 0,
                [(ActionId.生杀予夺, StatusId.生杀予夺)] = 0,
                [(ActionId.雷遁之术, StatusId.月影雷兽预备)] = 0,
                [(ActionId.水遁之术, StatusId.忍隐)] = 0,
                [(ActionId.天地人, StatusId.天地人)] = 0,
                [(ActionId.天地人, StatusId.天理人道预备)] = 0,
                [(ActionId.命水, StatusId.命水)] = 0,
                [(ActionId.分身之术, StatusId.分身之术)] = 0,
                [(ActionId.分身之术, StatusId.残影镰鼬预备)] = 0,
                [(ActionId.后续天之印, StatusId.结印)] = 0,
                [(ActionId.后续地之印, StatusId.结印)] = 0,
                [(ActionId.天地人雷遁, StatusId.月影雷兽预备)] = 0,
                [(ActionId.天地人风遁, StatusId.忍隐)] = 0,
                [(ActionId.天地人水遁, StatusId.忍隐)] = 0,
                [(ActionId.介毒之术, StatusId.介毒之术)] = 0,
                [(ActionId.介毒之术, StatusId.秘技预备)] = 0,
                [(ActionId.百雷铳, StatusId.百雷铳)] = 0
            };

        protected override IReadOnlyDictionary<ActionId, float> SpecialAnimationLocks { get; } =
            new Dictionary<ActionId, float>
            {
                [ActionId.天之印] = 0.35f,
                [ActionId.地之印] = 0.35f,
                [ActionId.人之印] = 0.35f,
                [ActionId.后续天之印] = 0.35f,
                [ActionId.后续地之印] = 0.35f,
                [ActionId.后续人之印] = 0.35f,
                [ActionId.缩地] = 0.8f,
                [ActionId.分身双刃旋] = 1.966f,
                [ActionId.分身绝风] = 1.933f,
                [ActionId.分身旋风刃] = 2.233f,
                [ActionId.分身强甲破点突] = 2.233f,
                [ActionId.分身飞刀] = 2.0f,
                [ActionId.分身血雨飞花] = 1.566f,
                [ActionId.分身八卦无刃杀] = 1.4f,
                [ActionId.分身月影雷兽爪] = 1.966f,
                [ActionId.分身月影雷兽牙] = 2.366f,
                [ActionId.分身残影镰鼬] = 2.433f,
            };

        private NinjaActions()
        {
        }

        internal override void OnSimStart()
        {
            var gauge = GetGauge();
            gauge.Ninki.Set(0);
            gauge.Kazematoi.Set(0);
            _clone = null;
            _tenChiJinOrigin = null;
        }

        internal override void OnSimEnd(bool canWritePlayerState)
        {
            _cloneFade?.Cancel();
            _cloneFade = null;
            _clone = null;
            _tenChiJinOrigin = null;
            if (canWritePlayerState)
                OnSimStart();
        }

        internal override void OnUpdate(Character player)
        {
            if (_tenChiJinOrigin.HasValue && (!HasStatus(player, StatusId.天地人) || _tenChiJinOrigin.Value != player.Pos))
            {
                RemoveStatus(player, StatusId.天地人);
                _tenChiJinOrigin = null;
            }
        }

        protected override bool? BuildAction(ActionEffects main, ActionEffectPackets packets)
        {
            var player = main.Caster;
            var request = main.Request;
            var gauge = GetGauge();
            var action = (ActionId)main.ActionId;
            var target = player;
            (Character Target, List<ActionEffect> Effects)[] hits;
            switch (action)
            {
                case ActionId.天之印:
                case ActionId.后续天之印:
                case ActionId.地之印:
                case ActionId.后续地之印:
                case ActionId.人之印:
                case ActionId.后续人之印:
                    var mudra = action == ActionId.天之印 || action == ActionId.后续天之印 ? 1
                        : action == ActionId.地之印 || action == ActionId.后续地之印 ? 2 : 3;
                    main.EffectsFor(player).Add(ApplyMudra(player, StatusId.结印, mudra));
                    break;
                case ActionId.生杀予夺:
                    main.AddStatus(player, StatusId.生杀予夺, 15, effectParam: 30);
                    break;
                case ActionId.天地人:
                    main.AddStatus(player, StatusId.天地人, 6, effectParam: 918, atSource: true);
                    if (player.Level >= 100)
                        main.AddStatus(player, StatusId.天理人道预备, 30, atSource: true);
                    break;
                case ActionId.忍术:
                case ActionId.通灵之术:
                case ActionId.风魔手里剑:
                case ActionId.火遁之术:
                case ActionId.雷遁之术:
                case ActionId.冰遁之术:
                case ActionId.风遁之术:
                case ActionId.土遁之术:
                case ActionId.水遁之术:
                case ActionId.劫火灭却之术:
                case ActionId.冰晶乱流之术:
                case ActionId.天地人风魔天:
                case ActionId.天地人风魔地:
                case ActionId.天地人风魔人:
                case ActionId.天地人火遁:
                case ActionId.天地人雷遁:
                case ActionId.天地人冰遁:
                case ActionId.天地人风遁:
                case ActionId.天地人土遁:
                case ActionId.天地人水遁:
                    return BuildNinjutsu(main, action);

                case ActionId.双刃旋:
                case ActionId.绝风:
                case ActionId.旋风刃:
                case ActionId.强甲破点突:
                case ActionId.飞刀:
                case ActionId.月影雷兽爪:
                case ActionId.月影雷兽牙:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    if (action == ActionId.月影雷兽爪 || action == ActionId.月影雷兽牙)
                    {
                        if (!RequireStatus(player, request, StatusId.月影雷兽预备))
                            return false;
                        ConsumeStatusStack(player, StatusId.月影雷兽预备);
                    }
                    else if (action != ActionId.飞刀 && HasStatus(player, StatusId.月影雷兽预备))
                        RemoveStatus(player, StatusId.月影雷兽预备);
                    main.AddDamage(target, WeaponAttackType);
                    AdvanceCombo(main, target, gauge, action);
                    break;
                case ActionId.血雨飞花:
                case ActionId.八卦无刃杀:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    main.AddHits(hits);
                    if (HasStatus(player, StatusId.月影雷兽预备))
                        RemoveStatus(player, StatusId.月影雷兽预备);
                    if (hits.Length != 0)
                        AdvanceCombo(main, hits[0].Target, gauge, action);
                    // 八卦无刃杀连击成功时，土遁中追加幻影野槌。
                    if (action == ActionId.八卦无刃杀 && hits.Length != 0 && hits[0].Effects.Any(effect => effect.Type == 0x1B))
                        main.AfterResolution = _ => Resolve幻影野槌(player);
                    break;
                case ActionId.断绝:
                case ActionId.梦幻三段:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    if (action == ActionId.梦幻三段)
                    {
                        main.AddDamage(target, WeaponAttackType);
                        main.AddDamage(target, WeaponAttackType);
                    }
                    break;
                case ActionId.攻其不备:
                case ActionId.百雷铳:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    if (!HasStatus(player, StatusId.隐遁) && !RequireStatus(player, request, StatusId.忍隐))
                        return false;
                    if (action == ActionId.百雷铳)
                    {
                        hits = AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target);
                        main.AddHits(hits);
                        foreach (var hit in hits)
                            main.AddStatus(hit.Target, StatusId.百雷铳, 15, effectParam: 10);
                    }
                    else
                    {
                        main.AddDamage(target, WeaponAttackType);
                        main.AddStatus(target, StatusId.攻其不备, 15, effectParam: 10);
                    }
                    RemoveStatus(player, StatusId.忍隐);
                    break;
                case ActionId.介毒之术:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target);
                    main.AddHits(hits);
                    foreach (var hit in hits)
                        main.AddStatus(hit.Target, StatusId.介毒之术, 20, effectParam: 0x0505);
                    // 忍气和秘技预备随首槽发送，范围打空时不获得。
                    if (hits.Length != 0)
                    {
                        AddNinki(hits[0].Effects, gauge, 40);
                        if (player.Level >= 96)
                            main.AddStatus(hits[0].Target, StatusId.秘技预备, 30, atSource: true);
                    }
                    break;
                case ActionId.夺取:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    main.AddStatus(target, StatusId.夺取, 20, effectParam: 0x0505);
                    break;
                case ActionId.命水:
                    if (!RequireStatus(player, request, StatusId.忍隐))
                        return false;
                    RemoveStatus(player, StatusId.忍隐);
                    AddNinki(main.EffectsFor(player), gauge, 50);
                    if (player.Level >= 88)
                        main.AddStatus(player, StatusId.命水, 30, atSource: true);
                    break;
                case ActionId.大虾蟆:
                case ActionId.虾蟆仙:
                case ActionId.六道轮回:
                case ActionId.是生灭法:
                    if (!TryGetEnemy(player, request, out target) ||
                        !TrySpendGauge(player, request, gauge.Ninki, 50))
                        return false;
                    if (action == ActionId.大虾蟆 || action == ActionId.虾蟆仙)
                        main.AddHits(AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target));
                    else
                    {
                        main.AddDamage(target, WeaponAttackType);
                        if (HasStatus(player, StatusId.命水))
                            RemoveStatus(player, StatusId.命水);
                    }
                    if (action == ActionId.虾蟆仙 || action == ActionId.是生灭法)
                        RemoveStatus(player, StatusId.秘技预备);
                    break;
                case ActionId.分身之术:
                    if (!TrySpendGauge(player, request, gauge.Ninki, 50))
                        return false;
                    Begin分身之术(main);
                    break;
                case ActionId.残影镰鼬:
                    if (!TryGetEnemy(player, request, out target) ||
                        !RequireStatus(player, request, StatusId.残影镰鼬预备))
                        return false;
                    RemoveStatus(player, StatusId.残影镰鼬预备);
                    AddNinki(main.EffectsFor(target), gauge, 5);
                    var clone = _clone;
                    if (clone?.IsActive == true)
                    {
                        var shadowTarget = target;
                        main.AfterResolution = resolvedAt => Entities.Scheduler.Schedule(
                            resolvedAt + 分身结算延迟[ActionId.分身残影镰鼬],
                            () => Resolve残影镰鼬(player, clone, shadowTarget), "分身结算残影镰鼬");
                    }
                    break;
                case ActionId.天理人道:
                    if (!TryGetEnemy(player, request, out target) ||
                        !RequireStatus(player, request, StatusId.天理人道预备))
                        return false;
                    main.AddHits(AddAreaDamage(player, request, WeaponAttackType, decayPercent: 50, selectedTarget: target));
                    RemoveStatus(player, StatusId.天理人道预备);
                    break;
                case ActionId.缩地:
                    main.EffectsFor(player).Add(new ActionEffect { Type = 0x3D });
                    break;
                case ActionId.残影:
                    main.AddStatus(player, StatusId.残影, 20,
                        effectParam: (ushort)Math.Min(ushort.MaxValue, player.MaxHp / 5), breaksOnDamage: true);
                    break;
                case ActionId.隐遁:
                    if (HasStatus(player, StatusId.隐遁))
                    {
                        RemoveStatus(player, StatusId.隐遁);
                        main.EffectsFor(player);
                    }
                    else
                    {
                        main.AddStatus(player, StatusId.隐遁, 0, param: 50);
                        if (player.Level >= 30)
                            RestoreCharges(ActionId.天之印, 2);
                        if (TryGetDoton(player, out var doton))
                        {
                            Entities.RemoveGroundEffect(player, doton.ActionId);
                            RemoveStatus(player, StatusId.土遁之术);
                        }
                    }
                    break;
                default:
                    return null;
            }

            main.AnimationTarget = target;
            return true;
        }

        protected override void OnStatusApplied(Character player, Character holder, StatusId status)
        {
            // 天地人以生效时的位置为原点，移动后中断。
            if (status == StatusId.天地人)
                _tenChiJinOrigin = player.Pos;
        }

        protected override void OnSourceAction(Character player, Character holder, StatusId status, PlayerActionResult result)
        {
            switch (status)
            {
                case StatusId.结印:
                    InvalidateMudra(player, result);
                    break;
                case StatusId.隐遁:
                    // 隐遁只在再次使用隐遁或冲刺时保留。
                    if (result.ActionId != (uint)ActionId.隐遁 && result.ActionId != (uint)GeneralActions.ActionId.冲刺)
                        RemoveStatus(holder, StatusId.隐遁);
                    break;
                case StatusId.分身之术:
                    var attack = Get分身技能((ActionId)result.ActionId);
                    if (attack == 0 || result.DamagedTargets.Count == 0)
                        return;

                    ConsumeStatusStack(holder, StatusId.分身之术);
                    var clone = _clone;
                    if (clone?.IsActive == true)
                    {
                        分身结算延迟.TryGetValue(attack, out var delay);
                        Entities.Scheduler.Schedule(result.ResolvedAt + delay,
                            () => Resolve分身攻击(clone, attack, result.DamagedTargets), "结算分身攻击");
                    }
                    break;
            }
        }

        private void AdvanceCombo(ActionEffects packet, Character slot, NinjaGauge gauge, ActionId action)
        {
            var player = packet.Caster;
            if (action == ActionId.双刃旋 || action == ActionId.血雨飞花)
                packet.AddCombo(slot);
            else if (action == ActionId.绝风 && HasCombo(ActionId.双刃旋) ||
                action == ActionId.八卦无刃杀 && HasCombo(ActionId.血雨飞花) ||
                (action == ActionId.旋风刃 || action == ActionId.强甲破点突) && HasCombo(ActionId.绝风))
            {
                packet.AddCombo(slot, succeeded: true);
                if (action == ActionId.强甲破点突)
                {
                    GainGauge(gauge.Kazematoi, 2, 5);
                    packet.AddGauge(slot, 327, 2);
                }
                else if (action == ActionId.旋风刃 && (byte)gauge.Kazematoi != 0)
                    gauge.Kazematoi.Set((byte)(gauge.Kazematoi - 1));
                if ((action == ActionId.旋风刃 || action == ActionId.强甲破点突) && player.Level >= 78)
                    AddNinki(packet.EffectsFor(slot), gauge, player.Level >= 84 ? (byte)10 : (byte)5);
            }
            if (player.Level >= 62)
                AddNinki(packet.EffectsFor(slot), gauge, 5);
        }

        private bool? BuildNinjutsu(ActionEffects main, ActionId action)
        {
            var player = main.Caster;
            var request = main.Request;
            var target = player;
            var tenChiJin = action >= ActionId.天地人风魔天 && action <= ActionId.天地人水遁;
            var ninjutsu = action == ActionId.忍术 ? ActionId.通灵之术 : action;
            main.ActionId = (uint)ninjutsu;
            var aoe = ninjutsu == ActionId.火遁之术 || ninjutsu == ActionId.风遁之术 ||
                ninjutsu == ActionId.劫火灭却之术 || ninjutsu == ActionId.天地人火遁 || ninjutsu == ActionId.天地人风遁;
            var doton = ninjutsu == ActionId.土遁之术 || ninjutsu == ActionId.天地人土遁;
            // 忍术的附加效果随首槽发送。范围忍术打空时没有首槽。
            var slot = player;
            if (!doton && ninjutsu != ActionId.通灵之术)
            {
                if (!TryGetEnemy(player, request, out target))
                    return false;
                if (aoe)
                {
                    var hits = AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target);
                    main.AddHits(hits);
                    slot = hits.Length != 0 ? hits[0].Target : null;
                }
                else
                {
                    main.AddDamage(target, WeaponAttackType);
                    slot = target;
                }
            }
            else
                main.EffectsFor(player);

            switch (ninjutsu)
            {
                case ActionId.雷遁之术:
                case ActionId.天地人雷遁:
                    if (player.Level >= 90)
                    {
                        TryGetStatus(player, StatusId.月影雷兽预备, out var ready);
                        main.AddStatus(slot, StatusId.月影雷兽预备, 30, param: (ushort)Math.Min(3, ready.Param + 1), atSource: true);
                    }
                    break;
                case ActionId.冰遁之术:
                case ActionId.天地人冰遁:
                    main.AddStatus(target, GeneralActions.StatusId.止步, 15, breaksOnDamage: true);
                    break;
                case ActionId.风遁之术:
                case ActionId.水遁之术:
                case ActionId.天地人风遁:
                case ActionId.天地人水遁:
                    if (slot != null)
                        main.AddStatus(slot, StatusId.忍隐, 20, atSource: true);
                    break;
                case ActionId.土遁之术:
                case ActionId.天地人土遁:
                    if (TryGetDoton(player, out var oldDoton))
                        Entities.RemoveGroundEffect(player, oldDoton.ActionId);
                    Entities.PlaceGroundAreaEffect(player, request, 18, 194, 5, onTick: TickDoton);
                    main.AddStatus(slot, StatusId.土遁之术, 18, effectParam: 0xE4C3, atSource: true);
                    break;
            }

            if (player.Level >= 64 && (ninjutsu == ActionId.雷遁之术 || ninjutsu == ActionId.火遁之术 ||
                ninjutsu == ActionId.冰遁之术 || ninjutsu == ActionId.冰晶乱流之术 || ninjutsu == ActionId.劫火灭却之术 ||
                ninjutsu == ActionId.天地人雷遁 || ninjutsu == ActionId.天地人火遁 || ninjutsu == ActionId.天地人冰遁))
                RestoreCharges(ActionId.缩地);

            if (tenChiJin)
            {
                if (action >= ActionId.天地人风遁)
                {
                    RemoveStatus(player, StatusId.天地人);
                    _tenChiJinOrigin = null;
                }
                else
                {
                    var mudra = action <= ActionId.天地人风魔人 ? (int)(action - ActionId.天地人风魔天) + 1
                        : (int)(action - ActionId.天地人火遁) + 1;
                    var mudraEffect = ApplyMudra(player, StatusId.天地人, mudra);
                    if (slot != null)
                        main.EffectsFor(slot).Add(mudraEffect);
                }
            }
            else
            {
                RemoveStatus(player, StatusId.结印);
                if (HasStatus(player, StatusId.生杀予夺))
                    RemoveStatus(player, StatusId.生杀予夺);
                if (HasStatus(player, StatusId.隐遁))
                    RemoveStatus(player, StatusId.隐遁);
            }

            if (ninjutsu == ActionId.火遁之术 || ninjutsu == ActionId.劫火灭却之术 || ninjutsu == ActionId.天地人火遁)
                main.AfterResolution = _ => Resolve幻影野槌(player);
            main.AnimationTarget = target;
            return true;
        }

        /// <summary>按结印顺序更新结印或天地人状态，返回随结算发送的状态效果项。</summary>
        private static ActionEffect ApplyMudra(Character player, StatusId status, int mudra)
        {
            TryGetStatus(player, status, out var current);
            var sequence = current.Param;
            // ProcessDeferredReplaceAction 只把有效印序映射到忍术，非零的未匹配印序派生为通灵之术。
            const int invalid = 0x40;
            var next = invalid;
            for (var step = 0; step < 3; step++)
            {
                var previous = sequence >> (step * 2) & 3;
                if (previous == mudra)
                    break;
                if (previous == 0)
                {
                    next = sequence | mudra << (step * 2);
                    break;
                }
            }
            // 结印状态的参数由低到高每两位记录一道印。缺少有效印序时忍术派生为通灵之术。
            ApplyStatus(player, status, current.RemainingTime > 0 ? current.RemainingTime : 6, (ushort)next);
            return new ActionEffect { Type = 0x0E, Param2 = (byte)next, Param4 = 0x80, Value = (ushort)status };
        }

        private static void InvalidateMudra(Character player, PlayerActionResult result)
        {
            var action = (ActionId)result.ActionId;
            if (action == ActionId.天之印 || action == ActionId.地之印 || action == ActionId.人之印 ||
                action >= ActionId.后续天之印 && action <= ActionId.后续人之印)
                return;

            if (!result.IsAutoAttack && TryGetStatus(player, StatusId.结印, out var mudra))
                ApplyStatus(player, StatusId.结印, mudra.RemainingTime, 0x40);
        }

        private static void AddNinki(List<ActionEffect> effects, NinjaGauge gauge, byte amount)
        {
            GainGauge(gauge.Ninki, amount);
            AddGaugeEffect(effects, 159, amount);
        }

        private void Begin分身之术(ActionEffects packet)
        {
            var player = packet.Caster;
            packet.AddGauge(player, 157, 0);
            packet.AddStatus(player, StatusId.分身之术, 30, param: 5, atSource: true);
            if (player.Level >= 82)
                packet.AddStatus(player, StatusId.残影镰鼬预备, 45, atSource: true);

            SpawnActionPet(player, 10897, 8313, 19, pet => _clone = pet,
                duration: player.Level >= 82 ? 45 : 30, displayFlags: 0x4002B);
        }

        private void Resolve分身攻击(SimActor clone, ActionId attack, IReadOnlyList<Character> targets)
        {
            if (!clone.IsActive)
                return;

            var hits = CreateHits(targets.Where(IsEnemy), clone.Pos);
            if (hits.Length == 0)
                return;

            var amount = attack == ActionId.分身血雨飞花 || attack == ActionId.分身八卦无刃杀 ? (ushort)8000 : (ushort)16000;
            foreach (var hit in hits)
                AddDamage(hit.Effects, attack, WeaponAttackType, amount);
            AddNinki(hits[0].Effects, GetGauge(), 5);
            foreach (var hit in hits)
                AddWeaponCombo(hit.Effects, attack);
            Show分身攻击(clone, attack);
            Entities.ResolvePetAction(clone, attack, clone.Entity, hits);
        }

        private void Resolve残影镰鼬(Character player, SimActor clone, Character target)
        {
            if (!clone.IsActive || !IsEnemy(target))
                return;

            const ActionId action = ActionId.分身残影镰鼬;
            var area = ActionArea.FromAction((uint)action);
            var origin = target.Pos;
            var nearby = GetAreaEnemies(area, origin).Where(enemy => enemy.Identity != target.Identity);
            var hits = CreateHits(SelectActionTargets(new[] { target }.Concat(nearby), origin, target));
            foreach (var hit in hits)
                AddDamage(hit.Effects, action, WeaponAttackType);
            AddNinki(hits[0].Effects, GetGauge(), 5);
            foreach (var hit in hits)
                AddWeaponCombo(hit.Effects, action);
            Show分身攻击(clone, action);
            Entities.ResolvePetAction(clone, action, clone.Entity, hits);
            Resolve幻影野槌(player);
        }

        private void Show分身攻击(SimActor clone, ActionId action)
        {
            clone.Entity.ActorControl(ActorControlCategory.SetActorTransparency);
            _cloneFade?.Cancel();
            // 分身在本次结算的动画锁结束前 0.15 秒渐隐。
            var fadeDelay = GetAnimationLock(null, action) - 0.15f;
            _cloneFade = Entities.Scheduler.ScheduleAfter(fadeDelay, () =>
            {
                if (clone.IsActive)
                    clone.Entity.ActorControl(ActorControlCategory.FadeOutAndHide);
            }, "分身渐隐");
        }

        private static bool TryGetDoton(Character player, out SimEntityManager.GroundEffect field)
            => Entities.TryGetGroundEffect(player, ActionId.土遁之术, out field) ||
                Entities.TryGetGroundEffect(player, ActionId.天地人土遁, out field);

        private static void TickDoton(SimEntityManager.GroundEffect field)
        {
            foreach (var enemy in GetAreaEnemies(field.Area, new Vector2(field.Position.X, field.Position.Y), field.Heading))
            {
                ApplyStatus(enemy, GeneralActions.StatusId.加重, 4, 40, field.Source);
                ApplyPeriodicEffect(field.Source, enemy, StatusId.土遁之术, 8000, isHealing: false);
            }
        }

        private static void Resolve幻影野槌(Character player)
        {
            if (player.Level < 86 || !TryGetDoton(player, out var field))
                return;

            var origin = new Vector2(field.Position.X, field.Position.Y);
            var hits = CreateHits(GetAreaEnemies(field.Area, origin, field.Heading), origin);
            foreach (var hit in hits)
                AddDamage(hit.Effects, ActionId.幻影野槌, WeaponAttackType, 7000);
            Entities.ResolveActionResults(player, null, null, ActionId.幻影野槌, hits, positionOverride: field.Position);
        }

        private static ActionId Get分身技能(ActionId action)
        {
            switch (action)
            {
                case ActionId.双刃旋: return ActionId.分身双刃旋;
                case ActionId.绝风: return ActionId.分身绝风;
                case ActionId.旋风刃: return ActionId.分身旋风刃;
                case ActionId.强甲破点突: return ActionId.分身强甲破点突;
                case ActionId.飞刀: return ActionId.分身飞刀;
                case ActionId.血雨飞花: return ActionId.分身血雨飞花;
                case ActionId.八卦无刃杀: return ActionId.分身八卦无刃杀;
                case ActionId.月影雷兽爪: return ActionId.分身月影雷兽爪;
                case ActionId.月影雷兽牙: return ActionId.分身月影雷兽牙;
                default: return 0;
            }
        }
    }
}
