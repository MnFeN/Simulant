using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;

namespace Simulant.Content.U6b.Presets
{
    [PhaseSelectionOrder(3)]
    internal class 屏幕探测 : SimPresetBase<Scene>
    {
        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);

        public override int TerritoryId { get; } = 1122;
        public override string Name { get; } = "P3 屏幕探测";
        public override string Author { get; } = "Simulant";
        public override DateTime LastUpdated { get; } = new DateTime(2026, 4, 21);
        public override PhaseData Phase { get; } = Scene.P3;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override int Level => 90;
        public override string Description { get; } = "占位符";
        public override bool IsImplemented => false;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>();
    }
}
