using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Game.Gauge;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using static Simulant.Simulation.Runtime.PlayerActions.PlayerActionRules;

namespace Simulant.Simulation.Runtime.PlayerActions.Jobs
{
    [DevState(Job.RPR, DevState.Unchecked)]
    internal sealed class ReaperActions : JobActionsBase<ReaperActions, ReaperGauge, ReaperActions.ActionId, ReaperActions.StatusId>
    {
        internal enum ActionId : uint
        {
            切割 = 24373,
            增盈切割 = 24374,
            地狱切割 = 24375,
            旋转钐割 = 24376,
            噩梦钐割 = 24377,
            死亡之影 = 24378,
            死亡之涡 = 24379,
            灵魂切割 = 24380,
            灵魂钐割 = 24381,
            绞决 = 24382,
            缢杀 = 24383,
            断首 = 24384,
            大丰收 = 24385,
            勾刃 = 24386,
            播魂种 = 24387,
            收获月 = 24388,
            隐匿挥割 = 24389,
            绞决爪 = 24390,
            缢杀爪 = 24391,
            束缚挥割 = 24392,
            暴食 = 24393,
            夜游魂衣 = 24394,
            虚无收割 = 24395,
            交错收割 = 24396,
            阴冷收割 = 24397,
            团契 = 24398,
            夜游魂切割 = 24399,
            夜游魂钐割 = 24400,
            地狱入境 = 24401,
            地狱出境 = 24402,
            回退 = 24403,
            神秘纹 = 24404,
            神秘环 = 24405,
            祭牲 = 36969,
            绞决处刑 = 36970,
            缢杀处刑 = 36971,
            断首处刑 = 36972,
            完人 = 36973
        }

        internal enum StatusId : ushort
        {
            死亡烙印 = 2586,
            妖异之镰 = 2587,
            绞决效果提高 = 2588,
            缢杀效果提高 = 2589,
            虚无收割效果提高 = 2590,
            交错收割效果提高 = 2591,
            死亡祭品 = 2592,
            夜游魂 = 2593,
            [KeepOnSimStart]
            播魂种 = 2594,
            回退预备 = 2595,
            守护纹 = 2597,
            活性纹 = 2598,
            神秘环 = 2599,
            祭祀环 = 2600,
            勾刃效果提高 = 2845,
            死亡祭祀 = 2972,
            祭牲预备 = 3857,
            处刑人 = 3858,
            补完 = 3859,
            完人预备 = 3860,
            夜游魂衣预备 = 3905
        }

        private const byte WeaponAttackType = 1;
        private SimScheduledAction _夜游魂Expiry;

        protected override IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays { get; } =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.死亡之影, StatusId.死亡烙印)] = 0,
                [(ActionId.死亡之涡, StatusId.死亡烙印)] = 0,
                [(ActionId.绞决, StatusId.缢杀效果提高)] = 0,
                [(ActionId.缢杀, StatusId.绞决效果提高)] = 0,
                [(ActionId.大丰收, StatusId.夜游魂衣预备)] = 0,
                [(ActionId.大丰收, StatusId.补完)] = 0,
                [(ActionId.隐匿挥割, StatusId.妖异之镰)] = 0,
                [(ActionId.绞决爪, StatusId.妖异之镰)] = 0,
                [(ActionId.缢杀爪, StatusId.妖异之镰)] = 0,
                [(ActionId.束缚挥割, StatusId.妖异之镰)] = 0,
                [(ActionId.暴食, StatusId.妖异之镰)] = 0,
                [(ActionId.暴食, StatusId.处刑人)] = 0,
                [(ActionId.夜游魂衣, StatusId.祭牲预备)] = 0,
                [(ActionId.虚无收割, StatusId.交错收割效果提高)] = 0,
                [(ActionId.交错收割, StatusId.虚无收割效果提高)] = 0,
                [(ActionId.团契, StatusId.完人预备)] = 0,
                [(ActionId.神秘纹, StatusId.守护纹)] = 0,
                [(ActionId.神秘环, StatusId.神秘环)] = true,
                [(ActionId.神秘环, StatusId.祭祀环)] = true,
                [(ActionId.绞决处刑, StatusId.缢杀效果提高)] = 0,
                [(ActionId.缢杀处刑, StatusId.绞决效果提高)] = 0
            };

        protected override IReadOnlyDictionary<ActionId, float> SpecialAnimationLocks { get; } =
            new Dictionary<ActionId, float>
            {
                [ActionId.地狱入境] = 0.8f,
                [ActionId.地狱出境] = 0.8f,
                [ActionId.回退] = 0.8f,
            };

        private ReaperActions()
        {
        }

        internal override void OnSimStart()
        {
            var gauge = GetGauge();
            gauge.Soul.Set(0);
            gauge.Shroud.Set(0);
            ResetEnshroudGauge();
        }

        internal override void OnSimEnd(bool canWritePlayerState)
        {
            _夜游魂Expiry = null;
            if (canWritePlayerState)
                ResetEnshroudGauge();
        }

        internal override bool TryHandleAction(Character player, ActionRequest request)
        {
            var target = player;
            var effects = new List<ActionEffect>();
            (Character Target, List<ActionEffect> Effects)[] hits = null;
            var action = (ActionId)request.ActionId;
            var usedAvatarStack = false;
            switch (action)
            {
                case ActionId.切割:
                case ActionId.增盈切割:
                case ActionId.地狱切割:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    if (action == ActionId.切割 || HasCombo(action == ActionId.增盈切割 ? ActionId.切割 : ActionId.增盈切割))
                    {
                        AddSoul(effects, 10);
                        AddWeaponCombo(effects, action, comboSucceeded: action != ActionId.切割);
                    }
                    break;
                case ActionId.旋转钐割:
                case ActionId.噩梦钐割:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    if (hits.Length != 0 && (action == ActionId.旋转钐割 || HasCombo(ActionId.旋转钐割)))
                    {
                        AddSoul(hits[0].Effects, 10);
                        AddWeaponCombo(hits[0].Effects, action, comboSucceeded: action == ActionId.噩梦钐割);
                    }
                    break;
                case ActionId.死亡之影:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    Add死亡烙印(player, target, effects);
                    break;
                case ActionId.死亡之涡:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    foreach (var hit in hits)
                        Add死亡烙印(player, hit.Target, hit.Effects);
                    break;
                case ActionId.灵魂切割:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    AddSoul(effects, 50);
                    break;
                case ActionId.灵魂钐割:
                    hits = AddAreaDamage(player, request, WeaponAttackType);
                    if (hits.Length != 0)
                        AddSoul(hits[0].Effects, 50);
                    break;
                case ActionId.隐匿挥割:
                case ActionId.绞决爪:
                case ActionId.缢杀爪:
                case ActionId.束缚挥割:
                case ActionId.暴食:
                    if (!TryGetEnemy(player, request, out target) || !TrySpendGauge(player, request, GetGauge().Soul, 50))
                        return true;
                    var gluttony = action == ActionId.暴食;
                    var avatarStatus = gluttony && player.Level >= 96 ? StatusId.处刑人 : StatusId.妖异之镰;
                    if (action == ActionId.束缚挥割 || gluttony)
                    {
                        hits = AddAreaDamage(player, request, WeaponAttackType,
                            decayPercent: gluttony ? (byte)25 : (byte)0, selectedTarget: target);
                        AddAvatarStatus(player, hits.Length == 0 ? effects : hits[0].Effects, avatarStatus, gluttony ? (ushort)2 : (ushort)1);
                    }
                    else
                    {
                        AddDamage(effects, request, WeaponAttackType);
                        if (player.Level >= 70)
                            AddAvatarStatus(player, effects, avatarStatus, 1);
                    }
                    break;
                case ActionId.绞决:
                case ActionId.缢杀:
                case ActionId.绞决处刑:
                case ActionId.缢杀处刑:
                    var enhanced = action == ActionId.绞决处刑 || action == ActionId.缢杀处刑;
                    var stack = enhanced ? StatusId.处刑人 : StatusId.妖异之镰;
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, stack))
                        return true;
                    _ = GetPositional(player, target); // 暂未实现身位差异
                    AddDamage(effects, request, WeaponAttackType);
                    AddShroud(effects);
                    var gibbet = action == ActionId.绞决 || action == ActionId.绞决处刑;
                    if (HasStatus(player, gibbet ? StatusId.绞决效果提高 : StatusId.缢杀效果提高))
                        RemoveStatus(player, gibbet ? StatusId.绞决效果提高 : StatusId.缢杀效果提高);
                    AddSourceStatus(player, effects, gibbet ? StatusId.缢杀效果提高 : StatusId.绞决效果提高, 60);
                    ConsumeStatusStack(player, stack);
                    usedAvatarStack = true;
                    break;
                case ActionId.断首:
                case ActionId.断首处刑:
                    var aoeStack = action == ActionId.断首处刑 ? StatusId.处刑人 : StatusId.妖异之镰;
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, aoeStack))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target);
                    if (hits.Length != 0)
                        AddShroud(hits[0].Effects);
                    ConsumeStatusStack(player, aoeStack);
                    usedAvatarStack = true;
                    break;
                case ActionId.大丰收:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.死亡祭品))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 20, selectedTarget: target);
                    var harvest = hits.Length == 0 ? effects : hits[0].Effects;
                    RemoveStatus(player, StatusId.死亡祭品);
                    AddSourceStatus(player, harvest, StatusId.夜游魂衣预备, 30);
                    if (player.Level >= 100)
                        AddSourceStatus(player, harvest, StatusId.补完, 30);
                    break;
                case ActionId.夜游魂衣:
                    var gauge = GetGauge();
                    if (HasStatus(player, StatusId.夜游魂衣预备))
                        RemoveStatus(player, StatusId.夜游魂衣预备);
                    else if (!TrySpendGauge(player, request, gauge.Shroud, 50))
                        return true;
                    if (HasStatus(player, StatusId.完人预备))
                        RemoveStatus(player, StatusId.完人预备);
                    gauge.EnshroudedTimeRemaining.Set(30000);
                    gauge.LemureShroud.Set(5);
                    gauge.VoidShroud.Set(0);
                    ApplyStatus(player, StatusId.夜游魂, 30);
                    AddGaugeEffect(effects, 260, 0);
                    if (player.Level >= 92)
                        AddSourceStatus(player, effects, StatusId.祭牲预备, 30);
                    _夜游魂Expiry?.Cancel();
                    _夜游魂Expiry = Entities.Scheduler.ScheduleAfter(30, () => EndEnshroud(player), "结束夜游魂衣");
                    break;
                case ActionId.虚无收割:
                case ActionId.交错收割:
                case ActionId.阴冷收割:
                    if (!TryGetEnemy(player, request, out target) || !TrySpendGauge(player, request, GetGauge().LemureShroud, 1))
                        return true;
                    if (action == ActionId.阴冷收割)
                        hits = AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target);
                    else
                    {
                        AddDamage(effects, request, WeaponAttackType);
                        var isVoid = action == ActionId.虚无收割;
                        var current = isVoid ? StatusId.虚无收割效果提高 : StatusId.交错收割效果提高;
                        if (HasStatus(player, current))
                            RemoveStatus(player, current);
                        AddSourceStatus(player, effects, isVoid ? StatusId.交错收割效果提高 : StatusId.虚无收割效果提高, 30);
                    }
                    var enshroud = GetGauge();
                    if (enshroud.LemureShroud.Get() == 0)
                        EndEnshroud(player);
                    else if (player.Level >= 86)
                    {
                        GainGauge(enshroud.VoidShroud, 1, 5);
                        AddGaugeEffect(hits == null || hits.Length == 0 ? effects : hits[0].Effects, 259, 1);
                    }
                    break;
                case ActionId.夜游魂切割:
                case ActionId.夜游魂钐割:
                    if (!TryGetEnemy(player, request, out target) || !TrySpendGauge(player, request, GetGauge().VoidShroud, 2))
                        return true;
                    if (action == ActionId.夜游魂切割)
                        AddDamage(effects, request, WeaponAttackType);
                    else
                        hits = AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target);
                    break;
                case ActionId.团契:
                    if (!TryGetEnemy(player, request, out target) || !TrySpendGauge(player, request, GetGauge().LemureShroud, 1))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 20, selectedTarget: target);
                    EndEnshroud(player);
                    if (HasStatus(player, StatusId.补完))
                    {
                        RemoveStatus(player, StatusId.补完);
                        AddSourceStatus(player, hits.Length == 0 ? effects : hits[0].Effects, StatusId.完人预备, 30);
                    }
                    break;
                case ActionId.祭牲:
                case ActionId.完人:
                    var ready = action == ActionId.祭牲 ? StatusId.祭牲预备 : StatusId.完人预备;
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, ready))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 20, selectedTarget: target);
                    RemoveStatus(player, ready);
                    break;
                case ActionId.勾刃:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    AddSoul(effects, 10);
                    if (request.CastProc == ActionManager.CastTimeProc.EnhancedHarpe)
                    {
                        RemoveStatus(player, StatusId.勾刃效果提高);
                        ReduceCooldown(ActionId.地狱入境, 5);
                    }
                    break;
                case ActionId.播魂种:
                    AddSourceStatus(player, effects, StatusId.播魂种, 0);
                    break;
                case ActionId.收获月:
                    if (!TryGetEnemy(player, request, out target) || !RequireStatus(player, request, StatusId.播魂种))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, decayPercent: 50, selectedTarget: target);
                    if (hits.Length != 0)
                        AddSoul(hits[0].Effects, 10);
                    RemoveStatus(player, StatusId.播魂种);
                    break;
                case ActionId.地狱入境:
                case ActionId.地狱出境:
                    AddSourceStatus(player, effects, StatusId.勾刃效果提高, 10);
                    if (player.Level >= 74)
                    {
                        AddSourceStatus(player, effects, StatusId.回退预备, 10);
                        // 国服实战中地狱之门是区域对象 1219，半径 0.5 米。
                        Entities.PlaceGroundAreaEffect(player, request, 10, 1219, 0.5f, onTick: null);
                    }
                    break;
                case ActionId.回退:
                    if (!RequireStatus(player, request, StatusId.回退预备))
                        return true;
                    RemoveStatus(player, StatusId.回退预备);
                    Entities.RemoveGroundEffect(player, ActionId.地狱入境);
                    Entities.RemoveGroundEffect(player, ActionId.地狱出境);
                    break;
                case ActionId.神秘纹:
                    AddSourceStatus(player, effects, StatusId.守护纹, 5, effectParam: (ushort)(player.MaxHP / 10), breaksOnDamage: true);
                    if (player.Level >= 84)
                        ObserveStatus(player, StatusId.守护纹, onBreak: _ => HealFromCrest(player));
                    break;
                case ActionId.神秘环:
                    hits = CreateHits(GetPartyInRange(player, request));
                    foreach (var hit in hits)
                    {
                        AddTargetStatus(player, hit.Target, hit.Effects, StatusId.神秘环, 20, effectParam: 3);
                        if (player.Level >= 88)
                        {
                            AddTargetStatus(player, hit.Target, hit.Effects, StatusId.祭祀环, 5, param: 1);
                            if (hit.Target.Identity == player.Identity)
                                AddSourceStatus(player, hit.Effects, StatusId.死亡祭祀, 6);
                        }
                    }
                    // 模拟队友只做演出，祭祀结束时直接给固定满层。
                    if (player.Level >= 88)
                        ObserveStatus(player, StatusId.死亡祭祀,
                            onExpire: _ => ApplyStatus(player, StatusId.死亡祭品, 30, 8));
                    break;
                default:
                    return false;
            }

            var category = GetAction(request).ActionCategory.RowId;
            if (!usedAvatarStack && (category == 2 || category == 3))
            {
                if (HasStatus(player, StatusId.妖异之镰))
                    RemoveStatus(player, StatusId.妖异之镰);
                if (HasStatus(player, StatusId.处刑人))
                    RemoveStatus(player, StatusId.处刑人);
            }
            ResolvePlayerAction(player, request, target, effects, hits);
            return true;
        }

        private void AddSoul(List<ActionEffect> effects, byte amount)
        {
            GainGauge(GetGauge().Soul, amount);
            AddGaugeEffect(effects, 256, amount);
        }

        private void AddShroud(List<ActionEffect> effects)
        {
            GainGauge(GetGauge().Shroud, 10);
            AddGaugeEffect(effects, 257, 10);
        }

        private void Add死亡烙印(Character player, Character target, List<ActionEffect> effects)
        {
            var duration = TryGetStatus(target, StatusId.死亡烙印, out var mark, player) ? mark.RemainingTime + 30 : 30;
            AddTargetStatus(player, target, effects, StatusId.死亡烙印, Math.Min(60, duration), effectParam: 10, param: 10);
            ObserveStatus(target, StatusId.死亡烙印, player, onDamage: (member, _) =>
            {
                if (member.HP == 0)
                {
                    GainGauge(GetGauge().Soul, 10);
                    RemoveStatus(member, StatusId.死亡烙印, player);
                }
            });
        }

        private static void AddAvatarStatus(Character player, List<ActionEffect> effects, StatusId status, ushort stacks)
        {
            var previous = status == StatusId.处刑人 ? StatusId.妖异之镰 : StatusId.处刑人;
            if (HasStatus(player, previous))
                RemoveStatus(player, previous);
            AddSourceStatus(player, effects, status, 30, param: stacks);
        }

        private void EndEnshroud(Character player)
        {
            _夜游魂Expiry?.Cancel();
            _夜游魂Expiry = null;
            ResetEnshroudGauge();
            RemoveStatus(player, StatusId.夜游魂);
            if (HasStatus(player, StatusId.祭牲预备))
                RemoveStatus(player, StatusId.祭牲预备);
            if (HasStatus(player, StatusId.虚无收割效果提高))
                RemoveStatus(player, StatusId.虚无收割效果提高);
            if (HasStatus(player, StatusId.交错收割效果提高))
                RemoveStatus(player, StatusId.交错收割效果提高);
        }

        private void ResetEnshroudGauge()
        {
            var gauge = GetGauge();
            gauge.EnshroudedTimeRemaining.Set(0);
            gauge.LemureShroud.Set(0);
            gauge.VoidShroud.Set(0);
        }

        private static void HealFromCrest(Character player)
        {
            var area = Simulant.Simulation.Geometry.ActionArea.Circle(15);
            foreach (var member in GetPartyCandidates(player))
                if (area.Contains(member.Pos, player.Pos, player.Heading))
                    ApplyHoTDoT(player, member, StatusId.活性纹, 15, 1250, isHealing: true);
        }
    }
}
