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
            救疗 = 135,
            神速咏唱 = 136,
            再生 = 137,
            天赐祝福 = 140,
            庇护所 = 3569,
            神名 = 3570,
            法令 = 3571,
            无中生有 = 7430,
            神祝祷 = 7432,
            全大赦 = 7433,
            安慰之心 = 16531,
            天辉 = 16532,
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
        // 庇护所技能结算后，按相同 OwnerId 匹配 ObjectSpawn 的区域对象编号及半径。
        private const uint 庇护所AreaObject = 1771;
        private const float 庇护所Radius = 15;
        private const byte BellPetId = 33;
        private const ushort BellInitialStacks = 5;
        private const float BellDuration = 20;
        private const double BellTriggerInterval = 1;
        private const float BellHealAnimationLock = 1.1f;
        private readonly PlayerHaste _神速咏唱Haste = new PlayerHaste();

        protected override IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays { get; } =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.神速咏唱, StatusId.闪飒预备)] = 0,
                [(ActionId.无中生有, StatusId.无中生有)] = 0,
                [(ActionId.全大赦, StatusId.告解)] = true,
                [(ActionId.节制, StatusId.神爱抚预备)] = 0,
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

        internal override bool TryHandleAction(Character player, ActionRequest request)
        {
            var target = player;
            var effects = new List<ActionEffect>();
            (Character Target, List<ActionEffect> Effects)[] hits = null;
            var action = (ActionId)request.ActionId;
            if (!Enum.IsDefined(typeof(ActionId), action))
                return false;

            var chargeMp = GetAction(request).PrimaryCostType == 3;
            var free = chargeMp && HasStatus(player, StatusId.无中生有);
            var mpCost = 0;
            if (chargeMp && !TryGetMpCost(player, request, out mpCost))
                return true;

            switch (action)
            {
                case ActionId.闪灼:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    AddWeaponCombo(effects, action);
                    break;
                case ActionId.天辉:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    AddHoTDoT(player, target, effects, StatusId.天辉, 30, 10000);
                    AddWeaponCombo(effects, action);
                    break;
                case ActionId.豪圣:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    foreach (var hit in hits)
                        AddTargetStatus(player, hit.Target, hit.Effects, StatusId.眩晕, 4);
                    break;
                case ActionId.神速咏唱:
                    // 国服回放的状态确认参数为 0，回包的 Param0 为有符号的 -20。
                    AddSelfStatus(player, effects, StatusId.神速咏唱, 15,
                        effectParam: unchecked((byte)-神速咏唱Haste),
                        onApply: () => _神速咏唱Haste.Apply(player, 神速咏唱Haste));
                    ObserveStatus(player, StatusId.神速咏唱, onExpire: _ => _神速咏唱Haste.Clear());
                    AddSourceStatus(player, effects, StatusId.闪飒预备, 30, param: 3);
                    break;
                case ActionId.闪飒:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.闪飒预备))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 40, selectedTarget: target);
                    AddWeaponCombo(hits[0].Effects, action);
                    ConsumeStatusStack(player, StatusId.闪飒预备);
                    break;
                case ActionId.治疗:
                case ActionId.救疗:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return true;
                    AddHealing(effects, action == ActionId.治疗 ? 12500u : 20000u);
                    AddWeaponCombo(effects, action);
                    break;
                case ActionId.医治:
                case ActionId.愈疗:
                case ActionId.医养:
                    if (action == ActionId.愈疗 && !TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return true;
                    hits = CreateHits(GetPartyInRange(player, request, target.Pos,
                        firstTarget: action == ActionId.愈疗 ? target : null));
                    foreach (var hit in hits)
                    {
                        var healing = action == ActionId.医养 ? 6250u : action == ActionId.愈疗 ? 13750u : 10000u;
                        AddGroupHealing(hit.Target, hit.Effects, healing);
                        if (action == ActionId.医养)
                            AddHoTDoT(player, hit.Target, hit.Effects, StatusId.医养, 15, 4375, isHealing: true);
                        AddWeaponCombo(hit.Effects, action);
                    }
                    break;
                case ActionId.再生:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return true;
                    AddHoTDoT(player, target, effects, StatusId.再生, 18, 6250, isHealing: true);
                    AddWeaponCombo(effects, action);
                    break;
                case ActionId.复活:
                    if (!TryGetPartyTarget(player, request, out target, dead: true))
                        return true;
                    OfferRaise(player, target, effects, action);
                    break;
                case ActionId.天赐祝福:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return true;
                    AddHealing(effects, target.MaxHP);
                    break;
                case ActionId.神名:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return true;
                    AddHealing(effects, 17500);
                    break;
                case ActionId.庇护所:
                    const float asylumDuration = 24;
                    AddSourceStatus(player, effects, StatusId.庇护所, asylumDuration, effectParam: 1849,
                        onApply: () => PlaceGroundHoT(player, request, asylumDuration, 庇护所AreaObject, 庇护所Radius,
                            StatusId.庇护所, StatusId.庇护所治疗, 2500));
                    ResolveGroundPlacement(player, request, effects);
                    return true;
                case ActionId.法令:
                    var origin = player.Pos;
                    var healingHits = CreateHits(GetPartyInRange(player, request, origin));
                    foreach (var hit in healingHits)
                        AddHealing(hit.Effects, 10000);
                    var recovery = (ushort)(player.MaxMp / 20);
                    // 施放者的回蓝与自疗共用自己的目标槽。
                    AddMpRecovery(healingHits[0].Effects, recovery, atSource: false);
                    hits = CreateMixedAreaDamageHits(GetAreaEnemies(player, request, origin), origin, healingHits,
                        request.ActionId, WeaponAttackType);
                    break;
                case ActionId.无中生有:
                    // 国服回放中 EffectResult 写入 -100，ActionEffect.Param2 只携带低字节 0x9C。
                    // GetActionCost 按有符号的状态参数计算百分比，原生快捷栏和技能可用性共用该结果。
                    AddSourceStatus(player, effects, StatusId.无中生有, 12, param: unchecked((ushort)无中生有MpModifier));
                    break;
                case ActionId.神祝祷:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return true;
                    AddTargetStatus(player, target, effects, StatusId.神祝祷, 15, breaksOnDamage: true);
                    AddWeaponCombo(effects, action);
                    break;
                case ActionId.全大赦:
                    hits = CreateHits(GetPartyInRange(player, request));
                    foreach (var hit in hits)
                        AddTargetStatus(player, hit.Target, hit.Effects, StatusId.告解, 10, param: unchecked((ushort)-10));
                    break;
                case ActionId.安慰之心:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true) || !SpendBlueLily(player, request))
                        return true;
                    AddHealing(effects, 20000);
                    AddGaugeEffect(effects, 238, 1);
                    AddWeaponCombo(effects, action);
                    break;
                case ActionId.狂喜之心:
                    if (!SpendBlueLily(player, request))
                        return true;
                    hits = CreateHits(GetPartyInRange(player, request));
                    foreach (var hit in hits)
                    {
                        AddGroupHealing(hit.Target, hit.Effects, 10000);
                        if (hit.Target == player)
                            AddGaugeEffect(hit.Effects, 238, 1);
                        AddWeaponCombo(hit.Effects, action);
                    }
                    break;
                case ActionId.苦难之心:
                    if (!TryGetEnemy(player, request, out target) || !TrySpendGauge(player, request, GetGauge().BloodLily, 3))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 50, selectedTarget: target);
                    AddWeaponCombo(hits[0].Effects, action);
                    break;
                case ActionId.节制:
                    AddSourceStatus(player, effects, StatusId.节制, 20, onApply: () =>
                    {
                        Refresh节制(player);
                        ObserveStatus(player, StatusId.节制, onTick: Refresh节制);
                    });
                    AddSourceStatus(player, effects, StatusId.神爱抚预备, 30);
                    break;
                case ActionId.水流幕:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return true;
                    AddTargetStatus(player, target, effects, StatusId.水流幕, 8);
                    AddWeaponCombo(effects, action);
                    break;
                case ActionId.礼仪之铃:
                    PlaceBell(player, request, effects);
                    return true;
                case ActionId.提前结束礼仪之铃:
                    if (!Entities.TryGetGroundEffect(player, ActionId.礼仪之铃, out var bell) ||
                        !TryGetStatus(player, StatusId.礼仪之铃, out var bellStatus))
                    {
                        player.RejectActionResult(request, 572);
                        return true;
                    }

                    // 提前结束先确认 28509，随后由铃本身发动 25864。
                    effects.Add(new ActionEffect { Type = 0x3D });
                    ResolvePlayerAction(player, request, player, effects);
                    try
                    {
                        FinishBell(bell, bellStatus.Param);
                        RemoveStatus(player, StatusId.礼仪之铃);
                    }
                    finally
                    {
                        Entities.RemoveGroundEffect(player, ActionId.礼仪之铃);
                    }
                    return true;
                case ActionId.神爱抚:
                    if (!RequireStatus(player, request, StatusId.神爱抚预备))
                        return true;
                    hits = CreateHits(GetPartyInRange(player, request));
                    foreach (var hit in hits)
                    {
                        AddTargetStatus(player, hit.Target, hit.Effects, StatusId.神爱抚, 10, breaksOnDamage: true);
                        ObserveStatus(hit.Target, StatusId.神爱抚, player,
                            onBreak: member => Add神爱环Regen(player, member), onExpire: member => Add神爱环Regen(player, member));
                    }
                    RemoveStatus(player, StatusId.神爱抚预备);
                    break;
                case ActionId.以太变移:
                    break;
            }

            ChangeMp(player, -mpCost);
            ResolvePlayerAction(player, request, target, effects, hits);
            if (free)
                RemoveStatus(player, StatusId.无中生有);
            return true;
        }

        private bool SpendBlueLily(Character player, ActionRequest request)
        {
            var gauge = GetGauge();
            if (!TrySpendGauge(player, request, gauge.BlueLily, 1))
                return false;
            GainGauge(gauge.BloodLily, 1, 3);
            return true;
        }

        private static void AddGroupHealing(Character target, List<ActionEffect> effects, uint amount)
        {
            AddHealing(effects, amount);
            if (HasStatus(target, StatusId.告解))
                AddHealing(effects, 5000);
        }

        private static void ResolveGroundPlacement(Character player, ActionRequest request, List<ActionEffect> effects)
        {
            // 地面技能的回包头没有主目标，但特效及自体状态仍占一个以施法者为目标的效果块。
            ResolvePlayerAction(player, request, null, effects, new[] { (player, effects) });
        }

        private static void Refresh节制(Character player)
        {
            var origin = player.Pos;
            foreach (var member in GetPartyCandidates(player))
                if (Vector2.DistanceSquared(origin, member.Pos) <= 50 * 50)
                    ApplyStatus(member, StatusId.节制减伤, 5, source: player);
        }

        private static void PlaceBell(Character player, ActionRequest request, List<ActionEffect> effects)
        {
            var entities = Entities;
            SimEntityManager.GroundEffect bell = null;
            var stacks = (int)BellInitialStacks;
            var nextTrigger = 0d;
            AddSourceStatus(player, effects, StatusId.礼仪之铃, BellDuration, param: BellInitialStacks);
            ObserveStatus(player, StatusId.礼仪之铃, onDamage: (_, __) => TriggerBell());
            AddGaugeEffect(effects, 157, 0);
            ResolveGroundPlacement(player, request, effects);
            bell = entities.PlaceGroundEffect(player, request, BellDuration, ActionArea.Circle(20),
                onExpire: effect => FinishBell(effect, stacks));

            // 国服回放里铃是 SubKind 为 Pet 的网络角色。OwnerId 为放置者，出生坐标是地面落点。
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
            }, pet =>
            {
                if (!entities.TryGetGroundEffect(player, ActionId.礼仪之铃, out var current) || !ReferenceEquals(current, bell))
                {
                    entities.Delete(pet);
                    return;
                }

                bell.Visual = pet.Entity;
                // 提前结束的 Action.SecondaryCostType 分支读取本机 PetInfo。白魔视角的回放在放铃后同步 Pet 33。
                entities.RegisterPlayerPet(player, pet, BellPetId);
            });

            void TriggerBell()
            {
                var now = entities.Scheduler.ElapsedSeconds;
                if (now < nextTrigger ||
                    !entities.TryGetGroundEffect(player, ActionId.礼仪之铃, out var current) || !ReferenceEquals(current, bell) ||
                    !(bell.Visual is Character pet) || !pet.IsAlive)
                    return;

                nextTrigger = now + BellTriggerInterval;
                stacks = entities.Attach(player).AdjustStatusStacks(StatusId.礼仪之铃, -1);
                try
                {
                    HealWithBell(bell, pet, ActionId.礼仪之铃受击治疗, 10000);
                }
                finally
                {
                    if (stacks == 0)
                    {
                        RetireBell(bell, pet);
                        entities.RemoveGroundEffect(player, ActionId.礼仪之铃);
                    }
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
