using Simulant.Content.U7a.Mechanics;
using Simulant.Core.Environment;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Presets
{
    internal enum PolarizingOrder
    {
        TMRH,
        THMR,
        TMRT
    }

    [PhaseSelectionOrder(5.3)]
    internal sealed class P53星灵之剑 : U7aPreset
    {
        private const PolarizingOrder DefaultOrder = PolarizingOrder.TMRH;

        public override PhaseData Phase => Scene.P5;

        protected override SimActor PrepareBosses() => Scene.PreparePandora();

        public override string Name => "P5-3 星灵之剑";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 23);
        public override string Description => "星灵之剑的四轮左右分摊。按所选顺序挡枪，回中躲开光暗余波，挡枪者受到耐性降低需要换边。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            U7aExerciseOptions.Direction(nameof(Facing), "潘多拉朝向"),
            Choice(nameof(Order), "挡枪职能顺序", DefaultOrder,
                (PolarizingOrder.TMRH, "T → 近 → 远 → H"),
                (PolarizingOrder.THMR, "T → H → 近 → 远"),
                (PolarizingOrder.TMRT, "T → 近 → 远 → T"))
        };

        internal static PolarizingOrder ConfiguredOrder(Configuration configuration)
            => configuration.OptionsFor<P53星灵之剑>().Read(nameof(Order), DefaultOrder);

        public ExerciseDirection Facing { get; set; }
        public PolarizingOrder Order { get; set; }

        private float Heading => (float)Facing.DirToRad(8);

        public P53星灵之剑() : base(Scene.PandoraFirstDummy + 8)
        {
        }

        protected override SimPosition InitialPartyPosition(int slot) => 星灵之剑.InitialPosition(slot, Heading);

        protected override SimTimeline BuildExercise()
        {
            var timeline = 星灵之剑.Build(this, 1, Order, Heading);
            timeline.At(27.1, Complete, "星灵之剑结束");
            return timeline;
        }
    }
}
