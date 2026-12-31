using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.Gauge;
using System;
using System.Collections.Generic;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using static Simulant.Simulation.Runtime.PlayerActions.PlayerActionRules;

namespace Simulant.Simulation.Runtime.PlayerActions.Jobs
{
    [DevState(Job.MNK, DevState.Unchecked)]
    internal sealed class MonkActions : JobActionsBase<MonkActions, MonkGauge, MonkActions.ActionId, MonkActions.StatusId>
    {
        internal enum ActionId : uint
        {
            连击 = 53,
            正拳 = 54,
            崩拳 = 56,
            双掌打 = 61,
            破坏神冲 = 62,
            真言 = 65,
            破碎拳 = 66,
            震脚 = 69,
            地烈劲 = 70,
            双龙脚 = 74,
            斗魂旋风脚 = 3543,
            苍气炮 = 3545,
            阴阳斗气斩 = 3547,
            演武 = 4262,
            金刚极意 = 7394,
            红莲极意 = 7395,
            义结金兰 = 7396,
            四面脚 = 16473,
            万象斗气圈 = 16474,
            六合星导脚 = 16476,
            铁山靠 = 25761,
            轻身步法 = 25762,
            空鸣拳 = 25763,
            翻天脚 = 25765,
            疾风极意 = 25766,
            破坏神脚 = 25767,
            凤凰舞 = 25768,
            梦幻斗舞 = 25769,
            爆裂脚 = 25882,
            铁山斗气 = 36940,
            空鸣斗气 = 36941,
            阴阳斗气 = 36942,
            万象斗气 = 36943,
            金刚周天 = 36944,
            猿舞连击 = 36945,
            龙颚正拳 = 36946,
            豹袭崩拳 = 36947,
            真空波 = 36948,
            绝空拳 = 36949,
            乾坤斗气弹 = 36950
        }

        internal enum StatusId : ushort
        {
            真言 = 102,
            魔猿身形 = 107,
            盗龙身形 = 108,
            猛豹身形 = 109,
            震脚 = 110,
            金刚极意 = 1179,
            金刚决意 = 1180,
            红莲极意 = 1181,
            义结金兰_斗气 = 1182,
            义结金兰_攻击 = 1185,
            无相身形 = 2513,
            六合星导脚 = 2514,
            疾风极意 = 2687,
            金刚周天预备 = 3841,
            绝空拳预备 = 3842,
            乾坤斗气弹预备 = 3843
        }

        private const byte WeaponAttackType = 1;
        private readonly Random _random = new Random();
        private static readonly StatusId[] Forms = { StatusId.魔猿身形, StatusId.盗龙身形, StatusId.猛豹身形 };

        protected override IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays { get; } =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.连击, StatusId.盗龙身形)] = 0,
                [(ActionId.正拳, StatusId.猛豹身形)] = 0,
                [(ActionId.崩拳, StatusId.魔猿身形)] = 0,
                [(ActionId.双掌打, StatusId.猛豹身形)] = 0,
                [(ActionId.真言, StatusId.真言)] = true,
                [(ActionId.破碎拳, StatusId.魔猿身形)] = 0,
                [(ActionId.震脚, StatusId.震脚)] = 0,
                [(ActionId.地烈劲, StatusId.魔猿身形)] = 0,
                [(ActionId.双龙脚, StatusId.盗龙身形)] = 0,
                [(ActionId.斗魂旋风脚, StatusId.无相身形)] = 0,
                [(ActionId.苍气炮, StatusId.无相身形)] = 0,
                [(ActionId.演武, StatusId.无相身形)] = 0,
                [(ActionId.金刚极意, StatusId.金刚极意)] = 0,
                [(ActionId.金刚极意, StatusId.金刚周天预备)] = 0,
                [(ActionId.红莲极意, StatusId.红莲极意)] = 0,
                [(ActionId.红莲极意, StatusId.乾坤斗气弹预备)] = 0,
                [(ActionId.义结金兰, StatusId.义结金兰_斗气)] = true,
                [(ActionId.义结金兰, StatusId.义结金兰_攻击)] = true,
                [(ActionId.四面脚, StatusId.猛豹身形)] = 0,
                [(ActionId.六合星导脚, StatusId.六合星导脚)] = 0,
                [(ActionId.翻天脚, StatusId.无相身形)] = 0,
                [(ActionId.疾风极意, StatusId.疾风极意)] = 0,
                [(ActionId.疾风极意, StatusId.绝空拳预备)] = 0,
                [(ActionId.破坏神脚, StatusId.盗龙身形)] = 0,
                [(ActionId.凤凰舞, StatusId.无相身形)] = 0,
                [(ActionId.梦幻斗舞, StatusId.无相身形)] = 0,
                [(ActionId.爆裂脚, StatusId.无相身形)] = 0,
                [(ActionId.猿舞连击, StatusId.盗龙身形)] = 0,
                [(ActionId.龙颚正拳, StatusId.猛豹身形)] = 0,
                [(ActionId.豹袭崩拳, StatusId.魔猿身形)] = 0,
                [(ActionId.真空波, StatusId.无相身形)] = 0,
                [(ActionId.乾坤斗气弹, StatusId.无相身形)] = 0
            };

        protected override IReadOnlyDictionary<ActionId, float> SpecialAnimationLocks { get; } =
            new Dictionary<ActionId, float>();

        private MonkActions()
        {
        }

        internal override void OnSimStart()
        {
            var gauge = GetGauge();
            gauge.Chakra.Set(0);
            gauge.BeastChakraStacks.Set(0);
            gauge.Nadi.Set(0);
            ClearBeastChakra(gauge);
        }

        internal override void OnSimEnd(bool canWritePlayerState)
        {
            if (canWritePlayerState)
                OnSimStart();
        }

        internal override void OnUpdate(Character player)
        {
            var gauge = GetGauge();
            if ((BeastChakraType)gauge.BeastChakra3 != BeastChakraType.None && (ushort)gauge.BlitzTimeRemaining == 0)
                ClearBeastChakra(gauge);
            if ((byte)gauge.Chakra > 5 && !HasStatus(player, StatusId.义结金兰_斗气))
                gauge.Chakra.Set(5);
        }

        internal override double GetAutoAttackInterval(Character player, double interval)
            => HasStatus(player, StatusId.疾风极意) ? interval * 0.5 : interval;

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
                case ActionId.连击:
                case ActionId.猿舞连击:
                case ActionId.双龙脚:
                case ActionId.正拳:
                case ActionId.龙颚正拳:
                case ActionId.双掌打:
                case ActionId.崩拳:
                case ActionId.豹袭崩拳:
                case ActionId.破碎拳:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    AdvanceForm(main, target, action, gauge);
                    break;
                case ActionId.破坏神冲:
                case ActionId.破坏神脚:
                case ActionId.四面脚:
                case ActionId.地烈劲:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    main.AddHits(hits);
                    if (hits.Length != 0)
                    {
                        var critical = AdvanceForm(main, hits[0].Target, action, gauge);
                        for (var i = 1; critical && i < hits.Length; i++)
                            MarkCritical(hits[i].Effects);
                    }
                    break;
                case ActionId.铁山斗气:
                case ActionId.空鸣斗气:
                case ActionId.阴阳斗气:
                case ActionId.万象斗气:
                    GainGauge(gauge.Chakra, player.Native.InCombat ? 1 : 5, ChakraLimit(player));
                    main.EffectsFor(player);
                    break;
                case ActionId.铁山靠:
                case ActionId.阴阳斗气斩:
                case ActionId.空鸣拳:
                case ActionId.万象斗气圈:
                    if (!TryGetEnemy(player, request, out target) ||
                        !TrySpendGauge(player, request, gauge.Chakra, 5))
                        return false;
                    if (action == ActionId.铁山靠 || action == ActionId.阴阳斗气斩)
                        main.AddDamage(target, WeaponAttackType);
                    else
                        main.AddHits(AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target));
                    break;
                case ActionId.演武:
                    main.AddStatus(player, StatusId.无相身形, 30);
                    break;
                case ActionId.震脚:
                    main.AddStatus(player, StatusId.震脚, 20, param: 3);
                    break;
                case ActionId.翻天脚:
                case ActionId.苍气炮:
                case ActionId.真空波:
                case ActionId.爆裂脚:
                case ActionId.凤凰舞:
                case ActionId.斗魂旋风脚:
                case ActionId.梦幻斗舞:
                    if ((BeastChakraType)gauge.BeastChakra3 == BeastChakraType.None)
                    {
                        player.RejectActionResult(request, 572);
                        return false;
                    }
                    if (action == ActionId.翻天脚 || action == ActionId.斗魂旋风脚 || action == ActionId.梦幻斗舞)
                    {
                        if (!TryGetEnemy(player, request, out target))
                            return false;
                        if (action == ActionId.翻天脚)
                            main.AddDamage(target, WeaponAttackType);
                        else
                            main.AddHits(AddAreaDamage(player, request, WeaponAttackType, decayPercent: 35, selectedTarget: target));
                    }
                    else
                        main.AddHits(AddAreaDamage(player, request, WeaponAttackType, decayPercent: 35));
                    FinishBlitz(main, gauge, action);
                    break;
                case ActionId.金刚极意:
                    main.AddStatus(player, StatusId.金刚极意, 10, effectParam: 236, atSource: true);
                    main.AddStatus(player, StatusId.金刚周天预备, 30, atSource: true);
                    break;
                case ActionId.金刚周天:
                    if (!RequireStatus(player, request, StatusId.金刚周天预备))
                        return false;
                    var healing = HasStatus(player, StatusId.金刚决意) ? 25000u : 15000u;
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                        main.AddHeal(hit.Target, healing);
                    RemoveStatus(player, StatusId.金刚周天预备);
                    break;
                case ActionId.红莲极意:
                    main.AddStatus(player, StatusId.红莲极意, 20, effectParam: 15, atSource: true);
                    if (player.Level >= 100)
                        main.AddStatus(player, StatusId.乾坤斗气弹预备, 20, atSource: true);
                    break;
                case ActionId.疾风极意:
                    main.AddStatus(player, StatusId.疾风极意, 15, effectParam: 206);
                    if (player.Level >= 96)
                        main.AddStatus(player, StatusId.绝空拳预备, 15, atSource: true);
                    break;
                case ActionId.绝空拳:
                case ActionId.乾坤斗气弹:
                    var ready = action == ActionId.绝空拳 ? StatusId.绝空拳预备 : StatusId.乾坤斗气弹预备;
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, ready))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 35, selectedTarget: target);
                    main.AddHits(hits);
                    RemoveStatus(player, ready);
                    if (action == ActionId.乾坤斗气弹 && hits.Length != 0)
                        main.AddStatus(hits[0].Target, StatusId.无相身形, 30, atSource: true);
                    break;
                case ActionId.六合星导脚:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    var potency = 780 + (byte)gauge.Chakra * 80;
                    main.AddDamage(target, WeaponAttackType, (ushort)(10000 * potency / 780));
                    gauge.Chakra.Set(0);
                    main.AddStatus(target, StatusId.六合星导脚, 5, param: 20, atSource: true);
                    main.AddCombo(target);
                    break;
                case ActionId.真言:
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                        main.AddStatus(hit.Target, StatusId.真言, 15, effectParam: 10);
                    break;
                case ActionId.义结金兰:
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                    {
                        main.AddStatus(hit.Target, StatusId.义结金兰_攻击, 20, effectParam: 5);
                        main.AddStatus(hit.Target, StatusId.义结金兰_斗气, 20,
                            effectParam: hit.Target.Identity == player.Identity ? (ushort)0x6400 : (ushort)0x1400);
                    }
                    break;
                case ActionId.轻身步法:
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
            if (status != StatusId.震脚)
                return;

            var gauge = GetGauge();
            if ((BeastChakraType)gauge.BeastChakra3 == BeastChakraType.None)
                ClearBeastChakra(gauge);
        }

        /// <summary>金刚极意期间受伤时获得金刚决意。</summary>
        protected override void OnHolderDamaged(Character player, Character holder, StatusId status, uint value, uint lostHp)
        {
            if (status == StatusId.金刚极意 && !HasStatus(holder, StatusId.金刚决意))
                ApplyHoTDoT(holder, holder, StatusId.金刚决意, 15, 5000, isHealing: true);
        }

        /// <summary>自身的义结金兰期间，命中敌人的战技和魔法获得斗气。88 级以下按 20% 概率触发。</summary>
        protected override void OnSourceAction(Character player, Character holder, StatusId status, PlayerActionResult result)
        {
            if (status == StatusId.义结金兰_斗气 && holder.Identity == player.Identity &&
                (result.IsWeaponskill || result.IsSpell) && result.DamagedTargets.Count != 0 &&
                (holder.Level >= 88 || _random.Next(100) < 20))
                GainGauge(GetGauge().Chakra, 1, 10);
        }

        /// <summary>按当前身形推进连段。返回本次是否必定暴击。</summary>
        private bool AdvanceForm(ActionEffects packet, Character slot, ActionId action, MonkGauge gauge)
        {
            var player = packet.Caster;
            var form = GetForm(action);
            var current = Forms[(int)form - 1];
            var balance = HasStatus(player, StatusId.震脚);
            var formless = HasStatus(player, StatusId.无相身形);
            var hasForm = balance || formless || HasStatus(player, current);
            var critical = hasForm && (action == ActionId.连击 || action == ActionId.猿舞连击 || action == ActionId.破坏神脚);
            if (critical)
            {
                MarkCritical(packet.EffectsFor(slot));
                if (player.Level >= 38 && (player.Level >= 74 || _random.Next(100) < 80))
                    GainGauge(gauge.Chakra, 1, ChakraLimit(player));
            }

            var addsPower = action == ActionId.双龙脚 || action == ActionId.双掌打 || action == ActionId.破碎拳;
            var spendsPower = action == ActionId.连击 || action == ActionId.猿舞连击 || action == ActionId.正拳 ||
                action == ActionId.龙颚正拳 || action == ActionId.崩拳 || action == ActionId.豹袭崩拳;
            if (hasForm && (addsPower || spendsPower))
            {
                var shift = 2 * ((int)form - 1);
                var stored = (byte)gauge.BeastChakraStacks;
                var stacks = addsPower ? (form == BeastChakraType.Coeurl ? 2 : 1) : Math.Max(0, (stored >> shift & 3) - 1);
                gauge.BeastChakraStacks.Set((byte)((stored & ~(3 << shift)) | stacks << shift));
                packet.AddGauge(slot, 325, (byte)((int)form - 1));
            }

            if (balance)
            {
                if (player.Level >= 60)
                    AddBeastChakra(gauge, form);
                ConsumeStatusStack(player, StatusId.震脚);
            }
            else
            {
                if (formless)
                    RemoveStatus(player, StatusId.无相身形);
                foreach (var previous in Forms)
                    if (HasStatus(player, previous))
                        RemoveStatus(player, previous);
                packet.AddStatus(slot, Forms[(int)form % 3], 30, atSource: true);
            }

            packet.AddCombo(slot);
            return critical;
        }

        /// <summary>结算必杀技，无相身形和连击记录在首槽。范围打空时不获得。</summary>
        private static void FinishBlitz(ActionEffects packet, MonkGauge gauge, ActionId action)
        {
            var player = packet.Caster;
            var nadi = (NadiFlags)gauge.Nadi;
            if (action == ActionId.斗魂旋风脚 || action == ActionId.梦幻斗舞)
                nadi = 0;
            else if (action == ActionId.爆裂脚 || action == ActionId.凤凰舞 || action == ActionId.翻天脚 && (nadi & NadiFlags.Lunar) != 0)
                nadi |= NadiFlags.Solar;
            else
                nadi |= NadiFlags.Lunar;
            gauge.Nadi.Set(nadi);
            ClearBeastChakra(gauge);
            if (packet.Hits.Count != 0)
            {
                var slot = packet.Hits[0].Target;
                packet.AddStatus(slot, StatusId.无相身形, 30, atSource: true);
                packet.AddCombo(slot);
            }
            player.ActorControl(ActorControlCategory.MonkBeastChakraConsumptionEffect);
        }

        private static void AddBeastChakra(MonkGauge gauge, BeastChakraType form)
        {
            if ((BeastChakraType)gauge.BeastChakra1 == BeastChakraType.None)
                gauge.BeastChakra1.Set(form);
            else if ((BeastChakraType)gauge.BeastChakra2 == BeastChakraType.None)
                gauge.BeastChakra2.Set(form);
            else if ((BeastChakraType)gauge.BeastChakra3 == BeastChakraType.None)
            {
                gauge.BeastChakra3.Set(form);
                gauge.BlitzTimeRemaining.Set(20000);
            }
        }

        private static void ClearBeastChakra(MonkGauge gauge)
        {
            gauge.BeastChakra1.Set(BeastChakraType.None);
            gauge.BeastChakra2.Set(BeastChakraType.None);
            gauge.BeastChakra3.Set(BeastChakraType.None);
            gauge.BlitzTimeRemaining.Set(0);
        }

        private static int ChakraLimit(Character player) => HasStatus(player, StatusId.义结金兰_斗气) ? 10 : 5;

        private static void MarkCritical(List<ActionEffect> effects)
        {
            var damage = effects[0];
            damage.Param0 |= 0x20;
            effects[0] = damage;
        }

        private static BeastChakraType GetForm(ActionId action)
        {
            switch (action)
            {
                case ActionId.正拳:
                case ActionId.龙颚正拳:
                case ActionId.双掌打:
                case ActionId.四面脚:
                    return BeastChakraType.Raptor;
                case ActionId.崩拳:
                case ActionId.豹袭崩拳:
                case ActionId.破碎拳:
                case ActionId.地烈劲:
                    return BeastChakraType.Coeurl;
                default:
                    return BeastChakraType.OpoOpo;
            }
        }
    }
}
