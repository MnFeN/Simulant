using Simulant.Content.U6b.ActionDefs;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using System;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>右臂独立连向最远的队员，结算时再锁定目标并打出宽 6 米的直线。</summary>
    internal static class 超能脉冲_远引导
    {
        /// <summary>距离顺序改变时换线，目标移动时同步右臂朝向。结算取消连线后停止轮询。</summary>
        internal static void Track(SimPresetBase<Scene> preset, SimActor arm)
        {
            Aim();
            preset.Poll(0.1, Update, "超能脉冲最远引导", firstDelay: 0.1);

            bool Update()
            {
                if (arm.GetTether() == null)
                    return false;

                Aim();
                return true;
            }

            void Aim()
            {
                var target = Farthest(preset.Scene.Snapshot(), arm.Pos);
                if (arm.GetTether()?.Target != target.Actor)
                    arm.TetherTo(target.Actor, 17);
                var heading = (float)arm.Pos.HeadingTo(target.Position);
                if (Math.Abs(((double)arm.Heading).RelAngleTo(heading)) > 1.Deg())
                    arm.ActorMove(arm.Pos3D, heading, 0);
            }
        }

        /// <summary>每只手单独读取一次全队位置，用同一份快照选择引导者和受击者。</summary>
        internal static void Fire(SimPresetBase<Scene> preset, SimActor arm, int expected, string name)
        {
            var scene = preset.Scene;
            arm.CancelTether();
            var party = scene.Snapshot();
            var farthest = Farthest(party, arm.Pos);
            var heading = (float)arm.Pos.HeadingTo(farthest.Position);
            var check = new AreaCheck(name, Actions.超能脉冲, arm.Pos)
            {
                Heading = heading,
                Failed = result => preset.Report(result.DescribeBaitFailure(name, expected, farthest.Slot), result)
            };
            scene.Run(party, check.RequireSlots(expected).From(arm, heading: heading));
        }

        private static PartyMemberSnapshot Farthest(PartySnapshot party, Vector2 center)
            => party.Members.OrderByDescending(member => Vector2.DistanceSquared(member.Position, center)).First();
    }
}
