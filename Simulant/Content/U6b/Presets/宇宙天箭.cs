using static Simulant.Utils.Maths.Angles;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6b.Presets
{
    [PhaseSelectionOrder(6)]
    internal class 宇宙天箭 : SimPresetBase
    {
        internal override SimScene CreateScene(SimEntityManager entities) => new Scene(_host, entities);

        public override int TerritoryId => 1122;
        public override string Name => "P6 宇宙天箭";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 14);
        public override PhaseData Phase => Scene.P6;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override int Level => 90;
        public override string Description =>
            "第一次：T 按第二次路径，其余人左下起步；治疗按第二次路径走位到正点，最后回左下分摊。\n\n" +
            "第二次：TH 正点、DPS 斜点分散，两组波动炮后左下集合，双 T 站在人群前挡枪。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            new ComboBoxOption<int>(nameof(PlayerSlot), "自己的职能", 1,
                new Map<int>
            {
                [1] = "MT", [2] = "ST", [3] = "H1", [4] = "H2",
                    [5] = "D1", [6] = "D2", [7] = "D3", [8] = "D4"
            }),
            new ComboBoxOption<ArrowOccurrence>(nameof(Occurrence), "第几次天箭", ArrowOccurrence.First,
                new Map<ArrowOccurrence>
            {
                [ArrowOccurrence.First] = "第一次：宇宙龙炎",
                    [ArrowOccurrence.Second] = "第二次：波动炮"
            }),
            new ComboBoxOption<ArrowMode>(nameof(ArrowMode), "宇宙天箭模式", ArrowMode.Random,
                new Map<ArrowMode>
            {
                [ArrowMode.Random] = "随机",
                    [ArrowMode.OutsideFirst] = "先外侧",
                    [ArrowMode.InsideFirst] = "先内侧"
            }),
        };

        [SimOption]
        internal int PlayerSlot { get; set; }

        [SimOption]
        internal ArrowMode ArrowMode { get; set; }

        [SimOption]
        internal ArrowOccurrence Occurrence { get; set; }

        private Scene Arena => (Scene)CurrentScene;
        private readonly SimActor[] _helpers = new SimActor[20];
        private readonly HashSet<int> _marked = new HashSet<int>();
        private int[] _beamOrder;
        private int _chargeTarget, _mistakes;
        private double _origin;
        private int SelfSlot => PlayerSlot - 1;

        protected override void BuildTimeline(SimTimeline timeline)
        {
            if (SelfSlot < 0 || SelfSlot >= 8)
                throw new InvalidOperationException("宇宙天箭的职能必须在 MT 至 D4 范围内。");

            _mistakes = 0;
            _marked.Clear();
            timeline.At(0, () => Arena.GeneratePartyMembers(PlayerSlot, PrepareActors), "生成天箭模拟小队");
        }

        private void PrepareActors()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                Arena.Party[slot].Pos = SpawnArea.Sample(Random);
                Arena.Party[slot].Heading = Heading(Center - Arena.Party[slot].Pos);
            }

            var actorReady = SimScene.WhenAllActorsReady(1 + _helpers.Length, () =>
                Scheduler.ScheduleAfter(3, StartMechanic, "实体就绪后开始宇宙天箭"));

            Arena.PrepareOmega(actorReady);

            Arena.SpawnHelpers(_helpers, new Vector3(100, 100, 0), actorReady);
        }

        private void StartMechanic()
        {
            _origin = Scheduler.ElapsedSeconds;
            _beamOrder = Enumerable.Range(0, 8).ToArray();

            for (var i = 7; i > 0; i--)
            {
                var j = Random.Next(i + 1);
                var value = _beamOrder[i];
                _beamOrder[i] = _beamOrder[j];
                _beamOrder[j] = value;
            }

            _chargeTarget = Random.Next(8);
            Arena.StartOmegaCombat();
            _host.LogSim($"[宇宙天箭] 你的职能为 {Roles[SelfSlot]}；{(Occurrence == ArrowOccurrence.First ? "第一次，后接宇宙龙炎" : "第二次，后接波动炮")}；{(ArrowMode == ArrowMode.InsideFirst ? "先内侧" : "先外侧")}。");
            var timeline = new SimTimeline();
            var finish = FollowupHit(Occurrence);
            timeline.At(0, () => Arena.Omega.Cast(ActionId.宇宙天箭_读条), "宇宙天箭读条");
            var nextHelper = 0;

            for (var set = 0; set < 2; set++)
            {
                var lines = InitialLines((ArrowMode == ArrowMode.InsideFirst) == (set == 0));

                foreach (var shot in lines)
                {
                    var index = nextHelper++;

                    timeline.At(set * Interval, () =>
                    {
                        PlaceHelper(index, shot.Position, shot.Heading).Cast(ActionId.宇宙天箭_首段);
                        PlaceHelper(index + 6, shot.Position, shot.Heading).Cast(ActionId.宇宙天箭_预兆);
                    }, "天箭宽直条预兆");
                }
            }

            for (var wave = 0; wave < 8; wave++)
            {
                var index = wave;
                var shots = Wave(ArrowMode, wave);

                if (shots.Length != 0)
                    timeline.At(Hit(wave), () => ResolveArrows(index, shots), $"第 {wave + 1} 次天箭判定");
            }

            for (var slot = 0; slot < 8; slot++)
            {
                if (slot == SelfSlot)
                    continue;

                var actor = Arena.Party[slot];

                timeline.AtEach(Route(ArrowMode, Occurrence, slot), move => move.Start,
                    move => actor.MoveForMechanic(move.Area, _origin + move.Arrival, _origin + finish + 1, urgent: move.Start > 0),
                    _ => $"{Roles[slot]} 天箭走位");
            }

            timeline.At(FollowupCast(Occurrence), () => Arena.Omega.Cast(Occurrence == ArrowOccurrence.First ? ActionId.宇宙龙炎_读条 : ActionId.波动炮_读条), "天箭后续读条");

            if (Occurrence == ArrowOccurrence.Second)
                timeline.AtEach(Enumerable.Range(0, 2), BeamHit, ResolveBeams, wave => $"第 {wave + 1} 组四人波动炮");

            timeline.At(finish, () =>
            {
                if (Occurrence == ArrowOccurrence.First)
                    ResolveDive();
                else
                    ResolveCharge();
            }, "天箭后续分摊判定");

            timeline.At(finish + 1, () =>
            {
                if (_mistakes == 0)
                    ShowMarker(SelfSlot, "m0489trg_a0c");

                _host.LogSim($"[宇宙天箭] 流程结束，共 {_mistakes} 项失误，3 秒后回收模拟实体。");
            }, "天箭结果提示");

            timeline.At(finish + 4, FinishTimeline, "回收天箭模拟小队");

            Scheduler.Schedule(_origin, () => Play(timeline), "开始天箭时间轴");
        }

        private SimActor PlaceHelper(int index, Vector2 position, float heading)
        {
            var actor = _helpers[index];
            actor.Pos = position;
            actor.Heading = heading;
            return actor;
        }

        private void Report(MechanicError error)
        {
            _mistakes++;

            foreach (var slot in error.Offenders)
                if (_marked.Add(slot))
                    ShowMarker(slot, "m0489trg_b0c");

            var message = FormattableString.Invariant($"[宇宙天箭] {Scheduler.ElapsedSeconds - _origin:0.000} 秒：") + error.Format(SelfSlot, slot => Roles[slot]);
            _host.LogWarning(message);

            try
            {
                GameChat.SendEcho(message, playSound: true);
            }
            catch (Exception errorSending)
            {
                _host.LogWarning("[宇宙天箭] 默语提示发送失败：" + errorSending.Message);
            }
        }

        private void ShowMarker(int slot, string marker)
        {
            try
            {
                VfxManager.ShowLockOn(Arena.Party[slot].Address, marker);
            }
            catch (Exception error)
            {
                _host.LogWarning("[宇宙天箭] 结果提示特效显示失败：" + error.Message);
            }
        }

        private static float Heading(Vector2 direction) => (float)Math.Atan2(direction.X, direction.Y);

        private void ResolveArrows(int wave, Shot[] shots)
        {
            Arena.EntityManager.RunMechanic(new MechanicGroup(shots.Select((shot, index) => new AreaMechanic($"第 {wave + 1} 次天箭",
                ActionArea.FromAction(shot.Action), shot.Position)
            {
                Heading = shot.Heading,
                MaxPlayers = 0,
                FailureSeverity = MechanicFailureSeverity.Warning, // 宽直条由读条结束自动演出，窄直条在本次判定统一播放。
                Visual = result =>
                {
                    if (shot.Action == ActionId.宇宙天箭_后续)
                        PlaceHelper(12 + index, shot.Position, shot.Heading).Execute(shot.Action, result.HitActors);
                },
            }))
            {
                Name = $"第 {wave + 1} 次天箭",
                Failed = result =>
                {
                    var hit = result.Children.Where(child => !child.Success).SelectMany(child => child.Participants).Select(member => member.Slot).Distinct().ToArray();
                    Report(MechanicError.Fixed($"第 {wave + 1} 次天箭", Array.Empty<int>(), hit)
                        .WithAttribution(hit, "自身进入天箭伤害范围"));
                },
            });
        }

        private void ResolveDive()
        {
            var tankArea = ActionArea.FromAction(ActionId.宇宙龙炎_死刑);
            var stackArea = ActionArea.FromAction(ActionId.宇宙龙炎_分摊);
            Vector2[] actualPositions = null;
            int[] targets = null;

            Arena.EntityManager.RunMechanic(new MechanicGroup(Enumerable.Range(0, 3).Select(index => new AreaMechanic(index < 2 ? "宇宙龙炎近点死刑" : "宇宙龙炎远点分摊",
                index < 2 ? tankArea : stackArea)
            {
                RequiredPlayers = index < 2 ? 1 : 6,
                FailureSeverity = MechanicFailureSeverity.Warning,
                CenterAtResolve = snapshot =>
                {
                    actualPositions = actualPositions ?? Positions(snapshot);
                    targets = targets ?? DiveTargets(actualPositions);
                    return snapshot.Get(targets[index]).Position;
                },
                Check = members => index < 2
                    ? (targets[index] < 2 && members.All(member => member.Slot < 2) ? null : "死刑必须由双 T 在近点单独引导。")
                    : (targets[index] >= 2 && members.All(member => member.Slot >= 2) ? null : "分摊必须由非坦克在远点引导，由六名非坦克共同承担。"), // 龙炎在被引导者身上播放，必须提供目标，单播施法者动作不会产生完整特效。
                Visual = result => PlaceHelper(12 + index, Arena.Omega.Pos, Heading(Arena.Party[targets[index]].Pos - Arena.Omega.Pos))
                        .ExecuteActionEffect(index < 2 ? ActionId.宇宙龙炎_死刑 : ActionId.宇宙龙炎_分摊, Arena.Party[targets[index]], hitTargets: result.HitActors),
            }))
            {
                Name = "宇宙龙炎",
                Failed = result =>
                {
                    var offenders = FindOffenders(actualPositions, FollowupHit(Occurrence),
                        positions => ValidDive(positions, tankArea, stackArea));

                    for (var index = 0; index < 3; index++)
                    {
                        var child = result.Children[index];

                        if (child.Success)
                        continue;

                        var target = targets[index];
                        var actual = child.Participants.Select(member => member.Slot).ToArray();
                        var error = index == 2
                            ? MechanicError.Targeted($"{Roles[target]} 引导的宇宙龙炎分摊", Enumerable.Range(2, 6), actual, target, child.Reason)
                            : target < 2
                                ? MechanicError.Targeted($"{Roles[target]} 引导的宇宙龙炎死刑", new[]
                        {
                            target
                        }, actual, target, child.Reason)
                                : MechanicError.Rule($"{Roles[target]} 误引导宇宙龙炎死刑", actual, child.Reason);
                        Report(error.WithAttribution(offenders, SelfSlot < 2 ? "自身未正确引导近点死刑，或与队友距离不足" : "自身未正确参与远点分摊，或误入近点死刑范围"));
                    }
                },
            });
        }

        private void ResolveBeams(int wave)
        {
            var targets = _beamOrder.Skip(wave * 4).Take(4).ToArray();
            var area = ActionArea.FromAction(ActionId.波动炮_分散);
            Vector2[] actualPositions = null;

            Arena.EntityManager.RunMechanic(new MechanicGroup(targets.Select((target, index) => new AreaMechanic($"第 {wave + 1} 组 {Roles[target]} 的波动炮",
                area, Center)
            {
                HeadingAtResolve = snapshot =>
                {
                    actualPositions = actualPositions ?? Positions(snapshot);
                    return TargetHeading(actualPositions, target);
                },
                RequiredPlayers = 1,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Visual = result => PlaceHelper(12 + index, Center,
                    Heading(Arena.Party[target].Pos - Center)).Execute(ActionId.波动炮_分散, result.HitActors),
            }))
            {
                Name = $"第 {wave + 1} 组波动炮",
                Failed = result =>
                {
                    var offenders = FindOffenders(actualPositions, BeamHit(wave), positions => ValidBeams(positions, targets, area));

                    for (var index = 0; index < targets.Length; index++)
                    {
                        var child = result.Children[index];

                        if (child.Success)
                        continue;

                        var target = targets[index];
                        Report(child.DescribeFailure($"第 {wave + 1} 组 {Roles[target]} 的波动炮分散", new[]
                        {
                            target
                        }, target)
                            .WithAttribution(offenders, "自身引导的直线波及队友，或自身进入队友的直线范围"));
                    }
                },
            });
        }

        private void ResolveCharge()
        {
            var area = ActionArea.FromAction(ActionId.波动炮_分摊);
            Vector2[] actualPositions = null;
            int[] front = null;

            Arena.EntityManager.RunMechanic(new AreaMechanic("波动炮八人分摊", area, Center)
            {
                RequiredPlayers = 8,
                FailureSeverity = MechanicFailureSeverity.Warning,
                HeadingAtResolve = snapshot =>
                {
                    actualPositions = Positions(snapshot);
                    var heading = TargetHeading(actualPositions, _chargeTarget);
                    front = ChargeFront(actualPositions, heading);
                    return heading;
                },
                Check = members => front.All(slot => slot < 2) ? null : "双 T 必须站在分摊队列最前方挡枪。",
                Visual = result =>
                {
                    Arena.Omega.FaceNetwork(Heading(Arena.Party[_chargeTarget].Pos - Center));
                    Arena.Omega.ExecuteActionEffect(ActionId.波动炮_分摊, Arena.Party[_chargeTarget], hitTargets: result.HitActors);
                },
                Failed = result => Report(result.DescribeFailure("波动炮八人分摊", Enumerable.Range(0, 8), _chargeTarget)
                    .WithDetail("最前两人：" + string.Join(" ", front.Select(slot => Roles[slot])))
                    .WithAttribution(FindOffenders(actualPositions, FollowupHit(Occurrence),
                        positions => ValidCharge(positions, _chargeTarget, area)),
                        SelfSlot < 2 ? "自身未在分摊前排挡枪" : "自身未进入分摊直线，或越过坦克站到前排")),
            });
        }

        private int[] FindOffenders(Vector2[] actualPositions, double time, Func<Vector2[], bool> valid)
            => FindOffenders(actualPositions, PositionsAt(ArrowMode, Occurrence, time), valid);

        private static Vector2[] Positions(PartySnapshot snapshot)
            => Enumerable.Range(0, 8).Select(slot => snapshot.Get(slot).Position).ToArray();

        internal static readonly Vector2 Center = new Vector2(100, 100);
        internal static readonly string[] Roles =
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
        // 从左上起，顺时针旋转；TH 最终到正点，DPS 最终留在斜点。
        private static readonly int[] Quadrants =
        {
            0,
            1,
            3,
            2,
            3,
            2,
            0,
            1
        };
        internal const double FirstHit = 8.08;
        internal const double Interval = 2.005;
        internal static readonly SimPosition SpawnArea = SimPosition.Ellipse(Center, 8);
        internal static double Hit(int wave) => FirstHit + Interval * wave;
        internal static double FollowupCast(ArrowOccurrence occurrence) => Hit(3) + (occurrence == ArrowOccurrence.First ? 1.1 : 0);
        internal static double FollowupHit(ArrowOccurrence occurrence) => FollowupCast(occurrence) + (occurrence == ArrowOccurrence.First ? 8.1 : 11.3);
        internal static double BeamHit(int wave) => FollowupCast(ArrowOccurrence.Second) + 3 + 2 * wave;

        internal readonly struct Shot
        {
            internal readonly Vector2 Position;
            internal readonly float Heading;
            internal readonly ActionId Action;
            internal Shot(Vector2 position, float heading, ActionId action)
            {
                Position = position;
                Heading = heading;
                Action = action;
            }
        }

        internal readonly struct Move
        {
            internal readonly double Start, Arrival;
            internal readonly SimPosition Area;
            internal Vector2 Position => Area.Midpoint();

            internal Move(double start, double arrival, SimPosition area)
            {
                Start = start;
                Arrival = arrival;
                Area = area;
            }
        }

        internal static Shot[] InitialLines(bool inside)
        {
            var offsets = inside ? new[]
            {
                0f
            }

            : new[]
            {
                -15f,
                15f
            };
            return offsets.SelectMany(offset => new[]
            {
                new Shot(new Vector2(80, 100 + offset), (float)Deg(90), ActionId.宇宙天箭_首段),
                new Shot(new Vector2(100 + offset, 80), 0, ActionId.宇宙天箭_首段),
            }).ToArray();
        }

        internal static Shot[] Wave(ArrowMode mode, int wave)
        {
            var shots = new List<Shot>();

            for (var set = 0; set < 2; set++)
            {
                var inside = (mode == ArrowMode.InsideFirst) == (set == 0);
                var step = wave - set;

                if (step < 0 || step > (inside ? 3 : 6))
                    continue;

                if (step == 0)
                {
                    shots.AddRange(InitialLines(inside));
                    continue;
                }

                var offset = inside ? 7.5f + 5 * (step - 1) : 7.5f - 5 * (step - 1);

                foreach (var sign in new[]
                {
                    -1,
                    1
                }

                )
                {
                    shots.Add(new Shot(new Vector2(80, 100 + sign * offset), (float)Deg(90), ActionId.宇宙天箭_后续));
                    shots.Add(new Shot(new Vector2(100 + sign * offset, 80), 0, ActionId.宇宙天箭_后续));
                }
            }

            return shots.ToArray();
        }

        internal static Vector2 InitialPosition(ArrowOccurrence occurrence, int slot)
            => Rotate(new Vector2(-7.5f, -7.5f), Quadrant(occurrence, slot));

        /// <summary>以格心的方向和半径定义扇环：径向 ±1.5 米，角度 ±1°，避免波动炮分散时横向靠近队友。</summary>
        internal static SimPosition SafeCell(Vector2 position)
        {
            var offset = position - Center;
            return SimPosition.AnnularSector(Center, offset.Length(), Math.Atan2(offset.X, offset.Y), 1.5f, Deg(1));
        }

        internal static Move[] Route(ArrowMode mode, ArrowOccurrence occurrence, int slot)
        {
            var steps = new List<Move>
            {
                new Move(0, Hit(0) - 0.05, SafeCell(InitialPosition(occurrence, slot)))
            };
            var support = slot < 4;

            void Add(int wave, float x, float y, int? arriveWave = null)
            {
                // 判定前进入安全格即可，允许稍后走完格内剩余路程，给原生移动更新留出余量。
                steps.Add(new Move(Hit(wave - 1) + 0.02, Hit(arriveWave ?? wave) + 0.3,
                    SafeCell(Rotate(new Vector2(x, y), Quadrant(occurrence, slot)))));
            }

            if (mode == ArrowMode.InsideFirst)
            {
                Add(1, -2.5f, -2.5f);
                // DPS 连续穿过两格；第三轮先进入外侧安全区，第四轮前再到最外侧格心附近。
                Add(3, support ? -7.5f : -12.5f, support ? -7.5f : -12.5f, support ? 3 : 4);

                if (support)
                {
                    Add(4, -7.5f, -12.5f);
                    Add(5, -2.5f, -12.5f);
                }

                Add(6, support ? 0 : -7.5f, -7.5f);
            }
            else
            {
                Add(1, -12.5f, -12.5f);
                Add(3, -7.5f, -7.5f);
                Add(4, support ? -2.5f : -12.5f, -12.5f);
                Add(5, support ? 0 : -7.5f, -7.5f);
            }

            var gather = occurrence == ArrowOccurrence.First ? Hit(6) + 0.05 : Math.Max(BeamHit(1), Hit(6)) + 0.05;
            steps.Add(new Move(gather, FollowupHit(occurrence) - 0.15, FinalArea(occurrence, slot)));
            return steps.ToArray();
        }

        internal static SimPosition FinalArea(ArrowOccurrence occurrence, int slot)
        {
            if (slot < 2)
                return SimPosition.Ellipse(Center + (occurrence == ArrowOccurrence.First
                    ? (slot == 0 ? new Vector2(0, -7.5f) : new Vector2(7.5f, 0))
                    : new Vector2(-4 - slot, 4 + slot)), 1);

            // 人群在左下分散站进同一个扇环；第二次收窄角度，保证任意队员被点名时全员仍在线内。
            return SimPosition.AnnularSector(Center, 12, Deg(-45), 1,
                Deg(occurrence == ArrowOccurrence.First ? 8 : 5));
        }

        /// <summary>用于归责的参考站位；只判断这些站位对应的技能范围，不按距导航点的距离画叉。</summary>
        internal static Vector2[] PositionsAt(ArrowMode mode, ArrowOccurrence occurrence, double time)
            => PositionsAt(Enumerable.Range(0, 8).Select(slot => Route(mode, occurrence, slot)).ToArray(), time);

        internal static Vector2[] PositionsAt(Move[][] routes, double time, double delay = 0.1)
        {
            return Enumerable.Range(0, 8).Select(slot =>
            {
                var moves = routes[slot];
                var position = moves[0].Position;

                for (var i = 1; i < moves.Length; i++)
                {
                    var move = moves[i];

                    if (time < move.Start)
                        break;

                    var delta = move.Position - position;
                    var length = delta.Length();
                    var end = i + 1 < moves.Length ? Math.Min(time, moves[i + 1].Start) : time;
                    var distance = Math.Max(0, end - move.Start - delay) * 6;
                    position = length <= distance ? move.Position : position + delta * (float)(distance / length);
                }

                return position;
            }).ToArray();
        }

        internal static int[] DiveTargets(Vector2[] positions)
        {
            var order = Enumerable.Range(0, 8).OrderBy(slot => Vector2.DistanceSquared(positions[slot], Center)).ThenBy(slot => slot).ToArray();
            return new[]
            {
                order[0],
                order[1],
                order[7]
            };
        }

        internal static int[] Hits(Vector2[] positions, ActionArea area, Vector2 center, float heading = 0)
            => Enumerable.Range(0, 8).Where(slot => area.Contains(positions[slot], center, heading)).ToArray();

        internal static float TargetHeading(Vector2[] positions, int target)
            => (float)Math.Atan2(positions[target].X - Center.X, positions[target].Y - Center.Y);

        internal static int[] ChargeFront(Vector2[] positions, float heading)
        {
            var direction = new Vector2((float)Math.Sin(heading), (float)Math.Cos(heading));
            return Enumerable.Range(0, 8).OrderBy(slot => Vector2.Dot(positions[slot] - Center, direction)).ThenBy(slot => slot).Take(2).ToArray();
        }

        internal static bool ValidDive(Vector2[] positions, ActionArea tankArea, ActionArea stackArea)
        {
            var targets = DiveTargets(positions);
            return targets[0] < 2 && targets[1] < 2 && targets[2] >= 2
                && targets.Take(2).All(target => Hits(positions, tankArea, positions[target]).SequenceEqual(new[]
            {
                target
            }))
                && Hits(positions, stackArea, positions[targets[2]]).SequenceEqual(Enumerable.Range(2, 6));
        }

        internal static bool ValidBeams(Vector2[] positions, int[] targets, ActionArea area)
            => targets.All(target => Hits(positions, area, Center, TargetHeading(positions, target)).SequenceEqual(new[]
        {
            target
        }));

        internal static bool ValidCharge(Vector2[] positions, int target, ActionArea area)
        {
            var heading = TargetHeading(positions, target);
            return Hits(positions, area, Center, heading).Length == 8 && ChargeFront(positions, heading).All(slot => slot < 2);
        }

        /// <summary>逐人代入实际位置，只有其位置单独破坏技能安全条件时才画叉；多人共同偏移不强行归责。</summary>
        internal static int[] FindOffenders(Vector2[] actual, Vector2[] reference, Func<Vector2[], bool> valid)
        {
            if (!valid(reference))
                return Array.Empty<int>();

            var offenders = new List<int>();
            var trial = (Vector2[])reference.Clone();

            for (var slot = 0; slot < 8; slot++)
            {
                trial[slot] = actual[slot];

                if (!valid(trial))
                    offenders.Add(slot);

                trial[slot] = reference[slot];
            }

            return offenders.ToArray();
        }

        private static int Quadrant(ArrowOccurrence occurrence, int slot)
            => occurrence == ArrowOccurrence.First && slot >= 2 ? 3 : Quadrants[slot];

        private static Vector2 Rotate(Vector2 offset, int turns)
        {
            for (var i = 0; i < turns; i++)
                offset = new Vector2(-offset.Y, offset.X);

            return Center + offset;
        }
    }

    internal enum ArrowMode
    {
        [RandomEnum(OutsideFirst, InsideFirst)]
        Random,
        OutsideFirst,
        InsideFirst,
    }

    internal enum ArrowOccurrence
    {
        First = 1,
        Second,
    }
}
