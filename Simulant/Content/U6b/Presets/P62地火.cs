using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    [Ignore]
    [PhaseSelectionOrder(6.2)]
    internal sealed class P62地火 : U6bPreset
    {
        public override string Name => "P6-2 地火";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 26);
        public override PhaseData Phase => Scene.P6;
        public override string Description =>
            "场中引导第一轮黄圈，从两标点之间穿出，沿地火出现的方向绕场。\n\n" +
            "第一次按天箭八方分散，两组波动炮后正南分摊，双 T 靠前挡枪。\n\n" +
            "第二次人群留在绕场终点分摊，双 T 靠近场中分开引导龙炎。面向场中，MT 去左侧，ST 去右侧。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(Occurrence), "第几次地火", P6Occurrence.First,
                (P6Occurrence.First, "第一次：波动炮"),
                (P6Occurrence.Second, "第二次：宇宙龙炎")),
            Choice(nameof(Rotation), "地火方向", FlameRotation.Random,
                (FlameRotation.Random, "随机"),
                (FlameRotation.Clockwise, "顺时针"),
                (FlameRotation.Counterclockwise, "逆时针")),
        };

        internal P6Occurrence Occurrence { get; set; }
        internal FlameRotation Rotation { get; set; }

        // 四条长读条之间穿插三轮各八个黄圈和前三次地火推进。
        protected override int HelperCount => 32;

        private const double FirstCircle = 10.03;
        private const double CannonCast = 23.1;
        private const double CannonDelay = 11.2;
        private const double DiveCast = 18.15;
        private const double DiveDelay = 8.0;

        protected override void PrepareBosses() => Scene.PrepareP6Omega();

        internal override SimPosition InitialPartyPosition(int slot) => SimPosition.Ellipse(Center, 8);

        protected override void SetOpeningEnmity()
        {
            Scene.StartP6Combat();
            Scene.ApplyBrilliantLight();
            Scene.OmegaP6.FollowTopEnmity = EnmityFollowMode.FacingOnly;
        }

        protected override void LoadSubPresetOptions(PresetConfiguration options)
            => Rotation = FlameRotation.Random.ResolveRandom(Random);

        internal override SimTimeline BuildExercise()
        {
            var end = Occurrence == P6Occurrence.First ? CannonCast + CannonDelay : DiveCast + DiveDelay;
            return new SimTimeline()
                .At(0, () => Scene.OmegaP6.BattleTalk(35830, 6000), "波动炮限制解除对白")
                .At(0, BuildMechanic(Occurrence))
                .At(end + 1, Complete, "地火结束");
        }

        /// <summary>四条地火每秒转过 45°，两次地火共用六轮黄圈引导，收尾分别接波动炮和宇宙龙炎。</summary>
        internal SimTimeline BuildMechanic(P6Occurrence occurrence)
        {
            var firstDir8 = Random.Next(8);
            var turn = Rotation == FlameRotation.Clockwise ? -1 : 1;
            var timeline = new SimTimeline();
            timeline.At(0, () => Scene.OmegaP6.Cast(Actions.波动炮_限制解除), "波动炮：限制解除");
            for (var line = 0; line < 4; line++)
                timeline.At(line, 波动炮地火.Build(this, line, firstDir8 + line * turn));

            timeline.Repeat(FirstCircle, 2, 6, DropCircles, "八人黄圈");
            // 从第一条地火的起点逆着刷新方向退一个半标点，穿过这里的地火最晚到达外场。
            var exit = (firstDir8 - 1.5 * turn).DirToRad(8);
            AddBaits(timeline, exit, turn);
            if (occurrence == P6Occurrence.First)
                AddCannon(timeline);
            else
                AddDive(timeline, exit + turn * Baits[Baits.Length - 1].Degrees.Deg());
            return timeline;
        }

        /// <summary>各自锁定脚下位置，三秒后独立结算半径 6 米的黄圈。</summary>
        private void DropCircles(int wave)
        {
            foreach (var slot in AllSlots)
            {
                var name = $"第 {wave + 1} 轮 {Roles[slot]} 脚下的波动炮黄圈";
                Scene.NextDummy(Scene.Party[slot].JudgementPosition).Cast(Actions.波动炮_黄圈)
                    .OnHit(hit => Scene.Run(new AreaCheck(name, hit).RequireSlots().ReportTo(this, slot)));
            }
        }

        // 每次黄圈锁定后前往下一点。角度从出场方向沿地火刷新方向累计，最后一次回到内侧。
        // 相邻点间距至少 8.5 米，两端各浮动 1 米后仍能离开上一轮黄圈。
        private static readonly (double Radius, int Degrees)[] Baits =
        {
            (8.5, 0), (17, 0), (17, 30), (16.2, 62), (15.8, 94), (10.5, 130)
        };

        private void AddBaits(SimTimeline timeline, double exit, int turn)
        {
            timeline.At(0, () => MoveAll(SimPosition.Ellipse(Center, 1), (3.8, 8.8), FirstCircle + 0.2), "场中集合");
            timeline.Repeat(FirstCircle + 0.2, 2, Baits.Length, MoveAfterBait, "引导黄圈后移动");

            void MoveAfterBait(int wave)
            {
                var point = Baits[wave];
                var destination = Center + Polar(point.Radius, exit + turn * point.Degrees.Deg());
                var arrive = FirstCircle + 2 * (wave + 1) - 0.3;
                MoveAll(SimPosition.Ellipse(destination, 1), arrive, DiveCast + DiveDelay + 1, urgent: true);
            }
        }

        private static readonly int[] SpreadDir8BySlot = { 0, 6, 2, 4, 3, 5, 1, 7 };

        /// <summary>末轮黄圈炸完后八方分散，两组分散判定完再向正南集合。</summary>
        private void AddCannon(SimTimeline timeline)
        {
            var gather = CannonCast + 波动炮P6.BeamHit(1) + 0.1;
            var hit = CannonCast + CannonDelay;
            timeline.At(CannonCast, 波动炮P6.Build(this, CannonDelay));
            timeline.At(CannonCast, () => MoveAll(Spread, CannonCast + 波动炮P6.BeamHit(0) - 0.4, gather, urgent: true), "波动炮八方分散");
            timeline.At(gather, () => MoveAll(Stack, (hit - 3.6, hit - 0.6), hit + 1), "波动炮正南集合");

            SimPosition Spread(int slot) => SimPosition.Ellipse(Center + PolarDir(10.25, SpreadDir8BySlot[slot], 8), 1);

            // 即使瞄准扇区的一边，另一边最远也只偏离分摊中线 12 × sin(16°) ≈ 3.31 米。
            SimPosition Stack(int slot) => SimPosition.AnnularSector(Center, slot < 2 ? 6 : 11, 0, 1, 8.Deg());
        }

        /// <summary>人群原地分摊。双 T 等最后一轮黄圈爆炸再去近点，三组各隔 120°。</summary>
        private void AddDive(SimTimeline timeline, double groupHeading)
        {
            const double hit = DiveCast + DiveDelay;
            timeline.At(DiveCast, 宇宙龙炎.Build(this, DiveDelay));
            timeline.At(CannonCast, SplitTanks, "双 T 引导宇宙龙炎");

            void SplitTanks()
            {
                for (var slot = 0; slot < 2; slot++)
                {
                    var heading = groupHeading + (slot == 0 ? -120 : 120).Deg();
                    Move(slot, SimPosition.Ellipse(Center + Polar(7.5, heading), 1), hit - 0.35, hit + 1, urgent: true);
                }
            }
        }
    }
}
