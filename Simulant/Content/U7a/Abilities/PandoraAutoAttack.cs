using Simulant.Content.U7a.Presets;
using Simulant.Simulation.Timeline;
using System;

namespace Simulant.Content.U7a.Abilities
{
    internal static class PandoraAutoAttack
    {
        private const int FirstHelper = 4;
        internal const int NextHelperIndex = FirstHelper + 2;

        internal static void Add(SimTimeline timeline, U7aPreset fight, double start, double hit)
        {
            timeline.At(start, () => fight.Eden.Pandora.ExecuteActionEffect(ActionId.攻击_潘多拉起手,
                fight.Eden.Pandora, fight.Eden.PandoraHeading, null, 1, 0.2f), "潘多拉双坦普攻起手");
            timeline.At(hit - 0.12, () =>
            {
                fight.Helper(FirstHelper, Scene.Center, fight.Eden.PandoraHeading);
                fight.Helper(FirstHelper + 1, Scene.Center, fight.Eden.PandoraHeading);
            }, "普攻辅助施法者转向");
            timeline.At(hit, () =>
            {
                var targets = fight.Eden.EntityManager.GetPartyEnmityOrder(fight.Eden.Pandora);
                for (var index = 0; index < Math.Min(2, targets.Length); index++)
                    fight.Helpers[FirstHelper + index].ExecuteActionEffect(ActionId.攻击_潘多拉命中, targets[index], fight.Eden.PandoraHeading, null, 1, 0.6f);
            }, "双坦普攻结算");
        }
    }
}
