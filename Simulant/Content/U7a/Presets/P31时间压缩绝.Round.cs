using Simulant.Content.U7a.Abilities;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Runtime.PlayerActions;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths.Angles;

namespace Simulant.Content.U7a.Presets
{
    internal abstract partial class U7aP3ExerciseLogic : U7aExerciseLogic
    {
        protected U7aP3ExerciseLogic(PluginHost host, SimPresetBase preset) : base(host, preset)
        {
        }

        protected sealed class RelativityRound
        {
            private const double ShellCrusherCastAt = 54.793, ShellCrusherVisualAt = 57.784, ShellCrusherHitAt = 58.051;
            private const uint ShellCrusherDamagePerShare = 120_000;
            private readonly U7aP3ExerciseLogic _fight;
            private readonly P31时间压缩绝Plan _plan;
            private readonly double _offset;
            private readonly SimActor[] _hourglasses = new SimActor[8];
            private readonly ReturnPoint[] _returnPoints = new ReturnPoint[8];
            private readonly bool _fastOpening;

            internal RelativityRound(U7aP3ExerciseLogic fight, P31时间压缩绝Plan plan, double offset, bool fastOpening)
            {
                _fight = fight;
                _plan = plan;
                _offset = offset;
                _fastOpening = fastOpening;
            }

            internal void AddTo(SimTimeline exercise, Action complete = null)
            {
                var timeline = new SimTimeline();
                var replayMap = _fight is P3Logic;
                if (!replayMap)
                    timeline.At(0, () => _fight.Map(0x28, 0x20), "切换时间压缩地板");
                timeline.At(0, () => _fight.Oracle.Cast(ActionId.时间压缩ꞏ绝, target: _fight.Oracle, castTime: _fastOpening ? 1 : 9.7f,
                    damageTargets: _fight.Party), "时间压缩·绝读条");
                timeline.At(10.74, Assign, "时间压缩点名");
                timeline.At(10.774, () =>
                {
                    // 无名状态 2459 单独控制头顶计时图标，不随回返状态的切换而移除。
                    for (var i = 0; i < 8; i++)
                        _fight.Status(i, StatusId.延迟咏唱_计时, 42);
                }, "显示回返头顶计时图标");
                timeline.At(replayMap ? 10.889 : 10.81, () => HourglassMaps(2), "八方沙漏场地预兆");
                timeline.At(replayMap ? 18.851 : 18.78, () => HourglassMaps(0x20), "沙漏场地效果进入等待阶段");
                timeline.At(_fight.IsStage ? 11.276 : 11.22, SpawnHourglasses, "生成八座沙漏");
                timeline.At(14.06, () => _fight.Oracle.Cast(ActionId.限速, target: _fight.Oracle), "限速读条");
                timeline.At(19.53, () =>
                {
                    for (var direction = 0; direction < 8; direction++)
                        if (P31时间压缩绝Plan.HourglassWave(direction) != 1)
                            _hourglasses[direction].CancelTether();
                }, "取消沙漏加减速连线");
                timeline.At(19.63, () =>
                {
                    for (var i = 0; i < 8; i++)
                        if (P31时间压缩绝Plan.HourglassWave(i) != 1)
                            _hourglasses[i].ExecuteActionEffect(P31时间压缩绝Plan.HourglassWave(i) == 0 ? ActionId.神速 : ActionId.减速, _hourglasses[i]);
                }, "沙漏加减速演出");

                double FireAt(int round) => 21.853 + 10.010 * round;
                var casts = new[] { 22.95, 32.94, 43.90 };
                var hits = new[] { 26.94, 36.94, 47.90 };
                var mapPreviews = new[] { 20.858, 25.884, 30.878 };
                var mapRotations = new[] { 22.868, 32.924, 43.890 };
                for (var round = 0; round < 3; round++)
                {
                    var wave = round;
                    timeline.At(FireAt(round), () => ResolveFire(wave), $"第 {round + 1} 次火与分摊");
                    timeline.At(FireAt(round) + 0.2, () => MoveAll(i => _plan.Between(i, wave), hits[wave] - 0.65, hits[wave] + 0.15), "引导激光或记录回返");
                    timeline.At(replayMap ? mapPreviews[round] : 20.798 + 5.005 * round,
                        () => HourglassMaps(0x80, wave), "沙漏就绪场地效果");
                    timeline.At(replayMap ? mapRotations[round] : casts[round] - 0.13, () =>
                    {
                        for (var direction = 0; direction < 8; direction++)
                            if (P31时间压缩绝Plan.HourglassWave(direction) == wave)
                            {
                                var actor = _hourglasses[direction];
                                _fight.Map(_plan.HourglassMapSlot(direction), 0x200);
                                actor.SetStatus(StatusId.沙漏_旋转, 0, (ushort)(_plan.Spins[direction] < 0 ? 0x15C : 0x10D));
                            }
                    }, "沙漏旋转方向与读条");
                    timeline.At(casts[round], () =>
                    {
                        for (var direction = 0; direction < 8; direction++)
                            if (P31时间压缩绝Plan.HourglassWave(direction) == wave)
                                _hourglasses[direction].Cast(ActionId.罪熔毁_读条, target: _hourglasses[direction], castTime: 3.7f);
                    }, "沙漏罪熔毁读条");
                    timeline.At(new[] { 26.85, 36.81, 47.88 }[round], () =>
                    {
                        // 2970 是常驻旋转标记，按回放的移除包主动结束。
                        for (var direction = 0; direction < 8; direction++)
                            if (P31时间压缩绝Plan.HourglassWave(direction) == wave)
                                _hourglasses[direction].RemoveStatus(StatusId.沙漏_旋转);
                    }, "移除沙漏旋转方向标记");
                    timeline.At(hits[round], () => LockLasers(wave), "锁定最近玩家并引导激光");
                    // 第一段之后固定等两秒，再让下一轮分散者穿出；不检测激光是否已经离开。
                    if (round < 2)
                        timeline.At(hits[round] + 2.05, () => MoveAll(i => _plan.FirePosition(i, wave + 1), FireAt(wave + 1) - 0.45, FireAt(wave + 1) + 0.1, true), "等待激光转过后再出去分散");
                }

                timeline.At(26.77, () => RecordReturn(true), "第一组记录回返位置");
                timeline.At(36.73, () => RecordReturn(false), "第二组记录回返位置");
                timeline.At(50.74, () =>
                {
                    for (var i = 0; i < 8; i++)
                    {
                        _fight.Status(i, StatusId.眩晕, 4);
                        if (i != _fight.Self)
                            _fight.Party[i].FaceNetwork(Heading(_returnPoints[i].GroundPosition - Center));
                    }
                }, "回返眩晕并调整假队友朝向");
                timeline.At(51.73, () =>
                {
                    for (var i = 0; i < 8; i++)
                    {
                        _fight.ClearStatus(i, StatusId.回返);
                        _returnPoints[i].Return(_fight.Party[i]);
                    }
                }, "带动画返回记录点");
                timeline.At(52.708, () =>
                {
                    for (var i = 0; i < 8; i++)
                        _fight.ClearStatus(i, StatusId.延迟咏唱_计时);
                }, "移除回返头顶计时图标");
                timeline.At(53.88, ResolveRewinds, "回返后的分散、分摊和石化");
                timeline.At(ShellCrusherCastAt, () =>
                {
                    MoveAll(_ => Spot(Center, 1), 57.0, 58.2, true);
                    _fight.Oracle.Cast(ActionId.破盾一击_读条, target: _fight.Oracle, castTime: 2.7f, executeOnFinish: false);
                }, "眩晕结束，破盾一击读条");
                timeline.At(ShellCrusherVisualAt, () => _fight.Oracle.ExecuteActionEffect(ActionId.破盾一击_读条, _fight.Oracle), "破盾一击读条结束演出");
                timeline.At(ShellCrusherHitAt, ResolveShellCrusher, "破盾一击判定");
                if (complete != null)
                    timeline.At(59, complete, "完成时间压缩练习");
                if (!replayMap)
                    timeline.At(61.23, RetireHourglasses, "沙漏退场");
                exercise.At(_offset, timeline);
            }

            private void ResolveShellCrusher()
            {
                var count = _fight.Party.Count;
                var slot = _fight.Random.Next(count);
                var target = _fight.Party[slot];
                var stack = _fight.Stack("破盾一击八人分摊", slot, count, Enumerable.Range(0, count), ActionId.破盾一击_结算);
                stack.Visual = result =>
                {
                    var hits = PlayerActionRules.CreateHits(result.HitActors.OrderBy(actor => actor != target).Select(actor => actor.Entity));
                    if (hits.Length == 0)
                        return;
                    var damage = ShellCrusherDamagePerShare * (uint)count / (uint)hits.Length;
                    foreach (var hit in hits)
                        PlayerActionRules.AddDamage(hit.Effects, ActionId.破盾一击_结算, weaponAttackType: 5, amount: damage);
                    _fight.EntityManager.ResolveActionResults(_fight.Oracle.Entity, null, target.Entity,
                        ActionId.破盾一击_结算, hits, animationLockOverride: 3.1f);
                };
                _fight.Run(stack);
            }

            internal void RetireHourglasses()
            {
                HourglassMaps(8);
                foreach (var hourglass in _hourglasses)
                    _fight.EntityManager.SetEnemyListVisibility(hourglass, false);
            }

            internal void DespawnHourglasses()
            {
                foreach (var hourglass in _hourglasses)
                    if (hourglass != null)
                        _fight.EntityManager.Delete(hourglass);
            }

            private void Assign()
            {
                for (var i = 0; i < 8; i++)
                {
                    var kind = P31时间压缩绝Plan.Kind(_plan.Codes[i]);
                    _fight.Status(i, kind == 0 ? StatusId.延迟咏唱黑暗冰封 : StatusId.延迟咏唱黑暗爆炎, kind == 0 ? 21.1f : kind * 10 + 1.1f);
                    _fight.Status(i, StatusId.延迟咏唱回返_时间压缩, _plan.EarlyReturn(i) ? 16 : 26);
                    _fight.Status(i, _plan.Gaze(i) ? StatusId.延迟咏唱暗影之眼 : _plan.Water(i) ? StatusId.延迟咏唱黑暗狂水 : StatusId.延迟咏唱暗炎喷发, 43.1f);
                }
                for (var wave = 0; wave < 3; wave++)
                    _fight.Status(_plan.StackTargets[wave], StatusId.延迟咏唱黑暗神圣, 11.1f + wave * 10);
                MoveAll(i => _plan.FirePosition(i, 0), 20.7, 22.05);
            }

            private void SpawnHourglasses()
            {
                var actorReady = WhenAllActorsReady(_hourglasses.Length, () =>
                    _fight.Scheduler.Schedule(Math.Max(_fight.Origin + _offset + 13.98, _fight.Scheduler.ElapsedSeconds), TetherHourglasses, "沙漏加减速连线"));
                for (var i = 0; i < _hourglasses.Length; i++)
                {
                    var slot = i;
                    var position = _plan.Hourglass(i);
                    _fight.EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
                    {
                        BNpcBaseId = 17832,
                        BNpcNameId = 9825,
                        LayoutId = 0xA55C00,
                        EventId = _fight.IsStage ? _fight._host.ZoneService.ContentDirectorId : 0,
                        Level = 100,
                        MaxHealthPoints = 188300,
                        Pos = new Vector3(position, 0),
                        Heading = Heading(Center - position),
                        Targetable = false,
                        EnemyListVisibility = true
                    }, actor =>
                    {
                        _hourglasses[slot] = actor;
                        actorReady();
                    });
                }
            }

            private void HourglassMaps(ushort state, int? wave = null)
            {
                for (var direction = 0; direction < 8; direction++)
                    if (!wave.HasValue || P31时间压缩绝Plan.HourglassWave(direction) == wave.Value)
                        _fight.Map(_plan.HourglassMapSlot(direction), state);
            }

            private void TetherHourglasses()
            {
                for (var i = 0; i < 8; i++)
                    if (P31时间压缩绝Plan.HourglassWave(i) != 1)
                        _hourglasses[i].TetherTo(_fight.Oracle, P31时间压缩绝Plan.HourglassWave(i) == 0 ? 134u : 133u);
            }

            private void ResolveFire(int wave)
            {
                var mechanics = new List<SimMechanic>();
                for (var i = 0; i < 8; i++)
                {
                    if (_plan.HasFire(i, wave))
                    {
                        _fight.ClearStatus(i, StatusId.延迟咏唱黑暗爆炎);
                        mechanics.Add(_fight.Spread($"{Roles[i]}的黑暗爆炎", i, ActionId.黑暗爆炎));
                    }
                    else if (wave == 1 && P31时间压缩绝Plan.Kind(_plan.Codes[i]) == 0)
                    {
                        _fight.ClearStatus(i, StatusId.延迟咏唱黑暗冰封);
                        var target = i;
                        mechanics.Add(new AreaMechanic("黑暗冰封月环", ActionArea.Donut(4, 12), centerSlot: target)
                        {
                            MaxPlayers = 0,
                            Visual = result => _fight.TargetEffect(target, ActionId.黑暗冰封, target, result.HitActors),
                            Failed = result => _fight.Report(result.DescribeFailure("黑暗冰封月环", Array.Empty<int>())
                                .WithAttribution(result.Participants.Select(p => p.Slot)), result)
                        });
                    }
                }
                var stack = _plan.StackTargets[wave];
                _fight.ClearStatus(stack, StatusId.延迟咏唱黑暗神圣);
                mechanics.Add(_fight.Stack($"第{wave + 1}轮黑暗神圣", stack, 5,
                    Enumerable.Range(0, 8).Where(i => !_plan.HasFire(i, wave)), ActionId.黑暗神圣));
                _fight.Run(mechanics);
            }

            private void LockLasers(int wave)
            {
                var snapshot = PartySnapshot.Capture(_fight.Party);
                var directions = Enumerable.Range(0, 8).Where(i => P31时间压缩绝Plan.HourglassWave(i) == wave).ToArray();
                var headings = new float[8];
                var firstLasers = new List<SimMechanic>();
                foreach (var direction in directions)
                {
                    var center = _plan.Hourglass(direction);
                    var target = snapshot.Nearest(center).Value;
                    var heading = Heading(target.Position - center);
                    var outward = _plan.North + Deg(direction * 45);
                    var angle = ToDegrees(Math.Abs(Math.Atan2(Math.Sin(heading - outward), Math.Cos(heading - outward))));
                    if (target.Slot == _fight.Self && angle < 70)
                        _fight.Report(MechanicError.Rule("激光引导", new[] { _fight.Self },
                            FormattableString.Invariant($"自身激光引导过于偏向场外（{angle:0}°），应控制在 80° 附近。"))
                            .WithAttribution(new[] { _fight.Self }));
                    var first = _fight.Avoid("沙漏初始激光", ActionId.罪熔毁_初始, center, direction, ActionArea.Rectangle(60, 5), heading);
                    first.LockedSnapshot = snapshot;
                    first.MaxPlayers = 1;
                    first.Failed = result => _fight.Report(result.DescribeFailure("沙漏初始激光", new[] { target.Slot }, target.Slot)
                        .WithAttribution(target.Slot == _fight.Self || result.Participants.Any(p => p.Slot == _fight.Self)
                            ? new[] { _fight.Self } : Array.Empty<int>(), "可能是自身站歪了"), result);
                    firstLasers.Add(first);
                    headings[direction] = heading;
                    if (wave == 2)
                        Move(target.Slot, _plan.LastLaserRetreat(direction), 49.0, ShellCrusherCastAt, true);
                    else
                        _fight.Move(target.Slot, Spot(Center, 0.7f), _fight.Now + 1.75, _fight.Now + 4.7, true);
                }

                // 同一轮先播放全部激光，再报告失败，避免第一道出错就取消其余演出。
                _fight.Run(firstLasers);
                for (var step = 1; step <= 9; step++)
                {
                    var rotationStep = step;
                    _fight.Scheduler.ScheduleAfter(2.1 + (step - 1) * 1.067, () =>
                    {
                        var lasers = directions.Select(direction => _fight.Avoid("沙漏旋转激光", ActionId.罪熔毁_旋转, _plan.Hourglass(direction), direction,
                            ActionArea.Rectangle(50, 5), headings[direction] + (float)Deg(_plan.Spins[direction] * rotationStep * 15)));
                        _fight.Run(lasers);
                    }, "旋转激光判定");
                }
            }

            private void RecordReturn(bool early)
            {
                for (var i = 0; i < 8; i++)
                    if (_plan.EarlyReturn(i) == early)
                    {
                        _returnPoints[i] = new ReturnPoint(_fight.Party[i]);
                        _fight.ClearStatus(i, StatusId.延迟咏唱回返_时间压缩);
                        _fight.Status(i, StatusId.回返, early ? 24 : 14);
                        _returnPoints[i].ShowTo(_fight.Party[_fight.Self]);
                    }
            }

            private void ResolveRewinds()
            {
                var mechanics = new List<SimMechanic>();
                for (var i = 0; i < 8; i++)
                {
                    var target = i;
                    if (_plan.Gaze(i))
                    {
                        _fight.ClearStatus(i, StatusId.延迟咏唱暗影之眼);
                        var gaze = new AreaMechanic(Roles[i] + "的暗影之眼", ActionArea.Circle(100), centerSlot: target)
                        {
                            Visual = result => _fight.TargetEffect(target, ActionId.暗影之眼, target, result.HitActors, damageHits: false),
                            Check = members => members.Any(p => p.Slot != target && FacingGaze(p.Actor, p.Position, _fight.Party[target].JudgementPosition))
                                ? "面前 90° 范围内存在石化源。" : null,
                            Failed = result => _fight.Report(MechanicError.Rule("暗影之眼", result.Participants.Where(p => p.Slot != target &&
                                FacingGaze(p.Actor, p.Position, result.Center)).Select(p => p.Slot), result.Reason)
                                .WithAttribution(result.Participants.Where(p => p.Slot != target && FacingGaze(p.Actor, p.Position, result.Center)).Select(p => p.Slot)), result)
                        };
                        mechanics.Add(gaze);
                    }
                    else if (_plan.Water(i))
                        mechanics.Add(_fight.DarkWaterStack("回返黑暗狂水", i, Enumerable.Range(0, 8).Where(s => _plan.Gaze(s) || _plan.Water(s))));
                    else
                    {
                        _fight.ClearStatus(i, StatusId.延迟咏唱暗炎喷发);
                        mechanics.Add(_fight.Spread(Roles[i] + "的回返暗炎喷发", i));
                    }
                }
                _fight.Run(mechanics);
            }

            private void Move(int slot, SimPosition position, double arrive, double hold, bool urgent = false)
                => _fight.Move(slot, position, _offset + arrive, _offset + hold, urgent);

            private void MoveAll(Func<int, SimPosition> destination, double arrive, double hold, bool urgent = false)
                => _fight.MoveAll(destination, _offset + arrive, _offset + hold, urgent);
        }

        internal static bool FacingGaze(SimActor actor, Vector2 position, Vector2 source)
            => ActionArea.Cone(100, 90).Contains(source, position, actor.JudgementHeading);
    }
}
