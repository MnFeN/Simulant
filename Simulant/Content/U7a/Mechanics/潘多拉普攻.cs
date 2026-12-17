using Simulant.Content.U7a.ActionDefs;
using Simulant.Simulation.Timeline;
using System;

namespace Simulant.Content.U7a.Mechanics
{
    /// <summary>潘多拉普攻：本体播放起手，0.69 秒后由技能假人对当时的一、二仇恨各结算一次。</summary>
    internal static class 潘多拉普攻
    {
        private const double HitDelay = 0.69;

        internal static SimTimeline Build(Scene scene)
        {
            return new SimTimeline()
                .At(0, () => scene.Pandora.Execute(Actions.AutoAttack_P5动作, heading: scene.PandoraHeading), "潘多拉普攻")
                .At(HitDelay, Hit, "潘多拉双坦普攻结算");

            void Hit()
            {
                var pandora = scene.Pandora;
                var targets = pandora.GetPartyEnmityOrder();
                var facing = scene.PandoraHeading;
                for (var index = 0; index < Math.Min(2, targets.Length); index++)
                    scene.NextDummy(pandora.Pos, facing).Execute(Actions.AutoAttack_P5伤害, targets[index], facing);
            }
        }
    }
}
