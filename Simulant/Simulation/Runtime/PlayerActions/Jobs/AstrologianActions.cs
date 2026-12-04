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
        private readonly StationaryStatus<StatusId> _命运之轮 = new StationaryStatus<StatusId>(StatusId.命运之轮);
        private readonly Dictionary<EntityIdentity, ulong> _大宇宙Damage = new Dictionary<EntityIdentity, ulong>();

        protected override IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays { get; } =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.吉星相位, StatusId.吉星相位)] = 0.97f,
                [(ActionId.吉星相位, StatusId.中间学派_护盾)] = 0,
                [(ActionId.烧灼, StatusId.烧灼)] = 1.07f,
                [(ActionId.阳星相位, StatusId.阳星相位)] = (1.07f, true),
                [(ActionId.阳星相位, StatusId.阳星天宫图)] = (1.09f, false),
                [(ActionId.阳星相位, StatusId.中间学派_护盾)] = (0, false),
                [(ActionId.光速, StatusId.光速)] = 0.13f,
                [(ActionId.炽灼, StatusId.炽灼)] = 1.07f,
                [(ActionId.命运之轮, StatusId.命运之轮)] = 0.37f,
                [(ActionId.命运之轮, StatusId.命运之轮_减伤)] = (0, false),
                [(ActionId.地星, StatusId.地星主宰)] = 0,
                [(ActionId.占卜, StatusId.占卜)] = (0.63f, true),
                [(ActionId.天星冲日, StatusId.天星冲日)] = (1.07f, true),
                [(ActionId.天星交错, StatusId.天星交错)] = 0,
                [(ActionId.天宫图, StatusId.天宫图)] = (0.63f, true),
                [(ActionId.擢升, StatusId.擢升)] = 0.70f,
                [(ActionId.大宇宙, StatusId.大宇宙)] = (0.63f, true),
                [(ActionId.阳星合相, StatusId.阳星天宫图)] = (1.06f, true),
                [(ActionId.阳星合相, StatusId.中间学派_护盾)] = (0, false),
                [(ActionId.阳星合相, StatusId.阳星合相)] = (1.06f, true),
                [(ActionId.太阳星座, StatusId.太阳星座)] = (1.48f, true),

                // 阳星的阳星天宫图只有一个偏长样本，使用缺省值。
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

        internal override bool TryHandleAction(ActionRequest request)
        {
            var action = (ActionId)request.ActionId;
            if (!Enum.IsDefined(typeof(ActionId), action))
                return false;

            var player = PluginHost.Instance.EntityProvider.GetMyself();
            var target = player;
            var effects = new List<ActionEffect>();
            IReadOnlyList<(Character Target, List<ActionEffect> Effects)> hits = null;
            var mpCost = 0;
            if (GetAction(request).ActionCategory.RowId == 2 && !TryGetMpCost(player, request, out mpCost))
                return true;

            switch (action)
            {
                case ActionId.凶星:
                case ActionId.灾星:
                case ActionId.祸星:
                case ActionId.煞星:
                case ActionId.落陷凶星:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    AddWeaponCombo(effects, action);
                    break;
                case ActionId.烧灼:
                case ActionId.炽灼:
                case ActionId.焚灼:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddHoTDoT(player, target, effects, action == ActionId.焚灼 ? StatusId.焚灼 :
                        action == ActionId.炽灼 ? StatusId.炽灼 : StatusId.烧灼, 30, 10000);
                    AddWeaponCombo(effects, action);
                    break;
                case ActionId.重力:
                case ActionId.中重力:
                case ActionId.神谕:
                    if (!TryGetEnemy(player, request, out target) ||
                        action == ActionId.神谕 && !RequireStatus(player, request, StatusId.神谕预备))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType,
                        decayPercent: action == ActionId.神谕 ? (byte)50 : (byte)0, selectedTarget: target);
                    if (action == ActionId.神谕)
                        RemoveStatus(player, StatusId.神谕预备);
                    else if (hits.Count != 0)
                        AddWeaponCombo(hits[0].Effects, action);
                    break;
                case ActionId.吉星:
                case ActionId.吉星相位:
                case ActionId.福星:
                case ActionId.先天禀赋:
                case ActionId.天星交错:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return true;
                    var healing = action == ActionId.吉星 ? 12500u : action == ActionId.福星 ? 20000u :
                        action == ActionId.先天禀赋 ? DignityHealing(target) : action == ActionId.天星交错 ? 5000u : 6250u;
                    var spell = action == ActionId.吉星 || action == ActionId.福星 || action == ActionId.吉星相位;
                    var sect = spell && HasStatus(player, StatusId.中间学派);
                    if (sect)
                        healing = healing * 12 / 10;
                    AddHealing(target, effects, healing);
                    if (action == ActionId.吉星相位)
                    {
                        AddHoTDoT(player, target, effects, StatusId.吉星相位, 15, 6250, isHealing: true);
                        if (sect)
                            AddTargetStatus(player, target, effects, StatusId.中间学派_护盾, 30,
                                effectParam: (ushort)(healing * 25 / 10), breaksOnDamage: true);
                    }
                    else if (action == ActionId.天星交错)
                        AddTargetStatus(player, target, effects, StatusId.天星交错, 30, effectParam: 10000, breaksOnDamage: true);
                    if (spell)
                    {
                        AddWeaponCombo(effects, action);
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
                    var isAspected = action == ActionId.阳星相位 || action == ActionId.阳星合相;
                    var helios = action != ActionId.天星冲日;
                    var neutral = helios && HasStatus(player, StatusId.中间学派);
                    var groupHeal = action == ActionId.阳星 ? 10000u : action == ActionId.天星冲日 ? 5000u : 6250u;
                    if (neutral)
                        groupHeal = groupHeal * 12 / 10;
                    foreach (var hit in hits)
                    {
                        AddHealing(hit.Target, hit.Effects, groupHeal);
                        if (isAspected)
                        {
                            AddHoTDoT(player, hit.Target, hit.Effects,
                                action == ActionId.阳星合相 ? StatusId.阳星合相 : StatusId.阳星相位, 15,
                                action == ActionId.阳星合相 ? (ushort)4375 : (ushort)3750, isHealing: true);
                        }
                        else if (!helios)
                            AddHoTDoT(player, hit.Target, hit.Effects, StatusId.天星冲日, 15, 2500, isHealing: true);
                        if (helios)
                        {
                            if (TryGetStatus(hit.Target, StatusId.天宫图, out _, player))
                            {
                                RemoveStatus(hit.Target, StatusId.天宫图, player);
                                AddHoroscope(player, hit.Target, hit.Effects, enhanced: true);
                            }
                            if (neutral && isAspected)
                                AddTargetStatus(player, hit.Target, hit.Effects, StatusId.中间学派_护盾, 30,
                                    effectParam: (ushort)(groupHeal * 125 / 100), breaksOnDamage: true);
                            AddWeaponCombo(hit.Effects, action);
                        }
                    }
                    break;
                case ActionId.生辰:
                    if (!TryGetPartyTarget(player, request, out target, dead: true))
                        return true;
                    OfferRaise(player, target, effects, action);
                    break;
                case ActionId.光速:
                    // 客户端将状态参数按有符号 16 位读取，每单位修正 100 毫秒。
                    AddSelfStatus(player, effects, StatusId.光速, 15, param: unchecked((ushort)-25));
                    break;
                case ActionId.星位合图:
                    if (!TryGetPartyTarget(player, request, out target))
                        return true;
                    AddTargetStatus(player, target, effects, StatusId.星位合图_目标, 20, effectParam: 40);
                    AddSourceStatus(player, effects, StatusId.星位合图, 20);
                    break;
                case ActionId.星极抽卡:
                case ActionId.灵极抽卡:
                    var draw = action == ActionId.星极抽卡 ? AstrologianDraw.Astral : AstrologianDraw.Umbral;
                    DrawCards(draw, player.Level);
                    AddMpRecovery(player, effects, (ushort)(player.MaxMp / 5));
                    AddGaugeEffect(effects, 320, (byte)draw);
                    break;
                case ActionId.太阳神之衡:
                case ActionId.战争神之枪:
                    var balance = action == ActionId.太阳神之衡;
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true) ||
                        !PlayCard(player, request, 0, balance ? AstrologianCard.Balance : AstrologianCard.Spear))
                        return true;
                    var melee = SimJobActions.For(target.Job)?.Melee == true;
                    AddTargetStatus(player, target, effects, balance ? StatusId.太阳神之衡 : StatusId.战争神之枪, 15,
                        effectParam: melee == balance ? (ushort)6 : (ushort)3);
                    break;
                case ActionId.放浪神之箭:
                case ActionId.世界树之干:
                    var arrow = action == ActionId.放浪神之箭;
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true) ||
                        !PlayCard(player, request, 1, arrow ? AstrologianCard.Arrow : AstrologianCard.Bole))
                        return true;
                    AddTargetStatus(player, target, effects, arrow ? StatusId.放浪神之箭 : StatusId.世界树之干, 15,
                        effectParam: arrow ? (ushort)10 : (ushort)0xF6);
                    break;
                case ActionId.建筑神之塔:
                case ActionId.河流神之瓶:
                    var spire = action == ActionId.建筑神之塔;
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true) ||
                        !PlayCard(player, request, 2, spire ? AstrologianCard.Spire : AstrologianCard.Ewer))
                        return true;
                    if (spire)
                        AddTargetStatus(player, target, effects, StatusId.建筑神之塔, 30, effectParam: 10000, breaksOnDamage: true);
                    else
                        AddHoTDoT(player, target, effects, StatusId.河流神之瓶, 15, 5000, isHealing: true);
                    break;
                case ActionId.王冠之领主:
                    if (!PlayCard(player, request, 3, AstrologianCard.Lord))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    break;
                case ActionId.王冠之贵妇:
                    if (!PlayCard(player, request, 3, AstrologianCard.Lady))
                        return true;
                    hits = CreateHits(GetPartyInRange(player, request));
                    foreach (var hit in hits)
                        AddHealing(hit.Target, hit.Effects, 10000);
                    break;
                case ActionId.占卜:
                case ActionId.太阳星座:
                    var divination = action == ActionId.占卜;
                    if (!divination && !RequireStatus(player, request, StatusId.太阳星座预备))
                        return true;
                    hits = CreateHits(GetPartyInRange(player, request));
                    foreach (var hit in hits)
                    {
                        AddTargetStatus(player, hit.Target, hit.Effects, divination ? StatusId.占卜 : StatusId.太阳星座,
                            divination ? 20 : 15, effectParam: divination ? (ushort)6 : (ushort)0xF6);
                        if (divination && player.Level >= 92 && hit.Target.Identity == player.Identity)
                            AddSourceStatus(player, hit.Effects, StatusId.神谕预备, 30);
                    }
                    if (!divination)
                        RemoveStatus(player, StatusId.太阳星座预备);
                    break;
                case ActionId.中间学派:
                    AddSourceStatus(player, effects, StatusId.中间学派, 20, effectParam: 20);
                    if (player.Level >= 100)
                        AddSourceStatus(player, effects, StatusId.太阳星座预备, 30);
                    break;
                case ActionId.命运之轮:
                    var wheelHits = CreateHits(GetPartyInRange(player, request));
                    hits = wheelHits;
                    foreach (var hit in wheelHits)
                        AddTargetStatus(player, hit.Target, hit.Effects, StatusId.命运之轮_减伤, 10, effectParam: 0xF6);

                    SimEntityManager.GroundEffect wheel = null;
                    _命运之轮.ApplyAfterAction(player, wheelHits[0].Effects, 18, () => RefreshWheel(player, wheel),
                        interval: 1, param: 0x0F3A, onApply: () =>
                        {
                            wheel = Entities.PlaceGroundAreaEffect(player, request, 18, 379, 8, onTick: null);
                            RefreshWheel(player, wheel);
                        });
                    break;
                case ActionId.地星:
                    PlaceStar(player, request);
                    AddSourceStatus(player, effects, StatusId.地星主宰, 10);
                    AddGaugeEffect(effects, 157, 0);
                    break;
                case ActionId.星体爆轰:
                    if (!Entities.TryGetGroundEffect(player, ActionId.地星, out var star))
                    {
                        player.RejectActionResult(request, 572);
                        return true;
                    }
                    ExplodeStar(player, star, HasStatus(player, StatusId.巨星主宰));
                    break;
                case ActionId.天宫图:
                    hits = CreateHits(GetPartyInRange(player, request));
                    foreach (var hit in hits)
                        AddHoroscope(player, hit.Target, hit.Effects, enhanced: false);
                    break;
                case ActionId.天宫图_治疗:
                    hits = CreateHits(GetPartyInRange(player, request).Where(member =>
                        TryGetStatus(member, StatusId.天宫图, out _, player) || TryGetStatus(member, StatusId.阳星天宫图, out _, player)));
                    foreach (var hit in hits)
                    {
                        var enhanced = TryGetStatus(hit.Target, StatusId.阳星天宫图, out _, player);
                        RemoveStatus(hit.Target, enhanced ? StatusId.阳星天宫图 : StatusId.天宫图, player);
                        AddHealing(hit.Target, hit.Effects, enhanced ? 10000u : 5000u);
                    }
                    break;
                case ActionId.擢升:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return true;
                    AddTargetStatus(player, target, effects, StatusId.擢升, 8, effectParam: 0xF6);
                    ObserveStatus(target, StatusId.擢升, player, onExpire: member =>
                        ApplyPeriodicEffect(player, member, StatusId.擢升, 12500, isHealing: true));
                    break;
                case ActionId.大宇宙:
                    var cosmos = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 40).ToList();
                    foreach (var member in GetPartyInRange(player, request))
                    {
                        var status = new List<ActionEffect>();
                        AddTargetStatus(player, member, status, StatusId.大宇宙, 15, effectParam: 0x8000);
                        cosmos.Add((member, status));
                        _大宇宙Damage[member.Identity] = 0;
                        ObserveStatus(member, StatusId.大宇宙, player, onDamage: (recipient, hp) => _大宇宙Damage[recipient.Identity] += hp,
                            onExpire: recipient =>
                                ApplyPeriodicEffect(player, recipient, StatusId.大宇宙, MicrocosmosAmount(recipient), isHealing: true));
                    }
                    hits = cosmos;
                    break;
                case ActionId.小宇宙:
                    hits = CreateHits(GetPartyInRange(player, request)
                        .Where(member => TryGetStatus(member, StatusId.大宇宙, out _, player)));
                    foreach (var hit in hits)
                    {
                        RemoveStatus(hit.Target, StatusId.大宇宙, player);
                        AddHealing(hit.Target, hit.Effects, MicrocosmosAmount(hit.Target));
                    }
                    break;
                default:
                    return false;
            }

            ChangeMp(player, -mpCost);
            ResolvePlayerAction(player, request, target, effects, hits);
            return true;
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
            var hp = (double)target.HP / target.MaxHP;
            return (uint)(10000 + 12500 * Math.Min(1, (1 - hp) / 0.7));
        }

        private static void AddHoroscope(Character player, Character target, List<ActionEffect> effects, bool enhanced)
        {
            var status = enhanced ? StatusId.阳星天宫图 : StatusId.天宫图;
            AddTargetStatus(player, target, effects, status, enhanced ? 30 : 10);
            ObserveStatus(target, status, player, onExpire: member =>
                ApplyPeriodicEffect(player, member, status, enhanced ? 10000u : 5000u, isHealing: true));
        }

        private static void RefreshWheel(Character player, SimEntityManager.GroundEffect wheel)
        {
            foreach (var member in GetPartyCandidates(player).Where(wheel.Contains))
            {
                if (TryGetStatus(member, StatusId.命运之轮_回复, out var regen, player) && regen.RemainingTime > 13)
                    continue;
                ApplyHoTDoT(player, member, StatusId.命运之轮_回复, 15, 2500, isHealing: true);
            }
        }

        private static void PlaceStar(Character player, ActionRequest request)
        {
            var entities = Entities;
            var field = entities.PlaceGroundEffect(player, request, 20, ActionArea.Circle(20),
                onExpire: star => ExplodeStar(player, star, empowered: true));
            // 7.58 回放在地星落点生成 BNpcBase 7245、BNpcName 6565、Pet 11。
            SpawnActionPet(player, 7245, 6565, StarPetId, pet =>
            {
                if (!entities.TryGetGroundEffect(player, ActionId.地星, out var current) || !ReferenceEquals(field, current))
                {
                    entities.Delete(pet);
                    return;
                }

                field.Visual = pet.Entity;
                // 星体爆轰的 Action.SecondaryCostType = 40 检查本机 PetInfo。
                entities.RegisterPlayerPet(player, pet, StarPetId);
            }, displayFlags: 0x40008, position: field.Position);
            entities.Scheduler.ScheduleAfter(10, () =>
            {
                if (entities.TryGetGroundEffect(player, ActionId.地星, out var current) && ReferenceEquals(field, current))
                {
                    RemoveStatus(player, StatusId.地星主宰);
                    ApplyStatus(player, StatusId.巨星主宰, 10);
                }
            }, "强化地星");
        }

        private static void ExplodeStar(Character player, SimEntityManager.GroundEffect star, bool empowered)
        {
            var entities = Entities;
            if (star.Visual is Character visual && visual.IsAlive)
            {
                var action = empowered ? ActionId.星体爆炸 : ActionId.星体破裂;
                var origin = new Vector2(star.Position.X, star.Position.Y);
                var hits = CreateHits(GetAreaEnemies(star.Area, origin)
                    .OrderBy(target => Vector2.DistanceSquared(target.Pos, origin))
                    .Concat(GetPartyCandidates(player).Where(star.Contains)));
                foreach (var hit in hits)
                    if (IsEnemy(hit.Target))
                        AddDamage(hit.Effects, action, WeaponAttackType);
                    else
                        AddHealing(hit.Target, hit.Effects, empowered ? 18000u : 13500u);

                entities.ResolvePetAction(entities.Attach(visual), action, visual, hits);
                star.Visual = null;
                entities.Scheduler.ScheduleAfter(0.6, () => entities.Delete(visual), "回收地星");
            }

            RemoveStatus(player, StatusId.地星主宰);
            RemoveStatus(player, StatusId.巨星主宰);
            entities.RemoveGroundEffect(player, ActionId.地星);
        }

        private uint MicrocosmosAmount(Character member)
        {
            _大宇宙Damage.TryGetValue(member.Identity, out var damage);
            _大宇宙Damage.Remove(member.Identity);
            return (uint)Math.Min(member.MaxHP, 5000 + damage / 2);
        }
    }
}
