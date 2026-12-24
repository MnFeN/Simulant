using Simulant.Content.U6b.ActionDefs;
using Simulant.Simulation.Runtime;
using System.Collections.Generic;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>一条宽天箭从预兆到结算，随后窄直线每轮推进 5 米。</summary>
    internal static class 天箭直线
    {
        private const double FirstHit = 8.08;
        internal const double Interval = 2.005;
        internal static double Hit(int step) => FirstHit + Interval * step;

        internal readonly struct Shot
        {
            internal readonly int Step;
            internal readonly Vector2 Position;
            internal readonly float Heading;
            internal ActionDef Action => Step == 0 ? Actions.宇宙天箭_首段 : Actions.宇宙天箭_后续;

            internal Shot(int step, bool horizontal, float offset)
            {
                Step = step;
                Position = horizontal ? new Vector2(80, 100 + offset) : new Vector2(100 + offset, 80);
                Heading = horizontal ? 90f.Deg() : 0;
            }

            internal void Cast(Scene scene)
            {
                // 宽直线与预兆分别读条。
                scene.NextDummy(Position, Heading).BeginCastUntargeted(Action, heading: Heading);
                scene.NextDummy(Position, Heading).CastUntargeted(Actions.宇宙天箭_预兆, heading: Heading);
            }

            internal ActionResult Resolve(Scene scene)
                => scene.NextDummy(Position, Heading).ExecuteUntargeted(Action, Heading);
        }

        /// <summary>从中线（0）向两侧各推进三次，或从北侧、左侧（-1）或南侧、右侧（1）向对侧推进六次。</summary>
        internal static IReadOnlyList<Shot> Plan(int side, bool horizontal)
        {
            var shots = new List<Shot> { new Shot(0, horizontal, 15 * side) };
            if (side == 0)
            {
                for (var step = 1; step <= 3; step++)
                {
                    var offset = 7.5f + 5 * (step - 1);
                    shots.Add(new Shot(step, horizontal, -offset));
                    shots.Add(new Shot(step, horizontal, offset));
                }
            }
            else
            {
                for (var step = 1; step <= 6; step++)
                    shots.Add(new Shot(step, horizontal, side * (7.5f - 5 * (step - 1))));
            }
            return shots;
        }
    }
}
