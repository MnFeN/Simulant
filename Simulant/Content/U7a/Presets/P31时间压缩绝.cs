using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;

namespace Simulant.Content.U7a.Presets
{
    [PhaseSelectionOrder(3.1)]
    internal sealed class P31时间压缩绝 : SimPresetBase
    {
        public override int TerritoryId => 1238;
        public override string Name => "P3-1 时间压缩·绝";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 16);
        public override PhaseData Phase => U7a.P3;
        public override int Level => 100;
        public override Type SimLogicType => typeof(RelativityLogic);
        public override WaymarkLayout Waymarks => U7a.Waymarks;
        public override string Description => "";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            U7aExerciseOptions.Player(),
            new ComboBoxOption<RelativitySolution>(nameof(RelativityLogic.Solution), "攻略解法", RelativitySolution.CN, new Map<RelativitySolution>
            {
                [RelativitySolution.CN] = "国服",
                [RelativitySolution.CNHTDH] = "国服（但改为 HTDH 优先级）",
                [RelativitySolution.NA] = "美服"
            }),
            new ComboBoxOption<RelativityDebuff>(nameof(RelativityLogic.Initial), "初始点名", RelativityDebuff.Random, new Map<RelativityDebuff>
            {
                [RelativityDebuff.Random] = "随机", 
                [RelativityDebuff.Ice] = "冰", 
                [RelativityDebuff.ShortFire] = "短火",
                [RelativityDebuff.MediumFire] = "中火", 
                [RelativityDebuff.LongFire] = "长火"
            }),
            U7aExerciseOptions.Direction(nameof(RelativityLogic.NorthDirection), "相对北"),
            U7aExerciseOptions.FastOpeningOption()
        };
    }

    internal sealed class RelativityLogic : U7aP3ExerciseLogic
    {
        [SimOption] public RelativitySolution Solution { get; set; }
        [SimOption] public RelativityDebuff Initial { get; set; }
        [SimOption] public ExerciseDirection NorthDirection { get; set; }
        [SimOption] public bool FastOpening { get; set; }
        protected override double OpeningAdvance => FastOpening ? 8.7 : 0;
        private RelativityRound _round;

        public RelativityLogic(PluginHost host, SimPresetBase preset) : base(host, preset)
        {
        }

        protected override void PreparePlan() => _round = new RelativityRound(this, new P31时间压缩绝Plan(Self, Initial, Solution, NorthDirection, Random), 0, FastOpening);

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            _round.AddTo(timeline, Complete);
            return timeline;
        }
    }
}
