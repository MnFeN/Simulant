using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>双子在原实体上切换武器和形态。</summary>
    internal static class 欧米茄变形
    {
        internal static void Liquid(SimActor actor, bool fromMale)
        {
            actor.SetModelState(fromMale ? (byte)6 : (byte)5);
            actor.RemoveStatus(fromMale ? Statuses.欧米茄M_P2 : Statuses.欧米茄F);
            actor.SetStatus(Statuses.液化, 493, actor);
        }
    }
}
