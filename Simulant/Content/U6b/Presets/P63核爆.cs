using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    [PhaseSelectionOrder(6.3)]
    internal sealed partial class P63核爆 : U6bPreset
    {
        internal const double EndAt = 82;
        private readonly 魔数 _magicNumber = new 魔数();

        internal enum Flare
        {
            Random, Stack, Marked
        }

        public override string Name => "P6-3 后半";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 28);
        public override PhaseData Phase => Scene.P6;
        public override string Description =>
            "从场中集合引导黄圈、八方分散至结尾的机制，D4、D3、MT、H1、ST、H2 依次释放 LB。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(SelfFlare), "自身点名", Flare.Random,
                (Flare.Random, "随机"),
                (Flare.Marked, "核爆"),
                (Flare.Stack, "分摊"))
        };

        internal Flare SelfFlare { get; set; }

        // 八人同时引导黄圈，之后每批分散、核爆和分摊各用四个木人。
        protected override int HelperCount => 8;

        protected override void PrepareBosses() => Scene.PrepareP6Omega();

        internal override SimPosition InitialPartyPosition(int slot) => SimPosition.Ellipse(Center, 1);

        protected override void SetOpeningEnmity()
        {
            Scene.StartP6Combat();
            Scene.ApplyBrilliantLight();
            // 单练按两名近战已用过补槽机会开场。完整阶段沿用前面实际释放的结果。
            ConsumeLight(Scene.Party[4]);
            ConsumeLight(Scene.Party[5]);
            Scene.EntityManager.LimitBreakResolved += OnLimitBreak;
            Scene.EntityManager.ShowLimitBreakGauge(Scene.Party[Self], 3, 30000);
        }

        internal override SimTimeline BuildExercise()
        {
            var timeline = BuildMechanic();
            timeline.At(EndAt, Complete, "核爆练习结束");
            return timeline;
        }

        /// <summary>从宇宙流星起读到代码：＊能＊结算。完整阶段保留前两次近战极限技的实际结果。</summary>
        internal SimTimeline BuildMechanic()
        {
            var timeline = new SimTimeline();
            timeline.At(0, StartMeteor, "宇宙流星读条，集合引导黄圈");
            timeline.At(5.05, BaitPuddles, "宇宙流星锁定八人脚下");
            timeline.At(5.1, Spread, "八方分散");
            timeline.At(7.5, () => Scene.OmegaP6.SetModelState(28), "宇宙流星抬手");
            AddMeteors(timeline);
            timeline.At(10.2, 宇宙流星.BuildSpreads(this, 1));
            // 第一轮后四人也已结算，H2 从 C 点回中抬血，独自在中间处理第二轮分散。
            timeline.At(11.25, () => Move(3, SimPosition.Ellipse(Center, 1), 13.8, 20.75, urgent: true), "H2 回中");
            timeline.At(16.22, 宇宙流星.BuildSpreads(this, 2));
            AddFlares(timeline);
            timeline.At(29.1, () => MoveAll(SimPosition.Ellipse(Center, 5), (30, 35), 65.75), "核爆后回中");
            timeline.At(29.28, EndMeteor, "宇宙流星结束");
            timeline.At(30.09, () => Scene.OmegaP6.SetModelState(0), "宇宙流星收招");

            timeline.At(33.7, () => UseLimitBreak(0), "MT 极限技");
            timeline.At(35.35, () => Scene.OmegaP6.BattleTalk(35834, 6000), "第一次魔数台词");
            timeline.At(35.45, () => _magicNumber.Cast(this, 1), "第一次魔数");
            timeline.At(43.1, () => UseLimitBreak(2), "H1 极限技");
            timeline.At(51.48, () => Scene.OmegaP6.BattleTalk(35835, 6000), "第二次魔数台词");
            timeline.At(51.55, () => _magicNumber.Cast(this, 2), "第二次魔数");
            // 坦克 LB3 逐人施加减伤，覆盖第八人最长约需 2.27 秒。
            timeline.At(52.55, SecondTankLimitBreak, "ST 极限技");
            timeline.At(59.85, () => UseLimitBreak(3), "H2 极限技");
            timeline.At(65.67, () => Scene.OmegaP6.BattleTalk(35836, 6000), "狂暴台词");
            timeline.At(65.75, () => Scene.OmegaP6.Cast(Actions.代码_潜能量), "代码：＊能＊");
            timeline.At(75.73, () => Scene.OmegaP6.BattleTalk(35837, 6000), "最终台词");
            return timeline;
        }

        private void StartMeteor()
        {
            var boss = Scene.OmegaP6;
            boss.FollowTopEnmity = EnmityFollowMode.Disabled;
            boss.FaceNetwork(πf);
            boss.BattleTalk(35833, 6000);
            boss.Cast(Actions.宇宙流星_读条, heading: πf).OnHit(_ => boss.SetStatus(Statuses.宇宙流星特效, 553, boss));
            MoveAll(SimPosition.Ellipse(Center, 1), (1.8, 4.2), 5.1);
        }

        private void EndMeteor()
        {
            var boss = Scene.OmegaP6;
            boss.RemoveStatus(Statuses.宇宙流星特效, boss);
            boss.Execute(Actions.宇宙流星_结束);
        }

        /// <summary>八个黄圈分别锁定脚下，四秒后按实际位置判定。</summary>
        private void BaitPuddles()
        {
            foreach (var slot in AllSlots)
            {
                Scene.NextDummy(Scene.Party[slot].JudgementPosition).Cast(Actions.宇宙流星_黄圈)
                    .OnHit(hit => Scene.Run(new AreaCheck("宇宙流星黄圈", hit).RequireSlots().ReportTo(this, slot)));
            }
        }

        // MT 西北、ST 东、H1 西、H2 南、D1 西南、D2 东南、D3 北、D4 东北
        private static readonly int[] SpreadDir8BySlot = { 1, 6, 2, 4, 3, 5, 0, 7 };

        /// <summary>集合与分散各有 1 米容差，半径 14 米时离最近黄圈中心仍有 12 米。</summary>
        private void Spread()
        {
            foreach (var slot in AllSlots)
            {
                var spot = Center + PolarDir(14, SpreadDir8BySlot[slot], 8);
                Move(slot, SimPosition.Ellipse(spot, 1), 8.1, slot == 6 ? 29.1 : 20.75, urgent: true);
            }
        }

        /// <summary>三人承担核爆，其余五人中随机选一人为分摊中心。只有核爆有点名头标。</summary>
        private void AddFlares(SimTimeline timeline)
        {
            var pool = new[] { Flare.Marked, Flare.Marked, Flare.Marked, Flare.Stack, Flare.Stack, Flare.Stack, Flare.Stack, Flare.Stack };
            var assignment = AssignmentRandom.EqualDraw(pool, Random, Self, value => SelfFlare == Flare.Random || value == SelfFlare);
            var marked = AllSlots.Where(slot => assignment[slot] == Flare.Marked).ToArray();
            var stack = AllSlots.Except(marked).ToArray();
            var target = stack[Random.Next(stack.Length)];
            timeline.At(20.17, MarkFlares, "核爆点名");
            timeline.At(20.75, () => AssignFlares(marked, stack), "法系极限技收招后分散");
            timeline.At(28.25, ResolveStack, "宇宙流星五人分摊");
            foreach (var slot in marked)
                timeline.At(28.25, () => 宇宙流星.Flare(this, slot), "宇宙流星核爆");

            void MarkFlares()
            {
                foreach (var slot in marked)
                    Icon(slot, 0x15A);
            }

            void ResolveStack()
                => Scene.Run(new AreaCheck("宇宙流星分摊", Actions.宇宙流星_分摊, target)
                    .RequireSlots(stack).ReportTo(this, target).FromDummy(Scene, Scene.Party[target], Center));
        }

        /// <summary>D3 在北侧释放极限技，始终留在原位。其他核爆按总路程最短分配剩余方向。</summary>
        private void AssignFlares(int[] marked, int[] stack)
        {
            // 核爆半径 18.5、分摊和 D3 半径 14。各浮动 1 米，相邻两组最近相距 21.2 米。
            var north = marked.Contains(6);
            var dirs4 = north ? new[] { 1, 3 } : new[] { 1, 2, 3 };
            var spots = dirs4.Select(dir4 => Center + PolarDir(18.5, dir4, 4)).ToArray();
            var slots = marked.Where(slot => slot != 6).ToArray();
            var match = MinimumMatchHelper.MatchVector2(slots.Select(slot => Scene.Party[slot].Pos).ToArray(), spots);
            for (var i = 0; i < spots.Length; i++)
                Move(slots[match.SrcIndexes[i]], SimPosition.Ellipse(spots[i], 1), (23.4, 27.4), 29.1);

            var group = SimPosition.Ellipse(Center + PolarDir(14, north ? 2 : 0, 4), 1);
            foreach (var slot in stack)
                if (slot != 6)
                    Move(slot, group, (23.4, 27.4), 29.1);
        }
    }
}
