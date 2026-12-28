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
    [PhaseSelectionOrder(6.1)]
    internal sealed class P61宇宙天箭 : U6bPreset
    {
        public override string Name => "P6-1 宇宙天箭";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 28);
        public override PhaseData Phase => Scene.P6;
        public override string Description =>
            "第一次：T 按第二次路径，其余人左下起步；治疗按第二次路径走位到正点，最后回左下分摊。\n\n" +
            "第二次：TH 正点、DPS 斜点分散，两组波动炮后正南集合，双 T 站在人群前挡枪。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(Occurrence), "第几次天箭", P6Occurrence.First,
                (P6Occurrence.First, "第一次：宇宙龙炎"),
                (P6Occurrence.Second, "第二次：波动炮")),
            Choice(nameof(ArrowMode), "宇宙天箭模式", ArrowMode.Random,
                (ArrowMode.Random, "随机"),
                (ArrowMode.OutsideFirst, "先外侧"),
                (ArrowMode.InsideFirst, "先内侧")),
        };

        internal ArrowMode ArrowMode { get; set; }

        internal P6Occurrence Occurrence { get; set; }

        // 两组宽直线共取用 12 次木人，第二组 7.7 秒读条结束前还会结算第一组的 2 或 4 条宽直线。
        // 后续每轮最多 8 条直线。
        protected override int HelperCount => 20;

        protected override void PrepareBosses() => Scene.PrepareP6Omega();

        internal override SimPosition InitialPartyPosition(int slot) => P6完整.AutoAttackPosition(slot, Self == 7 ? 6 : 7, Occurrence);

        protected override void SetOpeningEnmity()
        {
            Scene.StartP6Combat();
            Scene.ApplyBrilliantLight();
            MoveAll(slot => Scene.Party[slot].Pos, Now, Now + StartDelay);
        }

        protected override void LoadSubPresetOptions(PresetConfiguration options)
            => ArrowMode = ArrowMode.Random.ResolveRandom(Random);

        internal override SimTimeline BuildExercise()
        {
            _host.LogSim($"[宇宙天箭] 你的职能为 {Roles[Self]}；{(Occurrence == P6Occurrence.First ? "第一次，后接宇宙龙炎" : "第二次，后接波动炮")}；{(ArrowMode == ArrowMode.InsideFirst ? "先内侧" : "先外侧")}。");
            var timeline = BuildMechanic(Occurrence);
            timeline.At(FollowupHit(Occurrence) + 1, Complete, "宇宙天箭结束");
            return timeline;
        }

        /// <summary>两次天箭各自抽取内外顺序，后续技能由本轮在完整阶段中的位置决定。</summary>
        internal SimTimeline BuildMechanic(P6Occurrence occurrence)
        {
            var timeline = new SimTimeline();
            timeline.At(0, () => Scene.OmegaP6.Cast(Actions.宇宙天箭_读条), "宇宙天箭读条");
            AddArrows(timeline);
            var finish = FollowupHit(occurrence);
            foreach (var slot in AllSlots)
            {
                timeline.AtEach(Route(ArrowMode, occurrence, slot), move => move.Start, MoveStep, _ => $"{Roles[slot]} 天箭走位");

                void MoveStep(RouteStep move)
                {
                    if (move.Start == 0)
                        Move(slot, move.Area, (3, move.Arrival), finish + 1);
                    else
                        Move(slot, move.Area, move.Arrival, finish + 1, urgent: true);
                }
            }

            timeline.At(FollowupCast(occurrence), occurrence == P6Occurrence.First
                ? 宇宙龙炎.Build(this, FollowupDelay(occurrence))
                : 波动炮P6.Build(this, FollowupDelay(occurrence)));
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

        // 从左上起，顺时针旋转；TH 最终到正点，DPS 最终留在斜点。
        private static readonly int[] Quadrants =
        {
            0, 1, 3, 2, 3, 2, 0, 1
        };
        internal static double FollowupCast(P6Occurrence occurrence) => 天箭直线.Hit(3) + (occurrence == P6Occurrence.First ? 1.1 : 0);
        private static double FollowupDelay(P6Occurrence occurrence) => occurrence == P6Occurrence.First ? 8.1 : 11.3;
        internal static double FollowupHit(P6Occurrence occurrence) => FollowupCast(occurrence) + FollowupDelay(occurrence);
        internal static double BeamHit(int wave) => FollowupCast(P6Occurrence.Second) + 波动炮P6.BeamHit(wave);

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

        internal static Vector2 InitialPosition(P6Occurrence occurrence, int slot)
            => Center + new Vector2(-7.5f, -7.5f).RotateDir(-Quadrant(occurrence, slot), 4);

        /// <summary>以格心的方向和半径定义扇环：径向 ±1.5 米，角度 ±1°，避免波动炮分散时横向靠近队友。</summary>
        internal static SimPosition SafeCell(Vector2 position)
            => SimPosition.AnnularSector(Center, Distance(Center, position), Center.HeadingTo(position), 1.5f, 1.Deg());

        internal static RouteStep[] Route(ArrowMode mode, P6Occurrence occurrence, int slot)
        {
            var steps = new List<RouteStep>
            {
                new RouteStep(0, 天箭直线.Hit(0) - 0.5, SafeCell(InitialPosition(occurrence, slot)))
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

            // 先内时第七波扫过南侧 10～15 米。H2、D1、D2 等它扫完，其他人第二组分散后就收向正南。
            var waitForArrow = occurrence == P6Occurrence.First || mode == ArrowMode.InsideFirst && slot >= 3 && slot <= 5;
            var gather = waitForArrow ? 天箭直线.Hit(6) + 0.05 : BeamHit(1) + 0.02;
            var arrive = occurrence == P6Occurrence.First ? FollowupHit(occurrence) - 0.15 : BeamHit(1) + 3;
            steps.Add(new RouteStep(gather, arrive, FinalArea(occurrence, slot)));
            return steps.ToArray();
        }

        internal static SimPosition FinalArea(P6Occurrence occurrence, int slot)
        {
            if (occurrence == P6Occurrence.Second)
                return CannonStack(slot);
            if (slot < 2)
                return SimPosition.Ellipse(Center + (slot == 0 ? new Vector2(0, -7.5f) : new Vector2(7.5f, 0)), 1);
            return SimPosition.AnnularSector(Center, 12, (-45).Deg(), 1, 8.Deg());
        }

        /// <summary>两次波动炮都在正南挡枪。瞄准扇区边缘时，另一侧距中线最多 12 × sin(16°) ≈ 3.31 米。</summary>
        internal static SimPosition CannonStack(int slot)
            => SimPosition.AnnularSector(Center, slot < 2 ? 6 : 11, 0, 1, 8.Deg());

        private static int Quadrant(P6Occurrence occurrence, int slot)
            => occurrence == P6Occurrence.First && slot >= 2 ? 3 : Quadrants[slot];
    }

    internal enum P6Occurrence
    {
        First = 1,
        Second
    }

    internal enum ArrowMode
    {
        [RandomEnum(OutsideFirst, InsideFirst)]
        Random,
        OutsideFirst,
        InsideFirst,
    }
}
