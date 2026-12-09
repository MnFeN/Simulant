using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Simulation.Runtime;
using Simulant.Simulation;
using System.Numerics;
using System;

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

        internal const uint BossName = 11319;
        internal const uint BossMaxHp = 12_178_508;
        internal SimActor Thordan { get; private set; }

        internal void PrepareThordan(Vector2 position, float heading, bool targetable, Action ready)
        {
            EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 12616,
                BNpcNameId = BossName,
                Level = 90,
                MaxHealthPoints = BossMaxHp,
                Pos = new Vector3(position, 0),
                Heading = heading,
                Targetable = targetable
            }, actor =>
            {
                Thordan = actor;
                actor.FollowTopEnmity = EnmityFollowMode.FacingOnly;
                ready();
            });
        }

        internal void StartThordanCombat()
        {
            EntityManager.SetPartyEnmity(Thordan, 100, 92, 3, 3, 5, 5, 4, 4);
            EntityManager.SetCombatTarget(Thordan);
        }
    }
}
