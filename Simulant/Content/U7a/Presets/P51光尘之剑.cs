using Simulant.Content.U7a.Mechanics;
using Simulant.Core.Environment;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System;

namespace Simulant.Content.U7a.Presets
{
    [PhaseSelectionOrder(5.1)]
    internal sealed class P51光尘之剑 : U7aPreset
    {
        public override PhaseData Phase => Scene.P5;

        protected override SimActor PrepareBosses() => Scene.PreparePandora();

        public override string Name { get; } = "P5-1 光尘之剑";
        public override string Author { get; } = "阿洛";
        public override DateTime LastUpdated { get; } = new DateTime(2026, 11, 23);
        public override string Description { get; } = "躲避光尘之剑地火，随后处理死亡轮回。面向 Boss 一组左二组右。开启模拟队友后可练习两组四人分摊。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            new CheckBoxOption(nameof(GenerateSimulatedParty), "生成模拟队友", false),
            Role8Option(),
            U7aExerciseOptions.Direction4(nameof(CenterDir4), "地火安全点相对于中心的方向"),
            U7aExerciseOptions.Direction4(nameof(FirstLineDir4), "地火第一根线相对于安全点的方向"),
            U7aExerciseOptions.Turn(nameof(RotateDirection), "地火旋转方向"),
        };

        internal bool GenerateSimulatedParty { get; set; }
        internal Dir4 CenterDir4 { get; set; }
        internal Dir4 FirstLineDir4 { get; set; }
        internal ExerciseTurn RotateDirection { get; set; }

        internal override bool IsSolo => !GenerateSimulatedParty;

        // 第三组地火从读条到首段结算，本组读条和结算各 4 次，前两组最多结算 20 段，另有两次双坦普攻。
        protected override int HelperCount => 32;

        protected override SimTimeline BuildExercise()
        {
            var timeline = 光尘之剑.Build(this, 1, (CenterDir4, FirstLineDir4, RotateDirection));
            timeline.At(42, Complete, "光尘之剑练习结束");
            return timeline;
        }
    }
}
