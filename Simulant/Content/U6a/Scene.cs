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

        internal const uint HelperNameId = 3642;
        internal const uint BossName = 11319;
        internal const uint BossMaxHp = 12_178_508;
        internal SimActor Thordan { get; private set; }

        internal void PrepareThordan(Vector2 position, float heading, bool targetable)
        {
            Thordan = SpawnEnemy(12616, BossName, 90, new Vector3(position, 0), heading,
                maxHp: BossMaxHp, targetable: targetable);
            Thordan.FollowTopEnmity = EnmityFollowMode.FacingOnly;
        }

        internal void StartThordanCombat()
            => Thordan.SetPartyEnmity(100, 92, 3, 3, 5, 5, 4, 4);

        internal Vector2 MainTankDirection
        {
            get
            {
                var center = Thordan.Pos;
                var tank = Thordan.GetPartyEnmityOrder().FirstOrDefault();
                var direction = (tank?.Pos ?? center) - center;
                return direction.LengthSquared() < 0.01f ? UnitVector(Thordan.Heading) : Vector2.Normalize(direction);
            }
        }
    }
}
