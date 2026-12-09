using static Simulant.Content.U7b.Presets.ForsakenTiming;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using static Simulant.Utils.Maths.Angles;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(2.5)]
    internal sealed class P2遗弃末世 : SimPresetBase
    {
        internal override SimScene CreateScene(SimEntityManager entities) => new Scene(_host, entities);

        public override int TerritoryId => 1363;
        public override string Name => "P2遗弃末世";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 13);
        public override PhaseData Phase => Scene.P2_2;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override int Level => 100;
        public override string Description =>
            "按国服通用解法，A 组踩 1238 轮塔，B 组踩 4567 轮塔；攻略选项支持选择奇数轮站位、闲人左右分组方式。\n\n" +
            "半场刀引导偏离超过 30° 时判定为错误，半场刀偏离及命中队员不中断机制，其他错误中断机制。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            new ComboBoxOption<int>(nameof(PlayerSlot), "自己的职能", 1,
                new Map<int>
            {
                [1] = "MT", [2] = "ST", [3] = "H1", [4] = "H2",
                    [5] = "D1", [6] = "D2", [7] = "D3", [8] = "D4"
            }),
            new ComboBoxOption<ForsakenAssignment>(nameof(Assignment), "自己的点名", ForsakenAssignment.Random,
                new Map<ForsakenAssignment>
            {
                [ForsakenAssignment.Random] = "全随机",
                    [ForsakenAssignment.GroupARandom] = "A组随机（1238）",
                    [ForsakenAssignment.GroupBRandom] = "B组随机（4567）",
                    [ForsakenAssignment.GroupAFan] = "A组初始扇形",
                    [ForsakenAssignment.GroupACircle] = "A组初始钢铁",
                    [ForsakenAssignment.GroupAStackWithFan] = "A组初始分摊、同组扇形",
                    [ForsakenAssignment.GroupAStackWithCircle] = "A组初始分摊、同组钢铁",
                    [ForsakenAssignment.GroupBFan] = "B组初始扇形",
                    [ForsakenAssignment.GroupBCircle] = "B组初始钢铁",
            }, "限定自己所选职能的初始点名和踩塔组别，其余分配继续随机。分摊选项中的“同组”指与自己两两配对的队员。"),
            new ComboBoxOption<bool>(nameof(HelpersByRole), "[遗弃末世] 闲人处理机制时的左右分组方式", true,
                new Map<bool>
            {
                [false ] = "初始扇形左 初始钢铁右", [true ] = "TH 左 DPS 右"
            },
                "“闲人”指的是当前不踩塔的人；指定处理奇数轮分摊、引导扇形和偶数轮超级跳的左右分组方式。"),
            new ComboBoxOption<bool>(nameof(OptimizeMelee), "[遗弃末世] 奇数轮的站位", false,
                new Map<bool>
            {
                [false ] = "原版站位（分摊在两侧）", [true ] = "近战优化（分摊在前方）"
            }),
        };

        private const StatusId TroubleStatus = StatusId.咏唱危机;
        private static readonly string[] Roles =
        {
            "MT",
            "ST",
            "H1",
            "H2",
            "D1",
            "D2",
            "D3",
            "D4"
        };
        private Scene Arena => (Scene)CurrentScene;
        private SimActor[] Casters => Arena.ForsakenCasters;
        private readonly SimActor[] _helpers = new SimActor[10];
        private readonly int[] _stacks = new int[8];
        private readonly ForsakenMarker[] _markers = new ForsakenMarker[8];
        private readonly List<int>[] _triggered = new List<int>[8];
        private readonly Vector2[] _cleaveOrigins = new Vector2[4];
        private readonly float[] _cleaveHeadings = new float[4];
        private readonly HashSet<int> _failedPlayers = new HashSet<int>();
        private int _selfSlot;
        private int _mistakes;
        private int[] _jumpTargets;
        private double _origin;
        private bool _weatherChanged;

        [SimOption]
        internal int PlayerSlot { get; set; }

        [SimOption]
        internal ForsakenAssignment Assignment { get; set; }

        [SimOption]
        internal bool HelpersByRole { get; set; }

        [SimOption]
        internal bool OptimizeMelee { get; set; }

        protected override void BuildTimeline(SimTimeline timeline)
        {
            _mistakes = 0;
            _failedPlayers.Clear();
            Array.Clear(_helpers, 0, _helpers.Length);
            var me = _host.EntityProvider.GetMyself();

            if (me == null || !me.IsAlive)
                throw new InvalidOperationException("未找到自身玩家，无法准备遗弃末世。");

            _selfSlot = PlayerSlot - 1;

            if (_selfSlot < 0 || _selfSlot >= 8)
                throw new InvalidOperationException("遗弃末世的职能必须在 MT 至 D4 范围内。");

            AssignPositions(Random, _selfSlot, Assignment, OptimizeMelee, HelpersByRole);

            for (var i = 0; i < 8; i++)
            {
                _stacks[i] = 4;
                _lastMagicHit[i] = double.NegativeInfinity;
                _markers[i] = InitialMarkers[i];
                _triggered[i] = new List<int>();
            }

            _host.LogSim($"[遗弃末世] 你的职能为 {Roles[_selfSlot]}，{(GroupA[_selfSlot] ? "A 组（1238）" : "B 组（4567）")}，初始{MarkerName(InitialMarkers[_selfSlot])}；假队员自行安排走位，在目标时间前到达。");

            timeline.At(0, () => Arena.GeneratePartyMembers(_selfSlot + 1, PrepareEnemies), "准备遗弃末世小队");
        }

        private void PrepareEnemies()
        {
            // 开场全队按职能预站位；进入机制后只控制假队员，真实玩家自行走位。
            for (var i = 0; i < 8; i++)
            {
                Arena.Party[i].Pos = InitialPosition(i, SimJobActions.For(Arena.Party[i].Job)?.Melee == true).Sample(Random);
                Arena.Party[i].Heading = Heading(Arena.Party[i].Pos, Center);
            }

            var actorReady = SimScene.WhenAllActorsReady(Casters.Length + _helpers.Length, () =>
            {
                Arena.StartForsakenCombat();
                Scheduler.ScheduleAfter(3, StartMechanic, "演出实体就绪后开始遗弃末世");
            });

            Arena.PrepareForsakenCasters(actorReady);
            Arena.SpawnHelpers(_helpers, new Vector3(100, 100, 0), actorReady);
        }

        private void ApplyMarker(int slot, ForsakenMarker marker)
        {
            for (var id = StatusId.咏唱危机_分摊; id <= StatusId.咏唱危机_扇形; id++)
                Arena.Party[slot].RemoveStatus(id);

            if (marker == ForsakenMarker.None)
                return;

            var status = marker == ForsakenMarker.Stack ? StatusId.咏唱危机_分摊 :
                marker == ForsakenMarker.Circle ? StatusId.咏唱危机_圆形 : StatusId.咏唱危机_扇形;
            Arena.Party[slot].SetStatus(status, 0, 0, Casters[0]);
            // 头标本身使用原生收包入口；第二参数是被点名者 ID。
            Arena.Party[slot].ActorControl(ActorControlCategory.TargetIcon, (uint)marker, Arena.Party[slot].Id);
        }

        private void Effect(int helper, Vector2 position, float heading, ActionId action, IEnumerable<SimActor> hitTargets = null)
        {
            var actor = _helpers[helper];
            // 隐藏的技能假人每次演出前初始化位置与朝向，不播放走位过程。
            actor.Pos = position;
            actor.Heading = heading;
            actor.Execute(action, hitTargets);
        }

        protected override void OnStop()
        {
            if (!_weatherChanged)
                return;

            // 切地图或切进程会先使旧实体身份失效。
            if (Casters[0] != null && Casters[0].Entity.IsAlive)
                _host.EnvironmentService.SetWeather(_preset.Phase.Weather, 0);
            _weatherChanged = false;
        }

        private void CompleteMechanic()
        {
            if (_mistakes == 0)
                ShowResultMarker("m0489trg_a0c", _selfSlot);

            _host.LogSim($"[遗弃末世] 八轮塔与四轮前后刀结束，记录 {_mistakes} 项失误，已标记 {_failedPlayers.Count} 名队员的个人失误；3 秒后回收。");
        }

        private void ShowResultMarker(string marker, int slot)
        {
            try
            {
                if (slot < 0 || slot >= Arena.Party.Count || !Arena.Party[slot].IsActive)
                    return;

                VfxManager.ShowLockOn(Arena.Party[slot].Address, marker);
            }
            catch (Exception error)
            {
                _host.LogWarning($"[遗弃末世] {Roles[slot]} 的结果提示特效显示失败：" + error.Message);
            }
        }

        private void ReportTowerFailure(int index, int tower, MechanicResult result)
        {
            var round = Rounds[index];
            var expected = Enumerable.Range(0, 8).Where(slot => round.TowerBySlot[slot] == tower).ToArray();
            var error = result.DescribeFailure($"第 {index + 1} 轮第 {tower + 1} 座塔", expected);
            var noStacks = error.Actual.Where(slot => _stacks[slot] == 0).ToArray();
            // 实际塔范围已经确定；只把快照中存在却未入塔的分配队员视作个人漏踩。
            var missing = error.Missing.Where(slot => result.Snapshot.Members.Any(member => member.Slot == slot)).ToArray();

            if (missing.Length != error.Missing.Count)
                error.WithDetail("部分应踩塔队员不在判定快照中，需检查实体状态，不按个人漏踩标记");

            if (noStacks.Length != 0)
                error.WithDetail("无层数踩塔：" + string.Join(" ", noStacks.Select(slot => Roles[slot])));

            Fail(error.WithAttribution(missing.Concat(error.Extra).Concat(noStacks),
                noStacks.Contains(_selfSlot) ? "自身无层数时踩塔" : null));
        }

        private MechanicError DescribeMarkerFailure(int index, int source, ForsakenMarker marker, ActionArea area,
            MechanicResult result, int? baitSlot = null)
        {
            var positions = Rounds[index].Positions;
            var expectedHeading = 0f;
            var expectedTarget = source;
            var degrees = 0.0;

            if (baitSlot.HasValue)
            {
                expectedTarget = Enumerable.Range(0, positions.Length).Where(slot => slot != source)
                    .OrderBy(slot => Vector2.DistanceSquared(positions[source], positions[slot])).ThenBy(slot => slot).First();
                expectedHeading = Heading(positions[source], positions[expectedTarget]);
                // 比较同一轮世界坐标中的方向，取跨越正负 π 后的最小夹角。
                var difference = (double)result.Heading - expectedHeading;
                degrees = ToDegrees(Math.Abs(Math.Atan2(Math.Sin(difference), Math.Cos(difference))));

                if (result.Success && degrees <= 30)
                    return null;
            }

            // 预设点位只用于推导解法名单；名单差异不足以确认是哪位队员移动有误。
            var expected = Enumerable.Range(0, positions.Length).Where(slot => (!baitSlot.HasValue || slot != source) &&
                area.Contains(positions[slot], positions[source], expectedHeading));
            var description = $"第 {index + 1} 轮 {Roles[source]} 的{MarkerName(marker)}点名";
            var error = baitSlot.HasValue
                ? result.DescribeBaitFailure(description, expected, expectedTarget, baitSlot, source)
                : result.DescribeFailure(description, expected, source);

            if (degrees > 30)
                error.WithDetail(FormattableString.Invariant($"扇形偏离解法方向 {degrees:0.0}°，超过 30°；") +
                    $"实际由 {Roles[baitSlot.Value]} 引导，约定由 {Roles[expectedTarget]} 引导");

            return error;
        }

        private void ReportFanDirectionWarning(MechanicError error)
        {
            var message = RecordMistake(error);
            _host.LogWarning(message);

            try
            {
                GameChat.SendEcho(message, playSound: true);
            }
            catch (Exception chatError)
            {
                _host.LogWarning("[遗弃末世] 扇形引导偏差的默语提示发送失败：" + chatError.Message);
            }
        }

        private void ReportJumpFailure(ForsakenRound round, int target, MechanicResult result)
        {
            // 跳跃目标已在更早的节点锁定；这里诊断该目标的圆形伤害，不重新选择近点目标。
            var error = result.DescribeFailure($"第 {round.Number} 轮 {Roles[target]} 的跳跃圆形伤害", new[]
            {
                target
            }, target);
            Fail(error);
        }

        private static string MarkerName(ForsakenMarker marker)
            => marker == ForsakenMarker.Stack ? "分摊" : marker == ForsakenMarker.Fan ? "扇形" : "钢铁";

        private void Fail(MechanicError error)
            => throw new SimMechanicFailedException(RecordMistake(error));

        private void Warn(MechanicError error)
            => _host.LogWarning(RecordMistake(error));

        private string RecordMistake(MechanicError error)
        {
            _mistakes++;

            // 只画机制明确指定的个人失误，不从报错名单或自身推测反推画叉对象。
            foreach (var slot in error.Offenders)
            {
                _failedPlayers.Add(slot);
                ShowResultMarker("m0489trg_b0c", slot);
            }

            return FormattableString.Invariant($"[遗弃末世] {Scheduler.ElapsedSeconds - _origin:0.000} 秒：") + error.Format(_selfSlot, slot => Roles[slot]);
        }

        private readonly double[] _lastMagicHit = Enumerable.Repeat(double.NegativeInfinity, 8).ToArray();

        private SimMechanic CreateTowers(int index)
        {
            var round = Rounds[index];
            var towers = Enumerable.Range(0, 2).Select(tower => new AreaMechanic($"第 {index + 1} 轮第 {tower + 1} 座塔",
                ActionArea.FromAction(ActionId.光之波动), round.TowerCenters[tower])
            {
                RequiredPlayers = 2,
                Check = players => players.Any(player => _stacks[player.Slot] == 0) ? "踩塔者已没有咏唱危机层数。" : null,
                Started = context =>
                {
                    Arena.PlayMapEffect(round.TowerMapIndices[tower], 2);
                    context.ScheduleAfter(3.03, () => Arena.PlayMapEffect(round.TowerMapIndices[tower], 8), "塔动画转换");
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
                Cleanup = _ => Arena.PlayMapEffect(round.TowerMapIndices[tower], 4),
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
                        var bait = snapshot.Nearest(center, Arena.Party[source])
                            ?? throw new InvalidOperationException("扇形没有可引导的队员。");
                        baitSlot = bait.Slot;
                        return Heading(center, bait.Position);
                    },
                    Exclude = fan ? Arena.Party[source] : null,
                    RequiredPlayers = marker == ForsakenMarker.Stack ? 3 : 1,
                    Visual = result =>
                    {
                        // 目标仍由历史判定选定，特效在该目标当前的位置和方向上播放。
                        var center = Arena.Party[source].Pos;
                        var heading = baitSlot.HasValue ? Heading(center, Arena.Party[baitSlot.Value].Pos) : 0;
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

            Arena.EntityManager.RunMechanic(new MechanicGroup(spells)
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
                _markers[slot] = _stacks[slot] <= 1 ? ForsakenMarker.None : Rounds[index].MarkersAfter[slot];
                ApplyMarker(slot, _markers[slot]);
            }

            for (var slot = 0; slot < 8; slot++)
                _stacks[slot] = Arena.Party[slot].AdjustStatusStacks(TroubleStatus, _triggered[index].Contains(slot) ? -1 : 0, 30, Casters[0]);

            _host.LogSim($"[遗弃末世] 第 {index + 1}/8 轮完成；剩余层数 {string.Join("、", Enumerable.Range(0, 8).Select(slot => Roles[slot] + ":" + _stacks[slot]))}。");
        }

        private void SelectJumpTargets() // 本体取最近者，三个分身依次取第二至第四近者，不按动作包的先后重新选人。
        => _jumpTargets = PartySnapshot.Capture(Arena.Party).Nearest(Center, 4).Select(player => player.Slot).ToArray();

        private void ResolveJumps(ForsakenRound round, IEnumerable<int> sources)
        {
            var jumps = sources.Select(source =>
            {
                var target = _jumpTargets[source];
                var actor = Casters[source];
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
                        var targetPosition = Arena.Party[target].Pos;
                        var direction = targetPosition - Center;
                        var distance = direction.Length();
                        var landing = Center + (distance > 4 ? direction * (1 - 4 / distance) : Vector2.Zero);
                        var position = new Vector3(landing, actor.Pos3D.Z);
                        var heading = distance > 0.0001f ? Heading(Center, targetPosition) : (float)Math.PI;
                        actor.StopCasting();
                        actor.Entity.ResetBaseTimeline();
                        actor.FaceNetwork(heading);
                        // 圆形伤害仍以目标为中心；施法者沿场中心到目标的方向，停在目标前四米。
                        actor.ExecuteActionEffect(action, Arena.Party[target], hitTargets: result.HitActors);

                        // 回放在动作效果后约 0.65 秒以速度参数 90 更新落点，后续半场刀读取该实体位置。
                        Scheduler.ScheduleAfter(0.65, () =>
                        {
                            if (actor.IsActive)
                                actor.ActorMove(position, heading, 90);
                        }, $"第 {round.Number} 轮跳跃落地 {source + 1}", finishOnMechanicFailure: true);
                    },
                };
            });
            Arena.EntityManager.RunMechanic(new MechanicGroup(jumps)
            {
                Name = $"第 {round.Number} 轮近点圆",
                Resolved = result => ApplyMagicHits(result, $"第 {round.Number} 轮近点圆"),
            });
        }

        private void LockCleave(ForsakenRound round, int source)
        {
            var actor = Casters[source];
            var snapshot = PartySnapshot.Capture(Arena.Party);
            var origin = actor.Pos;
            var target = snapshot.Nearest(origin) ?? throw new InvalidOperationException("前后刀没有可引导的队员。");
            var direction = target.Position - origin;

            if (direction.LengthSquared() < 0.0001f)
                direction = new Vector2(0, -1);

            var heading = Heading(origin, origin + direction);
            var visualDirection = Arena.Party[target.Slot].Pos - origin;
            if (visualDirection.LengthSquared() < 0.0001f)
                visualDirection = new Vector2(0, -1);

            // 判定和演出各自在原锁定时刻保存方向，读条期间均不继续追踪。
            actor.FaceNetwork(Heading(origin, origin + visualDirection));
            _cleaveOrigins[source] = origin;
            // 判定保存锁定的目标角度，不读取客户端尚在插值的当前朝向。
            _cleaveHeadings[source] = heading + (round.FutureEnd ? 0 : (float)Math.PI);
            actor.Cast(round.FutureEnd ? ActionId.消灭之脚_前方 : ActionId.消灭之脚_后方, executeOnFinish: false);
        }

        private void ResolveCleaves(ForsakenRound round, IEnumerable<int> sources)
        {
            var action = round.FutureEnd ? ActionId.消灭之脚_前方 : ActionId.消灭之脚_后方;
            var name = $"第 {round.Number} 轮{(round.FutureEnd ? "前刀" : "后刀")}";
            Arena.EntityManager.RunMechanic(new MechanicGroup(sources.Select(source => new AreaMechanic(name,
                ActionArea.FromAction(action, coneAngleDegrees: 180), _cleaveOrigins[source])
            {
                Heading = _cleaveHeadings[source],
                RequiredPlayers = 0,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Failed = result => Warn(result.DescribeFailure(name, Array.Empty<int>())
                    .WithAttribution(result.Participants.Select(player => player.Slot),
                        $"自身未避开{(round.FutureEnd ? "前刀" : "后刀")}范围")),
                Visual = result => Casters[source].Execute(action, result.HitActors),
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
                Arena.Party[slot].SetStatus(StatusId.魔法受伤加重, 1.96f, 0, Casters[0]);
            }
        }

        private void StartMechanic()
        {
            _origin = Scheduler.ElapsedSeconds;
            var timeline = new SimTimeline();

            timeline.At(0, () =>
            {
                Arena.PlayMapEffect(0x11, 8);
                Casters[0].Cast(ActionId.遗弃末世);
            }, "遗弃末世读条");

            timeline.At(6.961, () => Arena.PlayMapEffect(0x11, 2), "遗弃末世全屏效果");
            timeline.At(7.9, () =>
            {
                _weatherChanged = true;
                _host.EnvironmentService.SetWeather(89, 2);
            }, "遗弃末世天气变化");

            timeline.At(8.568, () =>
            {
                // 原始 101 行在 0x12 的动画 4 使用低位 1（00040001）。
                Arena.PlayMapEffect(0x12, 4, 1);

                for (var slot = 0; slot < 8; slot++)
                {
                    Arena.Party[slot].SetStatus(TroubleStatus, 30, (ushort)_stacks[slot], Casters[0]);
                    ApplyMarker(slot, _markers[slot]);
                }
            }, "四层咏唱危机与初始钢扇分摊点名");

            for (var round = 0; round < 8; round++)
                AddTowerRound(timeline, round);

            for (var pair = 0; pair < 4; pair++)
                AddEndAttacks(timeline, pair);

            timeline.At(108.043, () => Casters[0].Cast(ActionId.制裁之光), "制裁之光读条");

            timeline.At(113.043, () =>
            {
                var remaining = Enumerable.Range(0, 8).Where(slot => _stacks[slot] != 0).ToArray();

                if (remaining.Length != 0)
                    Fail(MechanicError.Rule("制裁之光", remaining, "结算时仍有咏唱危机层数。")
                        .WithAttribution(remaining, "自身未完成规定的踩塔消层"));

                CompleteMechanic();
            }, "制裁之光检查剩余层数");

            timeline.At(116.043, FinishTimeline, "回收遗弃末世实体与状态");

            // 使用显式原点，使移动的绝对截止时刻与整条机制轴一致。
            Scheduler.Schedule(_origin, () => Play(timeline), "播放遗弃末世时间轴");
        }

        private void AddTowerRound(SimTimeline timeline, int index)
        {
            var round = Rounds[index];
            timeline.At(TowerShow(index), Mechanic(CreateTowers(index)));

            // 奇数轮（第一轮除外）必须等前后刀全部锁面向；偶数轮则等待上一轮点名伤害结束。
            var earliest = TowerMovementAvailable(index);
            var arrival = TowerArrival(index);
            timeline.At(earliest, () => PlanPartyMovement(round.SafePositions,
                arrival, SpellHit(index) + 0.1, round.NorthHeading),
                $"安排第 {index + 1} 轮队员站位");
            timeline.At(SpellHit(index), () => ResolveSpells(index), $"第 {index + 1} 轮钢铁、扇形与分摊判定");
        }

        private void AddEndAttacks(SimTimeline timeline, int pair)
        {
            var round = Rounds[pair * 2 + 1];
            // 集合按下一轮塔的相对北布置；最后一轮集合与穿背使用场地正北。
            var northHeading = pair < 3 ? Rounds[pair * 2 + 2].NorthHeading : Math.PI;

            timeline.At(EndCast(pair), () =>
            {
                // 上轮跳跃已改变实际落点；新一轮通过收包恢复中心与朝北面向。
                Casters[0].ActorMove(new Vector3(Center, Casters[0].Pos3D.Z), (float)Math.PI);
                Casters[0].Cast(round.FutureEnd ? ActionId.未来终结_读条 : ActionId.过去终结_读条);
            }, $"第 {pair + 1} 次{(round.FutureEnd ? "未来" : "过去")}终结读条");

            timeline.At(RowMin(JumpHit, pair) - 0.09, () =>
            {
                for (var caster = 1; caster < 4; caster++)
                {
                    // 分身仍隐藏时初始化本轮出场位置，出现后的跳跃落地使用 ActorMove。
                    Casters[caster].Pos = Center;
                    Casters[caster].EnableDraw();
                    Casters[caster].SetReadyToDraw();
                }
            }, $"第 {pair + 1} 次复制体出现");

            timeline.At(RowMin(JumpHit, pair), SelectJumpTargets, $"第 {pair + 1} 次选取最近四人");

            timeline.AtEach(Enumerable.Range(0, 4).GroupBy(source => JumpHit(pair, source)), moment => moment.Key,
                moment => ResolveJumps(round, moment), _ => $"第 {pair + 1} 次近点圆判定");

            timeline.AtEach(Enumerable.Range(0, 4).GroupBy(source => CleaveHit(pair, source)), moment => moment.Key,
                moment => ResolveCleaves(round, moment), _ => $"第 {pair + 1} 次消灭之脚判定");

            for (var caster = 0; caster < 4; caster++)
            {
                var source = caster;
                timeline.At(CleaveLock(pair, caster), () => LockCleave(round, source), $"第 {pair + 1} 次消灭之脚锁朝向 {caster + 1}");

                if (caster != 0)
                {
                    timeline.At(CleaveHit(pair, caster) + 3, () => Casters[source].ActorControl(ActorControlCategory.PlayActionTimeline, 0x1E39),
                        $"第 {pair + 1} 次复制体 {caster} 退场动画");
                    timeline.At(CleaveHit(pair, caster) + 4.5, () => Casters[source].Entity.DisableDraw(),
                        $"第 {pair + 1} 次隐藏复制体 {caster}");
                }
            }

            timeline.At(SpellHit(pair * 2 + 1) + 0.15, () =>
                PlanPartyMovement(Arena.Party.Select(actor => round.GatheringPosition(SimJobActions.For(actor.Job)?.Melee == true)).ToArray(),
                    GatheringArrival(pair), RowMax(CleaveLock, pair), northHeading),
                $"安排第 {pair + 1} 次前后刀集合");

            if (pair == 3 && round.FutureEnd)
            {
                var firstHit = RowMin(CleaveHit, pair);
                timeline.At(RowMax(CleaveLock, pair) + 0.1, () =>
                    PlanPartyMovement(Arena.Party.Select(actor => round.GatheringPosition(SimJobActions.For(actor.Job)?.Melee == true, finalDodge: true)).ToArray(),
                        firstHit, RowMax(CleaveHit, pair) + 0.2, northHeading, urgent: true),
                    "四名施法者锁定后安排最终穿背");
            }
        }

        private void PlanPartyMovement(SimPosition[] destinations, double arriveAt, double holdUntil, double northHeading, bool urgent = false)
        {
            for (var slot = 0; slot < 8; slot++)
            {
                if (slot == _selfSlot)
                    continue;

                // 解法只提供安全目的地和时间约束，出发、绕路、滑步与近战贪刀均由角色决定。
                Arena.Party[slot].MoveForMechanic(destinations[slot], _origin + arriveAt, _origin + holdUntil, urgent, northHeading);
            }
        }

        private static float Heading(Vector2 origin, Vector2 target) => (float)Math.Atan2(target.X - origin.X, target.Y - origin.Y);

        internal static readonly Vector2 Center = new Vector2(100, 100);
        internal const float TowerRadius = 4;
        internal const float SpellRadius = 5;
        internal const int MemberCount = 8;
        private const float TowerEdgeMargin = 0.05f;
        private static readonly Vector2[] LocalTowerCenters =
        {
            new Vector2(-(float)Math.Sqrt(32), (float)Math.Sqrt(32)),
            new Vector2((float)Math.Sqrt(32), (float)Math.Sqrt(32)),
        };

        // 参考点 (94.16974, 105.0749)、(95.60394, 103.6675) 的平均方向取最近的三度倍数。
        private static readonly double InitialDirection = Deg(-51);

        internal static SimPosition InitialPosition(int slot, bool melee)
        {
            if (slot < 0 || slot >= MemberCount)
                throw new ArgumentOutOfRangeException(nameof(slot), "职能下标必须在 0 至 7 之间。");

            var direction = slot < 4 ? InitialDirection : InitialDirection / 3;

            if (slot % 2 != 0)
                direction = -direction;

            return SimPosition.AnnularSector(Center, melee ? 5 : 7, direction, 1, Math.Abs(InitialDirection) / 6);
        }

        // 全部数组均使用 MT、ST、H1、H2、D1、D2、D3、D4 的零起始下标。
        private static readonly int[] Partners =
        {
            2,
            3,
            0,
            1,
            6,
            7,
            4,
            5
        };
        private static readonly bool[] GroupAByRound =
        {
            true,
            true,
            true,
            false,
            false,
            false,
            false,
            true
        };
        private static readonly SimPosition[] OddSoakers =
        {
            TowerCircle(new Vector2(-5.66f, 9.16f), 0),
            TowerCircle(new Vector2(2.20f, 6.50f), 1),
            TowerCircle(new Vector2(-6.30f, 4.70f), 0),
            TowerCircle(new Vector2(8.19f, 3.66f), 1),
        };
        private static readonly SimPosition[] OddHelpers =
        {
            // 沿用用户修正后的左侧分摊闲人点位，避开半场刀覆盖。
            TowerCircle(new Vector2(-10.14f, 5.11f)),
            TowerCircle(new Vector2(-5.66f, 11.66f)),
            // 右侧近战使用左侧坦克的镜像点；远程沿右塔同一圆周向后移动两米。
            TowerCircle(new Vector2(10.14f, 5.11f)),
            TowerCircle(AlongTower(new Vector2(10.14f, 5.11f), 1, 2)),
        };
        private static readonly SimPosition[] OddMeleeSoakers =
        {
            TowerCircle(new Vector2(-8, 8), 0),
            TowerCircle(new Vector2(8.13f, 8.13f), 1),
            TowerCircle(new Vector2(-4.95f, 4.95f), 0),
            TowerCircle(new Vector2(5.66f, 2.16f) + Vector2.Normalize(new Vector2(-1, 1)), 1),
        };
        private static readonly SimPosition[] OddMeleeHelpers =
        {
            TowerCircle(new Vector2(-2.45f, 2.45f)),
            TowerCircle(new Vector2(-9, 9)),
            TowerCircle(new Vector2(2.25f, 2.65f)),
            TowerCircle(new Vector2(2.65f, 2.25f)),
        };
        private static readonly Vector2[] EvenLeftOffsets =
        {
            new Vector2(-9.51f, 6.27f),
            new Vector2(-8.30f, 8.52f)
        };
        private static readonly SimPosition[] EvenSoakers =
        {
            // 两个扇环分别向彼此收进半个展角，外侧角边界仍经过各自原点位。
            TowerArc(EvenLeftOffsets[0], 0, TowerRadius - 0.35f, 0.25f, EvenLeftOffsets[1]),
            TowerArc(EvenLeftOffsets[1], 0, TowerRadius - 0.35f, 0.25f, EvenLeftOffsets[0]),
            TowerCircle(new Vector2(4.71f, 7.72f), 1),
            TowerArc(new Vector2(8.69f, 3.22f), 1, TowerRadius - 0.5f, 0.4f),
        };
        private static readonly SimPosition[] EvenHelpers =
        {
            TowerCircle(new Vector2(-1.90f, -3.50f)),
            TowerArc(new Vector2(-3.20f, 2.40f), 0, TowerRadius + 0.5f, 0.4f),
            TowerCircle(new Vector2(3.97f, -3.55f)),
            TowerArc(new Vector2(3.20f, 2.40f), 1, TowerRadius + 0.5f, 0.4f),
        };

        static P2遗弃末世()
        {
            ConstrainSpellTolerances(OddSoakers, OddHelpers, true);
            ConstrainSpellTolerances(OddMeleeSoakers, OddMeleeHelpers, true);
            ConstrainSpellTolerances(EvenSoakers, EvenHelpers, false);
        }

        /// <summary>从一米圆形容差开始收缩，整个范围与两座塔的边界都至少相隔五厘米。</summary>
        private static SimPosition TowerCircle(Vector2 position, int insideTower = -1)
        {
            var radius = 1f;

            for (var tower = 0; tower < LocalTowerCenters.Length; tower++)
            {
                var distance = Vector2.Distance(position, LocalTowerCenters[tower]);
                radius = Math.Min(radius, tower == insideTower
                    ? TowerRadius - TowerEdgeMargin - distance
                    : distance - TowerRadius - TowerEdgeMargin);
            }

            if (radius < 0)
                throw new InvalidOperationException("遗弃末世点位未留足塔边界余量，无法定义圆形容差。");

            return SimPosition.Ellipse(position, radius);
        }

        /// <summary>按原点位确定角度；最外半径处的切向半宽为半米，可向另一点收进半个展角。</summary>
        private static SimPosition TowerArc(Vector2 position, int tower, float radius, float radialTolerance, Vector2? towards = null)
        {
            var center = LocalTowerCenters[tower];
            var heading = Math.Atan2(position.X - center.X, position.Y - center.Y);
            var halfAngle = Math.Asin(0.5 / (radius + radialTolerance));

            if (towards.HasValue)
            {
                var other = towards.Value - center;
                var difference = Math.IEEERemainder(Math.Atan2(other.X, other.Y) - heading, Deg(360));
                heading += Math.Sign(difference) * halfAngle;
            }

            return SimPosition.AnnularSector(center, radius, heading, radialTolerance, halfAngle);
        }

        private static Vector2 AlongTower(Vector2 position, int tower, float arcLength)
        {
            var offset = position - LocalTowerCenters[tower];
            var angle = arcLength / offset.Length();
            return LocalTowerCenters[tower] + new Vector2(
                (float)(offset.X * Math.Cos(angle) - offset.Y * Math.Sin(angle)),
                (float)(offset.X * Math.Sin(angle) + offset.Y * Math.Cos(angle)));
        }

        /// <summary>只在初始化时收缩三套固定布局；运行时各人独立取点，不重抽队伍或改变判定。</summary>
        private static void ConstrainSpellTolerances(SimPosition[] soakers, SimPosition[] helpers, bool odd)
        {
            var original = soakers.Concat(helpers).ToArray();
            var reference = original.Select(position => position.Midpoint()).ToArray();
            var fanCount = odd ? 1 : 2;
            var baits = Enumerable.Range(0, fanCount).Select(source => Enumerable.Range(0, MemberCount)
                .Where(slot => slot != source).OrderBy(slot => Vector2.DistanceSquared(reference[source], reference[slot])).First()).ToArray();
            var expected = new bool[4, MemberCount];

            for (var source = fanCount; source < 4; source++)
                for (var slot = 0; slot < MemberCount; slot++)
                    expected[source, slot] = Vector2.Distance(reference[source], reference[slot]) <= SpellRadius;

            var scales = new float[MemberCount];
            Func<SimPosition[]> build = () => original.Select((position, slot) =>
            {
                double? heading = null;

                if (!odd && slot < 2)
                {
                    // 缩角时仍固定踩一、踩二外侧的角边界，不能悄悄离开原点位对应的射线。
                    var edge = EvenLeftOffsets[slot] - LocalTowerCenters[0];
                    var angle = Math.Atan2(edge.X, edge.Y);
                    heading = angle + Math.IEEERemainder(position.Heading - angle, Deg(360)) * scales[slot];
                }

                return position.ScaleTolerance(scales[slot], heading);
            }).ToArray();
            Func<bool> safe = () => IndependentSpellsAreSafe(build(), odd, baits, expected);

            if (!safe())
                throw new InvalidOperationException("遗弃末世布局在零容差下仍存在重复受击，需先修正点位。");

            // 先保留共同可用比例，再分别放宽各点，避免一个紧张的点位压缩所有人的容差。
            var lower = 0f;
            var upper = 1f;

            for (var iteration = 0; iteration < 18; iteration++)
            {
                var scale = (lower + upper) * 0.5f;

                for (var slot = 0; slot < MemberCount; slot++)
                    scales[slot] = scale;

                if (safe())
                    lower = scale;
                else
                    upper = scale;
            }

            for (var slot = 0; slot < MemberCount; slot++)
                scales[slot] = lower;

            for (var slot = 0; slot < MemberCount; slot++)
            {
                var min = scales[slot];
                var max = 1f;

                for (var iteration = 0; iteration < 18; iteration++)
                {
                    scales[slot] = (min + max) * 0.5f;

                    if (safe())
                        min = scales[slot];
                    else
                        max = scales[slot];
                }

                scales[slot] = min;
            }

            var constrained = build();

            if (!IndependentSpellsAreSafe(constrained, odd, baits, expected))
                throw new InvalidOperationException("遗弃末世容差收缩后仍无法保证独立取点安全。");

            Array.Copy(constrained, 0, soakers, 0, soakers.Length);
            Array.Copy(constrained, soakers.Length, helpers, 0, helpers.Length);
        }

        /// <summary>使用代表点周围的包围圆证明完整范围安全，而不是依赖少量随机样本碰巧通过。</summary>
        private static bool IndependentSpellsAreSafe(SimPosition[] positions, bool odd, int[] baits, bool[,] expected)
        {
            const double margin = 0.05;
            var points = positions.Select(position => position.Midpoint()).ToArray();
            var deviation = positions.Select(position => position.DeviationRadius).ToArray();

            for (var source = 0; source < 4; source++)
            {
                if (source >= baits.Length)
                {
                    for (var slot = 0; slot < MemberCount; slot++)
                    {
                        if (slot == source)
                            continue;

                        var distance = Vector2.Distance(points[source], points[slot]);
                        var uncertainty = deviation[source] + deviation[slot];

                        // 分摊必须始终带上指定队员，也必须始终排除后方引导扇形的闲人。
                        if (expected[source, slot] ? distance + uncertainty > SpellRadius - margin
                            : distance - uncertainty < SpellRadius + margin)
                            return false;
                    }

                    continue;
                }

                var bait = baits[source];
                var direction = points[bait] - points[source];
                var distanceToBait = direction.Length();
                var baitUncertainty = deviation[source] + deviation[bait];

                // 独立偏移后的引导角度不超过既有三十度限制。
                if (baitUncertainty > distanceToBait * 0.5 - margin)
                    return false;

                var baitAngle = Math.Asin(baitUncertainty / distanceToBait);

                for (var slot = 0; slot < MemberCount; slot++)
                {
                    if (slot == source || slot == bait)
                        continue;

                    var other = points[slot] - points[source];
                    var distance = other.Length();
                    var uncertainty = deviation[source] + deviation[slot];

                    if (distanceToBait + baitUncertainty + margin >= distance - uncertainty)
                        return false;

                    var angle = Math.Abs(Math.Atan2(direction.X * other.Y - direction.Y * other.X, Vector2.Dot(direction, other)));

                    if (uncertainty >= distance || angle <= Deg(45) + baitAngle + Math.Asin(uncertainty / distance) + 0.001)
                        return false;
                }
            }

            if (odd)
                return true;

            for (var helper = 4; helper < MemberCount; helper++)
                for (var slot = 0; slot < MemberCount; slot++)
                {
                    if (slot == helper)
                        continue;

                    if (Vector2.Distance(points[helper], points[slot]) - deviation[helper] - deviation[slot] < SpellRadius + margin)
                        return false;

                    if (slot < 4 && points[helper].Length() + deviation[helper] + margin >= points[slot].Length() - deviation[slot])
                        return false;
                }

            return true;
        }

        internal ForsakenMarker[] InitialMarkers { get; private set; }
        internal bool[] GroupA { get; private set; }
        internal ForsakenRound[] Rounds { get; private set; }

        /// <summary>按「U7b 绝妖星宝宝椅 v1.0.6」和预设选项分配八轮塔。初始北向从正北顺时针计数，塔每轮转过 45 度。</summary>
        internal void AssignPositions(Random random, int selfSlot = 0,
            ForsakenAssignment assignment = ForsakenAssignment.Random, bool optimizeMelee = false, bool helpersByRole = true)
        {
            if (random == null)
                throw new ArgumentNullException(nameof(random));

            if (selfSlot < 0 || selfSlot >= MemberCount)
                throw new ArgumentOutOfRangeException(nameof(selfSlot), "职能下标必须在 0 至 7 之间。");

            // 初始点名只有 32 种合法组合：TH/DPS 扇形钢铁互换，各自再抽一人分摊。
            // 先筛选再等概率抽取，避免反复重抽，也不偏向点名种类较多的 A 组。
            var candidates = (
                from fan in new[]
                {
                    true,
                    false
                }

                from support in Enumerable.Range(0, 4)
                from damage in Enumerable.Range(4, 4)
                where MatchesAssignment(assignment, selfSlot, fan, support, damage)
                select (SupportFan: fan, SupportStack: support, DamageStack: damage)).ToArray();
            var initial = candidates[random.Next(candidates.Length)];
            var supportFan = initial.SupportFan;
            var markers = Enumerable.Range(0, MemberCount)
                .Select(slot => (slot < 4) == supportFan ? ForsakenMarker.Fan : ForsakenMarker.Circle)
                .ToArray();
            var supportStack = initial.SupportStack;
            var damageStack = initial.DamageStack;
            markers[supportStack] = markers[damageStack] = ForsakenMarker.Stack;

            var coneStack = supportFan ? supportStack : damageStack;
            var circleStack = supportFan ? damageStack : supportStack;
            var activeA = new[]
            {
                Partners[coneStack],
                Partners[circleStack],
                coneStack,
                circleStack
            };
            var groupA = Enumerable.Range(0, MemberCount).Select(activeA.Contains).ToArray();
            var activeB = Enumerable.Range(0, MemberCount).Where(slot => !groupA[slot])
                .OrderBy(slot => MarkerOrder(markers[slot])).ThenBy(slot => slot).ToArray();
            var stacks = Enumerable.Repeat(4, MemberCount).ToArray();
            var initialNorth = random.Next(8);
            var rotation = random.Next(2) == 0 ? -1 : 1;
            var oddSoakers = optimizeMelee ? OddMeleeSoakers : OddSoakers;
            var oddHelpers = optimizeMelee ? OddMeleeHelpers : OddHelpers;
            InitialMarkers = (ForsakenMarker[])markers.Clone();
            GroupA = groupA;
            Rounds = new ForsakenRound[8];

            for (var index = 0; index < Rounds.Length; index++)
            {
                var odd = index % 2 == 0;
                var active = GroupAByRound[index] ? activeA : activeB;
                var north = NormalizeDirection(initialNorth + rotation * index);
                var localPositions = new SimPosition[MemberCount];
                var towerBySlot = Enumerable.Repeat(-1, MemberCount).ToArray();

                for (var slot = 0; slot < MemberCount; slot++)
                {
                    var positionIndex = Array.IndexOf(active, slot);

                    if (positionIndex < 0)
                    {
                        // 按初始点名分边时，扇形组在左、钢铁组在右；组内仍是 T/近战在前、H/远程在后。
                        var helperIndex = slot / 2;

                        if (!helpersByRole && !supportFan)
                            helperIndex = (helperIndex + 2) % 4;

                        localPositions[slot] = (odd ? oddHelpers : EvenHelpers)[helperIndex];
                        continue;
                    }

                    localPositions[slot] = (odd ? oddSoakers : EvenSoakers)[positionIndex];
                    towerBySlot[slot] = odd ? positionIndex % 2 : positionIndex / 2;
                }

                var beforeMarkers = (ForsakenMarker[])markers.Clone();
                var beforeStacks = (int[])stacks.Clone();
                var nextMarkers = odd
                    ? new[]
                {
                    ForsakenMarker.Fan,
                    ForsakenMarker.Fan,
                    ForsakenMarker.Circle,
                    ForsakenMarker.Circle
                }

                : new[]
                {
                    ForsakenMarker.Fan,
                    ForsakenMarker.Circle,
                    ForsakenMarker.Stack,
                    ForsakenMarker.Stack
                };
                Shuffle(nextMarkers, random);

                for (var i = 0; i < active.Length; i++)
                {
                    var slot = active[i];
                    stacks[slot]--;
                    markers[slot] = stacks[slot] == 0 ? ForsakenMarker.None : nextMarkers[i];
                }

                // 同类头标以刚才踩塔时的左右顺序决定下一次的位置，不再按职业重新排序。
                var nextActive = active.OrderBy(slot => MarkerOrder(markers[slot]))
                    .ThenBy(slot => localPositions[slot].Midpoint().X).ThenBy(slot => slot).ToArray();

                if (GroupAByRound[index])
                    activeA = nextActive;
                else
                    activeB = nextActive;

                var future = !odd && random.Next(2) == 0;
                var nextNorth = NormalizeDirection(initialNorth + rotation * (index + 1));
                var bait = index == 7
                    ? Center + new Vector2(0, -8)
                    : Transform(new Vector2(0, future ? -8 : 8), nextNorth);
                Rounds[index] = new ForsakenRound(
                    index + 1, north, (int[])active.Clone(), towerBySlot,
                    localPositions.Select(position => position.WithPosition(Transform(position.Pos, north))).ToArray(),
                    LocalTowerCenters.Select(position => Transform(position, north)).ToArray(),
                    new[]
                {
                    (byte)(NormalizeDirection(5 + north) + 1), (byte)(NormalizeDirection(3 + north) + 1)
                },
                    beforeMarkers, (ForsakenMarker[])markers.Clone(), beforeStacks, (int[])stacks.Clone(),
                    future, bait, index == 7 && future ? Center + new Vector2(0, 5) : bait);
            }

        }

        private static bool MatchesAssignment(ForsakenAssignment assignment, int slot, bool supportFan, int supportStack, int damageStack)
        {
            var stack = slot == supportStack || slot == damageStack;
            var groupA = stack || Partners[slot] == supportStack || Partners[slot] == damageStack;
            var fanGroup = (slot < 4) == supportFan;

            switch (assignment)
            {
                case ForsakenAssignment.Random:
                    return true;
                case ForsakenAssignment.GroupARandom:
                    return groupA;
                case ForsakenAssignment.GroupBRandom:
                    return !groupA;
                case ForsakenAssignment.GroupAFan:
                    return groupA && !stack && fanGroup;
                case ForsakenAssignment.GroupACircle:
                    return groupA && !stack && !fanGroup;
                case ForsakenAssignment.GroupAStackWithFan:
                    return stack && fanGroup;
                case ForsakenAssignment.GroupAStackWithCircle:
                    return stack && !fanGroup;
                case ForsakenAssignment.GroupBFan:
                    return !groupA && fanGroup;
                case ForsakenAssignment.GroupBCircle:
                    return !groupA && !fanGroup;
                default:
                    throw new ArgumentOutOfRangeException(nameof(assignment), "未识别的遗弃末世点名选项。");
            }
        }

        /// <summary>局部坐标的上方为 Boss，左右塔位于下方；返回游戏水平 XY 坐标。</summary>
        internal static Vector2 Transform(Vector2 position, int northDirection)
        {
            var angle = Deg(NormalizeDirection(northDirection) * 45);
            var cosine = (float)Math.Cos(angle);
            var sine = (float)Math.Sin(angle);
            return Center + new Vector2(position.X * cosine - position.Y * sine, position.X * sine + position.Y * cosine);
        }

        private static int NormalizeDirection(int direction) => (direction % 8 + 8) % 8;
        private static int MarkerOrder(ForsakenMarker marker) => marker == ForsakenMarker.Fan ? 0 : marker == ForsakenMarker.Circle ? 1 : 2;

        private static void Shuffle(ForsakenMarker[] values, Random random)
        {
            for (var i = values.Length - 1; i > 0; i--)
            {
                var target = random.Next(i + 1);
                var swap = values[target];
                values[target] = values[i];
                values[i] = swap;
            }
        }
    }

    /// <summary>机制时刻取自参考日志，以 BABC 开始读条为零点。</summary>
    internal static class ForsakenTiming
    {
        // 每组包含两轮塔，强制移动前后两轮各有自己的起始时刻。
        private const double TowerPairInterval = 21.027;
        internal static double TowerShow(int index) => (index % 2 == 0 ? 10.047 : 20.072) + TowerPairInterval * (index / 2);
        internal static double TowerHit(int index) => (index % 2 == 0 ? 20.183 : 30.215) + TowerPairInterval * (index / 2);
        internal static double SpellHit(int index) => (index % 2 == 0 ? 20.851 : 30.860) + TowerPairInterval * (index / 2);
        internal static double EndCast(int pair) => 23.140 + 20.928 * pair;

        private const double FirstCleaveSpacing = 0.0447;
        internal static double JumpHit(int pair, int source) => JumpHits[pair, source];
        internal static double CleaveLock(int pair, int source) => pair == 0
            ? 36.079 - FirstCleaveSpacing * source : LaterCleaveLocks[pair - 1, source];
        internal static double CleaveHit(int pair, int source) => pair == 0
            ? 41.0373 - FirstCleaveSpacing * source : LaterCleaveHits[pair - 1, source];

        // 二维数组的来源下标始终为本体、复制体一、复制体二、复制体三。
        private static readonly double[,] JumpHits =
        {
            {
                29.835,
                29.789,
                29.879,
                29.923
            },
            {
                50.713,
                50.891,
                50.757,
                50.757
            },
            {
                71.626,
                71.671,
                71.805,
                71.671
            },
            {
                92.799,
                92.576,
                92.620,
                92.620
            },
        };
        private static readonly double[,] LaterCleaveLocks =
        {
            {
                56.955,
                56.999,
                56.999,
                56.779
            },
            {
                77.862,
                77.682,
                77.907,
                77.907
            },
            {
                99.015,
                98.656,
                98.611,
                98.836
            },
        };
        private static readonly double[,] LaterCleaveHits =
        {
            {
                61.912,
                61.955,
                61.955,
                61.777
            },
            {
                82.852,
                82.674,
                82.897,
                82.897
            },
            {
                103.976,
                103.618,
                103.573,
                103.797
            },
        };

        // 偶数轮跳跃早于踩塔；全队必须先就位，避免跑动中的踩塔者误接近点圆。
        internal static double TowerPositionSnapshot(int index) => index % 2 == 0
            ? TowerHit(index) : Math.Min(TowerHit(index), RowMin(JumpHit, index / 2));
        internal static double TowerArrival(int index) => index > 0 && index % 2 == 0
            ? Math.Min(TowerHit(index), RowMin(CleaveHit, index / 2 - 1))
            : TowerPositionSnapshot(index);
        // 这里只声明机制允许离开和要求到位的时刻，具体何时出发、提前多久到达由实体决定。
        internal static double TowerMovementAvailable(int index) => index == 0 ? 8.7 : index % 2 == 0
            ? RowMax(CleaveLock, index / 2 - 1) + 0.01 : SpellHit(index - 1) + 0.15;
        internal static double GatheringArrival(int pair) => RowMin(CleaveLock, pair);
        internal static double RowMin(Func<int, int, double> time, int pair) => Enumerable.Range(0, 4).Min(source => time(pair, source));
        internal static double RowMax(Func<int, int, double> time, int pair) => Enumerable.Range(0, 4).Max(source => time(pair, source));
    }

    internal enum ForsakenMarker : ushort
    {
        None = 0,
        Stack = 0x2CB,
        Circle = 0x2CC,
        Fan = 0x2CD,
    }

    /// <summary>自己的初始点名限制；其余分配仍从符合机制规则的组合中随机选择。</summary>
    internal enum ForsakenAssignment
    {
        [RandomEnum(GroupARandom, GroupBRandom)]
        Random,
        [RandomEnum(GroupAFan, GroupACircle, GroupAStackWithFan, GroupAStackWithCircle)]
        GroupARandom,
        [RandomEnum(GroupBFan, GroupBCircle)]
        GroupBRandom,
        GroupAFan,
        GroupACircle,
        GroupAStackWithFan,
        GroupAStackWithCircle,
        GroupBFan,
        GroupBCircle,
    }

    /// <summary>一轮塔的头标、层数和固定解法站位；不包含任何原生实体或计时器。</summary>
    internal sealed class ForsakenRound
    {
        internal int Number { get; }
        internal int NorthDirection { get; }
        /// <summary>本轮相对北在场地中的 ACT 朝向；点位范围使用它解释相对角度。</summary>
        internal double NorthHeading => Math.PI - Deg(NorthDirection * 45);
        internal int[] Soakers { get; }
        internal int[] TowerBySlot { get; }
        /// <summary>实际移动使用的容差范围；角度相对于 NorthHeading，不随中心坐标重复旋转。</summary>
        internal SimPosition[] SafePositions { get; }
        /// <summary>范围的代表落点，仅用于顺位、解法名单与诊断；不作为随机落点缓存。</summary>
        internal Vector2[] Positions { get; }
        internal Vector2[] TowerCenters { get; }
        internal byte[] TowerMapIndices { get; }
        internal ForsakenMarker[] MarkersBefore { get; }
        internal ForsakenMarker[] MarkersAfter { get; }
        internal int[] StacksBefore { get; }
        internal int[] StacksAfter { get; }
        internal bool FutureEnd { get; }
        internal Vector2 BaitPosition { get; }
        internal Vector2 FinalDodgePosition { get; }

        /// <summary>前三次按下一轮塔的相对北集合，最后一次按场地正北；最终前刀单独去背面圆形范围。</summary>
        internal SimPosition GatheringPosition(bool melee, bool finalDodge = false)
        {
            if (Number == 8 && FutureEnd && finalDodge)
                return SimPosition.Ellipse(FinalDodgePosition, 3);

            var heading = Number == 8 || FutureEnd ? Math.PI : 0;
            return SimPosition.AnnularSector(P2遗弃末世.Center, melee ? 8 : 9.5f, heading, melee ? 1 : 1.5f, Deg(8));
        }

        internal ForsakenRound(int number, int northDirection, int[] soakers, int[] towerBySlot,
            SimPosition[] safePositions, Vector2[] towerCenters, byte[] towerMapIndices,
            ForsakenMarker[] markersBefore, ForsakenMarker[] markersAfter, int[] stacksBefore, int[] stacksAfter,
            bool futureEnd, Vector2 baitPosition, Vector2 finalDodgePosition)
        {
            Number = number;
            NorthDirection = northDirection;
            Soakers = soakers;
            TowerBySlot = towerBySlot;
            SafePositions = safePositions;
            Positions = safePositions.Select(position => position.Midpoint(NorthHeading)).ToArray();
            TowerCenters = towerCenters;
            TowerMapIndices = towerMapIndices;
            MarkersBefore = markersBefore;
            MarkersAfter = markersAfter;
            StacksBefore = stacksBefore;
            StacksAfter = stacksAfter;
            FutureEnd = futureEnd;
            BaitPosition = baitPosition;
            FinalDodgePosition = finalDodgePosition;
        }
    }
}
