using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    [PhaseSelectionOrder(6)]
    internal sealed class P61宇宙天箭 : U6bPreset
    {
        public override string Name => "P6-1 宇宙天箭";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 14);
        public override PhaseData Phase => Scene.P6;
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

        // 两组宽直线共取用 12 次木人，第二组 7.7 秒读条结束前还会结算第一组的 2 或 4 条宽直线。
        // 后续每轮最多 8 条直线。
        protected override int HelperCount => 20;
        private int[] _beamOrder;
        private int _chargeTarget;

        protected override void PrepareBosses() => Scene.PrepareP6Omega();
        internal override SimPosition InitialPartyPosition(int slot) => SpawnArea;
        protected override void SetOpeningEnmity() => Scene.StartP6Combat();

        internal override SimTimeline BuildExercise()
        {
            _beamOrder = Enumerable.Range(0, 8).ToArray();
            AssignmentRandom.Shuffle(_beamOrder, Random);
            _chargeTarget = Random.Next(8);
            _host.LogSim($"[宇宙天箭] 你的职能为 {Roles[Self]}；{(Occurrence == ArrowOccurrence.First ? "第一次，后接宇宙龙炎" : "第二次，后接波动炮")}；{(ArrowMode == ArrowMode.InsideFirst ? "先内侧" : "先外侧")}。");
            var timeline = new SimTimeline();
            timeline.At(0, () => Scene.OmegaP6.CastUntargeted(Actions.宇宙天箭_读条), "宇宙天箭读条");
            AddArrows(timeline);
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
            timeline.At(FollowupCast(Occurrence), () => Scene.OmegaP6.CastUntargeted(followup), "天箭后续读条");

            if (Occurrence == ArrowOccurrence.Second)
                timeline.AtEach(Enumerable.Range(0, 2), BeamHit, ResolveBeams, wave => $"第 {wave + 1} 组四人波动炮");

            timeline.At(finish, () =>
            {
                if (Occurrence == ArrowOccurrence.First)
                    ResolveDive();
                else
                    ResolveCharge();
            }, "天箭后续分摊判定");

            timeline.At(finish + 1, Complete, "宇宙天箭结束");
            return timeline;
        }

        private void AddArrows(SimTimeline timeline)
        {
            var waves = ArrowWaves(ArrowMode);
            for (var wave = 0; wave < waves.Length; wave++)
            {
                var name = $"第 {wave + 1} 次天箭";
                var shots = waves[wave];
                foreach (var shot in shots)
                    if (shot.Step == 0)
                        timeline.At(wave * 天箭直线.Interval, () => shot.Cast(Scene), "天箭宽直条预兆");

                timeline.At(天箭直线.Hit(wave), ResolveLines, name + "判定");

                void ResolveLines()
                {
                    var hits = new List<int>();
                    foreach (var shot in shots)
                        hits.AddRange(shot.Resolve(Scene).Hits.Select(member => member.Slot));

                    if (hits.Count > 0)
                        Report(MechanicError.Fixed(name, Array.Empty<int>(), hits).WithAttribution(hits, "自身进入天箭伤害范围"));
                }
            }
        }

        /// <summary>内外两组相隔一轮起手。同轮按组别、起始侧以及先横后竖的顺序结算。</summary>
        internal static List<天箭直线.Shot>[] ArrowWaves(ArrowMode mode)
        {
            var waves = Enumerable.Range(0, mode == ArrowMode.InsideFirst ? 8 : 7)
                .Select(_ => new List<天箭直线.Shot>()).ToArray();
            for (var group = 0; group < 2; group++)
            {
                var inside = (mode == ArrowMode.InsideFirst) == (group == 0);
                foreach (var side in inside ? new[] { 0 } : new[] { -1, 1 })
                {
                    var horizontal = 天箭直线.Plan(side, horizontal: true);
                    var vertical = 天箭直线.Plan(side, horizontal: false);
                    for (var i = 0; i < horizontal.Count; i++)
                    {
                        var shots = waves[group + horizontal[i].Step];
                        shots.Add(horizontal[i]);
                        shots.Add(vertical[i]);
                    }
                }
            }
            return waves;
        }

        protected override string FormatFailure(MechanicError error) => TimedFailure("宇宙天箭", error);

        /// <summary>两次近点死刑和远点分摊共用一次引导名单。</summary>
        private void ResolveDive()
        {
            var order = Scene.Snapshot().Nearest(Center, 8);
            Scene.Run(CreateDive(order[0].Slot, true));
            Scene.Run(CreateDive(order[1].Slot, true));
            Scene.Run(CreateDive(order[7].Slot, false));

            AreaCheck CreateDive(int slot, bool tank)
            {
                var action = tank ? Actions.宇宙龙炎_死刑 : Actions.宇宙龙炎_分摊;
                // 龙炎的完整特效需要指定引导者为目标。
                var target = Scene.Party[slot];
                return new AreaCheck(tank ? "宇宙龙炎近点死刑" : "宇宙龙炎远点分摊", action, centerSlot: slot)
                {
                    RequiredPlayers = tank ? 1 : 6,
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    Visual = result => Scene.NextDummy(Scene.OmegaP6.Pos, (float)Scene.OmegaP6.Pos.HeadingTo(result.Center))
                        .Execute(action, target, result: result),
                    Failed = result => ReportFailure(result, slot, tank),
                    Rule = members => tank
                        ? (slot < 2 && members.All(member => member.Slot < 2) ? null : "死刑必须由双 T 在近点单独引导。")
                        : (slot >= 2 && members.All(member => member.Slot >= 2) ? null : "分摊必须由非坦克在远点引导，由六名非坦克共同承担。")
                };
            }

            void ReportFailure(CheckResult result, int target, bool tank)
            {
                var error = !tank
                    ? result.DescribeFailure($"{Roles[target]} 引导的宇宙龙炎分摊", Enumerable.Range(2, 6), target)
                    : target < 2
                        ? result.DescribeFailure($"{Roles[target]} 引导的宇宙龙炎死刑", new[] { target }, target)
                        : MechanicError.Rule($"{Roles[target]} 误引导宇宙龙炎死刑", result.Participants.Select(member => member.Slot), result.Reason);
                if (tank ? target >= 2 : target < 2)
                    error.WithAttribution(new[] { target }, tank ? "自身误引导了近点死刑" : "自身误引导了远点分摊");
                Report(error, result);
            }
        }

        private void ResolveBeams(int wave)
        {
            var action = Actions.波动炮_分散;
            foreach (var target in _beamOrder.Skip(wave * 4).Take(4))
            {
                Scene.Run(new AreaCheck($"第 {wave + 1} 组 {Roles[target]} 的波动炮分散", action, Center)
                {
                    HeadingAtResolve = party => (float)Center.HeadingTo(party.Get(target).Position),
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    Visual = result => Scene.NextDummy(Center, result.Heading).ExecuteUntargeted(action, result: result)
                }.RequireSlots(target).ReportTo(this, target));
            }
        }

        private void ResolveCharge()
        {
            var snapshot = Scene.Snapshot();
            var heading = (float)Center.HeadingTo(snapshot.Get(_chargeTarget).Position);
            var direction = UnitVector(heading);
            int[] front = null;

            var target = Scene.Party[_chargeTarget];
            Scene.OmegaP6.FaceNetwork((float)Center.HeadingTo(target.Pos));
            Scene.Run(snapshot, new AreaCheck("波动炮八人分摊", Actions.波动炮_分摊, Center)
            {
                Heading = heading,
                RequiredPlayers = 8,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Rule = CheckFront,
                Failed = ReportFailure
            }.From(Scene.OmegaP6, target));

            string CheckFront(IReadOnlyList<PartyMemberSnapshot> members)
            {
                front = members.OrderBy(member => Vector2.Dot(member.Position - Center, direction))
                    .ThenBy(member => member.Slot).Take(2).Select(member => member.Slot).ToArray();
                return front.All(slot => slot < 2) ? null : "双 T 必须站在分摊队列最前方挡枪。";
            }

            void ReportFailure(CheckResult result)
            {
                var error = result.DescribeFailure("波动炮八人分摊", AllSlots, _chargeTarget)
                    .WithDetail("最前两人：" + string.Join(" ", front.Select(slot => Roles[slot])));
                if (error.Missing.Count == 0)
                    error.WithAttribution(front.Where(slot => slot >= 2), "自身越过坦克站到前排");
                Report(error, result);
            }
        }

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
