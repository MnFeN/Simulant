using Simulant.Content.U6a.EntityDefs;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Simulation.Runtime;
using Simulant.Simulation;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6a
{
    /// <summary>绝龙诗的阶段定义与本轮首领准备。</summary>
    [SimTerritory(968)]
    public sealed class Scene : SimScene
    {
        [PhaseSelectionOrder(7)]
        public static readonly PhaseData P7 = new PhaseData("P7 龙威骑神托尔丹", 3, 907,
            new ushort?[] { null, 4, 4, 4, 4, 4, 4, 4, 4 });

        internal Scene(PluginHost host, SimEntityManager entities) : base(host, entities)
        {
        }

        internal SimActor ThordanP7 { get; private set; }

        internal void PrepareThordan(Vector2 position, float heading, bool targetable)
        {
            ThordanP7 = SpawnEnemy(Npcs.龙威骑神托尔丹, position, heading, targetable);
            ThordanP7.FollowTopEnmity = EnmityFollowMode.FacingOnly;
        }

        internal void StartThordanCombat()
            => ThordanP7.SetPartyEnmity(100, 92, 3, 3, 5, 5, 4, 4);

        internal Vector2 MainTankDirection
        {
            get
            {
                var center = ThordanP7.Pos;
                var tank = ThordanP7.GetPartyEnmityOrder().FirstOrDefault();
                var direction = (tank?.Pos ?? center) - center;
                return direction.LengthSquared() < 0.01f ? UnitVector(ThordanP7.Heading) : Vector2.Normalize(direction);
            }
        }
    }
}
