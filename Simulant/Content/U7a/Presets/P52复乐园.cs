using Simulant.Content.U7a.Mechanics;
using Simulant.Core.Environment;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System.Numerics;
using System;

namespace Simulant.Content.U7a.Presets
{
    internal enum ParadiseTower
    {
        [RandomEnum(South, Northeast, Northwest)]
        Random = -1,
        South = 0,
        Northeast = 1,
        Northwest = 2
    }

    internal enum ParadiseWings
    {
        [RandomEnum(DarkFirst, LightFirst)]
        Random,
        DarkFirst,
        LightFirst
    }

    internal enum ParadiseTowerRule
    {
        FirstWing,
        LeftRight,
        SpawnOrder
    }

    internal enum ParadiseTowerGroups
    {
        H12D12D34,
        H12D34D12,
        D12H12D34,
        D12D34H12,
        D34H12D12,
        D34D12H12
    }

    [PhaseSelectionOrder(5.2)]
    internal sealed class P52复乐园 : U7aPreset
    {
        private const ParadiseTowerRule DefaultTowerRule = ParadiseTowerRule.FirstWing;
        private const ParadiseTowerGroups DefaultTowerGroups = ParadiseTowerGroups.H12D12D34;

        public override PhaseData Phase => Scene.P5;

        protected override SimActor PrepareBosses() => Scene.PreparePandora();

        public override string Name => "P5-2 复乐园";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 23);
        public override WaymarkLayout Waymarks => WaymarkLayout.Center(100, 100).Circle("A14C32", true, 8);
        public override string Description =>
            "复乐园 / 光与暗的孤翼。双 T 换仇，依次引导扇形和远近连线。其余人按所选方式分配三座双人塔。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(TowerRule), "踩塔分配方式", DefaultTowerRule,
                "首塔为后。左右以从首塔面向场中为准。",
                (ParadiseTowerRule.FirstWing, "按首翼（后、危险侧、安全侧）"),
                (ParadiseTowerRule.LeftRight, "按左右（后、左、右）"),
                (ParadiseTowerRule.SpawnOrder, "按出塔顺序（后、第二塔、第三塔）")),
            Choice(nameof(TowerGroups), "踩塔者顺序", DefaultTowerGroups,
                "三组依次对应所选分配方式的三座塔。",
                (ParadiseTowerGroups.H12D12D34, "H12 D12 D34"),
                (ParadiseTowerGroups.H12D34D12, "H12 D34 D12"),
                (ParadiseTowerGroups.D12H12D34, "D12 H12 D34"),
                (ParadiseTowerGroups.D12D34H12, "D12 D34 H12"),
                (ParadiseTowerGroups.D34H12D12, "D34 H12 D12"),
                (ParadiseTowerGroups.D34D12H12, "D34 D12 H12")),
            Choice(nameof(FirstTower), "第一塔位置", ParadiseTower.Random,
                (ParadiseTower.Random, "随机"),
                (ParadiseTower.South, "南"),
                (ParadiseTower.Northeast, "东北"),
                (ParadiseTower.Northwest, "西北")),
            U7aExerciseOptions.Turn(nameof(Rotation), "塔出现顺序"),
            Choice(nameof(Wings), "光暗顺序", ParadiseWings.Random,
                (ParadiseWings.Random, "随机"),
                (ParadiseWings.DarkFirst, "先暗后光"),
                (ParadiseWings.LightFirst, "先光后暗"))
        };

        internal static (ParadiseTowerRule Rule, ParadiseTowerGroups Groups) ConfiguredAssignment(Configuration configuration)
        {
            var options = configuration.OptionsFor<P52复乐园>();
            return (options.Read(nameof(TowerRule), DefaultTowerRule), options.Read(nameof(TowerGroups), DefaultTowerGroups));
        }

        public ParadiseTower FirstTower { get; set; }
        public ExerciseTurn Rotation { get; set; }
        public ParadiseWings Wings { get; set; }
        public ParadiseTowerRule TowerRule { get; set; }
        public ParadiseTowerGroups TowerGroups { get; set; }

        public P52复乐园() : base(Scene.PandoraFirstDummy + 4)
        {
        }

        protected override SimPosition InitialPartyPosition(int slot)
            => Spot(Center + new Vector2((slot & 1) == 0 ? -1.5f : 1.5f, slot < 2 ? -8 : 5), 0.8f);

        protected override SimTimeline BuildExercise()
        {
            var timeline = 复乐园.Build(this, 1, (TowerRule, TowerGroups), (FirstTower, Rotation, Wings));
            timeline.At(28.35, Complete, "复乐园结束");
            return timeline;
        }
    }
}
