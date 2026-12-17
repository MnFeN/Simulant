using Simulant.Content.U7a.StatusDefs;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7a.Mechanics
{
    internal static class 死亡刻印
    {
        /// <summary>分摊人数不足时，给每名实际参与者增加一层死亡刻印并刷新时长。</summary>
        internal static void ApplyIfUnderfilled(CheckResult result, int required, SimActor source)
        {
            if (result.Participants.Count >= required)
                return;

            foreach (var member in result.Participants)
                member.Actor.AdjustStatusStacks(Statuses.死亡刻印, 1, source);
        }
    }
}
