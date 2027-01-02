using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Numerics;

namespace Simulant.Content.U6a.Presets
{
    internal abstract class U6aPreset : SimPresetBase<Scene>
    {
        public sealed override int TerritoryId => 968;
        public sealed override int Level => 90;
        internal static readonly Vector2 Center = new Vector2(100, 100);

        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);
        protected abstract SimTimeline BuildExercise();
    }
}
