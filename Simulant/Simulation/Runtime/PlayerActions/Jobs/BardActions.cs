using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game.FFCS.Client.Game.Gauge;
using Simulant.Simulation.Geometry;
using System;
using System.Collections.Generic;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using static Simulant.Simulation.Runtime.PlayerActions.PlayerActionRules;

namespace Simulant.Simulation.Runtime.PlayerActions.Jobs
{
    [DevState(Job.BRD, DevState.Unchecked)]
    internal sealed class BardActions : JobActionsBase<BardActions, BardGauge, BardActions.ActionId, BardActions.StatusId>
    {
        internal enum ActionId : uint
        {
            强力射击 = 97,
            直线射击 = 98,
            毒咬箭 = 100,
            猛者强击 = 101,
            连珠箭 = 106,
            纷乱箭 = 107,
            失血箭 = 110,
            后跃射击 = 112,
            风蚀箭 = 113,
            贤者的叙事谣 = 114,
            军神的赞美歌 = 116,
            死亡箭雨 = 117,
            战斗之声 = 118,
            九天连箭 = 3558,
            放浪神的小步舞曲 = 3559,
            伶牙俐齿 = 3560,
            光阴神的礼赞凯歌 = 3561,
            侧风诱导箭 = 3562,
            完美音调 = 7404,
            行吟 = 7405,
            烈毒咬箭 = 7406,
            狂风蚀箭 = 7407,
            大地神的抒情恋歌 = 7408,
            辉煌箭 = 7409,
            影噬箭 = 16494,
            爆发射击 = 16495,
            绝峰箭 = 16496,
            百首龙牙箭 = 25783,
            爆破箭 = 25784,
            光明神的最终乐章 = 25785,
            广域群射 = 36974,
            碎心箭 = 36975,
            共鸣箭 = 36976,
            光明神的返场余音 = 36977
        }

        internal enum StatusId : ushort
        {
            毒咬箭 = 124,
            猛者强击 = 125,
            纷乱箭 = 128,
            风蚀箭 = 129,
            战斗之声 = 141,
            光阴神的礼赞凯歌 = 866,
            烈毒咬箭 = 1200,
            狂风蚀箭 = 1201,
            大地神的抒情恋歌 = 1202,
            军神的加护 = 1932,
            军神的契约 = 1933,
            行吟 = 1934,
            放浪神的小步舞曲 = 2216,
            贤者的叙事谣 = 2217,
            军神的赞美歌 = 2218,
            爆破箭预备 = 2692,
            最终乐章_自身 = 2722,
            光明神的最终乐章 = 2964,
            鹰眼 = 3861,
            共鸣箭预备 = 3862,
            返场余音预备 = 3863
        }

        private const byte WeaponAttackType = 2;
        private const SongFlags CodaMask = SongFlags.MagesBalladCoda | SongFlags.ArmysPaeonCoda | SongFlags.WanderersMinuetCoda;
        private readonly Random _random = new Random();
        private readonly PlayerHaste _songHaste = new PlayerHaste();
        private int _nextRepertoire;
        private int _hastePercent;

        protected override IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays { get; } =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.强力射击, StatusId.鹰眼)] = 0,
                [(ActionId.连珠箭, StatusId.鹰眼)] = 0,
                [(ActionId.纷乱箭, StatusId.纷乱箭)] = 0,
                [(ActionId.纷乱箭, StatusId.共鸣箭预备)] = 0,
                [(ActionId.战斗之声, StatusId.战斗之声)] = true,
                [(ActionId.伶牙俐齿, StatusId.鹰眼)] = 0,
                [(ActionId.光阴神的礼赞凯歌, StatusId.光阴神的礼赞凯歌)] = 0,
                [(ActionId.行吟, StatusId.行吟)] = true,
                [(ActionId.烈毒咬箭, StatusId.鹰眼)] = 0,
                [(ActionId.狂风蚀箭, StatusId.鹰眼)] = 0,
                [(ActionId.大地神的抒情恋歌, StatusId.大地神的抒情恋歌)] = true,
                [(ActionId.爆发射击, StatusId.鹰眼)] = 0,
                [(ActionId.绝峰箭, StatusId.爆破箭预备)] = 0,
                [(ActionId.百首龙牙箭, StatusId.鹰眼)] = 0,
                [(ActionId.光明神的最终乐章, StatusId.光明神的最终乐章)] = true,
                [(ActionId.光明神的最终乐章, StatusId.返场余音预备)] = 0
            };

        protected override IReadOnlyDictionary<ActionId, float> SpecialAnimationLocks { get; } =
            new Dictionary<ActionId, float>
            {
                [ActionId.后跃射击] = 0.8f,
            };

        private BardActions()
        {
        }

        internal override void OnSimStart()
        {
            var gauge = GetGauge();
            gauge.SongTimer.Set(0);
            gauge.SongFlags.Set(0);
            gauge.Repertoire.Set(0);
            gauge.SoulVoice.Set(0);
            gauge.RadiantFinaleCoda.Set(0);
            _nextRepertoire = 0;
        }

        internal override void OnSimEnd(bool canWritePlayerState)
        {
            _songHaste.Clear();
            _hastePercent = 0;
            if (canWritePlayerState)
                OnSimStart();
        }

        internal override void OnUpdate(Character player)
        {
            var gauge = GetGauge();
            var song = (SongFlags)gauge.SongFlags & SongFlags.WanderersMinuet;
            var remaining = (ushort)gauge.SongTimer;
            if (song != 0)
            {
                if (remaining == 0)
                {
                    if (song == SongFlags.ArmysPaeon && player.Level >= 78 && (byte)gauge.Repertoire != 0)
                        ApplyStatus(player, StatusId.军神的契约, 30, gauge.Repertoire);
                    gauge.SongFlags.Set((SongFlags)gauge.SongFlags & ~SongFlags.WanderersMinuet);
                    gauge.Repertoire.Set(0);
                    song = 0;
                }
                else if (remaining <= _nextRepertoire)
                {
                    _nextRepertoire -= 3000;
                    RefreshSongBuff(player, song);
                    if (_random.Next(100) < 80)
                        GainRepertoire(player, gauge);
                }
            }

            var haste = song == SongFlags.ArmysPaeon ? 4 * (byte)gauge.Repertoire : 0;
            if (TryGetStatus(player, StatusId.军神的加护, out var muse))
                haste = Math.Max(haste, muse.Param == 4 ? 12 : muse.Param == 3 ? 4 : muse.Param);
            if (_hastePercent != haste)
            {
                _songHaste.Clear();
                _hastePercent = haste;
                if (haste != 0)
                    _songHaste.Apply(player, haste);
            }
        }

        internal override double GetAutoAttackInterval(Character player, double interval)
            => interval * (100 - _hastePercent) / 100;

        internal override bool TryHandleAction(Character player, ActionRequest request)
        {
            var gauge = GetGauge();
            var action = (ActionId)request.ActionId;
            var target = player;
            var effects = new List<ActionEffect>();
            (Character Target, List<ActionEffect> Effects)[] hits = null;
            switch (action)
            {
                case ActionId.强力射击:
                case ActionId.爆发射击:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    TryHawksEye(player, effects, action == ActionId.强力射击 ? 20 : 35);
                    AddWeaponCombo(effects, action);
                    break;
                case ActionId.连珠箭:
                case ActionId.百首龙牙箭:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    hits = AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target);
                    if (hits.Length != 0)
                    {
                        TryHawksEye(player, hits[0].Effects, action == ActionId.连珠箭 ? 30 : 35);
                        AddWeaponCombo(hits[0].Effects, action);
                    }
                    break;
                case ActionId.直线射击:
                case ActionId.辉煌箭:
                case ActionId.广域群射:
                case ActionId.影噬箭:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    var barrage = HasStatus(player, StatusId.纷乱箭);
                    if (!barrage && !RequireStatus(player, request, StatusId.鹰眼))
                        return true;

                    if (action == ActionId.直线射击 || action == ActionId.辉煌箭)
                    {
                        AddDamage(effects, request, WeaponAttackType);
                        if (barrage)
                        {
                            AddDamage(effects, request, WeaponAttackType);
                            AddDamage(effects, request, WeaponAttackType);
                        }
                    }
                    else
                    {
                        hits = AddAreaDamage(player, request, WeaponAttackType, selectedTarget: target);
                        if (barrage)
                            foreach (var hit in hits)
                            {
                                var damage = hit.Effects[0];
                                damage.Value = (ushort)(damage.Value * 3 / 2);
                                hit.Effects[0] = damage;
                            }
                    }

                    RemoveStatus(player, barrage ? StatusId.纷乱箭 : StatusId.鹰眼);
                    break;
                case ActionId.毒咬箭:
                case ActionId.烈毒咬箭:
                case ActionId.风蚀箭:
                case ActionId.狂风蚀箭:
                case ActionId.伶牙俐齿:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    var poison = player.Level >= 64 ? StatusId.烈毒咬箭 : StatusId.毒咬箭;
                    var wind = player.Level >= 64 ? StatusId.狂风蚀箭 : StatusId.风蚀箭;
                    if (action == ActionId.伶牙俐齿)
                    {
                        if (TryGetStatus(target, poison, out _, player))
                            AddHoTDoT(player, target, effects, poison, 45, player.Level >= 64 ? (ushort)2000 : (ushort)1500);
                        if (TryGetStatus(target, wind, out _, player))
                            AddHoTDoT(player, target, effects, wind, 45, player.Level >= 64 ? (ushort)2500 : (ushort)2000);
                    }
                    else if (action == ActionId.毒咬箭 || action == ActionId.烈毒咬箭)
                        AddHoTDoT(player, target, effects, poison, 45, player.Level >= 64 ? (ushort)2000 : (ushort)1500);
                    else
                        AddHoTDoT(player, target, effects, wind, 45, player.Level >= 64 ? (ushort)2500 : (ushort)2000);
                    TryHawksEye(player, effects, 35);
                    AddWeaponCombo(effects, action);
                    break;
                case ActionId.九天连箭:
                case ActionId.失血箭:
                case ActionId.碎心箭:
                case ActionId.侧风诱导箭:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    AddDamage(effects, request, WeaponAttackType);
                    if (action == ActionId.九天连箭 && player.Level >= 68 &&
                        ((SongFlags)gauge.SongFlags & SongFlags.WanderersMinuet) != 0)
                        GainRepertoire(player, gauge);
                    break;
                case ActionId.死亡箭雨:
                case ActionId.绝峰箭:
                case ActionId.爆破箭:
                case ActionId.完美音调:
                case ActionId.共鸣箭:
                case ActionId.光明神的返场余音:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    var ready = action == ActionId.爆破箭 ? StatusId.爆破箭预备
                        : action == ActionId.共鸣箭 ? StatusId.共鸣箭预备
                        : action == ActionId.光明神的返场余音 ? StatusId.返场余音预备 : 0;
                    if (ready != 0 && !RequireStatus(player, request, ready))
                        return true;
                    if (action == ActionId.绝峰箭 && (byte)gauge.SoulVoice < 20 ||
                        action == ActionId.完美音调 && (byte)gauge.Repertoire == 0)
                    {
                        player.RejectActionResult(request, 572);
                        return true;
                    }

                    hits = AddAreaDamage(player, request, WeaponAttackType,
                        decayPercent: action == ActionId.绝峰箭 || action == ActionId.死亡箭雨 ? (byte)0 : (byte)50,
                        selectedTarget: target);
                    effects = hits.Length == 0 ? effects : hits[0].Effects;
                    var scale = GetDamageScale(action, gauge);
                    foreach (var hit in hits)
                    {
                        var damage = hit.Effects[0];
                        damage.Value = (ushort)(damage.Value * scale);
                        hit.Effects[0] = damage;
                    }
                    if (action == ActionId.绝峰箭)
                    {
                        if (player.Level >= 86 && (byte)gauge.SoulVoice >= 80)
                            AddSourceStatus(player, effects, StatusId.爆破箭预备, 10);
                        gauge.SoulVoice.Set(0);
                    }
                    if (action == ActionId.完美音调)
                        gauge.Repertoire.Set(0);
                    if (ready != 0)
                        RemoveStatus(player, ready);
                    break;
                case ActionId.后跃射击:
                    if (!TryGetEnemy(player, request, out target))
                        return true;
                    break;
                case ActionId.猛者强击:
                    AddSelfStatus(player, effects, StatusId.猛者强击, 20, effectParam: 15);
                    break;
                case ActionId.纷乱箭:
                    AddSourceStatus(player, effects, StatusId.纷乱箭, 10, effectParam: 2);
                    if (player.Level >= 96)
                        AddSourceStatus(player, effects, StatusId.共鸣箭预备, 30);
                    break;
                case ActionId.贤者的叙事谣:
                    StartSong(player, gauge, SongFlags.MagesBallad, SongFlags.MagesBalladCoda);
                    break;
                case ActionId.军神的赞美歌:
                    StartSong(player, gauge, SongFlags.ArmysPaeon, SongFlags.ArmysPaeonCoda);
                    break;
                case ActionId.放浪神的小步舞曲:
                    StartSong(player, gauge, SongFlags.WanderersMinuet, SongFlags.WanderersMinuetCoda);
                    break;
                case ActionId.战斗之声:
                case ActionId.行吟:
                case ActionId.大地神的抒情恋歌:
                case ActionId.光明神的最终乐章:
                    var buff = action == ActionId.战斗之声 ? StatusId.战斗之声
                        : action == ActionId.行吟 ? StatusId.行吟
                        : action == ActionId.大地神的抒情恋歌 ? StatusId.大地神的抒情恋歌 : StatusId.光明神的最终乐章;
                    var seconds = action == ActionId.行吟 || action == ActionId.大地神的抒情恋歌 ? 15 : 20;
                    ushort strength = action == ActionId.行吟 ? (ushort)(player.Level >= 98 ? 241 : 246)
                        : (ushort)(action == ActionId.战斗之声 ? 20 : 15);
                    if (action == ActionId.光明神的最终乐章)
                    {
                        var flags = (SongFlags)gauge.SongFlags;
                        var count = CountCoda(flags);
                        if (count == 0)
                        {
                            player.RejectActionResult(request, 572);
                            return true;
                        }
                        strength = (ushort)(count * 2);
                        gauge.RadiantFinaleCoda.Set(count);
                        gauge.SongFlags.Set(flags & ~CodaMask);
                    }

                    hits = CreateHits(GetPartyInRange(player, request));
                    foreach (var hit in hits)
                        AddTargetStatus(player, hit.Target, hit.Effects, buff, seconds, effectParam: strength);
                    if (action == ActionId.光明神的最终乐章)
                    {
                        AddSourceStatus(player, hits[0].Effects, StatusId.最终乐章_自身, 20);
                        if (player.Level >= 100)
                            AddSourceStatus(player, hits[0].Effects, StatusId.返场余音预备, 30);
                    }
                    break;
                case ActionId.光阴神的礼赞凯歌:
                    if (!TryGetPartyTarget(player, request, out target, allowSelf: true))
                        return true;
                    if (!AddDispel(target, effects))
                        AddTargetStatus(player, target, effects, StatusId.光阴神的礼赞凯歌, 30, effectParam: 10);
                    break;
                default:
                    return false;
            }

            ResolvePlayerAction(player, request, target, effects, hits);
            return true;
        }

        private void StartSong(Character player, BardGauge gauge, SongFlags song, SongFlags coda)
        {
            var flags = (SongFlags)gauge.SongFlags;
            if (player.Level >= 78 && song != SongFlags.ArmysPaeon)
            {
                var stacks = (flags & SongFlags.WanderersMinuet) == SongFlags.ArmysPaeon ? (byte)gauge.Repertoire : (byte)0;
                if (TryGetStatus(player, StatusId.军神的契约, out var ethos))
                {
                    stacks = (byte)ethos.Param;
                    RemoveStatus(player, StatusId.军神的契约);
                }
                if (stacks != 0)
                    ApplyStatus(player, StatusId.军神的加护, 10, stacks);
            }

            flags &= ~(SongFlags.WanderersMinuet | SongFlags.WanderersMinuetLastPlayed);
            if (player.Level >= 90)
                flags |= coda;
            gauge.SongFlags.Set(flags | song | (SongFlags)((byte)song << 2));
            gauge.SongTimer.Set(45000);
            gauge.Repertoire.Set(0);
            _nextRepertoire = 42000;
            RefreshSongBuff(player, song);
        }

        private static void RefreshSongBuff(Character player, SongFlags song)
        {
            var status = song == SongFlags.MagesBallad ? StatusId.贤者的叙事谣
                : song == SongFlags.ArmysPaeon ? StatusId.军神的赞美歌 : StatusId.放浪神的小步舞曲;
            var range = ActionArea.Circle(50);
            foreach (var member in GetPartyCandidates(player))
                if (range.Contains(member.Pos, player.Pos, player.Heading))
                    ApplyStatus(member, status, 5, source: player);
        }

        private static void GainRepertoire(Character player, BardGauge gauge)
        {
            var song = (SongFlags)gauge.SongFlags & SongFlags.WanderersMinuet;
            if (song == SongFlags.MagesBallad)
                ReduceCooldown(player.Level >= 92 ? ActionId.碎心箭 : ActionId.失血箭, 7.5f);
            else
                GainGauge(gauge.Repertoire, 1, song == SongFlags.ArmysPaeon ? 4 : 3);

            if (player.Level >= 80)
                GainGauge(gauge.SoulVoice, 5);

            player.ActorControl(Game.ActorControlCategory.BardRepertoireEffect);
        }

        private void TryHawksEye(Character player, List<ActionEffect> effects, int chance)
        {
            if (_random.Next(100) < chance)
                AddSourceStatus(player, effects, StatusId.鹰眼, 30);
        }

        private static double GetDamageScale(ActionId action, BardGauge gauge)
        {
            switch (action)
            {
                case ActionId.绝峰箭:
                    return (byte)gauge.SoulVoice / 100d;
                case ActionId.完美音调:
                    byte repertoire = gauge.Repertoire;
                    return repertoire == 3 ? 1 : (repertoire == 2 ? 220d : 100d) / 360;
                case ActionId.光明神的返场余音:
                    byte coda = gauge.RadiantFinaleCoda;
                    return coda == 3 ? 1 : (coda == 2 ? 800d : 700d) / 1100;
                default:
                    return 1;
            }
        }

        private static byte CountCoda(SongFlags flags)
            => (byte)(((flags & SongFlags.MagesBalladCoda) != 0 ? 1 : 0)
                + ((flags & SongFlags.ArmysPaeonCoda) != 0 ? 1 : 0)
                + ((flags & SongFlags.WanderersMinuetCoda) != 0 ? 1 : 0));
    }
}
