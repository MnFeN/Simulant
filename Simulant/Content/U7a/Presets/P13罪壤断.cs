using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;

namespace Simulant.Content.U7a.Presets
{
    [PhaseSelectionOrder(1.3)]
    internal sealed class P13罪壤断 : SimPresetBase
    {
        public override int TerritoryId => 1238;
        public override string Name => "P1-3 罪壤断";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 22);
        public override PhaseData Phase => U7a.P1;
        public override int Level => 100;
        public override Type SimLogicType => typeof(FallOfFaithLogic);
        public override WaymarkLayout Waymarks => U7a.Waymarks;
        public override string Description => "暂未完成。\n\n罪壤断的四根雷火线。默认南北分组：开场东西两侧各排一条纵列，奇数线去 A（北），偶数线去 C（南）；可改为东西分组。火线四人分摊，雷线三向引导。无连线者按优先级补位。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            U7aExerciseOptions.Player(),
            new CheckBoxOption(nameof(FallOfFaithLogic.EastWest), "东西分组", false,
                "开场南北两侧各排一行，奇数线去 D（西），偶数线去 B（东）。默认东西两侧各排一列，奇数线去 A（北），偶数线去 C（南）。")
        };
    }

    internal sealed class FallOfFaithLogic : U7aP1ExerciseLogic
    {
        [SimOption] public bool EastWest { get; set; }
        protected override bool FallOfFaithEastWest => EastWest;
        protected override double OpeningLeadIn => 3.7;

        public FallOfFaithLogic(PluginHost host, SimPresetBase preset) : base(host, preset, 0)
        {
        }

        protected override void SchedulePrelude()
        {
            BeforeOpening(-3.7, () => SetTankTarget(Oracle), "绝命战士仇恨");
            foreach (var time in new[] { -3.615, -0.573 })
                BeforeOpening(time, WarriorAutoAttack, "绝命战士普攻");
            base.SchedulePrelude();
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            AddFallOfFaith(timeline);
            return timeline.At(22.670, WarriorAutoAttack, "绝命战士普攻")
                .At(24.45, Complete, "罪壤断结束");
        }

        private void WarriorAutoAttack() => AttackTopEnmity(ActionId.攻击_绝命战士);
    }
}
