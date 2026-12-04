using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Game.Gauge;
using System;
using System.Collections.Generic;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using static Simulant.Simulation.Runtime.PlayerActions.PlayerActionRules;

namespace Simulant.Simulation.Runtime.PlayerActions.Jobs
{
    [DevState(Job.BLM, DevState.Unchecked)]
    internal sealed class BlackMageActions : JobActionsBase<BlackMageActions, BlackMageGauge, BlackMageActions.ActionId, BlackMageActions.StatusId>
    {
        internal enum ActionId : uint
        {
            火炎 = 141,
            冰结 = 142,
            闪雷 = 144,
            烈炎 = 147,
            星灵移位 = 149,
            爆炎 = 152,
            暴雷 = 153,
            冰封 = 154,
            以太步 = 155,
            崩溃 = 156,
            魔罩 = 157,
            魔泉 = 158,
            玄冰 = 159,
            核爆 = 162,
            黑魔纹 = 3573,
            冰澈 = 3576,
            炽炎 = 3577,
            魔纹步 = 7419,
            霹雷 = 7420,
            三连咏唱 = 7421,
            秽浊 = 7422,
            震雷 = 7447,
            绝望 = 16505,
            灵极魂 = 16506,
            异言 = 16507,
            冰冻 = 25793,
            高烈炎 = 25794,
            高冰冻 = 25795,
            详述 = 25796,
            悖论 = 25797,
            高闪雷 = 36986,
            高震雷 = 36987,
            魔纹重置 = 36988,
            耀星 = 36989
        }

        internal enum StatusId : ushort
        {
            闪雷 = 161,
            震雷 = 162,
            暴雷 = 163,
            火苗 = 165,
            魔罩 = 168,
            黑魔纹 = 737,
            魔纹环 = 738,
            霹雷 = 1210,
            三连咏唱 = 1211,
            云砧 = 3870,
            高闪雷 = 3871,
            高震雷 = 3872
        }

        private const byte WeaponAttackType = 3;
        private static readonly StatusId[] ThunderDots =
        {
            StatusId.闪雷, StatusId.暴雷, StatusId.高闪雷, StatusId.震雷, StatusId.霹雷, StatusId.高震雷
        };

        private readonly PlayerHaste _leyLinesHaste = new PlayerHaste();
        private readonly Random _random = new Random();

        protected override IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays { get; } =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.火炎, StatusId.火苗)] = 1.02f,
                [(ActionId.暴雷, StatusId.暴雷)] = 1.03f,
                [(ActionId.魔罩, StatusId.魔罩)] = 1.12f,
                [(ActionId.黑魔纹, StatusId.黑魔纹)] = 0.49f,
                [(ActionId.霹雷, StatusId.霹雷)] = (1.16f, false),
                [(ActionId.三连咏唱, StatusId.三连咏唱)] = 0.80f,
                [(ActionId.震雷, StatusId.震雷)] = (0.98f, false),
                [(ActionId.高闪雷, StatusId.高闪雷)] = 0.77f,
                [(ActionId.高震雷, StatusId.高震雷)] = (0.75f, false),
                [(ActionId.魔纹重置, StatusId.黑魔纹)] = 0.53f,

                // 闪雷暂无可配对的状态生效样本。
                // 魔泉的云砧暂无可配对的状态生效样本。
            };

        protected override IReadOnlyDictionary<ActionId, float> SpecialAnimationLocks { get; } =
            new Dictionary<ActionId, float>
            {
                [ActionId.以太步] = 0.8f,
                [ActionId.魔纹步] = 0.8f,
            };

        private BlackMageActions()
        {
        }

        internal override void OnSimStart()
        {
            var gauge = GetGauge();
            gauge.ElementStance.Set(0);
            gauge.EnochianTimer.Set(0);
            gauge.EnochianActive.Disable();
            gauge.ParadoxActive.Disable();
            gauge.UmbralHearts.Set(0);
            gauge.PolyglotStacks.Set(0);
            gauge.AstralSoulStacks = 0;
        }

        internal override void OnSimEnd(bool canWritePlayerState)
        {
            _leyLinesHaste.Clear();
            if (canWritePlayerState)
                OnSimStart();
        }

        internal override void OnUpdate(Character player)
        {
            var gauge = GetGauge();
            if (player.Level >= 70 && gauge.EnochianActive && (short)gauge.EnochianTimer == 0)
            {
                GainPolyglot(player, gauge);
                gauge.EnochianTimer.Set(30000);
            }

            if (TryGetLeyLines(player, out var leyLines) && leyLines.Contains(player))
            {
                if (!HasStatus(player, StatusId.魔纹环))
                    ApplyStatus(player, StatusId.魔纹环, 5);
                _leyLinesHaste.Apply(player, 15);
            }
            else if (_leyLinesHaste.IsApplied)
            {
                RemoveStatus(player, StatusId.魔纹环);
                _leyLinesHaste.Clear();
            }
        }

        internal override double GetAutoAttackInterval(Character player, double interval)
            => _leyLinesHaste.IsApplied ? interval * 0.85 : interval;

        internal override bool TryHandleAction(ActionRequest request)
        {
            var player = PluginHost.Instance.EntityProvider.GetMyself();
            var gauge = GetGauge();
            var action = (ActionId)request.ActionId;
            var target = player;
            var effects = new List<ActionEffect>();
            switch (action)
            {
                case ActionId.星灵移位:
                    SetElement(player, gauge, effects, -Math.Sign((sbyte)gauge.ElementStance), 53);
                    break;
                case ActionId.魔泉:
                    AddMpRecovery(player, effects, 10000);
                    SetElement(player, gauge, effects, 3, 67);
                    gauge.UmbralHearts.Set(player.Level >= 58 ? (byte)3 : (byte)0);
                    if (player.Level >= 90)
                        gauge.ParadoxActive.Enable();
                    AddGaugeEffect(effects, 322, 0);
                    ApplyStatus(player, StatusId.云砧, 0);
                    break;
                case ActionId.灵极魂:
                    var ice = player.Native.InCombat ? Math.Min(3, gauge.UmbralStacks + 1) : 3;
                    SetElement(player, gauge, effects, -ice, 45);
                    if (player.Level >= 58)
                        GainGauge(gauge.UmbralHearts, player.Native.InCombat ? 1 : 3, 3);
                    RecoverIceMp(player, effects, ice);
                    AddWeaponCombo(effects, action);
                    break;
                case ActionId.详述:
                    GainPolyglot(player, gauge);
                    AddGaugeEffect(effects, 268, 0);
                    break;
                case ActionId.三连咏唱:
                    AddSourceStatus(player, effects, StatusId.三连咏唱, 15, param: 3);
                    break;
                case ActionId.魔罩:
                    var shield = (ushort)Math.Min(ushort.MaxValue, player.MaxHP * 30u / 100);
                    AddSelfStatus(player, effects, StatusId.魔罩, 20, effectParam: shield, breaksOnDamage: true);
                    break;
                case ActionId.黑魔纹:
                    PlaceLeyLines(player, request, effects, 20);
                    break;
                case ActionId.魔纹重置:
                    if (!TryGetLeyLines(player, out var previous))
                    {
                        player.RejectActionResult(request, 572);
                        return true;
                    }
                    var remaining = (float)(previous.ExpiresAt - Entities.Scheduler.ElapsedSeconds);
                    Entities.RemoveGroundEffect(player, previous.ActionId);
                    PlaceLeyLines(player, request, effects, remaining);
                    break;
                case ActionId.以太步:
                    if (!TryGetPartyTarget(player, request, out target))
                        return true;
                    effects.Add(new ActionEffect { Type = 0x3D });
                    break;
                case ActionId.魔纹步:
                    if (!TryGetLeyLines(player, out var field))
                    {
                        player.RejectActionResult(request, 572);
                        return true;
                    }
                    effects.Add(new ActionEffect { Type = 0x3D });
                    Entities.ResolveActionResults(player, request, player, request.ActionId,
                        new[] { (Target: player, Effects: effects) }, positionOverride: field.Position);
                    return true;
                case ActionId.火炎:
                case ActionId.烈炎:
                case ActionId.高烈炎:
                case ActionId.爆炎:
                case ActionId.炽炎:
                case ActionId.绝望:
                case ActionId.核爆:
                case ActionId.耀星:
                case ActionId.冰结:
                case ActionId.冰冻:
                case ActionId.高冰冻:
                case ActionId.冰封:
                case ActionId.玄冰:
                case ActionId.冰澈:
                case ActionId.崩溃:
                case ActionId.秽浊:
                case ActionId.异言:
                case ActionId.悖论:
                case ActionId.闪雷:
                case ActionId.暴雷:
                case ActionId.高闪雷:
                case ActionId.震雷:
                case ActionId.霹雷:
                case ActionId.高震雷:
                    return ResolveSpell(player, request, action, gauge);
                default:
                    return false;
            }

            ResolvePlayerAction(player, request, target, effects);
            return true;
        }

        private bool ResolveSpell(Character player, ActionRequest request, ActionId action, BlackMageGauge gauge)
        {
            if (!TryGetEnemy(player, request, out var target) || !TryGetMpCost(player, request, out var cost))
                return true;
            if (action == ActionId.悖论)
            {
                cost = gauge.AstralStacks > 0 ? 1600 : 0;
                if (player.MP < cost)
                {
                    player.RejectActionResult(request, 568);
                    return true;
                }
            }
            if ((action == ActionId.秽浊 || action == ActionId.异言) &&
                !TrySpendGauge(player, request, gauge.PolyglotStacks, 1))
                return true;

            var thunder = GetThunderStatus(action);
            if (thunder.Id != 0 && !RequireStatus(player, request, StatusId.云砧))
                return true;

            var effects = new List<ActionEffect>();
            (Character Target, List<ActionEffect> Effects)[] hits = null;
            var row = GetAction(request);
            if (row.EffectRange == 0)
                AddDamage(effects, request, WeaponAttackType);
            else
            {
                var decay = action == ActionId.耀星 ? 65 : action == ActionId.核爆 ? 30 : action == ActionId.秽浊 ? 25 : 0;
                hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: (byte)decay, selectedTarget: target);
                if (hits.Length != 0)
                    effects = hits[0].Effects;
            }

            ChangeMp(player, -cost);
            var formerIce = gauge.UmbralStacks;
            var formerFire = gauge.AstralStacks;
            var stance = (sbyte)gauge.ElementStance;
            var max = player.Level >= 35 ? 3 : player.Level >= 20 ? 2 : 1;
            switch (action)
            {
                case ActionId.火炎:
                case ActionId.冰结:
                    var fire = action == ActionId.火炎;
                    var next = fire ? (stance < 0 ? 0 : Math.Min(stance + 1, max))
                        : (stance > 0 ? 0 : Math.Max(stance - 1, -max));
                    SetElement(player, gauge, effects, next, 67);
                    if (fire && player.Level >= 42 && _random.Next(100) < 40)
                        AddSourceStatus(player, effects, StatusId.火苗, 0);
                    break;
                case ActionId.烈炎:
                    SetElement(player, gauge, effects, player.Level >= 35 ? max : Math.Min(max, formerFire + 1), 67);
                    break;
                case ActionId.爆炎:
                case ActionId.高烈炎:
                case ActionId.绝望:
                case ActionId.核爆:
                    SetElement(player, gauge, effects, max, 67);
                    break;
                case ActionId.冰冻:
                    SetElement(player, gauge, effects, -(player.Level >= 35 ? max : Math.Min(max, formerIce + 1)), 67);
                    break;
                case ActionId.冰封:
                case ActionId.高冰冻:
                    SetElement(player, gauge, effects, -max, 67);
                    break;
                case ActionId.崩溃:
                    if (_random.Next(5) == 0)
                    {
                        var damage = effects[0];
                        damage.Value *= 2;
                        effects[0] = damage;
                    }
                    break;
                case ActionId.玄冰:
                case ActionId.冰澈:
                    if (player.Level >= 58)
                        gauge.UmbralHearts.Set(3);
                    break;
                case ActionId.耀星:
                    gauge.AstralSoulStacks = 0;
                    break;
                case ActionId.悖论:
                    gauge.ParadoxActive.Disable();
                    if (formerFire > 0)
                        AddSourceStatus(player, effects, StatusId.火苗, 0);
                    break;
            }

            if (action == ActionId.冰结 || action == ActionId.冰封 || action == ActionId.冰冻 ||
                action == ActionId.高冰冻 || action == ActionId.冰澈 || action == ActionId.玄冰)
            {
                if (gauge.UmbralStacks > 0)
                    RecoverIceMp(player, effects, Math.Max(1, formerIce));
            }

            if (formerFire > 0 && cost > 0 && (byte)gauge.UmbralHearts > 0 &&
                (action == ActionId.火炎 || action == ActionId.烈炎 || action == ActionId.高烈炎 ||
                action == ActionId.爆炎 || action == ActionId.炽炎 || action == ActionId.核爆))
            {
                gauge.UmbralHearts.Set(action == ActionId.核爆 ? (byte)0 : (byte)(gauge.UmbralHearts - 1));
                if (action == ActionId.炽炎 || action == ActionId.核爆)
                    AddGaugeEffect(effects, 323, 1);
            }
            else if (action == ActionId.炽炎 || action == ActionId.核爆)
                AddGaugeEffect(effects, 323, 0);
            if (player.Level >= 100 && (action == ActionId.炽炎 || action == ActionId.核爆))
                gauge.AstralSoulStacks = Math.Min(6, gauge.AstralSoulStacks + (action == ActionId.核爆 ? 3 : 1));

            if (thunder.Id != 0)
            {
                RemoveStatus(player, StatusId.云砧);
                if (hits == null)
                    ApplyThunder(player, target, effects, thunder);
                else
                    foreach (var hit in hits)
                        ApplyThunder(player, hit.Target, hit.Effects, thunder);
            }

            if (request.CastProc == ActionManager.CastTimeProc.Firestarter)
                RemoveStatus(player, StatusId.火苗);
            else if (request.CastProc == ActionManager.CastTimeProc.Triplecast)
                ConsumeStatusStack(player, StatusId.三连咏唱);

            AddWeaponCombo(effects, action);
            ResolvePlayerAction(player, request, target, effects, hits);
            return true;
        }

        private static void SetElement(Character player, BlackMageGauge gauge, List<ActionEffect> effects, int next, ushort effect)
        {
            var prior = (sbyte)gauge.ElementStance;
            var changedElement = prior * next < 0;
            if (player.Level >= 90 && changedElement && (prior == 3 || prior == -3 && (byte)gauge.UmbralHearts == 3))
                gauge.ParadoxActive.Enable();
            if (next <= 0)
                gauge.AstralSoulStacks = 0;
            if (next == 0)
            {
                gauge.EnochianActive.Disable();
                gauge.EnochianTimer.Set(0);
                gauge.ParadoxActive.Disable();
                gauge.UmbralHearts.Set(0);
            }
            else
            {
                if (player.Level >= 70 && !gauge.EnochianActive)
                    gauge.EnochianTimer.Set(30000);
                if (player.Level >= 56)
                    gauge.EnochianActive.Enable();
                if (prior == 0 || changedElement)
                    ApplyStatus(player, StatusId.云砧, 0);
            }

            gauge.ElementStance.Set((sbyte)next);
            AddGaugeEffect(effects, effect, unchecked((byte)next));
        }

        private static void GainPolyglot(Character player, BlackMageGauge gauge)
            => GainGauge(gauge.PolyglotStacks, 1, player.Level >= 98 ? 3 : player.Level >= 80 ? 2 : 1);

        private static void RecoverIceMp(Character player, List<ActionEffect> effects, int ice)
        {
            if (player.MP < player.MaxMp)
                AddMpRecovery(player, effects, ice >= 3 ? (ushort)10000 : (ushort)(2500 * ice));
        }

        private static (StatusId Id, float Seconds, ushort Amount) GetThunderStatus(ActionId action)
        {
            switch (action)
            {
                case ActionId.闪雷: return (StatusId.闪雷, 24, 4500);
                case ActionId.暴雷: return (StatusId.暴雷, 27, 5000);
                case ActionId.高闪雷: return (StatusId.高闪雷, 30, 6000);
                case ActionId.震雷: return (StatusId.震雷, 18, 3000);
                case ActionId.霹雷: return (StatusId.霹雷, 21, 3500);
                case ActionId.高震雷: return (StatusId.高震雷, 24, 4000);
                default: return default;
            }
        }

        private static void ApplyThunder(Character player, Character target, List<ActionEffect> effects,
            (StatusId Id, float Seconds, ushort Amount) thunder)
        {
            foreach (var status in ThunderDots)
                if (status != thunder.Id && TryGetStatus(target, status, out _, player))
                    RemoveStatus(target, status, player);
            AddHoTDoT(player, target, effects, thunder.Id, thunder.Seconds, thunder.Amount);
        }

        private static bool TryGetLeyLines(Character player, out SimEntityManager.GroundEffect field)
            => Entities.TryGetGroundEffect(player, ActionId.黑魔纹, out field) ||
                Entities.TryGetGroundEffect(player, ActionId.魔纹重置, out field);

        private void PlaceLeyLines(Character player, ActionRequest request, List<ActionEffect> effects, float duration)
        {
            // 回放 ObjectSpawn 的区域编号为 377，半径为 3 米。
            Entities.PlaceGroundAreaEffect(player, request, duration, 377, 3, onTick: null, position: player.Pos3D);
            AddSourceStatus(player, effects, StatusId.黑魔纹, duration);
            ApplyStatus(player, StatusId.魔纹环, 5);
            _leyLinesHaste.Apply(player, 15);
        }
    }
}
