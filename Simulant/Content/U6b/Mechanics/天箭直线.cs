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

            // 外组北线从东向西发射，东线从南向北发射。窄线穿过中线后仍保持起手方向。
            internal Shot(int step, bool horizontal, float offset, int side)
            {
                Step = step;
                var reverse = horizontal ? side < 0 : side > 0;
                var edge = reverse ? 120 : 80;
                Position = horizontal ? new Vector2(edge, 100 + offset) : new Vector2(100 + offset, edge);
                Heading = horizontal ? (reverse ? -90f : 90f).Deg() : reverse ? πf : 0;
            }

            internal void Cast(Scene scene)
            {
                // 宽直线与预兆分别读条。
                scene.NextDummy(Position, Heading).BeginCast(Action, heading: Heading);
                scene.NextDummy(Position, Heading).Cast(Actions.宇宙天箭_预兆, heading: Heading);
            }

            internal ActionResult Resolve(Scene scene)
                => scene.NextDummy(Position, Heading).Execute(Action, heading: Heading);
        }

        /// <summary>从中线（0）向两侧各推进三次，或从北侧、左侧（-1）或南侧、右侧（1）向对侧推进六次。</summary>
        internal static IReadOnlyList<Shot> Plan(int side, bool horizontal)
        {
            var shots = new List<Shot> { new Shot(0, horizontal, 15 * side, side) };
            if (side == 0)
            {
                for (var step = 1; step <= 3; step++)
                {
                    var offset = 7.5f + 5 * (step - 1);
                    shots.Add(new Shot(step, horizontal, -offset, side));
                    shots.Add(new Shot(step, horizontal, offset, side));
                }
            }
            else
            {
                for (var step = 1; step <= 6; step++)
                    shots.Add(new Shot(step, horizontal, side * (7.5f - 5 * (step - 1)), side));
            }
            return shots;
        }
    }
}
