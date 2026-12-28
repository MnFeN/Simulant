using Simulant.Content.U7a.ActionDefs;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Mechanics
{
    /// <summary>起跳时播放技能，落地时同步模型位置。两次朝向的取法由跳跃动作决定。</summary>
    internal static class 跳跃
    {
        /// <summary>起跳时锁定朝向，未指定时面朝落点。落地时间从起跳算起。</summary>
        internal static SimTimeline Build(SimActor actor, ActionDef action, Vector3 destination, double landingAt, float? heading = null)
        {
            var point = new Vector2(destination.X, destination.Y);
            var facing = 0f;
            return new SimTimeline()
                .At(0, () =>
                {
                    facing = heading ?? (float)actor.Pos.HeadingTo(point);
                    actor.ExecuteAt(action, destination, facing);
                }, "巫女跳跃")
                .At(landingAt, () => Scene.FinishJump(actor, point, facing), "巫女落地");
        }

        /// <summary>绝命战士与希瓦回场时，起跳和落地分别沿用当时的朝向。</summary>
        internal static SimTimeline ReturnToCenter(SimActor actor, ActionDef action, double landingAt)
            => new SimTimeline()
                .At(0, () => actor.ExecuteAt(action, Scene.Ground(Scene.Center), actor.Heading), "跳回场中")
                .At(landingAt, () => Scene.FinishJump(actor, Scene.Center, actor.Heading), "回场落地");

        /// <summary>P4 两名巫女同时起跳，圣龙随后跟到希瓦身边。</summary>
        internal static SimTimeline ShivaAndOracle(Scene scene, Vector2 shiva, Vector2 oracle)
            => new SimTimeline()
                .At(0, Build(scene.OracleP4, Actions.跳跃_暗, new Vector3(oracle, 0), 0.585))
                .At(0, Shiva(scene, shiva, 0.715, 0.9));

        /// <summary>时间结晶的光波期间只有希瓦跳跃。希瓦与圣龙的落地时刻都从起跳计时。</summary>
        internal static SimTimeline Shiva(Scene scene, Vector2 destination, double landingAt, double wyrmAt)
            => Build(scene.ShivaP4, Actions.跳跃_光, new Vector3(destination, 0), landingAt)
                .At(wyrmAt, () => scene.Wyrm.ActorMove(new Vector3(destination, 0), scene.ShivaP4.Heading, 60), "圣龙跟随希瓦");
    }
}
