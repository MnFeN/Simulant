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
            暗影锋_掠影 = 17908,
            血溅_掠影 = 17909,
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

        internal override bool TryHandleAction(Character player, ActionRequest request)
        {
            var target = player;
            var effects = new List<ActionEffect>();
            (Character Target, List<ActionEffect> Effects)[] hits = null;
            var action = (ActionId)request.ActionId;
            ushort 血乱Mp = 0;
            switch (action)
            {
                case ActionId.重斩:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    AddWeaponCombo(effects, action);
                    break;
                case ActionId.吸收斩:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    if (HasCombo(ActionId.重斩))
                    {
                        AddMpRecovery(effects, 600);
                        AddWeaponCombo(effects, action, comboSucceeded: true);
                    }
                    break;
                case ActionId.噬魂斩:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    if (HasCombo(ActionId.吸收斩))
                    {
                        AddBlood(effects, 20);
                        AddHealing(effects, 7500, atSource: true);
                        AddWeaponCombo(effects, action, comboSucceeded: true);
                    }
                    break;
                case ActionId.释放:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    if (hits.Length != 0)
                        AddWeaponCombo(hits[0].Effects, action);
                    break;
                case ActionId.刚魂:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    if (hits.Length != 0 && HasCombo(ActionId.释放))
                    {
                        AddMpRecovery(hits[0].Effects, 600);
                        AddBlood(hits[0].Effects, 20);
                        AddWeaponCombo(hits[0].Effects, action, comboSucceeded: true);
                    }
                    break;
                case ActionId.血乱:
                    GetGauge().DeliriumStep.Set(0);
                    AddSourceStatus(player, effects, StatusId.血乱, 15, param: 3);
                    AddSourceStatus(player, effects, StatusId.嗜血, 15, param: 3);
                    break;
                case ActionId.血溅:
                    if (!TryGetEnemy(player, request, out target) || !TrySpendGauge(player, request, GetGauge().Blood, 50))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    break;
                case ActionId.寂灭:
                    if (!TrySpendGauge(player, request, GetGauge().Blood, 50))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    break;
                case ActionId.血红乱:
                case ActionId.报应:
                case ActionId.戮山:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.血乱))
                        return true;
                    var step = (ushort)(action - ActionId.血红乱);
                    var 血乱Step = GetGauge().DeliriumStep;
                    if (血乱Step.Get() != step)
                    {
                        player.RejectActionResult(request, 572);
                        return true;
                    }
                    AddDamage(effects, request, WeaponAttackType);
                    血乱Mp = 200;
                    ConsumeStatusStack(player, StatusId.血乱);
                    血乱Step.Set(action == ActionId.戮山 ? (ushort)0 : (ushort)(step + 1));
                    break;
                case ActionId.刺穿:
                    if (!RequireStatus(player, request, StatusId.血乱))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    血乱Mp = 500;
                    ConsumeStatusStack(player, StatusId.血乱);
                    if (!HasStatus(player, StatusId.血乱))
                        GetGauge().DeliriumStep.Set(0);
                    break;
                case ActionId.暗影锋:
                case ActionId.暗影波动:
                    if (!TryGetEnemy(player, request, out target) || !SpendMpOr暗技(player, request))
                        return true;
                    if (action == ActionId.暗影波动)
                        hits = AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target);
                    else
                        AddDamage(effects, request, WeaponAttackType);
                    var timer = GetGauge().DarksideTimer;
                    timer.Set((ushort)Math.Min(60000, timer.Get() + 30000));
                    break;
                case ActionId.暗影使者:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    if (GetGauge().DarksideTimer.Get() == 0)
                    {
                        player.RejectActionResult(request, 572);
                        return true;
                    }
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 25, selectedTarget: target);
                    break;
                case ActionId.腐秽大地:
                    // 国服回放中同一 OwnerId 的 AreaObject 380 与腐秽大地对应，半径 5 米。
                    var saltedEarthPosition = request.GroundPosition ?? player.Pos3D;
                    AddSourceStatus(player, effects, StatusId.腐秽大地, 15, onApply: () =>
                        Entities.PlaceGroundAreaEffect(player, request, 15, 380, 5, onTick: area =>
                        {
                            foreach (var enemy in GetAreaEnemies(area.Area, new Vector2(area.Position.X, area.Position.Y), area.Heading))
                                ApplyPeriodicEffect(player, enemy, StatusId.腐秽大地, 10000, isHealing: false);
                        }, position: saltedEarthPosition));
                    break;
                case ActionId.腐秽黑暗:
                    if (!RequireStatus(player, request, StatusId.腐秽大地) ||
                        !Entities.TryGetGroundEffect(player, ActionId.腐秽大地, out var earth))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, ActionId.腐秽黑暗结算,
                        new Vector2(earth.Position.X, earth.Position.Y), earth.Area, decayPercent: 25);
                    ResolvePlayerAction(player, request, player, effects);
                    Entities.ResolveActionResults(player, null, null, ActionId.腐秽黑暗结算, hits, positionOverride: earth.Position);
                    return true;
                case ActionId.掠影示现:
                    GetGauge().ShadowTimer.Set(22000);
                    Summon掠影(player);
                    AddSourceStatus(player, effects, StatusId.掠影的蔑视预备, 30);
                    break;
                case ActionId.掠影的蔑视:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.掠影的蔑视预备))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 25, selectedTarget: target);
                    RemoveStatus(player, StatusId.掠影的蔑视预备);
                    break;
                case ActionId.吸血深渊:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target);
                    foreach (var hit in hits)
                        AddHealing(hit.Effects, 12500, atSource: true);
                    AddMpRecovery(hits[0].Effects, 600);
                    break;
                case ActionId.精雕怒斩:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    AddHealing(effects, 12500, atSource: true);
                    AddMpRecovery(effects, 600);
                    break;
                case ActionId.伤残:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    break;
                case ActionId.暗影步:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    break;
                case ActionId.深恶痛绝:
                    AddSelfStatus(player, effects, StatusId.深恶痛绝, 0);
                    break;
                case ActionId.解除深恶痛绝:
                    RemoveSourceStatus(player, effects, StatusId.深恶痛绝);
                    break;
                case ActionId.弃明投暗:
                    AddSelfStatus(player, effects, StatusId.弃明投暗, 10);
                    break;
                case ActionId.行尸走肉:
                    AddSelfStatus(player, effects, StatusId.行尸走肉, 10);
                    break;
                case ActionId.暗黑布道:
                    hits = CreateHits(GetPartyInRange(player, request));
                    foreach (var hit in hits)
                        AddTargetStatus(player, hit.Target, hit.Effects, StatusId.暗黑布道, 15);
                    break;
                case ActionId.至黑之夜:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true) ||
                        !TryGetMpCost(player, request, out var shieldCost))
                        return true;
                    ChangeMp(player, -shieldCost);
                    AddTargetStatus(player, target, effects, StatusId.至黑之夜, 7, breaksOnDamage: true);
                    ObserveStatus(target, StatusId.至黑之夜, player, onBreak: _ =>
                    {
                        GetGauge().DarkArtsState.Set(1);
                        ApplyStatus(player, StatusId.暗技, 0);
                    });
                    break;
                case ActionId.献奉:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return true;
                    AddTargetStatus(player, target, effects, StatusId.献奉, 10);
                    break;
                case ActionId.暗影卫:
                    AddSelfStatus(player, effects, StatusId.暗影卫, 15);
                    AddLowHpHeal(player, player, effects, StatusId.影卫, 20, member => RestoreHp(member, 30000));
                    break;
                default:
                    return false;
            }

            var firstEffects = hits == null ? effects : hits.FirstOrDefault().Effects;
            var category = GetAction(request).ActionCategory.RowId;
            if ((category == 2 || category == 3) && firstEffects?.Any(effect => effect.Type == 3) == true &&
                HasStatus(player, StatusId.嗜血))
            {
                AddMpRecovery(firstEffects, 600);
                GainGauge(GetGauge().Blood, 10);
                ConsumeStatusStack(player, StatusId.嗜血);
            }

            if (血乱Mp != 0 && firstEffects != null)
                AddMpRecovery(firstEffects, 血乱Mp);

            if (IsEnemy(target))
                _lastEnemy = target;
            else if (hits?.Length > 0 && IsEnemy(hits[0].Target))
                _lastEnemy = hits[0].Target;
            ResolvePlayerAction(player, request, target, effects, hits);
            return true;
        }

        private void ClearTimers()
        {
            var gauge = GetGauge();
            gauge.DarkArtsState.Set(0);
            gauge.DarksideTimer.Set(0);
            gauge.ShadowTimer.Set(0);
            gauge.DeliriumStep.Set(0);
        }

        private void AddBlood(List<ActionEffect> effects, byte amount)
        {
            GainGauge(GetGauge().Blood, amount);
            AddGaugeEffect(effects, 214, amount);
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
            // 国服回放中英雄的掠影使用 BNpcBase 10489、BNpcName 8229，约六秒后开始六段攻击。
            SpawnActionPet(player, 10489, 8229, 17, pet =>
            {
                Schedule掠影Attack(pet, player, ActionId.吸血深渊_掠影, 6);
                Schedule掠影Attack(pet, player, ActionId.暗影步_掠影, 8.2);
                Schedule掠影Attack(pet, player, ActionId.暗影使者_掠影, 10.4, 25);
                Schedule掠影Attack(pet, player, ActionId.暗影锋_掠影, 12.6);
                Schedule掠影Attack(pet, player, ActionId.血溅_掠影, 14.8);
                Schedule掠影Attack(pet, player, ActionId.掠影的蔑视_掠影, 17, 25);
            }, 22);
        }

        private void Schedule掠影Attack(SimActor pet, Character player, ActionId action, double delay, byte falloff = 0)
        {
            Entities.Scheduler.ScheduleAfter(delay, () =>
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
            }, "结算英雄的掠影");
        }
    }
}
