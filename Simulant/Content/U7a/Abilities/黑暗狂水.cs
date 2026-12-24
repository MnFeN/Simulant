using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Runtime;
using System.Collections.Generic;

namespace Simulant.Content.U7a.Abilities
{
    internal static class 黑暗狂水
    {

        internal static AreaMechanic CreateStack(SimEntityManager entities, string name, int target, IEnumerable<int> expected)
        {
            entities.Party[target].RemoveStatus(StatusId.延迟咏唱黑暗狂水);
            return new AreaMechanic(name, ActionArea.FromAction(ActionId.黑暗狂水_分摊), centerSlot: target)
            {
                RequiredPlayers = 4,
                Check = members => AreaMechanic.CheckPartyAssignment(members, expected)
            };
        }
    }
}
