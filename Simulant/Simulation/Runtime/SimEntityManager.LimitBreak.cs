using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Party;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime.PlayerActions;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ActionRow = Lumina.Excel.Sheets.Action;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using ClassJob = Lumina.Excel.Sheets.ClassJob;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using static Simulant.Utils.Maths;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimEntityManager
    {
        internal enum LimitBreakActionId : uint
        {
            铜墙铁盾 = 197, // 坦克 1
            坚守要塞 = 198, // 坦克 2
            终极堡垒 = 199, // 骑士 3
            原初大地 = 4240, // 战士 3
            暗黑之力 = 4241, // 黑骑 3
            灵魂之青 = 17105, // 绝枪 3

            治愈微风 = 206, // 治疗 1
            大地气息 = 207, // 治疗 2
            生命鼓动 = 208, // 白魔 3
            天使之羽 = 4247, // 学者 3
            星天开门 = 4248, // 占星 3
            术道恒久 = 24859, // 贤者 3

            勇猛烈斩 = 200, // 近战 1
            刀光剑舞 = 201, // 近战 2
            最终天堂 = 202, // 武僧 3
            苍穹龙炎 = 4242, // 龙骑 3
            月遁血祭 = 4243, // 忍者 3
            生者必灭 = 7861, // 武士 3
            终结时刻 = 24858, // 钐镰 3
            吞世巨蛇 = 34866, // 蝰蛇 3

            冲天怒射 = 4238, // 远敏 1
            亡命暴徒 = 4239, // 远敏 2
            射手天箭 = 4244, // 诗人 3
            卫星光束 = 4245, // 机工 3
            红舞华莲 = 17106, // 舞者 3

            苍穹破碎 = 203, // 法系 1
            星体风暴 = 204, // 法系 2
            陨石流星 = 205, // 黑魔 3
            万亿核爆 = 4246, // 召唤 3
            赤红灾变 = 7862, // 赤魔 3
            赋彩幻想 = 34867 // 画家 3
        }

        // 坦克极限技结算时写入确认包的减伤状态参数，时长单位为秒。
        private static readonly IReadOnlyDictionary<LimitBreakActionId, (ushort Status, float Duration, ushort EffectParam)> TankLimitBreakEffects =
            new Dictionary<LimitBreakActionId, (ushort Status, float Duration, ushort EffectParam)>
            {
                [LimitBreakActionId.铜墙铁盾] = (194, 10, 0xEC),
                [LimitBreakActionId.坚守要塞] = (195, 12, 0xD8),
                [LimitBreakActionId.终极堡垒] = (196, 8, 0xB0),
                [LimitBreakActionId.原初大地] = (863, 8, 0xB0),
                [LimitBreakActionId.暗黑之力] = (864, 8, 0xB0),
                [LimitBreakActionId.灵魂之青] = (1931, 8, 0xB0)
            };

        private const byte LimitBreakReviveEffectType = 0x32;

        /// <summary>极限技结算包的动画锁时长，单位为秒。</summary>
        private static readonly IReadOnlyDictionary<LimitBreakActionId, float> LimitBreakAnimationLocks =
            new Dictionary<LimitBreakActionId, float>
            {
                [LimitBreakActionId.铜墙铁盾] = 1.93f,
                [LimitBreakActionId.坚守要塞] = 3.86f,
                [LimitBreakActionId.终极堡垒] = 3.86f,
                [LimitBreakActionId.原初大地] = 3.86f,
                [LimitBreakActionId.暗黑之力] = 3.86f,
                [LimitBreakActionId.灵魂之青] = 3.86f,

                [LimitBreakActionId.治愈微风] = 2.1f,
                [LimitBreakActionId.大地气息] = 5.13f,
                [LimitBreakActionId.生命鼓动] = 8.1f,
                [LimitBreakActionId.天使之羽] = 8.1f,
                [LimitBreakActionId.星天开门] = 8.1f,
                [LimitBreakActionId.术道恒久] = 8.1f,

                [LimitBreakActionId.勇猛烈斩] = 3.86f,
                [LimitBreakActionId.刀光剑舞] = 3.86f,
                [LimitBreakActionId.最终天堂] = 3.7f,
                [LimitBreakActionId.苍穹龙炎] = 3.7f,
                [LimitBreakActionId.月遁血祭] = 3.7f,
                [LimitBreakActionId.生者必灭] = 3.7f,
                [LimitBreakActionId.终结时刻] = 3.7f,
                [LimitBreakActionId.吞世巨蛇] = 3.7f,

                [LimitBreakActionId.冲天怒射] = 3.1f,
                [LimitBreakActionId.亡命暴徒] = 3.1f,
                [LimitBreakActionId.射手天箭] = 3.7f,
                [LimitBreakActionId.卫星光束] = 3.7f,
                [LimitBreakActionId.红舞华莲] = 3.7f,

                [LimitBreakActionId.苍穹破碎] = 3.1f,
                [LimitBreakActionId.星体风暴] = 5.1f,
                [LimitBreakActionId.陨石流星] = 8.1f,
                [LimitBreakActionId.万亿核爆] = 8.1f,
                [LimitBreakActionId.赤红灾变] = 8.1f,
                [LimitBreakActionId.赋彩幻想] = 8.1f,
            };

        private const uint LimitBreakBarUnits = 10000;
        private const double LimitBreakChargeInterval = 3;
        private const uint LimitBreakChargeUnits = 220;
        private SimActor _limitBreakPlayer;
        private uint[] _limitBreakActions;
        private uint _limitBreakBars;
        private uint _limitBreakUnits;
        private bool _limitBreakPending;
        private uint _lastLimitBreakAction;
        private ushort _tankLimitBreakStatus;
        private SimScheduledAction _limitBreakChargeTick;

        /// <summary>战斗中默认自然充能。过场可暂时关闭，开关不影响机制直接补充量表。</summary>
        internal bool LimitBreakAutoChargeEnabled { get; set; } = true;

        internal static uint[] LimitBreakActions(ClassJob job)
            => new[] { job.LimitBreak1.RowId, job.LimitBreak2.RowId, job.LimitBreak3.RowId };

        internal static bool IsTankJob(Job job)
            => GameDataService.Instance.GetSheet<ClassJob>().TryGetRow((uint)job, out var row) && row.Role == 1;

        /// <summary>极限技实际结算并扣除量表后，通知本场机制施法者、等级、技能编号和命中实体。</summary>
        internal event Action<SimActor, int, uint, IReadOnlyList<SimActor>> LimitBreakResolved;

        internal bool TankLimitBreakActive
        {
            get
            {
                lock (_gate)
                {
                    if (_tankLimitBreakStatus == 0)
                        return false;

                    var now = _scheduler.ElapsedSeconds;
                    return Party.All(actor => _statuses.Any(status => status.Participant == actor &&
                        status.StatusId == _tankLimitBreakStatus && status.ExpiresAt > now));
                }
            }
        }

        internal void ShowLimitBreakGauge(SimActor player, uint bars, uint units)
        {
            if (bars < 1 || bars > 3)
                throw new ArgumentOutOfRangeException(nameof(bars), "极限技量表需有一至三格。");

            lock (_gate)
            {
                EnsureAcceptingEntities();
                _limitBreakPlayer = player;
                _limitBreakActions = LimitBreakActions(GameDataService.Instance.GetSheet<ClassJob>().GetRow((uint)player.Job));
                _limitBreakBars = bars;
                _limitBreakUnits = Math.Min(units, bars * LimitBreakBarUnits);
                PublishLimitBreakGauge();
                QueueLimitBreakCharge();
            }
        }

        private void QueueLimitBreakCharge()
        {
            if (_limitBreakChargeTick != null || _limitBreakPlayer?.IsActive != true || !_behaviors.InCombat)
                return;

            SimScheduledAction tick = null;
            tick = _scheduler.ScheduleRelativeToNode(LimitBreakChargeInterval, () => ChargeLimitBreak(tick), "极限技槽自然充能");
            _limitBreakChargeTick = tick;
        }

        private void ChargeLimitBreak(SimScheduledAction tick)
        {
            lock (_gate)
            {
                if (!ReferenceEquals(_limitBreakChargeTick, tick))
                    return;

                _limitBreakChargeTick = null;
                if (!_acceptingEntities || !_scheduler.IsRunning || !_behaviors.InCombat)
                    return;

                if (LimitBreakAutoChargeEnabled)
                    GainLimitBreak(LimitBreakChargeUnits);
                QueueLimitBreakCharge();
            }
        }

        private void StopLimitBreakCharge()
        {
            _limitBreakChargeTick?.Cancel();
            _limitBreakChargeTick = null;
        }

        internal void GainLimitBreak(uint units, uint presentation = 0)
        {
            lock (_gate)
            {
                if (_limitBreakPlayer?.IsActive != true)
                    return;
                var gained = Math.Min(units, _limitBreakBars * LimitBreakBarUnits - _limitBreakUnits);
                if (gained == 0 && presentation == 0)
                    return;
                _limitBreakUnits += gained;
                PublishLimitBreakGauge(presentation);
            }
        }

        private void PublishLimitBreakGauge(uint presentation = 0)
            => _limitBreakPlayer.ActorControlSelf(ActorControlCategory.LimitBreakGauge,
                _limitBreakBars, _limitBreakUnits, LimitBreakBarUnits, presentation);

        internal uint GetLimitBreakActionId(ActionRequest request)
        {
            lock (_gate)
                return GetRequestedLimitBreak(request);
        }

        private uint GetRequestedLimitBreak(ActionRequest request)
        {
            if (_limitBreakActions == null)
                return 0;

            // 通用动作 3 根据当前量表选择技能，选点或普通技能路径也可能直接带对应级别的技能编号。
            if (request.ActionType == ActionType.GeneralAction && request.ActionId == 3)
            {
                var level = (int)(_limitBreakUnits / LimitBreakBarUnits);
                return level > 0 ? _limitBreakActions[level - 1] : 0;
            }
            return request.ActionType == ActionType.Action && _limitBreakActions.Contains(request.ActionId) ? request.ActionId : 0;
        }

        internal bool TryUseLimitBreak(Character player, ActionRequest request)
        {
            lock (_gate)
            {
                var action = GetRequestedLimitBreak(request);
                if (action == 0)
                    return false;

                if (_limitBreakPlayer?.Entity.Identity != player.Identity || !QueueLimitBreak(_limitBreakPlayer, action, 1, request))
                    player.RejectActionResult(request, 582);
                return true;
            }
        }

        /// <summary>让假队员对指定敌人或地面坐标使用极限技，省略目标时沿用当前选中目标。</summary>
        internal bool UsePartyLimitBreak(SimActor actor, int requiredLevel, SimActor target = null, Vector3? point = null)
        {
            lock (_gate)
                return QueueLimitBreak(actor, 0, requiredLevel, selected: target, ground: point);
        }

        private bool QueueLimitBreak(SimActor source, uint requestedAction, int requiredLevel, ActionRequest request = null,
            SimActor selected = null, Vector3? ground = null)
        {
            var level = (int)(_limitBreakUnits / LimitBreakBarUnits);
            if (!_acceptingEntities || !_scheduler.IsRunning || _limitBreakPending || level < requiredLevel ||
                source?.IsActive != true || source.Entity.Hp == 0 || !Party.Contains(source))
                return false;

            var data = GameDataService.Instance;
            var job = data.GetSheet<ClassJob>().GetRow((uint)source.Job);
            var id = LimitBreakActions(job)[level - 1];
            if (id == 0 || requestedAction != 0 && requestedAction != id ||
                request == null && source.Entity.AreActionsLocked() ||
                source == _limitBreakPlayer && source.HasPendingAction)
                return false;

            var action = data.GetSheet<ActionRow>().GetRow(id);
            var hostile = action.CanTargetHostile || action.TargetArea;
            // 地面极限技有明确落点时，不绑定选中目标。读条中敌人消失也应在原地结算。
            ground = action.TargetArea ? request?.GroundPosition ?? ground : null;
            SimActor target = source;
            if (hostile && !ground.HasValue)
            {
                var enemies = _partyEnmity.Keys.Where(actor => actor.IsActive && actor.Entity.Hp != 0 && actor.Entity.IsTargetable).ToArray();
                if (request != null)
                    target = enemies.FirstOrDefault(actor => request.TargetId == actor.Id);
                else if (selected != null)
                    target = enemies.FirstOrDefault(actor => actor == selected);
                else
                {
                    var softTarget = SimPartyService.GetSelectedTarget(preferSoftTarget: true);
                    var hardTarget = SimPartyService.GetSelectedTarget();
                    target = enemies.FirstOrDefault(actor => actor.Address == softTarget) ??
                        enemies.FirstOrDefault(actor => actor.Address == hardTarget) ?? enemies.FirstOrDefault();
                }
                if (target == null)
                    return false;
            }

            _scheduler.ScheduleAfter(0, () => BeginLimitBreak(source, target, action, level, hostile, request, ground), "开始模拟极限技");
            _limitBreakPending = true;
            return true;
        }

        private void BeginLimitBreak(SimActor source, SimActor target, ActionRow action, int level, bool hostile,
            ActionRequest request, Vector3? ground)
        {
            lock (_gate)
            {
                if (!source.IsActive || source.Entity.Hp == 0 ||
                    hostile && !ground.HasValue && (!target.IsActive || target.Entity.Hp == 0 || !target.Entity.IsTargetable))
                {
                    _limitBreakPending = false;
                    return;
                }

                if (request != null && source.Entity.AreActionsLocked())
                {
                    _limitBreakPending = false;
                    source.Entity.RejectActionResult(request, 572);
                    return;
                }

                var point = ground ?? target.Pos3D;
                var facing = request?.Facing ?? (hostile ? (float)(new Vector2(point.X, point.Y) - source.Pos).Heading() : source.Heading);
                var duration = SimActor.CastDuration(action.Cast100ms);
                if (request != null || duration <= 0)
                {
                    FinishLimitBreak(source, target, action, level, point, facing, hostile, request);
                    return;
                }

                var player = _limitBreakPlayer;
                _lastLimitBreakAction = action.RowId;
                player.ActorControl(ActorControlCategory.LimitBreakStart, action.RowId, source == player ? 0u : 1u);
                var cast = new ActionDef(action.RowId).Duration(duration);
                if (action.TargetArea)
                    source.BeginCastUntargeted(cast, point, facing);
                else
                    source.BeginCast(cast, target, facing);

                _scheduler.ScheduleRelativeToNode(duration + 0.3,
                    () => FinishLimitBreak(source, target, action, level, point, facing, hostile), "模拟极限技结算");
            }
        }

        private void FinishLimitBreak(SimActor source, SimActor target, ActionRow action, int level, Vector3 point, float heading,
            bool hostile, ActionRequest request = null)
        {
            lock (_gate)
            {
                _limitBreakPending = false;
                if (!source.IsActive || source.Entity.Hp == 0 ||
                    hostile && !action.TargetArea && (!target.IsActive || target.Entity.Hp == 0 || !target.Entity.IsTargetable))
                {
                    _limitBreakPlayer.ActorControl(ActorControlCategory.EndLimitBreakHud, action.RowId);
                    return;
                }

                var animationLock = LimitBreakAnimationLocks[(LimitBreakActionId)action.RowId];
                var resolvedAt = _scheduler.ElapsedSeconds;
                var statuses = new List<ActionStatus>();
                var hits = hostile ? BuildDamageLimitBreakHits(source, target, action, point, heading) :
                    BuildPartyLimitBreakHits(source, action, level, statuses);
                ResolveActionResults(source.Entity, request, action.TargetArea ? null : target.Entity, action.RowId,
                    hits, animationLock, action.TargetArea ? (Vector3?)point : null, resolvedAt, heading, statuses: statuses);

                if (source == _limitBreakPlayer)
                    source.Entity.PlayBlendTimeline((ushort)action.AnimationEnd.RowId);

                _limitBreakUnits = 0;
                _lastLimitBreakAction = action.RowId;
                // 同帧扣槽并通知 HUD 开始闪烁，倒计时结束后由客户端显示最新量表。
                // 已核对不同 LB 技能时长均符合下述公式。
                var hudTenths = (uint)Math.Floor(animationLock * 10 - 1);
                var player = _limitBreakPlayer;
                GameInterop.Connection.RunInFrame(() =>
                {
                    PublishLimitBreakGauge();
                    player.ActorControl(ActorControlCategory.LimitBreakPartyStart, action.RowId, player == source ? 0u : 1u, hudTenths);
                });
                foreach (var member in Party.Where(member => member != player && member.IsActive))
                    member.ActorControl(ActorControlCategory.LimitBreakPartyStart, action.RowId, member == source ? 0u : 1u, hudTenths);

                LimitBreakResolved?.Invoke(source, level, action.RowId, hits.Select(hit => _actors[hit.Target.Identity]).ToArray());
            }
        }

        private static bool TryGetTankLimitBreakStatusDelay(uint action, ushort status, out StatusDelayInfo delay)
        {
            delay = true;
            return TankLimitBreakEffects.TryGetValue((LimitBreakActionId)action, out var effect) && effect.Status == status;
        }

        private (Character Target, List<ActionEffect> Effects)[] BuildPartyLimitBreakHits(SimActor source, ActionRow action, int level,
            List<ActionStatus> statuses)
        {
            var tank = TankLimitBreakEffects.TryGetValue((LimitBreakActionId)action.RowId, out var effect);
            var area = ActionArea.FromAction(action.RowId);
            var origin = source.Pos;
            var targets = new[] { source }.Concat(Party.Where(member => member != source && member.IsActive &&
                (member.Entity.Hp != 0 || !tank && level == 3) && area.Contains(member.Pos, origin, 0)));
            var hits = PlayerActionRules.CreateHits(targets.Select(member => member.Entity), origin);
            if (tank && level == 3)
                _tankLimitBreakStatus = effect.Status;

            foreach (var hit in hits)
            {
                if (tank)
                {
                    statuses.Add(new ActionStatus
                    {
                        Source = source,
                        Target = Attach(hit.Target),
                        Id = effect.Status,
                        Seconds = effect.Duration,
                        HitEffects = hit.Effects
                    });
                    hit.Effects.Add(PlayerActionRules.CreateStatusEffect(effect.Status, effectParam: effect.EffectParam));
                }
                else if (hit.Target.Hp == 0)
                    hit.Effects.Add(new ActionEffect { Type = LimitBreakReviveEffectType, Value = 1 });
                else
                {
                    var multiplier = level == 1 ? 25u : level == 2 ? 60u : 100u;
                    PlayerActionRules.AddHealing(hit.Effects, (uint)((ulong)hit.Target.MaxHp * multiplier / 100));
                }
            }
            return hits;
        }

        private (Character Target, List<ActionEffect> Effects)[] BuildDamageLimitBreakHits(
            SimActor source, SimActor target, ActionRow action, Vector3 point, float heading)
        {
            IEnumerable<Character> targets = new[] { target.Entity };
            if (action.EffectRange > 0)
            {
                var origin = action.TargetArea ? new Vector2(point.X, point.Y) : source.Pos;
                var area = ActionArea.FromAction(action.RowId, source.Entity.HitboxRadius);
                var candidates = _partyEnmity.Keys.Where(enemy => enemy.IsActive && PlayerActionRules.IsEnemy(enemy.Entity) &&
                    area.IntersectsCircle(enemy.Pos, enemy.Entity.HitboxRadius, origin, heading)).Select(enemy => enemy.Entity);
                targets = PlayerActionRules.SelectActionTargets(candidates, origin, action.TargetArea ? null : target.Entity);
            }

            var hits = PlayerActionRules.CreateHits(targets);
            foreach (var hit in hits)
                PlayerActionRules.AddDamage(hit.Effects, action.RowId, 8);
            return hits;
        }

        private void ClearLimitBreakGauge()
        {
            lock (_gate)
            {
                LimitBreakResolved = null;
                StopLimitBreakCharge();
                if (_limitBreakPlayer?.IsActive == true)
                {
                    if (_lastLimitBreakAction != 0)
                        _limitBreakPlayer.ActorControl(ActorControlCategory.EndLimitBreakHud, _lastLimitBreakAction);
                    _limitBreakPlayer.ActorControlSelf(ActorControlCategory.LimitBreakGauge, 0, 0, LimitBreakBarUnits);
                }
                _lastLimitBreakAction = 0;
                _limitBreakPending = false;
                _limitBreakBars = 0;
                _limitBreakUnits = 0;
                _limitBreakPlayer = null;
                _limitBreakActions = null;
                _tankLimitBreakStatus = 0;
                LimitBreakAutoChargeEnabled = true;
            }
        }
    }
}
