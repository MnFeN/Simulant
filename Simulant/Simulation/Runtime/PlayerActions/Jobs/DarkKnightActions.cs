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
    [DevState(Job.DRK, DevState.Unchecked)]
    internal sealed class DarkKnightActions : JobActionsBase<DarkKnightActions, DarkKnightGauge, DarkKnightActions.ActionId, DarkKnightActions.StatusId>
    {
        internal enum ActionId : uint
        {
            重斩 = 3617,
            释放 = 3621,
            吸收斩 = 3623,
            伤残 = 3624,
            深恶痛绝 = 3629,
            噬魂斩 = 3632,
            弃明投暗 = 3634,
            暗影墙 = 3636,
            行尸走肉 = 3638,
            腐秽大地 = 3639,
            吸血深渊 = 3641,
            精雕怒斩 = 3643,
            血乱 = 7390,
            寂灭 = 7391,
            血溅 = 7392,
            至黑之夜 = 7393,
            刚魂 = 16468,
            暗影波动 = 16469,
            暗影锋 = 16470,
            暗黑布道 = 16471,
            掠影示现 = 16472,
            吸血深渊_掠影 = 17904,
            暗影波动_掠影 = 17907,
            暗影锋_掠影 = 17908,
            血溅_掠影 = 17909,
            精雕怒斩_掠影 = 17915,
            献奉 = 25754,
            腐秽黑暗 = 25755,
            腐秽黑暗结算 = 25756,
            暗影使者 = 25757,
            暗影使者_掠影 = 25881,
            解除深恶痛绝 = 32067,
            暗影步 = 36926,
            暗影卫 = 36927,
            血红乱 = 36928,
            报应 = 36929,
            戮山 = 36930,
            刺穿 = 36931,
            掠影的蔑视 = 36932,
            掠影的蔑视_掠影 = 36933,
            暗影步_掠影 = 38512
        }

        internal enum StatusId : ushort
        {
            嗜血 = 742,
            [KeepOnSimStart]
            深恶痛绝 = 743,
            弃明投暗 = 746,
            暗影墙 = 747,
            腐秽大地 = 749,
            暗技 = 752,
            行尸走肉 = 810,
            至黑之夜 = 1178,
            暗黑布道 = 1894,
            献奉 = 2682,
            暗影卫 = 3835,
            血乱 = 3836,
            掠影的蔑视预备 = 3837,
            影卫 = 3902
        }

        private const byte WeaponAttackType = 1;
        private Character _lastEnemy;

        protected override IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays { get; } =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.行尸走肉, StatusId.行尸走肉)] = 0,
                [(ActionId.血乱, StatusId.血乱)] = 0,
                [(ActionId.血乱, StatusId.嗜血)] = 0,
                [(ActionId.暗黑布道, StatusId.暗黑布道)] = true,
                [(ActionId.掠影示现, StatusId.掠影的蔑视预备)] = 0
            };

        protected override IReadOnlyDictionary<ActionId, float> SpecialAnimationLocks { get; } =
            new Dictionary<ActionId, float>();

        private DarkKnightActions()
        {
        }

        internal override void OnSimStart()
        {
            GetGauge().Blood.Set(0);
            ClearTimers();
        }

        internal override void OnSimEnd(bool canWritePlayerState)
        {
            _lastEnemy = null;
            if (canWritePlayerState)
                ClearTimers();
        }

        protected override bool? BuildAction(ActionEffects main, ActionEffectPackets packets)
        {
            var player = main.Caster;
            var request = main.Request;
            var target = player;
            (Character Target, List<ActionEffect> Effects)[] hits;
            var action = (ActionId)main.ActionId;
            ushort 血乱Mp = 0;
            switch (action)
            {
                case ActionId.重斩:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    main.AddCombo(target);
                    break;
                case ActionId.吸收斩:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    if (HasCombo(ActionId.重斩))
                    {
                        main.AddMpRecovery(target, 600);
                        main.AddCombo(target, succeeded: true);
                    }
                    break;
                case ActionId.噬魂斩:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    if (HasCombo(ActionId.吸收斩))
                    {
                        AddBlood(main, target, 20);
                        main.AddHeal(target, 7500, atSource: true);
                        main.AddCombo(target, succeeded: true);
                    }
                    break;
                case ActionId.释放:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    main.AddHits(hits);
                    if (hits.Length != 0)
                        main.AddCombo(hits[0].Target);
                    break;
                case ActionId.刚魂:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    main.AddHits(hits);
                    if (hits.Length != 0 && HasCombo(ActionId.释放))
                    {
                        main.AddMpRecovery(hits[0].Target, 600);
                        AddBlood(main, hits[0].Target, 20);
                        main.AddCombo(hits[0].Target, succeeded: true);
                    }
                    break;
                case ActionId.血乱:
                    GetGauge().DeliriumStep.Set(0);
                    main.AddStatus(player, StatusId.血乱, 15, param: 3, atSource: true);
                    main.AddStatus(player, StatusId.嗜血, 15, param: 3, atSource: true);
                    break;
                case ActionId.血溅:
                case ActionId.寂灭:
                    if (action == ActionId.血溅 && !TryGetEnemy(player, request, out target))
                        return false;
                    if (player.Level < 96 && HasStatus(player, StatusId.血乱))
                    {
                        ConsumeStatusStack(player, StatusId.血乱);
                        血乱Mp = action == ActionId.血溅 ? (ushort)200 : (ushort)500;
                    }
                    else if (!TrySpendGauge(player, request, GetGauge().Blood, 50))
                        return false;
                    if (action == ActionId.血溅)
                        main.AddDamage(target, WeaponAttackType);
                    else
                        main.AddHits(AddAreaDamage(player, request, WeaponAttackType));
                    break;
                case ActionId.血红乱:
                case ActionId.报应:
                case ActionId.戮山:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.血乱))
                        return false;
                    var step = (ushort)(action - ActionId.血红乱);
                    var 血乱Step = GetGauge().DeliriumStep;
                    if (血乱Step.Get() != step)
                    {
                        player.RejectActionResult(request, 572);
                        return false;
                    }
                    main.AddDamage(target, WeaponAttackType);
                    血乱Mp = 200;
                    ConsumeStatusStack(player, StatusId.血乱);
                    血乱Step.Set(action == ActionId.戮山 ? (ushort)0 : (ushort)(step + 1));
                    break;
                case ActionId.刺穿:
                    if (!RequireStatus(player, request, StatusId.血乱))
                        return false;
                    main.AddHits(AddAreaDamage(player, request, WeaponAttackType));
                    血乱Mp = 500;
                    ConsumeStatusStack(player, StatusId.血乱);
                    if (!HasStatus(player, StatusId.血乱))
                        GetGauge().DeliriumStep.Set(0);
                    break;
                case ActionId.暗影锋:
                case ActionId.暗影波动:
                    if (!TryGetEnemy(player, request, out target) || !SpendMpOr暗技(player, request))
                        return false;
                    if (action == ActionId.暗影波动)
                        main.AddHits(AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target));
                    else
                        main.AddDamage(target, WeaponAttackType);
                    var timer = GetGauge().DarksideTimer;
                    timer.Set((ushort)Math.Min(60000, timer.Get() + 30000));
                    break;
                case ActionId.暗影使者:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    if (GetGauge().DarksideTimer.Get() == 0)
                    {
                        player.RejectActionResult(request, 572);
                        return false;
                    }
                    main.AddHits(AddAreaDamage(player, request, WeaponAttackType, decayPercent: 25, selectedTarget: target));
                    break;
                case ActionId.腐秽大地:
                    // 状态生效时在施放落点放置地面效果。
                    var saltedEarthPosition = request.GroundPosition ?? player.Pos3D;
                    main.AddStatus(player, StatusId.腐秽大地, 15, atSource: true, onApply: () =>
                        Entities.PlaceGroundAreaEffect(player, request, 15, 380, 5, onTick: area =>
                        {
                            foreach (var enemy in GetAreaEnemies(area.Area, new Vector2(area.Position.X, area.Position.Y), area.Heading))
                                ApplyPeriodicEffect(player, enemy, StatusId.腐秽大地, 10000, isHealing: false);
                        }, position: saltedEarthPosition));
                    break;
                case ActionId.腐秽黑暗:
                    if (!RequireStatus(player, request, StatusId.腐秽大地) ||
                        !Entities.TryGetGroundEffect(player, ActionId.腐秽大地, out var earth))
                        return false;
                    // 主包只确认技能，伤害随后以结算技能在地面效果处另行发送。
                    var darknessHits = AddAreaDamage(player, request, WeaponAttackType, ActionId.腐秽黑暗结算,
                        new Vector2(earth.Position.X, earth.Position.Y), earth.Area, decayPercent: 25);
                    main.EffectsFor(player);
                    main.AnimationTarget = player;
                    main.AfterResolution = _ => Entities.ResolveActionResults(player, null, null, ActionId.腐秽黑暗结算,
                        darknessHits, positionOverride: earth.Position);
                    return true;
                case ActionId.掠影示现:
                    GetGauge().ShadowTimer.Set(22000);
                    Summon掠影(player);
                    if (player.Level >= 100)
                        main.AddStatus(player, StatusId.掠影的蔑视预备, 30, atSource: true);
                    break;
                case ActionId.掠影的蔑视:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.掠影的蔑视预备))
                        return false;
                    main.AddHits(AddAreaDamage(player, request, WeaponAttackType, decayPercent: 25, selectedTarget: target));
                    RemoveStatus(player, StatusId.掠影的蔑视预备);
                    break;
                case ActionId.吸血深渊:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    hits = AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target);
                    main.AddHits(hits);
                    foreach (var hit in hits)
                        main.AddHeal(hit.Target, 12500, atSource: true);
                    main.AddMpRecovery(hits[0].Target, 600);
                    break;
                case ActionId.精雕怒斩:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    main.AddHeal(target, 12500, atSource: true);
                    main.AddMpRecovery(target, 600);
                    break;
                case ActionId.伤残:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.AddDamage(target, WeaponAttackType);
                    if (player.Level >= 84)
                        ReduceCooldown(ActionId.暗影步, 5);
                    break;
                case ActionId.暗影步:
                    if (!TryGetEnemy(player, request, out target))
                        return false;
                    main.EffectsFor(target);
                    break;
                case ActionId.深恶痛绝:
                    main.AddStatus(player, StatusId.深恶痛绝, 0);
                    break;
                case ActionId.解除深恶痛绝:
                    main.RemoveSourceStatus(player, StatusId.深恶痛绝);
                    break;
                case ActionId.弃明投暗:
                    main.AddStatus(player, StatusId.弃明投暗, 10);
                    break;
                case ActionId.行尸走肉:
                    main.AddStatus(player, StatusId.行尸走肉, 10);
                    break;
                case ActionId.暗黑布道:
                    hits = CreateHits(GetPartyInRange(player, request));
                    main.AddHits(hits);
                    foreach (var hit in hits)
                        main.AddStatus(hit.Target, StatusId.暗黑布道, 15);
                    break;
                case ActionId.至黑之夜:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true) ||
                        !TryGetMpCost(player, request, out var shieldCost))
                        return false;
                    ChangeMp(player, -shieldCost);
                    main.AddStatus(target, StatusId.至黑之夜, 7, breaksOnDamage: true);
                    break;
                case ActionId.献奉:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return false;
                    main.AddStatus(target, StatusId.献奉, 10);
                    break;
                case ActionId.暗影墙:
                    main.AddStatus(player, StatusId.暗影墙, 15);
                    break;
                case ActionId.暗影卫:
                    main.AddStatus(player, StatusId.暗影卫, 15);
                    main.AddStatus(player, StatusId.影卫, 20, param: 50);
                    break;
                default:
                    return null;
            }

            // 首槽带伤害的魔法或战技消耗一层嗜血。
            var first = main.Hits.FirstOrDefault();
            var category = GetAction(request).ActionCategory.RowId;
            if ((category == 2 || category == 3) && first.Effects?.Any(effect => effect.Type == 3) == true &&
                HasStatus(player, StatusId.嗜血))
            {
                main.AddMpRecovery(first.Target, 600);
                GainGauge(GetGauge().Blood, 10);
                ConsumeStatusStack(player, StatusId.嗜血);
            }

            if (血乱Mp != 0 && first.Effects != null)
                main.AddMpRecovery(first.Target, 血乱Mp);

            if (IsEnemy(target))
                _lastEnemy = target;
            else if (first.Effects != null && IsEnemy(first.Target))
                _lastEnemy = first.Target;
            main.AnimationTarget = target;
            return true;
        }

        protected override void OnStatusApplied(Character player, Character holder, StatusId status)
        {
            if (status == StatusId.影卫 && TryConsumeLowHpStatus(player, holder, status))
                RestoreHp(holder, 30000);
        }

        protected override void OnHolderDamaged(Character player, Character holder, StatusId status, uint value, uint lostHp)
        {
            if (status == StatusId.影卫 && TryConsumeLowHpStatus(player, holder, status))
                RestoreHp(holder, 30000);
        }

        /// <summary>影卫到期前未触发时，到期结算治疗。</summary>
        protected override void OnStatusExpired(Character player, Character holder, StatusId status, uint value)
        {
            if (status == StatusId.影卫)
                RestoreHp(holder, 30000);
        }

        /// <summary>至黑之夜被完全吸收时获得暗技。</summary>
        protected override void OnStatusBroken(Character player, Character holder, StatusId status)
        {
            if (status != StatusId.至黑之夜)
                return;

            GetGauge().DarkArtsState.Set(1);
            ApplyStatus(player, StatusId.暗技, 0);
        }

        private void ClearTimers()
        {
            var gauge = GetGauge();
            gauge.DarkArtsState.Set(0);
            gauge.DarksideTimer.Set(0);
            gauge.ShadowTimer.Set(0);
            gauge.DeliriumStep.Set(0);
        }

        private void AddBlood(ActionEffects packet, Character target, byte amount)
        {
            GainGauge(GetGauge().Blood, amount);
            packet.AddGauge(target, 214, amount);
        }

        private bool SpendMpOr暗技(Character player, ActionRequest request)
        {
            var gauge = GetGauge();
            if (gauge.DarkArtsState.Get() != 0)
            {
                gauge.DarkArtsState.Set(0);
                RemoveStatus(player, StatusId.暗技);
                return true;
            }

            if (!TryGetMpCost(player, request, out var cost))
                return false;
            ChangeMp(player, -cost);
            return true;
        }

        private void Summon掠影(Character player)
        {
            // 英雄的掠影在生成约 6 秒后开始六段攻击。
            SpawnActionPet(player, 10489, 8229, 17, pet =>
            {
                Schedule掠影Attack(pet, player, ActionId.吸血深渊_掠影, 6);
                Schedule掠影Attack(pet, player, ActionId.暗影步_掠影, 8.2);
                if (player.Level >= 90)
                    Schedule掠影Attack(pet, player, ActionId.暗影使者_掠影, 10.4, 25);
                else
                    Schedule掠影Attack(pet, player, ActionId.暗影波动_掠影, 10.4);
                Schedule掠影Attack(pet, player, ActionId.暗影锋_掠影, 12.6);
                Schedule掠影Attack(pet, player, ActionId.血溅_掠影, 14.8);
                if (player.Level >= 100)
                    Schedule掠影Attack(pet, player, ActionId.掠影的蔑视_掠影, 17, 25);
                else
                    Schedule掠影Attack(pet, player, ActionId.精雕怒斩_掠影, 17);
            }, 22);
        }

        private void Schedule掠影Attack(SimActor pet, Character player, ActionId action, double delay, byte falloff = 0)
        {
            Entities.Scheduler.ScheduleAfter(delay, ResolveAttack, "结算英雄的掠影");

            void ResolveAttack()
            {
                var enemy = IsEnemy(_lastEnemy) ? _lastEnemy : GetAreaEnemies(ActionArea.Circle(25), player.Pos)
                    .OrderBy(candidate => Vector2.DistanceSquared(candidate.Pos, player.Pos)).FirstOrDefault();
                if (action == ActionId.暗影步_掠影)
                {
                    if (IsEnemy(enemy))
                        Entities.ResolvePetAction(pet, action, enemy, CreateHits(new[] { enemy }));
                }
                else
                    ResolvePetAttack(pet, enemy, action, WeaponAttackType, falloff);
            }
        }
    }
}
