using Simulant.Content.U7a.Presets;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using System.Numerics;
using System;

namespace Simulant.Content.U7a.Abilities
{
    internal static class ShivaActions
    {
        internal static readonly ActionArea KickDonut = ActionArea.Donut(4, 20);

        internal static void StartJump(SimActor actor, Vector2 destination, float heading)
            => actor.ExecuteActionEffectAt(ActionId.跳跃_光, new Vector3(destination, -0.0153f), heading, 1.1f, packetTargetCapacity: 8);

        internal static void FinishJump(SimActor actor, Vector2 destination, float heading)
        {
            actor.ActorControl(ActorControlCategory.FinishTimelineMoveAtServerPosition);
            actor.ActorMove(new Vector3(destination, 0), heading, 90);
        }

        internal static void Kick(U7aPreset preset, SimActor actor, ActionId action, ActionArea area)
        {
            preset.Scene.Run(preset.HitArea(action == ActionId.阔斧回旋踢 ? "斧踢" : "镰踢月环", area, actor.Pos, actor.Heading, result =>
                actor.ExecuteActionEffect(action, actor, result.Heading, result.HitActors, 8, 2.1f), Array.Empty<int>()));
        }
    }
}
