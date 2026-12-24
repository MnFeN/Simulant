using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U7b.Presets.ForsakenTiming;

namespace Simulant.Content.U7b.Presets
{
    internal sealed partial class P2遗弃末世Logic
    {
        private readonly double[] _lastMagicHit = Enumerable.Repeat(double.NegativeInfinity, 8).ToArray();

        private SimMechanic CreateTowers(int index)
        {
            var round = _plan.Rounds[index];
            var towers = Enumerable.Range(0, 2).Select(tower => new AreaMechanic($"第 {index + 1} 轮第 {tower + 1} 座塔",
                ActionArea.FromAction(ActionId.光之波动), round.TowerCenters[tower])
            {
                RequiredPlayers = 2,
                Check = players => players.Any(player => _stacks[player.Slot] == 0) ? "踩塔者已没有咏唱危机层数。" : null,
                Started = context =>
                {
                    PlayMapEffect(round.TowerMapIndices[tower], 2);
                    context.ScheduleAfter(3.03, () => PlayMapEffect(round.TowerMapIndices[tower], 8), "塔动画转换");
                },
                Visual = result => Effect(8 + tower, result.Center, 0, result.Success ? ActionId.光之波动 : ActionId.光之大波动, result.HitActors),
                Failed = result => ReportTowerFailure(index, tower, result),
                Resolved = result =>
                {
                    foreach (var player in result.Participants)
                    {
                        if (!_triggered[index].Contains(player.Slot))
                        _triggered[index].Add(player.Slot);

                        if (round.TowerBySlot[player.Slot] != tower)
                        _host.LogSim($"[遗弃末世] {Roles[player.Slot]} 的踩塔分工与约定解法不同，已按实际入塔者结算。");
                    }
                },
                Cleanup = _ => PlayMapEffect(round.TowerMapIndices[tower], 4),
            });
            return new MechanicGroup(towers)
            {
                Name = $"第 {index + 1} 轮双人塔",
                ResolveAfter = TowerHit(index) - TowerShow(index)
            };
        }

        private void ResolveSpells(int index)
        {
            var spells = _triggered[index].Where(slot => _markers[slot] != ForsakenMarker.None).Select(source =>
            {
                var marker = _markers[source];
                var fan = marker == ForsakenMarker.Fan;
                var action = marker == ForsakenMarker.Stack ? ActionId.咏唱危机ꞏ驱动 : fan ? ActionId.咏唱危机ꞏ波动 : ActionId.咏唱危机ꞏ散碎;
                var area = ActionArea.FromAction(action, coneAngleDegrees: fan ? 90f : (float?)null);
                int? baitSlot = null;
                MechanicError fanError = null;
                return new AreaMechanic($"第 {index + 1} 轮 {Roles[source]} 的{MarkerName(marker)}点名", area, centerSlot: source)
                {
                    HeadingAtResolve = snapshot =>
                    {
                        if (!fan)
                            return 0;

                        var center = snapshot.Get(source).Position;
                        var bait = snapshot.Nearest(center, Party[source])
                            ?? throw new InvalidOperationException("扇形没有可引导的队员。");
                        baitSlot = bait.Slot;
                        return Heading(center, bait.Position);
                    },
                    Exclude = fan ? Party[source] : null,
                    RequiredPlayers = marker == ForsakenMarker.Stack ? 3 : 1,
                    Visual = result =>
                    {
                        // 目标仍由历史判定选定，特效在该目标当前的位置和方向上播放。
                        var center = Party[source].Pos;
                        var heading = baitSlot.HasValue ? Heading(center, Party[baitSlot.Value].Pos) : 0;
                        Effect(source, center, heading, action, result.HitActors);

                        if (fan)
                        {
                            fanError = DescribeMarkerFailure(index, source, marker, area, result, baitSlot);
                            // 人数也失败时由 Failed 上报，方向说明随同一次中断提示发送。
                            if (result.Success && fanError != null)
                                ReportFanDirectionWarning(fanError);
                        }
                    },
                    Failed = result => Fail(fan ? fanError : DescribeMarkerFailure(index, source, marker, area, result)),
                };
            }).ToArray();

            if (spells.Length == 0)
            {
                FinishSpells(index);
                return;
            }

            EntityManager.RunMechanic(new MechanicGroup(spells)
            {
                Name = $"第 {index + 1} 轮钢铁、扇形与分摊",
                Resolved = result =>
                {
                    ApplyMagicHits(result, $"第 {index + 1} 轮钢扇分摊");
                    FinishSpells(index);
                },
            });
        }

        private void FinishSpells(int index)
        {
            // 只有本轮判定全部通过，才更新实际入塔者的层数与后续点名。
            foreach (var slot in _triggered[index])
            {
                _markers[slot] = _stacks[slot] <= 1 ? ForsakenMarker.None : _plan.Rounds[index].MarkersAfter[slot];
                ApplyMarker(slot, _markers[slot]);
            }

            for (var slot = 0; slot < 8; slot++)
                _stacks[slot] = Party[slot].AdjustStatusStacks(TroubleStatus, _triggered[index].Contains(slot) ? -1 : 0, 30, _casters[0]);

            _host.LogSim($"[遗弃末世] 第 {index + 1}/8 轮完成；剩余层数 {string.Join("、", Enumerable.Range(0, 8).Select(slot => Roles[slot] + ":" + _stacks[slot]))}。");
        }

        private void SelectJumpTargets() // 本体取最近者，三个分身依次取第二至第四近者，不按动作包的先后重新选人。
        => _jumpTargets = PartySnapshot.Capture(Party).Nearest(ForsakenPlan.Center, 4).Select(player => player.Slot).ToArray();

        private void ResolveJumps(ForsakenRoundPlan round, IEnumerable<int> sources)
        {
            var jumps = sources.Select(source =>
            {
                var target = _jumpTargets[source];
                var actor = _casters[source];
                var action = source == 0
                    ? (round.FutureEnd ? ActionId.未来终结_本体 : ActionId.过去终结_本体)
                    : (round.FutureEnd ? ActionId.未来终结_分身 : ActionId.过去终结_分身);
                return new AreaMechanic($"第 {round.Number} 轮 {Roles[target]} 的跳跃圆形伤害", ActionArea.FromAction(action), centerSlot: target)
                {
                    RequiredPlayers = 1,
                    Failed = result => ReportJumpFailure(round, target, result),
                    Visual = result =>
                    {
                        // 落点在动作触发时锁定，延迟发送移动包时不再次追踪玩家。
                        var targetPosition = Party[target].Pos;
                        var direction = targetPosition - ForsakenPlan.Center;
                        var distance = direction.Length();
                        var landing = ForsakenPlan.Center + (distance > 4 ? direction * (1 - 4 / distance) : Vector2.Zero);
                        var position = new Vector3(landing, actor.Pos3D.Z);
                        var heading = distance > 0.0001f ? Heading(ForsakenPlan.Center, targetPosition) : (float)Math.PI;
                        actor.StopCasting();
                        actor.Entity.ResetBaseTimeline();
                        actor.FaceNetwork(heading);
                        // 圆形伤害仍以目标为中心；施法者沿场中心到目标的方向，停在目标前四米。
                        actor.ExecuteActionEffect(action, Party[target], hitTargets: result.HitActors);

                        // 回放在动作效果后约 0.65 秒以速度参数 90 更新落点，后续半场刀读取该实体位置。
                        Scheduler.ScheduleAfter(0.65, () =>
                        {
                            if (actor.IsActive)
                                actor.ActorMove(position, heading, 90);
                        }, $"第 {round.Number} 轮跳跃落地 {source + 1}", finishOnMechanicFailure: true);
                    },
                };
            });
            EntityManager.RunMechanic(new MechanicGroup(jumps)
            {
                Name = $"第 {round.Number} 轮近点圆",
                Resolved = result => ApplyMagicHits(result, $"第 {round.Number} 轮近点圆"),
            });
        }

        private void LockCleave(ForsakenRoundPlan round, int source)
        {
            var actor = _casters[source];
            var snapshot = PartySnapshot.Capture(Party);
            var origin = actor.Pos;
            var target = snapshot.Nearest(origin) ?? throw new InvalidOperationException("前后刀没有可引导的队员。");
            var direction = target.Position - origin;

            if (direction.LengthSquared() < 0.0001f)
                direction = new Vector2(0, -1);

            var heading = Heading(origin, origin + direction);
            var visualDirection = Party[target.Slot].Pos - origin;
            if (visualDirection.LengthSquared() < 0.0001f)
                visualDirection = new Vector2(0, -1);

            // 判定和演出各自在原锁定时刻保存方向，读条期间均不继续追踪。
            actor.FaceNetwork(Heading(origin, origin + visualDirection));
            _cleaveOrigins[source] = origin;
            // 判定保存锁定的目标角度，不读取客户端尚在插值的当前朝向。
            _cleaveHeadings[source] = heading + (round.FutureEnd ? 0 : (float)Math.PI);
            actor.Cast(round.FutureEnd ? ActionId.消灭之脚_前方 : ActionId.消灭之脚_后方, executeOnFinish: false);
        }

        private void ResolveCleaves(ForsakenRoundPlan round, IEnumerable<int> sources)
        {
            var action = round.FutureEnd ? ActionId.消灭之脚_前方 : ActionId.消灭之脚_后方;
            var name = $"第 {round.Number} 轮{(round.FutureEnd ? "前刀" : "后刀")}";
            EntityManager.RunMechanic(new MechanicGroup(sources.Select(source => new AreaMechanic(name,
                ActionArea.FromAction(action, coneAngleDegrees: 180), _cleaveOrigins[source])
            {
                Heading = _cleaveHeadings[source],
                RequiredPlayers = 0,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Failed = result => Warn(result.DescribeFailure(name, Array.Empty<int>())
                    .WithAttribution(result.Participants.Select(player => player.Slot),
                        $"自身未避开{(round.FutureEnd ? "前刀" : "后刀")}范围")),
                Visual = result => _casters[source].Execute(action, result.HitActors),
            })));
        }

        private void ApplyMagicHits(MechanicResult result, string description)
        {
            var now = Scheduler.ElapsedSeconds;
            // 组名单已按槽位去重，从各子技能的名单保留重复受击。
            var hitsBySlot = result.Children.SelectMany(child => child.Participants)
                .GroupBy(member => member.Slot).OrderBy(group => group.Key);

            foreach (var hits in hitsBySlot)
            {
                var slot = hits.Key;

                if (hits.Count() > 1 || now - _lastMagicHit[slot] < 1.96)
                    Fail(MechanicError.Rule(description + "重复魔法伤害", new[]
                    {
                    slot
                    }, "短时间内受到多次魔法伤害。")
                        .WithDetail("仅凭受伤次数无法确定责任人，需结合各次伤害的位置与点名检查"));

                _lastMagicHit[slot] = now;
                Party[slot].SetStatus(StatusId.魔法受伤加重, 1.96f, 0, _casters[0]);
            }
        }

    }
}
