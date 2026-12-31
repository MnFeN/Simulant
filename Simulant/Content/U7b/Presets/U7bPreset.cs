using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using System.Numerics;

namespace Simulant.Content.U7b.Presets
{
    /// <summary>绝妖星各阶段共用的场地、小队标点和首领引用。</summary>
    internal abstract partial class U7bPreset : SimPresetBase<Scene>
    {
        public override int TerritoryId => 1363;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override int Level => 100;
        public override string Description => string.Empty;

        internal static Vector2 Center => Scene.Center;

        protected SimActor _kefka;
        protected SimActor _chaos;
        protected SimActor _exdeath;

        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);
    }
}
