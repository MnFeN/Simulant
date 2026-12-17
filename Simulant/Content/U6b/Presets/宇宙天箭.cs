using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    [PhaseSelectionOrder(6)]
    internal class 宇宙天箭 : SimPresetBase<Scene>
    {
        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);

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
            Role8Option(),
            Choice(nameof(Occurrence), "第几次天箭", ArrowOccurrence.First,
                (ArrowOccurrence.First, "第一次：宇宙龙炎"),
                (ArrowOccurrence.Second, "第二次：波动炮")),
            Choice(nameof(ArrowMode), "宇宙天箭模式", ArrowMode.Random,
                (ArrowMode.Random, "随机"),
                (ArrowMode.OutsideFirst, "先外侧"),
                (ArrowMode.InsideFirst, "先内侧")),
        };

        internal ArrowMode ArrowMode { get; set; }

        internal ArrowOccurrence Occurrence { get; set; }

        // 六条宽直线各用两个假人读条，每轮最多再有八条窄直线。
        private const int HelperCount = 20;
        private int[] _beamOrder;
        private int _chargeTarget;

        protected override void OnStart()
        {
            if (Self < 0 || Self >= 8)
                throw new InvalidOperationException("宇宙天箭的职能必须在 MT 至 D4 范围内。");

            PrepareParty();
            PlaceParty(_ => SpawnArea, Center);
            Scene.PrepareOmega();
            Scene.SpawnHelpers(HelperCount, new Vector3(Center, 0), Scene.HelperNameId);
            Scheduler.ScheduleAfter(3, StartMechanic, "实体就绪后开始宇宙天箭");
        }

        private void StartMechanic()
        {
            BeginTimeline();
            _beamOrder = Enumerable.Range(0, 8).ToArray();
            AssignmentRandom.Shuffle(_beamOrder, Random);
            _chargeTarget = Random.Next(8);
            Scene.StartOmegaCombat();
            _host.LogSim($"[宇宙天箭] 你的职能为 {Roles[Self]}；{(Occurrence == ArrowOccurrence.First ? "第一次，后接宇宙龙炎" : "第二次，后接波动炮")}；{(ArrowMode == ArrowMode.InsideFirst ? "先内侧" : "先外侧")}。");
            var timeline = 天箭直线.Build(this);
            var finish = FollowupHit(Occurrence);

            foreach (var slot in Enumerable.Range(0, 8))
            {
                if (slot == Self)
                    continue;

                timeline.AtEach(Route(ArrowMode, Occurrence, slot), move => move.Start,
                    move => Move(slot, move.Area, move.Arrival, finish + 1, urgent: move.Start > 0),
                    _ => $"{Roles[slot]} 天箭走位");
            }

            var followup = Occurrence == ArrowOccurrence.First ? Actions.宇宙龙炎_读条 : Actions.波动炮_读条;
            timeline.At(FollowupCast(Occurrence), () => Scene.Omega.CastUntargeted(followup), "天箭后续读条");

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
                if (Mistakes == 0)
                    MarkCorrect(Scene.Party[Self]);

                _host.LogSim($"[宇宙天箭] 流程结束，共 {Mistakes} 项失误，3 秒后回收模拟实体。");
            }, "天箭结果提示");

            timeline.At(finish + 4, FinishTimeline, "回收天箭模拟小队");

            QueueFromOrigin(timeline, "开始天箭时间轴");
        }

        protected override string FormatFailure(MechanicError error) => TimedFailure("宇宙天箭", error);
        protected override void SendFailure(string message, CheckResult result) => WarnWithEcho(message, result);

        /// <summary>两次近点死刑和远点分摊共用一次引导名单。</summary>
        private void ResolveDive()
        {
            var snapshot = Scene.Snapshot();
            var actualPositions = Positions(snapshot);
            var targets = DiveTargets(actualPositions);
            Scene.Run(snapshot, new CheckGroup(targets.Select(CreateDive))
            {
                Name = "宇宙龙炎",
                Failed = ReportFailures
            });

            AreaCheck CreateDive(int slot, int index)
            {
                var tank = index < 2;
                var action = tank ? Actions.宇宙龙炎_死刑 : Actions.宇宙龙炎_分摊;
                // 龙炎的完整特效需要指定引导者为目标。
                var target = Scene.Party[slot];
                var actor = Scene.NextDummy(Scene.Omega.Pos, (float)Scene.Omega.Pos.HeadingTo(target.Pos));
                return new AreaCheck(tank ? "宇宙龙炎近点死刑" : "宇宙龙炎远点分摊", action, centerSlot: slot)
                {
                    RequiredPlayers = tank ? 1 : 6,
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    Rule = members => tank
                        ? (slot < 2 && members.All(member => member.Slot < 2) ? null : "死刑必须由双 T 在近点单独引导。")
                        : (slot >= 2 && members.All(member => member.Slot >= 2) ? null : "分摊必须由非坦克在远点引导，由六名非坦克共同承担。")
                }.From(actor, target);
            }

            void ReportFailures(CheckResult result)
            {
                var offenders = FindOffenders(actualPositions, FollowupHit(Occurrence),
                    positions => ValidDive(positions, Actions.宇宙龙炎_死刑.Area, Actions.宇宙龙炎_分摊.Area));
                for (var index = 0; index < result.Children.Count; index++)
                {
                    var child = result.Children[index];
                    if (child.Success)
                        continue;

                    var target = targets[index];
                    var error = index == 2
                        ? child.DescribeFailure($"{Roles[target]} 引导的宇宙龙炎分摊", Enumerable.Range(2, 6), target)
                        : target < 2
                            ? child.DescribeFailure($"{Roles[target]} 引导的宇宙龙炎死刑", new[] { target }, target)
                            : MechanicError.Rule($"{Roles[target]} 误引导宇宙龙炎死刑", child.Participants.Select(member => member.Slot), child.Reason);
                    Report(error.WithAttribution(offenders, Self < 2 ? "自身未正确引导近点死刑，或与队友距离不足" : "自身未正确参与远点分摊，或误入近点死刑范围"));
                }
            }
        }

        private void ResolveBeams(int wave)
        {
            var targets = _beamOrder.Skip(wave * 4).Take(4).ToArray();
            var action = Actions.波动炮_分散;
            var snapshot = Scene.Snapshot();
            var actualPositions = Positions(snapshot);
            Scene.Run(snapshot, new CheckGroup(targets.Select(CreateBeam))
            {
                Name = $"第 {wave + 1} 组波动炮",
                Failed = ReportFailures
            });

            AreaCheck CreateBeam(int target)
            {
                var caster = Scene.NextDummy(Center, (float)Center.HeadingTo(Scene.Party[target].Pos));
                return new AreaCheck($"第 {wave + 1} 组 {Roles[target]} 的波动炮", action, Center)
                {
                    Heading = TargetHeading(actualPositions, target),
                    RequiredPlayers = 1,
                    FailureSeverity = MechanicFailureSeverity.Warning
                }.Untargeted(caster);
            }

            void ReportFailures(CheckResult result)
            {
                var offenders = FindOffenders(actualPositions, BeamHit(wave), positions => ValidBeams(positions, targets, action.Area));
                for (var index = 0; index < targets.Length; index++)
                {
                    var child = result.Children[index];
                    if (child.Success)
                        continue;

                    var target = targets[index];
                    Report(child.DescribeFailure($"第 {wave + 1} 组 {Roles[target]} 的波动炮分散", new[] { target }, target)
                        .WithAttribution(offenders, "自身引导的直线波及队友，或自身进入队友的直线范围"));
                }
            }
        }

        private void ResolveCharge()
        {
            var snapshot = Scene.Snapshot();
            var actualPositions = Positions(snapshot);
            var heading = TargetHeading(actualPositions, _chargeTarget);
            var front = ChargeFront(actualPositions, heading);
            var action = Actions.波动炮_分摊;

            var target = Scene.Party[_chargeTarget];
            Scene.Omega.FaceNetwork((float)Center.HeadingTo(target.Pos));
            Scene.Run(snapshot, new AreaCheck("波动炮八人分摊", action, Center)
            {
                Heading = heading,
                RequiredPlayers = 8,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Rule = members => front.All(slot => slot < 2) ? null : "双 T 必须站在分摊队列最前方挡枪。",
                Failed = ReportFailure
            }.From(Scene.Omega, target));

            void ReportFailure(CheckResult result)
            {
                var error = result.DescribeFailure("波动炮八人分摊", Enumerable.Range(0, 8), _chargeTarget)
                    .WithDetail("最前两人：" + string.Join(" ", front.Select(slot => Roles[slot])));
                var offenders = FindOffenders(actualPositions, FollowupHit(Occurrence),
                    positions => ValidCharge(positions, _chargeTarget, action.Area));
                Report(error.WithAttribution(offenders, Self < 2 ? "自身未在分摊前排挡枪" : "自身未进入分摊直线，或越过坦克站到前排"));
            }
        }

        private int[] FindOffenders(Vector2[] actualPositions, double time, Func<Vector2[], bool> valid)
            => FindOffenders(actualPositions, PositionsAt(ArrowMode, Occurrence, time), valid);

        private static Vector2[] Positions(PartySnapshot snapshot)
            => Enumerable.Range(0, 8).Select(slot => snapshot.Get(slot).Position).ToArray();

        internal static readonly Vector2 Center = new Vector2(100, 100);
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
        internal static readonly SimPosition SpawnArea = SimPosition.Ellipse(Center, 8);
        internal static double FollowupCast(ArrowOccurrence occurrence) => 天箭直线.Hit(3) + (occurrence == ArrowOccurrence.First ? 1.1 : 0);
        internal static double FollowupHit(ArrowOccurrence occurrence) => FollowupCast(occurrence) + (occurrence == ArrowOccurrence.First ? 8.1 : 11.3);
        internal static double BeamHit(int wave) => FollowupCast(ArrowOccurrence.Second) + 3 + 2 * wave;

        internal readonly struct RouteStep
        {
            internal readonly double Start, Arrival;
            internal readonly SimPosition Area;
            internal Vector2 Position => Area.Midpoint();

            internal RouteStep(double start, double arrival, SimPosition area)
            {
                Start = start;
                Arrival = arrival;
                Area = area;
            }
        }

        internal static Vector2 InitialPosition(ArrowOccurrence occurrence, int slot)
            => Center + new Vector2(-7.5f, -7.5f).RotateDir(-Quadrant(occurrence, slot), 4);

        /// <summary>以格心的方向和半径定义扇环：径向 ±1.5 米，角度 ±1°，避免波动炮分散时横向靠近队友。</summary>
        internal static SimPosition SafeCell(Vector2 position)
            => SimPosition.AnnularSector(Center, Distance(Center, position), Center.HeadingTo(position), 1.5f, 1.Deg());

        internal static RouteStep[] Route(ArrowMode mode, ArrowOccurrence occurrence, int slot)
        {
            var steps = new List<RouteStep>
            {
                new RouteStep(0, 天箭直线.Hit(0) - 0.05, SafeCell(InitialPosition(occurrence, slot)))
            };
            var support = slot < 4;

            void Add(int wave, float x, float y, int? arriveWave = null)
            {
                // 判定前进入安全格即可，允许稍后走完格内剩余路程，给原生移动更新留出余量。
                steps.Add(new RouteStep(天箭直线.Hit(wave - 1) + 0.02, 天箭直线.Hit(arriveWave ?? wave) + 0.3,
                    SafeCell(Center + new Vector2(x, y).RotateDir(-Quadrant(occurrence, slot), 4))));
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

            var gather = occurrence == ArrowOccurrence.First ? 天箭直线.Hit(6) + 0.05 : Math.Max(BeamHit(1), 天箭直线.Hit(6)) + 0.05;
            steps.Add(new RouteStep(gather, FollowupHit(occurrence) - 0.15, FinalArea(occurrence, slot)));
            return steps.ToArray();
        }

        internal static SimPosition FinalArea(ArrowOccurrence occurrence, int slot)
        {
            if (slot < 2)
                return SimPosition.Ellipse(Center + (occurrence == ArrowOccurrence.First
                    ? (slot == 0 ? new Vector2(0, -7.5f) : new Vector2(7.5f, 0))
                    : new Vector2(-4 - slot, 4 + slot)), 1);

            // 人群在左下分散站进同一个扇环；第二次收窄角度，保证任意队员被点名时全员仍在线内。
            return SimPosition.AnnularSector(Center, 12, (-45).Deg(), 1,
                (occurrence == ArrowOccurrence.First ? 8 : 5).Deg());
        }

        /// <summary>用于归责的参考站位；只判断这些站位对应的技能范围，不按距导航点的距离画叉。</summary>
        internal static Vector2[] PositionsAt(ArrowMode mode, ArrowOccurrence occurrence, double time)
            => PositionsAt(Enumerable.Range(0, 8).Select(slot => Route(mode, occurrence, slot)).ToArray(), time);

        internal static Vector2[] PositionsAt(RouteStep[][] routes, double time, double delay = 0.1)
        {
            var positions = new Vector2[8];
            for (var slot = 0; slot < positions.Length; slot++)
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

                positions[slot] = position;
            }
            return positions;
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
            => (float)Center.HeadingTo(positions[target]);

        internal static int[] ChargeFront(Vector2[] positions, float heading)
        {
            var direction = UnitVector(heading);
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
