using Simulant.Content.U7a.ActionDefs;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Mechanics
{
    /// <summary>P4 两名巫女同时跳到指定位置，圣龙随后跟到希瓦身边。</summary>
    internal static class 双巫女跳跃
    {
        internal static SimTimeline Build(Scene scene, Vector2 shiva, Vector2 oracle)
            => new SimTimeline()
                .At(0, Jump(scene.OracleP4, Actions.跳跃_暗, oracle, 0.585))
                .At(0, Jump(scene.ShivaP4, Actions.跳跃_光, shiva, 0.715))
                .At(0.9, () => scene.Wyrm.ActorMove(new Vector3(shiva, 0), scene.ShivaP4.Heading, 60), "圣龙跟随希瓦");

        private static SimTimeline Jump(SimActor actor, ActionDef action, Vector2 destination, double landingAt)
        {
            var heading = 0f;
            return new SimTimeline()
                .At(0, () =>
                {
                    heading = (float)actor.Pos.HeadingTo(destination);
                    actor.ExecuteAt(action, new Vector3(destination, 0), heading);
                }, "巫女跳跃")
                .At(landingAt, () => Scene.FinishJump(actor, destination, heading), "巫女落地");
        }
    }
}
