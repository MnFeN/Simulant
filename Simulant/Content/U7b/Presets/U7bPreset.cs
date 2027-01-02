using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace Simulant.Content.U7b.Presets
{
    /// <summary>绝妖星各阶段共用的场地和小队标点。</summary>
    internal abstract partial class U7bPreset : SimPresetBase<Scene>
    {
        public override int TerritoryId => 1363;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override int Level => 100;
        public override string Description => string.Empty;

        internal static Vector2 Center => Scene.Center;

        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);

        /// <summary>从本次符合条件的存活队员中随机点名，缺少必要目标时中断机制。</summary>
        protected PartyMemberSnapshot PickTarget(string name, IReadOnlyList<PartyMemberSnapshot> candidates)
        {
            if (candidates.Count == 0)
                Fail(MechanicError.Rule(name, Array.Empty<int>(), "没有符合点名条件的存活队员。"));
            return candidates[Random.Next(candidates.Count)];
        }
    }
}
