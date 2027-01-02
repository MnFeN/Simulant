using Simulant.Game.FFCS.Client.Game.Character;
using System;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Simulation.Runtime
{
    internal sealed partial class SimActorBehaviorController
    {
        private bool TryGapClose(State state, MovePlan plan, double now)
        {
            if (!plan.GapClose)
                return false;

            var action = state.Actions?.GapCloser;
            var target = ReadTarget(state.Target);
            var canGapClose = action != null && target.Targetable && !state.Actor.ActionsLocked;
            // 单独的突进意图会等待首领复现或技能解禁，普通机制走位直接回跑。
            if (plan.GapCloseOnly && action != null && !canGapClose && now < plan.HoldUntil)
                return true;
            plan.GapClose = false;
            if (!canGapClose || plan.GapCloseOnly && now >= plan.HoldUntil)
                return false;

            var actor = state.Actor;
            var position = _movement.PositionAfterKnockback(actor);
            var targetPosition = target.Position;
            var radius = target.Radius + 0.5f;
            if (Distance(position, targetPosition) <= radius + SimMovementController.NetworkArrivalTolerance)
                return false;

            var angle = position.HeadingTo(targetPosition);
            var destination = targetPosition - Polar(radius, angle);
            var heading = (float)angle;
            CancelOwnCast(state);
            _movement.StopVoluntary(actor);
            SetSprintEffect(state, false);
            actor.ActorMove(new Vector3(position, actor.Pos3D.Z), heading, 0);
            if (actor.Job == Job.NIN || actor.Job == Job.ROG)
                actor.ExecuteAt(action.Value, new Vector3(destination, actor.Pos3D.Z), heading);
            else
                actor.Execute(action.Value, actor.Job == Job.RPR ? actor : state.Target, heading);

            // 技能演出不负责更新逻辑位置；显式同步到目标圈外，并保留已选定的机制目的地。
            const float duration = 0.3f;
            _movement.DashTo(actor, destination, duration);
            state.SuspendedUntil = now + duration + 0.1;
            state.NextAction = Math.Max(state.NextAction, state.SuspendedUntil);
            plan.Speed = RunSpeed;
            plan.StageFirst = false;
            plan.Points.Clear();
            plan.Point = 0;
            plan.Arrived = plan.GapCloseOnly;
            if (plan.GapCloseOnly)
            {
                plan.Destination = destination;
                state.Anchor = destination;
            }
            else
                plan.Points.Add(plan.Destination);
            return true;
        }
    }
}
