using Simulant.Core;
using Simulant.Core.Entity;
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
    [DevState(Job.AST, DevState.Unchecked)]
    internal sealed class AstrologianActions : JobActionsBase<AstrologianActions, AstrologianGauge, AstrologianActions.ActionId, AstrologianActions.StatusId>
    {
        internal enum ActionId : uint
        {
            吉星 = 3594,
            吉星相位 = 3595,
            凶星 = 3596,
            灾星 = 3598,
            烧灼 = 3599,
            阳星 = 3600,
            阳星相位 = 3601,
            生辰 = 3603,
            光速 = 3606,
            炽灼 = 3608,
            福星 = 3610,
            星位合图 = 3612,
            命运之轮 = 3613,
            先天禀赋 = 3614,
            重力 = 3615,
            地星 = 7439,
            星体破裂 = 7440,
            星体爆炸 = 7441,
            祸星 = 7442,
            王冠之领主 = 7444,
            王冠之贵妇 = 7445,
            星体爆轰 = 8324,
            占卜 = 16552,
            天星冲日 = 16553,
            焚灼 = 16554,
            煞星 = 16555,
            天星交错 = 16556,
            天宫图 = 16557,
            天宫图_治疗 = 16558,
            中间学派 = 16559,
            落陷凶星 = 25871,
            中重力 = 25872,
            擢升 = 25873,
            大宇宙 = 25874,
            小宇宙 = 25875,
            星极抽卡 = 37017,
            灵极抽卡 = 37018,
            太阳神之衡 = 37023,
            放浪神之箭 = 37024,
            建筑神之塔 = 37025,
            战争神之枪 = 37026,
            世界树之干 = 37027,
            河流神之瓶 = 37028,
            神谕 = 37029,
            阳星合相 = 37030,
            太阳星座 = 37031
        }

        internal enum StatusId : ushort
        {
            吉星相位 = 835,
            阳星相位 = 836,
            烧灼 = 838,
            光速 = 841,
            炽灼 = 843,
            星位合图 = 845,
            星位合图_目标 = 846,
            命运之轮 = 848,
            命运之轮_减伤 = 849,
            命运之轮_回复 = 956,
            地星主宰 = 1224,
            巨星主宰 = 1248,
            占卜 = 1878,
            天星冲日 = 1879,
            焚灼 = 1881,
            天星交错 = 1889,
            天宫图 = 1890,
            阳星天宫图 = 1891,
            中间学派 = 1892,
            中间学派_护盾 = 1921,
            擢升 = 2717,
            大宇宙 = 2718,
            太阳神之衡 = 3887,
            放浪神之箭 = 3888,
            战争神之枪 = 3889,
            世界树之干 = 3890,
            河流神之瓶 = 3891,
            建筑神之塔 = 3892,
            神谕预备 = 3893,
            阳星合相 = 3894,
            太阳星座预备 = 3895,
            太阳星座 = 3896
        }

        private const byte WeaponAttackType = 3;
        private const byte StarPetId = 11;
        private readonly StationaryStatus<StatusId> _命运之轮 = new StationaryStatus<StatusId>(StatusId.命运之轮, interval: 1);
        private readonly Dictionary<EntityIdentity, ulong> _大宇宙Damage = new Dictionary<EntityIdentity, ulong>();

        protected override IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays { get; } =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.阳星相位, StatusId.阳星相位)] = true,
                [(ActionId.光速, StatusId.光速)] = 0,
                [(ActionId.命运之轮, StatusId.命运之轮_减伤)] = 0,
                [(ActionId.地星, StatusId.地星主宰)] = 0,
                [(ActionId.占卜, StatusId.占卜)] = true,
                [(ActionId.占卜, StatusId.神谕预备)] = 0,
                [(ActionId.天星冲日, StatusId.天星冲日)] = true,
                [(ActionId.天星交错, StatusId.天星交错)] = 0,
                [(ActionId.天宫图, StatusId.天宫图)] = 0,
                [(ActionId.中间学派, StatusId.太阳星座预备)] = 0,
                [(ActionId.大宇宙, StatusId.大宇宙)] = 0,
                [(ActionId.阳星合相, StatusId.阳星天宫图)] = 0,
                [(ActionId.阳星合相, StatusId.中间学派_护盾)] = 0,
                [(ActionId.阳星合相, StatusId.阳星合相)] = true,
                [(ActionId.太阳星座, StatusId.太阳星座)] = true
            };

        protected override IReadOnlyDictionary<ActionId, float> SpecialAnimationLocks { get; } =
            new Dictionary<ActionId, float>();

        private AstrologianActions()
        {
        }

        internal override void OnSimStart() => DrawCards(AstrologianDraw.Astral, PluginHost.Instance.EntityProvider.GetMyself().Level);

        internal override void OnSimEnd(bool canWritePlayerState)
        {
            _命运之轮.Reset();
            _大宇宙Damage.Clear();
        }

        internal override void OnUpdate(Character player)
        {
            _命运之轮.Update(player);
            if (Entities.TryGetGroundEffect(player, ActionId.命运之轮, out _) && !HasStatus(player, StatusId.命运之轮))
                Entities.RemoveGroundEffect(player, ActionId.命运之轮);
        }

        protected override bool? BuildAction(ActionEffects main, ActionEffectPackets packets)
        {
            var action = (ActionId)main.ActionId;
            if (!Enum.IsDefined(typeof(ActionId), action))
                return null;

            var player = main.Caster;
            var request = main.Request;
            var target = player;
            (Character Target, List<ActionEffect> Effects)[] hits;
            var mpCost = 0;
            if (GetAction(request).ActionCategory.RowId == 2 && !TryGetMpCost(player, request, out mpCost))
                return false;

            var enhancedHealing = player.Level >= 85;
            switch (action)
            {
                case ActionId.凶星:
                case ActionId.灾星:
                case ActionId.祸星:
                case ActionId.煞星:
                case ActionId.落陷凶星:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    main.AddCombo(target);
                    break;
                case ActionId.烧灼:
                case ActionId.炽灼:
                case ActionId.焚灼:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddHoTDoT(target, action == ActionId.焚灼 ? StatusId.焚灼 :
                        action == ActionId.炽灼 ? StatusId.炽灼 : StatusId.烧灼, 30, 10000);
                    main.AddCombo(target);
                    break;
                case ActionId.重力:
                case ActionId.中重力:
                case ActionId.神谕:
                    if (!TryGetEnemy(player, request, out target) ||
                        action == ActionId.神谕 && !RequireStatus(player, request, StatusId.神谕预备))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType,
                        decayPercent: action == ActionId.神谕 ? (byte)50 : (byte)0, selectedTarget: target);
                    main.AddHits(hits);
                    if (action == ActionId.神谕)
                        RemoveStatus(player, StatusId.神谕预备);
                    else if (hits.Length != 0)
                        main.AddCombo(hits[0].Target);
                    break;
                case ActionId.吉星:
                case ActionId.吉星相位:
                case ActionId.福星:
                case ActionId.先天禀赋:
                case ActionId.天星交错:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return false;
                    var healing = action == ActionId.吉星 ? (enhancedHealing ? 12500u : 11250u) :
                        action == ActionId.福星 ? (enhancedHealing ? 20000u : 17500u) :
                        action == ActionId.先天禀赋 ? DignityHealing(target) : action == ActionId.天星交错 ? 5000u :
                        enhancedHealing ? 6250u : 5000u;
                    var spell = action == ActionId.吉星 || action == ActionId.福星 || action == ActionId.吉星相位;
                    var sect = spell && HasStatus(player, StatusId.中间学派);
                    if (sect)
                        healing = healing * 12 / 10;
                    main.AddHeal(target, healing);
                    if (action == ActionId.吉星相位)
                    {
                        main.AddHoTDoT(target, StatusId.吉星相位, 15, enhancedHealing ? (ushort)6250 : (ushort)5000, isHealing: true);
                        if (sect)
                            main.AddStatus(target, StatusId.中间学派_护盾, 30,
                                effectParam: (ushort)(healing * 25 / 10), breaksOnDamage: true);
                    }
                    else if (action == ActionId.天星交错)
                        main.AddStatus(target, StatusId.天星交错, 30, effectParam: 10000, breaksOnDamage: true);
                    if (spell)
                    {
                        main.AddCombo(target);
                        var synastry = GetPartyCandidates(player).FirstOrDefault(member =>
                            TryGetStatus(member, StatusId.星位合图_目标, out _, player));
                        if (synastry != null)
                            RestoreHp(synastry, healing * 4 / 10);
                    }
                    break;
                case ActionId.阳星:
                case ActionId.阳星相位:
                case ActionId.阳星合相:
                case ActionId.天星冲日:
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    var isAspected = action == ActionId.阳星相位 || action == ActionId.阳星合相;
                    var helios = action != ActionId.天星冲日;
                    var neutral = helios && HasStatus(player, StatusId.中间学派);
                    var groupHeal = action == ActionId.阳星 ? (enhancedHealing ? 10000u : 7500u) :
                        action == ActionId.天星冲日 || !enhancedHealing ? 5000u : 6250u;
                    if (neutral)
                        groupHeal = groupHeal * 12 / 10;
                    foreach (var hit in hits)
                    {
                        main.AddHeal(hit.Target, groupHeal);
                        if (isAspected)
                        {
                            main.AddHoTDoT(hit.Target, action == ActionId.阳星合相 ? StatusId.阳星合相 : StatusId.阳星相位, 15,
                                action == ActionId.阳星合相 ? (ushort)4375 : enhancedHealing ? (ushort)3750 : (ushort)2500, isHealing: true);
                        }
                        else if (!helios)
                            main.AddHoTDoT(hit.Target, StatusId.天星冲日, 15, 2500, isHealing: true);
                        if (helios)
                        {
                            if (TryGetStatus(hit.Target, StatusId.天宫图, out _, player))
                            {
                                RemoveStatus(hit.Target, StatusId.天宫图, player);
                                AddHoroscope(main, hit.Target, enhanced: true);
                            }
                            if (neutral && isAspected)
                                main.AddStatus(hit.Target, StatusId.中间学派_护盾, 30,
                                    effectParam: (ushort)(groupHeal * 125 / 100), breaksOnDamage: true);
                            main.AddCombo(hit.Target);
                        }
                    }
                    break;
                case ActionId.生辰:
                    if (!TryGetPartyTarget(player, request, out target, dead: true))
                        return false;
                    OfferRaise(player, target, main.EffectsFor(target), action);
                    break;
                case ActionId.光速:
                    // 客户端将状态参数按有符号 16 位读取，每单位修正 100 毫秒。
                    main.AddStatus(player, StatusId.光速, 15, param: unchecked((ushort)-25));
                    break;
                case ActionId.星位合图:
                    if (!TryGetPartyTarget(player, request, out target))
                        return false;
                    main.AddStatus(target, StatusId.星位合图_目标, 20, effectParam: 40);
                    main.AddStatus(target, StatusId.星位合图, 20, atSource: true);
                    break;
                case ActionId.星极抽卡:
                case ActionId.灵极抽卡:
                    var draw = action == ActionId.星极抽卡 ? AstrologianDraw.Astral : AstrologianDraw.Umbral;
                    DrawCards(draw, player.Level);
                    main.AddMpRecovery(player, (ushort)(player.MaxMp / 5));
                    main.AddGauge(player, 320, (byte)draw);
                    break;
                case ActionId.太阳神之衡:
                case ActionId.战争神之枪:
                    var balance = action == ActionId.太阳神之衡;
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true) ||
                        !PlayCard(player, request, 0, balance ? AstrologianCard.Balance : AstrologianCard.Spear))
                        return false;
                    var melee = SimJobActions.For(target.Job)?.Melee == true;
                    main.AddStatus(target, balance ? StatusId.太阳神之衡 : StatusId.战争神之枪, 15,
                        effectParam: melee == balance ? (ushort)6 : (ushort)3);
                    break;
                case ActionId.放浪神之箭:
                case ActionId.世界树之干:
                    var arrow = action == ActionId.放浪神之箭;
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true) ||
                        !PlayCard(player, request, 1, arrow ? AstrologianCard.Arrow : AstrologianCard.Bole))
                        return false;
                    main.AddStatus(target, arrow ? StatusId.放浪神之箭 : StatusId.世界树之干, 15,
                        effectParam: arrow ? (ushort)10 : (ushort)0xF6);
                    break;
                case ActionId.建筑神之塔:
                case ActionId.河流神之瓶:
                    var spire = action == ActionId.建筑神之塔;
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true) ||
                        !PlayCard(player, request, 2, spire ? AstrologianCard.Spire : AstrologianCard.Ewer))
                        return false;
                    if (spire)
                        main.AddStatus(target, StatusId.建筑神之塔, 30, effectParam: 10000, breaksOnDamage: true);
                    else
                        main.AddHoTDoT(target, StatusId.河流神之瓶, 15, 5000, isHealing: true);
                    break;
                case ActionId.王冠之领主:
                    if (!PlayCard(player, request, 3, AstrologianCard.Lord))
                        return false;
                    main.AddHits(AddAreaDamage(player, request, WeaponAttackType));
                    break;
                case ActionId.王冠之贵妇:
                    if (!PlayCard(player, request, 3, AstrologianCard.Lady))
                        return false;
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                        main.AddHeal(hit.Target, 10000);
                    break;
                case ActionId.占卜:
                case ActionId.太阳星座:
                    var divination = action == ActionId.占卜;
                    if (!divination && !RequireStatus(player, request, StatusId.太阳星座预备))
                        return false;
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                    {
                        main.AddStatus(hit.Target, divination ? StatusId.占卜 : StatusId.太阳星座,
                            divination ? 20 : 15, effectParam: divination ? (ushort)6 : (ushort)0xF6);
                        if (divination && player.Level >= 92 && hit.Target.Identity == player.Identity)
                            main.AddStatus(hit.Target, StatusId.神谕预备, 30, atSource: true);
                    }
                    if (!divination)
                        RemoveStatus(player, StatusId.太阳星座预备);
                    break;
                case ActionId.中间学派:
                    main.AddStatus(player, StatusId.中间学派, 20, effectParam: 20, atSource: true);
                    if (player.Level >= 100)
                        main.AddStatus(player, StatusId.太阳星座预备, 30, atSource: true);
                    break;
                case ActionId.命运之轮:
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                        main.AddStatus(hit.Target, StatusId.命运之轮_减伤, 10, effectParam: 0xF6);
                    _命运之轮.ApplyAfterAction(main, hits[0].Target, 18, param: 0x0F3A, onApply: () =>
                        Refresh命运之轮(player, Entities.PlaceGroundAreaEffect(player, request, 18, 379, 8, onTick: null)));
                    break;
                case ActionId.地星:
                    Place地星(player, request);
                    main.AddStatus(player, StatusId.地星主宰, 10, atSource: true);
                    main.AddGauge(player, 157, 0);
                    break;
                case ActionId.星体爆轰:
                    if (!Entities.TryGetGroundEffect(player, ActionId.地星, out var star))
                    {
                        player.RejectActionResult(request, 572);
                        return false;
                    }
                    main.EffectsFor(player).Add(new ActionEffect { Type = 0x3D });
                    var empowered = HasStatus(player, StatusId.巨星主宰);
                    // 手动引爆后另行结算地星伤害和治疗，巨星的结算稍晚。
                    main.AfterResolution = resolvedAt =>
                        Detonate地星(player, star, empowered, resolvedAt + (empowered ? 0.092 : 0.087));
                    return true;
                case ActionId.天宫图:
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                        AddHoroscope(main, hit.Target, enhanced: false);
                    break;
                case ActionId.天宫图_治疗:
                    hits = CreateHits(GetPartyInRange(player, request).Where(member =>
                        TryGetStatus(member, StatusId.天宫图, out _, player) || TryGetStatus(member, StatusId.阳星天宫图, out _, player)));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                    {
                        var enhanced = TryGetStatus(hit.Target, StatusId.阳星天宫图, out _, player);
                        RemoveStatus(hit.Target, enhanced ? StatusId.阳星天宫图 : StatusId.天宫图, player);
                        main.AddHeal(hit.Target, enhanced ? 10000u : 5000u);
                    }
                    break;
                case ActionId.擢升:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return false;
                    main.AddStatus(target, StatusId.擢升, 8, effectParam: 0xF6);
                    break;
                case ActionId.大宇宙:
                    var cosmosOrigin = player.Pos;
                    var cosmosParty = CreateHits(GetPartyInRange(player, request, cosmosOrigin));
                    main.AddHits(CreateMixedAreaDamageHits(GetAreaEnemies(player, request, cosmosOrigin), cosmosOrigin, cosmosParty,
                        request.ActionId, WeaponAttackType, decayPercent: 40));
                    foreach (var hit in cosmosParty)
                    {
                        main.AddStatus(hit.Target, StatusId.大宇宙, 15, effectParam: 0x8000);
                        _大宇宙Damage[hit.Target.Identity] = 0;
                    }
                    break;
                case ActionId.小宇宙:
                    hits = CreateHits(GetPartyInRange(player, request)
                        .Where(member => TryGetStatus(member, StatusId.大宇宙, out _, player)));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                    {
                        RemoveStatus(hit.Target, StatusId.大宇宙, player);
                        main.AddHeal(hit.Target, Get小宇宙Healing(hit.Target));
                    }
                    break;
                default:
                    return null;
            }

            ChangeMp(player, -mpCost);
            main.AnimationTarget = target;
            return true;
        }

        protected override void OnStatusApplied(Character player, Character holder, StatusId status)
        {
            if (status != StatusId.命运之轮)
                return;

            _命运之轮.OnApplied(player);
        }

        protected override void OnStatusTick(Character player, Character holder, StatusId status)
        {
            if (status == StatusId.命运之轮 && _命运之轮.Tick(player) &&
                Entities.TryGetGroundEffect(player, ActionId.命运之轮, out var field))
                Refresh命运之轮(player, field);
        }

        protected override void OnStatusExpired(Character player, Character holder, StatusId status, uint value)
        {
            switch (status)
            {
                case StatusId.命运之轮:
                    _命运之轮.Reset();
                    break;
                case StatusId.天宫图:
                    ApplyPeriodicEffect(player, holder, status, 5000, isHealing: true);
                    break;
                case StatusId.阳星天宫图:
                    ApplyPeriodicEffect(player, holder, status, 10000, isHealing: true);
                    break;
                case StatusId.擢升:
                    ApplyPeriodicEffect(player, holder, status, 12500, isHealing: true);
                    break;
                case StatusId.大宇宙:
                    ApplyPeriodicEffect(player, holder, status, Get小宇宙Healing(holder), isHealing: true);
                    break;
            }
        }

        protected override void OnHolderDamaged(Character player, Character holder, StatusId status, uint value, uint lostHp)
        {
            if (status == StatusId.大宇宙)
                _大宇宙Damage[holder.Identity] += lostHp;
        }

        protected override void OnSourceAction(Character player, Character holder, StatusId status, PlayerActionResult result)
        {
            if (status == StatusId.命运之轮)
                _命运之轮.OnSourceAction(player, result);
        }

        private void DrawCards(AstrologianDraw draw, byte level)
        {
            var astral = draw == AstrologianDraw.Astral;
            var gauge = GetGauge();
            var first = astral ? AstrologianCard.Balance : AstrologianCard.Spear;
            var second = astral ? AstrologianCard.Arrow : AstrologianCard.Bole;
            var third = astral ? AstrologianCard.Spire : AstrologianCard.Ewer;
            var arcana = level < 70 ? AstrologianCard.None : astral ? AstrologianCard.Lord : AstrologianCard.Lady;
            gauge.Cards.Set((short)((int)first | (int)second << 4 | (int)third << 8 | (int)arcana << 12));
            gauge.CurrentDraw.Set(astral ? AstrologianDraw.Umbral : AstrologianDraw.Astral);
        }

        private bool PlayCard(Character player, ActionRequest request, int slot, AstrologianCard card)
        {
            var cards = GetGauge().Cards;
            var value = cards.Get();
            var shift = slot * 4;
            if ((value >> shift & 0xF) != (int)card)
            {
                player.RejectActionResult(request, 572);
                return false;
            }

            cards.Set((short)(value & ~(0xF << shift)));
            return true;
        }

        private static uint DignityHealing(Character target)
        {
            var hp = (double)target.Hp / target.MaxHp;
            return (uint)(10000 + 12500 * Math.Min(1, (1 - hp) / 0.7));
        }

        private static void AddHoroscope(ActionEffects packet, Character target, bool enhanced)
            => packet.AddStatus(target, enhanced ? StatusId.阳星天宫图 : StatusId.天宫图, enhanced ? 30 : 10);

        private static void Refresh命运之轮(Character player, SimEntityManager.GroundEffect wheel)
        {
            foreach (var member in GetPartyCandidates(player).Where(wheel.Contains))
            {
                if (TryGetStatus(member, StatusId.命运之轮_回复, out var regen, player) && regen.RemainingTime > 13)
                    continue;
                ApplyHoTDoT(player, member, StatusId.命运之轮_回复, 15, 2500, isHealing: true);
            }
        }

        private static void Place地星(Character player, ActionRequest request)
        {
            var entities = Entities;
            var field = entities.PlaceGroundEffect(player, request, 20, ActionArea.Circle(20),
                // 地星到期后延迟 139 毫秒结算伤害和治疗。
                onExpire: star => Detonate地星(player, star, true, star.ExpiresAt + 0.139));
            // 在地面落点生成地星宠物，用于显示地星。
            SpawnActionPet(player, 7245, 6565, StarPetId, AttachStar, displayFlags: 0x40008, position: field.Position);
            entities.Scheduler.ScheduleAfter(10, () =>
            {
                if (entities.TryGetGroundEffect(player, ActionId.地星, out var current) && ReferenceEquals(field, current))
                {
                    RemoveStatus(player, StatusId.地星主宰);
                    ApplyStatus(player, StatusId.巨星主宰, 10);
                }
            }, "强化地星");

            void AttachStar(SimActor pet)
            {
                if (!entities.TryGetGroundEffect(player, ActionId.地星, out var current) || !ReferenceEquals(field, current))
                {
                    entities.Delete(pet);
                    return;
                }

                field.Visual = pet.Entity;
                // 星体爆轰的 Action.SecondaryCostType = 40 检查本机 PetInfo。
                entities.RegisterPlayerPet(player, pet, StarPetId);
            }
        }

        private static void Detonate地星(Character player, SimEntityManager.GroundEffect star, bool empowered, double resolvedAt)
        {
            var entities = Entities;
            var visual = star.Visual as Character;
            // 地面效果先结束，保留地星本体直到它发出自己的结算包。
            star.Visual = null;
            RemoveStatus(player, StatusId.地星主宰);
            RemoveStatus(player, StatusId.巨星主宰);
            entities.RemoveGroundEffect(player, ActionId.地星);
            if (visual == null)
                return;

            entities.Scheduler.Schedule(resolvedAt, ResolveExplosion, "结算地星爆炸");

            void ResolveExplosion()
            {
                if (!visual.IsAlive)
                    return;
                var action = empowered ? ActionId.星体爆炸 : ActionId.星体破裂;
                var origin = new Vector2(star.Position.X, star.Position.Y);
                var party = CreateHits(GetPartyInRange(player, star.Area, origin, star.Heading));
                foreach (var hit in party)
                    AddHealing(hit.Effects, empowered ? 18000u : 13500u);

                var hits = CreateMixedAreaDamageHits(GetAreaEnemies(star.Area, origin, star.Heading), origin, party,
                    (uint)action, WeaponAttackType);
                entities.ResolvePetAction(entities.Attach(visual), action, visual, hits);
                entities.Scheduler.ScheduleAfter(0.6, () => entities.Delete(visual), "回收地星");
            }
        }

        private uint Get小宇宙Healing(Character member)
        {
            _大宇宙Damage.TryGetValue(member.Identity, out var damage);
            _大宇宙Damage.Remove(member.Identity);
            return (uint)Math.Min(member.MaxHp, 5000 + damage / 2);
        }
    }
}
