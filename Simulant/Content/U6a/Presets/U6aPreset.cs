using Simulant.Content.U6a.StatusDefs;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6a.Presets
{
    internal abstract partial class U6aPreset : SimPresetBase<Scene>
    {
        internal enum Dir4
        {
            [RandomEnum(North, West, South, East)]
            Random = -1,
            North, West, South, East
        }

        public sealed override int TerritoryId => 968;
        public sealed override int Level => 90;
        public override WaymarkLayout Waymarks { get; } = WaymarkLayout.Center(100, 100).Circle("A4D3C2B1", true, 13.2);
        internal static Vector2 Center => Scene.Center;

        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);
        protected abstract SimTimeline BuildExercise();

        /// <summary>至天之阵单练从场中集合起步，开战时建立骑神仇恨并施加圣剑的加护。</summary>
        protected void StartP5()
        {
            PositionParty(slot => SimPosition.Ellipse(Center, 3), Center);
            StartCombat(Begin);

            void Begin()
            {
                Scene.骑神托尔丹.SetPartyEnmity(100, 92, 3, 3, 5, 5, 4, 4);
                Scene.骑神托尔丹.SetStatus(Statuses.圣剑的加护.Delay(0), source: Scene.骑神托尔丹);
                BeginTimeline(StartDelay);
                PlayFromOrigin(BuildExercise());
            }
        }

        internal void ReportHits(string name, ActionResult result)
        {
            if (result.Hits.Count == 0)
                return;

            var slots = result.Hits.Select(m => m.Slot).ToArray();
            Fail(MechanicError.Fixed(name, Array.Empty<int>(), slots).WithAttribution(slots));
        }
    }
}
