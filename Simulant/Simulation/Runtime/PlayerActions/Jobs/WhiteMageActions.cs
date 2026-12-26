using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Game.Gauge;
using Simulant.Simulation.Geometry;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using static Simulant.Simulation.Runtime.PlayerActions.PlayerActionRules;

namespace Simulant.Simulation.Runtime.PlayerActions.Jobs
{
    [DevState(Job.WHM, DevState.Checked)]
    internal sealed class WhiteMageActions : JobActionsBase<WhiteMageActions, WhiteMageGauge, WhiteMageActions.ActionId, WhiteMageActions.StatusId>
    {
        internal enum ActionId : uint
        {
            治疗 = 120,
            医治 = 124,
            复活 = 125,
            愈疗 = 131,
            医济 = 133,
            救疗 = 135,
            神速咏唱 = 136,
            再生 = 137,
            神圣 = 139,
            天赐祝福 = 140,
            庇护所 = 3569,
            神名 = 3570,
            法令 = 3571,
            无中生有 = 7430,
            神祝祷 = 7432,
            全大赦 = 7433,
            安慰之心 = 16531,
            天辉 = 16532,
            闪耀 = 16533,
            狂喜之心 = 16534,
            苦难之心 = 16535,
            节制 = 16536,
            闪灼 = 25859,
            豪圣 = 25860,
            水流幕 = 25861,
            礼仪之铃 = 25862,
            礼仪之铃受击治疗 = 25863,
            礼仪之铃结束治疗 = 25864,
            提前结束礼仪之铃 = 28509,
            以太变移 = 37008,
            闪飒 = 37009,
            医养 = 37010,
            神爱抚 = 37011
        }

        internal enum StatusId : ushort
        {
            眩晕 = 2,
            医济 = 150,
            神速咏唱 = 157,
            再生 = 158,
            无中生有 = 1217,
            神祝祷 = 1218,
            告解 = 1219,
            天辉 = 1871,
            节制 = 1872,
            节制减伤 = 1873,
            庇护所 = 1911,
            庇护所治疗 = 1912,
            水流幕 = 2708,
            礼仪之铃 = 2709,
            闪飒预备 = 3879,
            医养 = 3880,
            神爱抚预备 = 3881,
            神爱抚 = 3903,
            神爱环 = 3904
        }

        private const byte WeaponAttackType = 3;
        private const short BlueLilyIntervalMs = 20000;
        private const short 无中生有MpModifier = -100;
        private const int 神速咏唱Haste = 20;
        private const uint 庇护所AreaObject = 1771;
        private const float 庇护所Radius = 15;
        private const byte BellPetId = 33;
        private const ushort BellInitialStacks = 5;
        private const float BellDuration = 20;
        private const double BellTriggerInterval = 1;
        private const float BellHealAnimationLock = 1.1f;
        private const float 庇护所Duration = 24;
        private readonly PlayerHaste _神速咏唱Haste = new PlayerHaste();
        private SimEntityManager.GroundEffect _bell;
        private int _bellStacks;
        private double _nextBellTrigger;

        protected override IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays { get; } =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.神速咏唱, StatusId.闪飒预备)] = 0,
                [(ActionId.无中生有, StatusId.无中生有)] = 0,
                [(ActionId.全大赦, StatusId.告解)] = true,
                [(ActionId.节制, StatusId.神爱抚预备)] = 0,
                [(ActionId.神圣, StatusId.眩晕)] = true,
                [(ActionId.医济, StatusId.医济)] = true,
                [(ActionId.豪圣, StatusId.眩晕)] = true,
                [(ActionId.礼仪之铃, StatusId.礼仪之铃)] = 0,
                [(ActionId.医养, StatusId.医养)] = true,
                [(ActionId.神爱抚, StatusId.神爱抚)] = 0
            };

        protected override IReadOnlyDictionary<ActionId, float> SpecialAnimationLocks { get; } =
            new Dictionary<ActionId, float>
            {
                [ActionId.以太变移] = 0.7f,
            };

        private WhiteMageActions()
        {
        }

        internal override void OnSimStart()
        {
            var gauge = GetGauge();
            gauge.LilyTimer.Set(0);
            gauge.BlueLily.Set(3);
            gauge.BloodLily.Set(3);
        }

        internal override void OnSimEnd(bool canWritePlayerState) => _神速咏唱Haste.Clear();

        internal override void OnUpdate(Character player)
        {
            if (_神速咏唱Haste.IsApplied && !HasStatus(player, StatusId.神速咏唱))
                _神速咏唱Haste.Clear();

            var gauge = GetGauge();
            var lilies = gauge.BlueLily.Get();
            // 客户端在战斗中推进计时，到达 20 秒后等待 ActorGauge 确认。
            if (lilies < 3 && gauge.LilyTimer.Get() >= BlueLilyIntervalMs)
                JobGaugeManager.Instance().ApplyMatureBlueLily((byte)(lilies + 1), gauge.BloodLily.Get());
        }

        protected override bool? BuildAction(ActionEffects main, ActionEffectPackets packets)
        {
            var player = main.Caster;
            var request = main.Request;
            var target = player;
            (Character Target, List<ActionEffect> Effects)[] hits;
            var action = (ActionId)main.ActionId;
            if (!Enum.IsDefined(typeof(ActionId), action))
                return null;

            var chargeMp = GetAction(request).PrimaryCostType == 3;
            var free = chargeMp && HasStatus(player, StatusId.无中生有);
            var mpCost = 0;
            if (chargeMp && !TryGetMpCost(player, request, out mpCost))
                return false;

            var enhancedHealing = player.Level >= 85;
            switch (action)
            {
                case ActionId.闪耀:
                case ActionId.闪灼:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    main.AddCombo(target);
                    break;
                case ActionId.天辉:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    main.AddHoTDoT(target, StatusId.天辉, 30, 10000);
                    main.AddCombo(target);
                    break;
                case ActionId.神圣:
                case ActionId.豪圣:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    main.AddHits(hits);
                    foreach (var hit in hits)
                        main.AddStatus(hit.Target, StatusId.眩晕, 4);
                    break;
                case ActionId.神速咏唱:
                    // 神速咏唱的状态确认参数为 0，ActionEffect.Param0 用有符号的 -20 表示加速。
                    main.AddStatus(player, StatusId.神速咏唱, 15, effectParam: unchecked((byte)-神速咏唱Haste));
                    if (player.Level >= 92)
                        main.AddStatus(player, StatusId.闪飒预备, 30, param: 3, atSource: true);
                    break;
                case ActionId.闪飒:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.闪飒预备))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 40, selectedTarget: target);
                    main.AddHits(hits);
                    main.AddCombo(hits[0].Target);
                    ConsumeStatusStack(player, StatusId.闪飒预备);
                    break;
                case ActionId.治疗:
                case ActionId.救疗:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return false;
                    main.AddHeal(target, action == ActionId.治疗
                        ? (enhancedHealing ? 12500u : 11250u)
                        : (enhancedHealing ? 20000u : 17500u));
                    main.AddCombo(target);
                    break;
                case ActionId.医治:
                case ActionId.愈疗:
                case ActionId.医济:
                case ActionId.医养:
                    if (action == ActionId.愈疗 && !TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return false;
                    hits = CreateHits(GetPartyInRange(player, request, target.Pos,
                        firstTarget: action == ActionId.愈疗 ? target : null));
                    main.AddHits(hits);
                    var healing = action == ActionId.愈疗 ? (enhancedHealing ? 15000u : 13750u) :
                        action == ActionId.医治 ? (enhancedHealing ? 10000u : 7500u) :
                        enhancedHealing ? 6250u : 5000u;
                    foreach (var hit in hits)
                    {
                        AddGroupHealing(main, hit.Target, healing);
                        if (action == ActionId.医养)
                            main.AddHoTDoT(hit.Target, StatusId.医养, 15, 4375, isHealing: true);
                        else if (action == ActionId.医济)
                            main.AddHoTDoT(hit.Target, StatusId.医济, 15, enhancedHealing ? (ushort)3750 : (ushort)2500, isHealing: true);
                        main.AddCombo(hit.Target);
                    }
                    break;
                case ActionId.再生:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return false;
                    main.AddHoTDoT(target, StatusId.再生, 18, enhancedHealing ? (ushort)6250 : (ushort)5000, isHealing: true);
                    main.AddCombo(target);
                    break;
                case ActionId.复活:
                    if (!TryGetPartyTarget(player, request, out target, dead: true))
                        return false;
                    OfferRaise(player, target, main.EffectsFor(target), action);
                    break;
                case ActionId.天赐祝福:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return false;
                    main.AddHeal(target, target.MaxHp);
                    break;
                case ActionId.神名:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return false;
                    main.AddHeal(target, 17500);
                    break;
                case ActionId.庇护所:
                    main.AddStatus(player, StatusId.庇护所, 庇护所Duration, effectParam: 1849, atSource: true, onApply: () =>
                        PlaceGroundHoT(player, request, 庇护所Duration, 庇护所AreaObject, 庇护所Radius,
                            StatusId.庇护所, StatusId.庇护所治疗, 2500));
                    // 地面技能的回包头没有主目标，但特效及自体状态仍占一个以施法者为目标的效果块。
                    main.AnimationTarget = null;
                    return true;
                case ActionId.法令:
                    var origin = player.Pos;
                    var healingHits = CreateHits(GetPartyInRange(player, request, origin));
                    main.AddHits(CreateMixedAreaDamageHits(GetAreaEnemies(player, request, origin), origin, healingHits,
                        request.ActionId, WeaponAttackType));
                    foreach (var hit in healingHits)
                        main.AddHeal(hit.Target, 10000);
                    // 施放者的回蓝与自疗共用自己的目标槽。
                    main.AddMpRecovery(healingHits[0].Target, (ushort)(player.MaxMp / 20), atSource: false);
                    break;
                case ActionId.无中生有:
                    // EffectResult 写入 -100，ActionEffect.Param2 只携带其低字节 0x9C。
                    // GetActionCost 按有符号的状态参数计算百分比，原生快捷栏和技能可用性共用该结果。
                    main.AddStatus(player, StatusId.无中生有, 12, param: unchecked((ushort)无中生有MpModifier), atSource: true);
                    break;
                case ActionId.神祝祷:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return false;
                    main.AddStatus(target, StatusId.神祝祷, 15, breaksOnDamage: true);
                    main.AddCombo(target);
                    break;
                case ActionId.全大赦:
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                        main.AddStatus(hit.Target, StatusId.告解, 10, param: unchecked((ushort)-10));
                    break;
                case ActionId.安慰之心:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true) || !SpendBlueLily(player, request))
                        return false;
                    main.AddHeal(target, enhancedHealing ? 20000u : 17500u);
                    main.AddGauge(target, 238, 1);
                    main.AddCombo(target);
                    break;
                case ActionId.狂喜之心:
                    if (!SpendBlueLily(player, request))
                        return false;
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                    {
                        AddGroupHealing(main, hit.Target, enhancedHealing ? 10000u : 7500u);
                        if (hit.Target == player)
                            main.AddGauge(hit.Target, 238, 1);
                        main.AddCombo(hit.Target);
                    }
                    break;
                case ActionId.苦难之心:
                    if (!TryGetEnemy(player, request, out target) || !TrySpendGauge(player, request, GetGauge().BloodLily, 3))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 50, selectedTarget: target);
                    main.AddHits(hits);
                    main.AddCombo(hits[0].Target);
                    break;
                case ActionId.节制:
                    main.AddStatus(player, StatusId.节制, 20, atSource: true);
                    if (player.Level >= 100)
                        main.AddStatus(player, StatusId.神爱抚预备, 30, atSource: true);
                    break;
                case ActionId.水流幕:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return false;
                    main.AddStatus(target, StatusId.水流幕, 8);
                    main.AddCombo(target);
                    break;
                case ActionId.礼仪之铃:
                    main.AddStatus(player, StatusId.礼仪之铃, BellDuration, param: BellInitialStacks, atSource: true);
                    main.AddGauge(player, 157, 0);
                    main.AnimationTarget = null;
                    main.AfterResolution = _ => PlaceBell(player, request);
                    return true;
                case ActionId.提前结束礼仪之铃:
                    if (!Entities.TryGetGroundEffect(player, ActionId.礼仪之铃, out var bell) ||
                        !TryGetStatus(player, StatusId.礼仪之铃, out var bellStatus))
                    {
                        player.RejectActionResult(request, 572);
                        return false;
                    }

                    // 提前结束先确认 28509，随后由铃本身发动 25864。
                    main.EffectsFor(player).Add(new ActionEffect { Type = 0x3D });
                    main.AfterResolution = _ =>
                    {
                        try
                        {
                            FinishBell(bell, bellStatus.Param);
                            RemoveStatus(player, StatusId.礼仪之铃);
                        }
                        finally
                        {
                            Entities.RemoveGroundEffect(player, ActionId.礼仪之铃);
                        }
                    };
                    return true;
                case ActionId.神爱抚:
                    if (!RequireStatus(player, request, StatusId.神爱抚预备))
                        return false;
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                        main.AddStatus(hit.Target, StatusId.神爱抚, 10, breaksOnDamage: true);
                    RemoveStatus(player, StatusId.神爱抚预备);
                    break;
                case ActionId.以太变移:
                    main.EffectsFor(player);
                    break;
            }

            ChangeMp(player, -mpCost);
            main.AnimationTarget = target;
            if (free)
                main.AfterResolution = _ => RemoveStatus(player, StatusId.无中生有);
            return true;
        }

        protected override void OnStatusApplied(Character player, Character holder, StatusId status)
        {
            switch (status)
            {
                case StatusId.神速咏唱:
                    _神速咏唱Haste.Apply(player, 神速咏唱Haste);
                    break;
                case StatusId.节制:
                    Refresh节制(player);
                    break;
            }
        }

        protected override void OnStatusTick(Character player, Character holder, StatusId status)
        {
            if (status == StatusId.节制)
                Refresh节制(player);
        }

        protected override void OnStatusExpired(Character player, Character holder, StatusId status, uint value)
        {
            switch (status)
            {
                case StatusId.神速咏唱:
                    _神速咏唱Haste.Clear();
                    break;
                case StatusId.神爱抚:
                    Add神爱环Regen(player, holder);
                    break;
            }
        }

        protected override void OnStatusBroken(Character player, Character holder, StatusId status)
        {
            if (status == StatusId.神爱抚)
                Add神爱环Regen(player, holder);
        }

        protected override void OnHolderDamaged(Character player, Character holder, StatusId status, uint value, uint lostHp)
        {
            if (status == StatusId.礼仪之铃)
                TriggerBell(player);
        }


        private bool SpendBlueLily(Character player, ActionRequest request)
        {
            var gauge = GetGauge();
            if (!TrySpendGauge(player, request, gauge.BlueLily, 1))
                return false;
            GainGauge(gauge.BloodLily, 1, 3);
            return true;
        }

        private static void AddGroupHealing(ActionEffects packet, Character target, uint amount)
        {
            packet.AddHeal(target, amount);
            if (HasStatus(target, StatusId.告解))
                packet.AddHeal(target, 5000);
        }

        private static void Refresh节制(Character player)
        {
            var origin = player.Pos;
            foreach (var member in GetPartyCandidates(player))
                if (Vector2.DistanceSquared(origin, member.Pos) <= 50 * 50)
                    ApplyStatus(member, StatusId.节制减伤, 5, source: player);
        }

        /// <summary>主技能结算后放置礼仪之铃，并在落点生成铃。</summary>
        private void PlaceBell(Character player, ActionRequest request)
        {
            var entities = Entities;
            _bellStacks = BellInitialStacks;
            _nextBellTrigger = 0;
            var bell = _bell = entities.PlaceGroundEffect(player, request, BellDuration, ActionArea.Circle(20),
                onExpire: effect => FinishBell(effect, _bellStacks));

            // 在地面落点生成礼仪之铃，实体类型为宠物，归属于放置者。
            entities.SpawnPet(player, new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 13961,
                BNpcNameId = 10349,
                PetId = BellPetId,
                Pos = bell.Position,
                Heading = bell.Heading,
                Level = player.Level,
                DisplayFlags = 0x40008,
                CharacterDataFlags = 1,
                Targetable = false
            }, AttachBell);

            void AttachBell(SimActor pet)
            {
                if (!entities.TryGetGroundEffect(player, ActionId.礼仪之铃, out var current) || !ReferenceEquals(current, bell))
                {
                    entities.Delete(pet);
                    return;
                }

                bell.Visual = pet.Entity;
                // 提前结束礼仪之铃时，Action.SecondaryCostType 分支从本机 PetInfo 查找铃。
                entities.RegisterPlayerPet(player, pet, BellPetId);
            }
        }

        /// <summary>放置者受伤时由铃治疗，每秒至多一次，层数耗尽后回收。</summary>
        private void TriggerBell(Character player)
        {
            var entities = Entities;
            var bell = _bell;
            var now = entities.Scheduler.ElapsedSeconds;
            if (now < _nextBellTrigger ||
                !entities.TryGetGroundEffect(player, ActionId.礼仪之铃, out var current) || !ReferenceEquals(current, bell) ||
                !(bell.Visual is Character pet) || !pet.IsAlive)
                return;

            _nextBellTrigger = now + BellTriggerInterval;
            _bellStacks = entities.Attach(player).AdjustStatusStacks(StatusId.礼仪之铃, -1);
            try
            {
                HealWithBell(bell, pet, ActionId.礼仪之铃受击治疗, 10000);
            }
            finally
            {
                if (_bellStacks == 0)
                {
                    RetireBell(bell, pet);
                    entities.RemoveGroundEffect(player, ActionId.礼仪之铃);
                }
            }
        }

        private static void FinishBell(SimEntityManager.GroundEffect effect, int stacks)
        {
            if (!(effect.Visual is Character bell) || !bell.IsAlive)
                return;

            if (stacks > 0)
                HealWithBell(effect, bell, ActionId.礼仪之铃结束治疗, 5000u * (uint)stacks);
            RetireBell(effect, bell);
        }

        private static void HealWithBell(SimEntityManager.GroundEffect effect, Character bell, ActionId action, uint healing)
        {
            var origin = new Vector2(effect.Position.X, effect.Position.Y);
            var hits = CreateHits(GetPartyInRange(effect.Source, effect.Area, origin, effect.Heading));
            foreach (var hit in hits)
            {
                AddHealing(hit.Effects, healing);
                AddWeaponCombo(hit.Effects, action);
            }

            Entities.ResolveActionResults(bell, null, bell, action, hits, animationLockOverride: BellHealAnimationLock);
        }

        private static void RetireBell(SimEntityManager.GroundEffect effect, Character bell)
        {
            var entities = Entities;
            // 先保留铃作为治疗演出的来源，动作结束后再回收。停止模拟时由实体管理器回收。
            entities.Scheduler.ScheduleAfter(BellHealAnimationLock, () => entities.Delete(bell), "回收完成治疗的礼仪之铃");
            effect.Visual = null;
        }

        private static void Add神爱环Regen(Character player, Character target)
            => ApplyHoTDoT(player, target, StatusId.神爱环, 15, 5000, isHealing: true);
    }
}
