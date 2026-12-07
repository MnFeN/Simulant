using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;

namespace Simulant.Content.U7a.Presets
{
    [PhaseSelectionOrder(4.1)]
    internal sealed class P41光与暗的龙诗 : SimPresetBase
    {
        public override int TerritoryId => 1238;
        public override string Name => "P4-1 光与暗的龙诗";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 16);
        public override PhaseData Phase => U7a.P4;
        public override int Level => 100;
        public override Type SimLogicType => typeof(DarklitLogic);
        public override WaymarkLayout Waymarks => U7a.Waymarks;
        public override string Description => "处理光之锁、双塔、近点扇形、碎灵一击、半场刀与分摊，再引导先远后近的真夜舞蹈。坦克可用 /e sim ac 无敌，或使用本职业无敌的快捷栏按键。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            U7aExerciseOptions.Player(),
            new ComboBoxOption<DarklitSolution>(nameof(DarklitLogic.Solution), "攻略解法", DarklitSolution.RopeTHMR, new Map<DarklitSolution>
            {
                [DarklitSolution.RopeTHMR] = "国服翻绳（MT ST H1 H2 | D1-4）",
                [DarklitSolution.RopeHTMR] = "日服翻绳（H1 H2 MT ST | D1-4）",
                [DarklitSolution.RopeHTRM] = "美服翻绳（H1 H2 MT ST | D3 D4 D1 D2）"
            }),
            new ComboBoxOption<DiagonalSwap>(nameof(DarklitLogic.HourglassSwap), "沙漏换位", DiagonalSwap.Anti, new Map<DiagonalSwap>
            {
                [DiagonalSwap.Main] = "主斜向（左上↔右下）", [DiagonalSwap.Anti] = "副斜向（右上↔左下）国/日/美服"
            }),
            new ComboBoxOption<SideSwap>(nameof(DarklitLogic.SquareSwap), "方形换位", SideSwap.Left, new Map<SideSwap>
            {
                [SideSwap.Left] = "左侧（左上↔左下）国服", [SideSwap.Right] = "右侧（右上↔右下）美/日"
            }),
            new ComboBoxOption<SomberDanceBait>(nameof(DarklitLogic.TankBait), "死刑跳跃引导", SomberDanceBait.MTInvulnerable, new Map<SomberDanceBait>
            {
                [SomberDanceBait.MTInvulnerable] = "MT 无敌两次", [SomberDanceBait.STInvulnerable] = "ST 无敌两次",
                [SomberDanceBait.MTThenST] = "MT → ST", [SomberDanceBait.STThenMT] = "ST → MT"
            }),
            new ComboBoxOption<DarklitDebuff>(nameof(DarklitLogic.Initial), "初始点名", DarklitDebuff.Random, new Map<DarklitDebuff>
            {
                [DarklitDebuff.Random] = "全随机", [DarklitDebuff.ChainWater] = "连线 + 水分摊", [DarklitDebuff.Chain] = "连线，无水分摊",
                [DarklitDebuff.ProteanWater] = "无连线 + 水分摊", [DarklitDebuff.Protean] = "无连线，无水分摊"
            }),
            new ComboBoxOption<WingSide>(nameof(DarklitLogic.Wing), "神圣之翼", WingSide.Random, new Map<WingSide>
            {
                [WingSide.Random] = "随机", [WingSide.Left] = "左侧刀（右侧安全）", [WingSide.Right] = "右侧刀（左侧安全）"
            }),
            U7aExerciseOptions.FastOpeningOption()
        };
    }

    internal sealed class DarklitLogic : DarklitExerciseLogic
    {
        [SimOption] public DarklitSolution Solution { get; set; }
        [SimOption] public DiagonalSwap HourglassSwap { get; set; }
        [SimOption] public SideSwap SquareSwap { get; set; }
        [SimOption] public SomberDanceBait TankBait { get; set; }
        [SimOption] public DarklitDebuff Initial { get; set; }
        [SimOption] public WingSide Wing { get; set; }
        [SimOption] public bool FastOpening { get; set; }
        protected override double OpeningAdvance => FastOpening ? 3.7 : 0;
        private P41光与暗的龙诗Plan _plan;

        public DarklitLogic(PluginHost host, SimPresetBase preset) : base(host, preset)
        {
        }

        protected override void PreparePlan() => _plan = new P41光与暗的龙诗Plan(Self, Initial, Solution, HourglassSwap,
            SquareSwap, TankBait, Wing, Random);

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            new DarklitRound(this, _plan, offset: 0, fastOpening: FastOpening)
                .AddTo(timeline, () => EntityManager.SetSecondaryBossEnmity(Oracle));
            timeline.At(DarklitRound.End, Complete, "完成光与暗的龙诗练习");
            return timeline;
        }
    }
}
