using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Simulation.Runtime;
using Simulant.Simulation;
using System.Linq;
using System.Numerics;
using System;
using static Simulant.Utils.Maths;

namespace Simulant.Content.S4b
{
    /// <summary>欧米茄零式时空狭缝 西格玛幻境 4的阶段定义与本轮首领准备。</summary>
    [SimTerritory(755)]
    public sealed class Scene : SimScene
    {
        [PhaseSelectionOrder(0)]
        public static readonly PhaseData 门神P1;
        [PhaseSelectionOrder(5)]
        public static readonly PhaseData 门神P2;
        [PhaseSelectionOrder(10)]
        public static readonly PhaseData 本体P1;
        [PhaseSelectionOrder(15)]
        public static readonly PhaseData 本体P2;

        static Scene()
        {
            var mapEffects = new ushort?[0];

            门神P1 = new PhaseData("门神 P1", 77, 529, mapEffects);
            门神P2 = new PhaseData("门神 P2", 78, 530, mapEffects);

            本体P1 = new PhaseData("本体 P1", 79, 533, mapEffects);
            本体P2 = new PhaseData("本体 P2", 80, 533, mapEffects);
        }

        internal Scene(PluginHost host, SimEntityManager entities) : base(host, entities)
        {
        }

        internal void PrepareKefka(Vector3 position, Action<SimActor> ready)
            => EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 8528,
                BNpcNameId = 7131,
                Level = 80,
                Pos = position,
                Heading = πf,
            }, ready);
    }
}
