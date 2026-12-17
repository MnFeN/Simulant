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
using ActionRow = Lumina.Excel.Sheets.Action;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using static Simulant.Simulation.Runtime.PlayerActions.PlayerActionRules;

namespace Simulant.Simulation.Runtime.PlayerActions.Jobs
{
    [DevState(Job.PCT, DevState.Unchecked)]
    internal sealed class PictomancerActions : JobActionsBase<PictomancerActions, PictomancerGauge, PictomancerActions.ActionId, PictomancerActions.StatusId>
    {
        internal enum ActionId : uint
        {
            火炎之红 = 34650,
            疾风之绿 = 34651,
            流水之蓝 = 34652,
            冰结之蓝青 = 34653,
            飞石之纯黄 = 34654,
            闪雷之品红 = 34655,
            烈炎之红 = 34656,
            烈风之绿 = 34657,
            激水之蓝 = 34658,
            冰冻之蓝青 = 34659,
            坚石之纯黄 = 34660,
            震雷之品红 = 34661,
            神圣之白 = 34662,
            彗星之黑 = 34663,
            绒球彩绘 = 34664,
            翅膀彩绘 = 34665,
            兽爪彩绘 = 34666,
            尖牙彩绘 = 34667,
            重锤彩绘 = 34668,
            星空彩绘 = 34669,
            绒球构想 = 34670,
            翅膀构想 = 34671,
            兽爪构想 = 34672,
            尖牙构想 = 34673,
            重锤构想 = 34674,
            星空构想 = 34675,
            莫古力激流 = 34676,
            马蒂恩惩罚 = 34677,
            重锤敲章 = 34678,
            重锤掠刷 = 34679,
            重锤抛光 = 34680,
            天星棱光 = 34681,
            天星棱光治疗 = 34682,
            减色混合 = 34683,
            速涂 = 34684,
            坦培拉涂层 = 34685,
            油性坦培拉涂层 = 34686,
            彩虹点滴 = 34688
        }

        internal enum StatusId : ushort
        {
            减色混合 = 3674,
            以太色调 = 3675,
            以太色调II = 3676,
            彩虹点滴效果提高 = 3679,
            重锤连击 = 3680,
            天星棱光预备 = 3681,
            速涂 = 3684,
            星空构想 = 3685,
            坦培拉涂层 = 3686,
            油性坦培拉涂层 = 3687,
            绘灵幻景 = 3688,
            绘画装置 = 3689,
            减色混合预备 = 3690,
            色调反转 = 3691
        }

        private const CanvasFlags CreatureCanvases = CanvasFlags.Pom | CanvasFlags.Wing | CanvasFlags.Claw | CanvasFlags.Maw;
        private const CreatureFlags CreatureDepictions = CreatureFlags.Pom | CreatureFlags.Wings | CreatureFlags.Claw;
        private const float StarryFieldRadius = 8f;
        private const float StarryFieldDuration = 20f;
        private const string StarryFieldCircle = "s5p5_general_blue_01e1";
        private const byte MagicAttack = 5;

        protected override IReadOnlyDictionary<(ActionId, StatusId), StatusDelayInfo> ActionStatusDelays { get; } =
            new Dictionary<(ActionId, StatusId), StatusDelayInfo>
            {
                [(ActionId.火炎之红, StatusId.以太色调)] = 0,
                [(ActionId.疾风之绿, StatusId.以太色调II)] = 0,
                [(ActionId.冰结之蓝青, StatusId.以太色调)] = 0,
                [(ActionId.飞石之纯黄, StatusId.以太色调II)] = 0,
                [(ActionId.烈炎之红, StatusId.以太色调)] = 0,
                [(ActionId.烈风之绿, StatusId.以太色调II)] = 0,
                [(ActionId.冰冻之蓝青, StatusId.以太色调)] = 0,
                [(ActionId.坚石之纯黄, StatusId.以太色调II)] = 0,
                [(ActionId.重锤构想, StatusId.重锤连击)] = 0,
                [(ActionId.星空构想, StatusId.星空构想)] = 0,
                [(ActionId.星空构想, StatusId.天星棱光预备)] = 0,
                [(ActionId.速涂, StatusId.速涂)] = 0,
                [(ActionId.坦培拉涂层, StatusId.坦培拉涂层)] = 0,
                [(ActionId.油性坦培拉涂层, StatusId.油性坦培拉涂层)] = 0
            };

        protected override IReadOnlyDictionary<ActionId, float> SpecialAnimationLocks { get; } =
            new Dictionary<ActionId, float>
            {
                [ActionId.速涂] = 0.8f,
            };

        private PictomancerActions()
        {
        }

        internal override void OnSimStart() => ResetGauge();

        internal override void OnSimEnd(bool canWritePlayerState)
        {
            if (canWritePlayerState)
                GameInterop.Connection.RunInFrame(ResetGauge);
        }

        internal override void OnUpdate(Character player)
        {
            if (Entities.TryGetGroundEffect(player, ActionId.星空构想, out var field))
                UpdateInspirationForPlayer(player, field.Contains(player));
        }

        private void ResetGauge()
        {
            var gauge = GetGauge();
            SetGauge(gauge, ReadGauge(gauge), default);
        }

        private static byte HammerCapacity(byte level) => level >= 86 ? (byte)3 : (byte)1;

        protected override bool? BuildAction(ActionEffects main, ActionEffectPackets packets)
        {
            var action = (ActionId)main.ActionId;
            if (action == ActionId.天星棱光治疗 || !Enum.IsDefined(typeof(ActionId), action))
                return null;

            var player = main.Caster;
            var request = main.Request;
            var row = GetAction(request);
            var target = player;
            if (row.Range > 0 && !TryGetEnemyInRange(player, request, out target))
                return false;

            var gauge = GetGauge();
            var before = ReadGauge(gauge);
            var after = before;
            int mpCost;
            // Action 表以类型 96 或 92 保存绘灵色魔法的魔力消耗，每单位为 100 MP。
            if (row.PrimaryCostType == 96 || row.PrimaryCostType == 92)
            {
                mpCost = row.PrimaryCostValue * 100;
                if (player.MP < mpCost)
                    return Reject(player, request, 568);
            }
            else if (!TryGetMpCost(player, request, out mpCost))
                return false;

            var hits = AddHits(main, target, row);
            // 来源效果随第一个目标槽发送。范围打空时没有目标槽，不获得这些状态。
            var slot = hits.Length == 0 ? null : hits[0].Target;
            var subtractive = HasStatus(player, StatusId.减色混合);

            if (action >= ActionId.火炎之红 && action <= ActionId.震雷之品红)
            {
                var color = (int)(action - ActionId.火炎之红) % 6;
                var step = color % 3;
                var hues = HasStatus(player, StatusId.以太色调II) ? 2 : HasStatus(player, StatusId.以太色调) ? 1 : 0;
                if (subtractive != (color >= 3) || hues != step)
                    return Reject(player, request, 572);

                if (step == 0)
                    AddReadyStatus(main, slot, StatusId.以太色调, 30);
                else if (step == 1)
                {
                    RemoveStatus(player, StatusId.以太色调);
                    AddReadyStatus(main, slot, StatusId.以太色调II, 30);
                }
                else
                {
                    RemoveStatus(player, StatusId.以太色调II);
                    if (player.Level >= 80)
                        after.Paint = (byte)Math.Min(5, before.Paint + 1);
                    if (!subtractive && player.Level >= 60)
                        after.Palette = (byte)Math.Min(100, before.Palette + 25);
                }

                if (subtractive)
                    ConsumeStatusStack(player, StatusId.减色混合);
                ConsumeInspiration(main, slot);
            }
            else
            {
                switch (action)
                {
                    case ActionId.神圣之白:
                    case ActionId.彗星之黑:
                        var black = action == ActionId.彗星之黑;
                        if (before.Paint == 0 || black != HasStatus(player, StatusId.色调反转))
                            return Reject(player, request, 572);
                        after.Paint--;
                        if (black)
                            RemoveStatus(player, StatusId.色调反转);
                        ConsumeInspiration(main, slot);
                        break;
                    case ActionId.减色混合:
                        var free = HasStatus(player, StatusId.减色混合预备);
                        if (subtractive || (!free && before.Palette < row.PrimaryCostValue))
                            return Reject(player, request, 572);
                        if (free)
                            RemoveStatus(player, StatusId.减色混合预备);
                        else
                            after.Palette = (byte)(before.Palette - row.PrimaryCostValue);
                        main.AddStatus(slot, StatusId.减色混合, 9999, param: 3, atSource: true);
                        if (player.Level >= 90 && !HasStatus(player, StatusId.色调反转))
                            main.AddStatus(slot, StatusId.色调反转, 9999, atSource: true);
                        break;
                    case ActionId.绒球彩绘:
                    case ActionId.翅膀彩绘:
                    case ActionId.兽爪彩绘:
                    case ActionId.尖牙彩绘:
                        var motif = (CanvasFlags)(1 << (int)(action - ActionId.绒球彩绘));
                        if ((before.Canvases & CreatureCanvases) != 0)
                            return Reject(player, request, 572);
                        after.Canvases |= motif;
                        break;
                    case ActionId.重锤彩绘:
                        if ((before.Canvases & CanvasFlags.Weapon) != 0)
                            return Reject(player, request, 572);
                        after.Canvases |= CanvasFlags.Weapon;
                        break;
                    case ActionId.星空彩绘:
                        if ((before.Canvases & CanvasFlags.Landscape) != 0 || HasStatus(player, StatusId.星空构想))
                            return Reject(player, request, 572);
                        after.Canvases |= CanvasFlags.Landscape;
                        break;
                    case ActionId.绒球构想:
                    case ActionId.翅膀构想:
                    case ActionId.兽爪构想:
                    case ActionId.尖牙构想:
                        // 生物构想的技能表消耗值就是所需画布位。
                        var creature = (CanvasFlags)row.PrimaryCostValue;
                        if ((before.Canvases & creature) == 0)
                            return Reject(player, request, 572);
                        after.Canvases &= ~creature;
                        if (action == ActionId.尖牙构想)
                            after.Depictions = CreatureFlags.MadeenPortrait;
                        else
                        {
                            // 绒球、翅膀和兽爪在两个字段中使用相同的位。
                            after.Depictions |= (CreatureFlags)creature;
                            if (action == ActionId.翅膀构想)
                                after.Depictions = player.Level >= 96
                                    ? (after.Depictions & CreatureDepictions) | CreatureFlags.MooglePortait
                                    : CreatureFlags.MooglePortait;
                        }
                        break;
                    case ActionId.莫古力激流:
                    case ActionId.马蒂恩惩罚:
                        var portrait = action == ActionId.莫古力激流 ? CreatureFlags.MooglePortait : CreatureFlags.MadeenPortrait;
                        if ((before.Depictions & portrait) == 0)
                            return Reject(player, request, 572);
                        after.Depictions &= ~portrait;
                        break;
                    case ActionId.重锤构想:
                        if ((before.Canvases & CanvasFlags.Weapon) == 0 || HasStatus(player, StatusId.重锤连击))
                            return Reject(player, request, 572);
                        after.Canvases &= ~CanvasFlags.Weapon;
                        main.AddStatus(slot, StatusId.重锤连击, 30, param: HammerCapacity(player.Level), atSource: true);
                        main.AddCombo(slot);
                        break;
                    case ActionId.重锤敲章:
                    case ActionId.重锤掠刷:
                    case ActionId.重锤抛光:
                        var hammerStep = (int)(action - ActionId.重锤敲章);
                        var expectedStacks = HammerCapacity(player.Level) - hammerStep;
                        if (expectedStacks <= 0 || GetStacks(player, StatusId.重锤连击) != expectedStacks)
                            return Reject(player, request, 572);
                        ConsumeStatusStack(player, StatusId.重锤连击);
                        if (slot != null)
                            main.AddCombo(slot, succeeded: hammerStep > 0);
                        break;
                    case ActionId.星空构想:
                        if ((before.Canvases & CanvasFlags.Landscape) == 0 || !player.Native.InCombat.Get())
                            return Reject(player, request, 572);
                        after.Canvases &= ~CanvasFlags.Landscape;
                        ConferStarryMuse(main, hits);
                        main.AfterResolution = _ => PlaceStarryField(player, request);
                        break;
                    case ActionId.天星棱光:
                        if (!RequireStatus(player, request, StatusId.天星棱光预备))
                            return false;
                        RemoveStatus(player, StatusId.天星棱光预备);
                        ConsumeInspiration(main, slot);
                        // 天星棱光主效果结算后，再单独结算治疗。
                        main.AfterResolution = resolvedAt =>
                            Entities.Scheduler.Schedule(resolvedAt + 1.252, () => Resolve天星棱光治疗(player, target), "结算天星棱光治疗");
                        break;
                    case ActionId.彩虹点滴:
                        after.Paint = (byte)Math.Min(5, before.Paint + 1);
                        if (request.CastProc == ActionManager.CastTimeProc.RainbowBright)
                            RemoveStatus(player, StatusId.彩虹点滴效果提高);
                        break;
                    case ActionId.速涂:
                        if (player.Level >= 84)
                            main.AddStatus(slot, StatusId.速涂, 5, param: 30, atSource: true);
                        break;
                    case ActionId.坦培拉涂层:
                        main.AddStatus(slot, StatusId.坦培拉涂层, 10, breaksOnDamage: true, atSource: true);
                        break;
                    case ActionId.油性坦培拉涂层:
                        if (!RequireStatus(player, request, StatusId.坦培拉涂层))
                            return false;
                        RemoveStatus(player, StatusId.坦培拉涂层);
                        foreach (var hit in hits)
                            main.AddStatus(hit.Target, StatusId.油性坦培拉涂层, 10, breaksOnDamage: true);
                        break;
                }
            }

            SetGauge(gauge, before, after);
            ChangeMp(player, -mpCost);
            main.AnimationTarget = target;
            return true;
        }

        protected override void OnStatusBroken(Character player, Character holder, StatusId status)
        {
            // 坦培拉涂层被完全击破时缩短其冷却，油性涂层只按施放者自身的护盾计算。
            if (status == StatusId.坦培拉涂层)
                ReduceCooldown(ActionId.坦培拉涂层, 60);
            else if (status == StatusId.油性坦培拉涂层 && holder.Identity == player.Identity)
                ReduceCooldown(ActionId.坦培拉涂层, 30);
        }

        /// <summary>在第一个目标槽附加自身状态。范围打空时不获得。</summary>
        private static void AddReadyStatus(ActionEffects packet, Character slot, StatusId status, float seconds)
        {
            if (slot != null)
                packet.AddStatus(slot, status, seconds, atSource: true);
        }

        /// <summary>在结算包中登记本次技能的目标槽及伤害，返回登记的目标槽。</summary>
        private static (Character Target, List<ActionEffect> Effects)[] AddHits(ActionEffects packet, Character target, ActionRow row)
        {
            var player = packet.Caster;
            var request = packet.Request;
            if (target.Identity == player.Identity && row.EffectRange > 0)
            {
                // 来源自己始终是第一项，以便合并星空构想的职业触发状态。
                var partyHits = CreateHits(GetPartyInRange(player, request, firstTarget: player));
                packet.AddHits(partyHits);
                return partyHits;
            }

            var action = (ActionId)request.ActionId;
            if (row.EffectRange == 0)
            {
                if (row.Range > 0)
                    packet.AddDamage(target, MagicAttack);
                return new[] { (target, packet.EffectsFor(target)) };
            }

            var hits = AddAreaDamage(player, request, MagicAttack, decayPercent: GetDamageFalloff(action), selectedTarget: target);
            if (action >= ActionId.重锤敲章 && action <= ActionId.重锤抛光)
            {
                foreach (var hit in hits)
                {
                    // 伤害标志 0x60 表示暴击且直击。
                    var damage = hit.Effects[0];
                    damage.Param0 = 0x60;
                    hit.Effects[0] = damage;
                }
            }
            packet.AddHits(hits);
            return hits;
        }

        private static byte GetDamageFalloff(ActionId action)
        {
            switch (action)
            {
                case ActionId.神圣之白:
                case ActionId.彗星之黑:
                    return 65;
                case ActionId.绒球构想:
                case ActionId.翅膀构想:
                case ActionId.兽爪构想:
                case ActionId.尖牙构想:
                case ActionId.莫古力激流:
                case ActionId.马蒂恩惩罚:
                case ActionId.重锤敲章:
                case ActionId.重锤掠刷:
                case ActionId.重锤抛光:
                case ActionId.天星棱光:
                    return 70;
                case ActionId.彩虹点滴:
                    return 85;
                default:
                    return 0;
            }
        }

        private static void ConferStarryMuse(ActionEffects packet, (Character Target, List<ActionEffect> Effects)[] hits)
        {
            var player = packet.Caster;
            foreach (var hit in hits)
                packet.AddStatus(hit.Target, StatusId.星空构想, StarryFieldDuration, effectParam: 5);
            var first = hits[0].Target;
            packet.AddStatus(first, StatusId.减色混合预备, 30, atSource: true);
            if (player.Level >= 82)
                packet.AddStatus(first, StatusId.绘灵幻景, 30, param: 5, atSource: true);
            if (player.Level >= 100)
                packet.AddStatus(first, StatusId.天星棱光预备, 20, atSource: true);
        }

        private static void PlaceStarryField(Character player, ActionRequest request)
        {
            var field = Entities.PlaceGroundEffect(player, request, StarryFieldDuration, ActionArea.Circle(StarryFieldRadius),
                onExpire: effect => RemoveInspiration(effect.Source));
            field.HasVfx = true;
            try
            {
                VfxManager.ShowOmen(StarryFieldCircle, field.Position, field.Heading,
                    new Vector3(StarryFieldRadius, StarryFieldRadius, 1), StarryFieldDuration, field);
            }
            catch (InvalidOperationException error)
            {
                PluginHost.Instance.LogWarning("星空构想范围特效未能播放：" + error.Message);
            }
            UpdateInspirationForPlayer(player, field.Contains(player));
        }

        private static void UpdateInspirationForPlayer(Character player, bool inside)
        {
            if (!inside || !HasStatus(player, StatusId.绘灵幻景))
            {
                RemoveInspiration(player);
                return;
            }

            if (!TryGetStatus(player, StatusId.绘画装置, out var device) || device.RemainingTime < 0.5f)
                ApplyStatus(player, StatusId.绘画装置, 5);
        }

        private static void RemoveInspiration(Character player)
            => RemoveStatus(player, StatusId.绘画装置);

        private static void ConsumeInspiration(ActionEffects packet, Character slot)
        {
            var player = packet.Caster;
            if (!Entities.TryGetGroundEffect(player, ActionId.星空构想, out var field) || !field.Contains(player))
                return;

            var stacks = GetStacks(player, StatusId.绘灵幻景);
            if (stacks == 0)
                return;
            ConsumeStatusStack(player, StatusId.绘灵幻景);
            if (stacks == 1)
            {
                RemoveInspiration(player);
                if (player.Level >= 92)
                    AddReadyStatus(packet, slot, StatusId.彩虹点滴效果提高, 30);
            }
        }

        private static void Resolve天星棱光治疗(Character player, Character target)
        {
            if (!player.IsAlive || !target.IsAlive || player.HP == 0)
                return;

            var area = ActionArea.FromAction((uint)ActionId.天星棱光治疗);
            var center = target.Pos;
            var hits = CreateHits(GetPartyInRange(player, area, center));
            if (hits.Length == 0)
                return;
            foreach (var hit in hits)
                AddHealing(hit.Effects, 10000);
            Entities.ResolveActionResults(player, null, target, ActionId.天星棱光治疗, hits);
        }

        private static ushort GetStacks(Character player, StatusId status)
            => TryGetStatus(player, status, out var current) ? current.Param : (ushort)0;

        private static (byte Palette, byte Paint, CanvasFlags Canvases, CreatureFlags Depictions) ReadGauge(PictomancerGauge gauge)
            => (gauge.PalleteGauge.Get(), gauge.Paint.Get(), gauge.CanvasFlags.Get(), gauge.CreatureFlags.Get());

        private static void SetGauge(PictomancerGauge gauge,
            (byte Palette, byte Paint, CanvasFlags Canvases, CreatureFlags Depictions) before,
            (byte Palette, byte Paint, CanvasFlags Canvases, CreatureFlags Depictions) after)
        {
            if (before.Palette != after.Palette)
                gauge.PalleteGauge.Set(after.Palette);
            if (before.Paint != after.Paint)
                gauge.Paint.Set(after.Paint);
            if (before.Canvases != after.Canvases)
                gauge.CanvasFlags.Set(after.Canvases);
            if (before.Depictions != after.Depictions)
                gauge.CreatureFlags.Set(after.Depictions);
        }

        private static bool Reject(Character player, ActionRequest request, uint message)
        {
            player.RejectActionResult(request, message);
            return false;
        }
    }
}
