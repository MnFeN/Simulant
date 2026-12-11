using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Simulation.Runtime;
using Simulant.Simulation;
using Simulant.Simulation.Mechanics;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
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

        internal void CastBoss(ActionId action, float duration, Vector2 front)
            => Thordan.Cast(action, target: Thordan, castTime: duration, omenHeading: (float)front.Heading(), executeOnFinish: false);

        internal void CastAt(int helper, ActionId action, Vector2 point, float heading, float seconds)
        {
            var actor = PlaceHelper(helper, point, heading);
            actor.Cast(action, target: actor, omenPosition: new Vector3(point, 0), omenHeading: heading,
                castTime: seconds, executeOnFinish: false);
        }

        internal void PointEffect(int helper, ActionId action, Vector2 point, IEnumerable<SimActor> actors, float heading = 0)
        {
            var source = PlaceHelper(helper, point, heading);
            source.ExecuteActionEffect(action, source, heading, actors, 8);
        }

        internal void BossEffect(ActionId action, Vector2? castDirection = null)
            => Thordan.ExecuteActionEffect(action, Thordan, castDirection.HasValue ? (float)castDirection.Value.Heading() : (float?)null);

        internal void Resolve(IEnumerable<SimMechanic> group)
            => Run(new MechanicGroup(group) { Name = "绝龙诗 P7" });
    }
}
