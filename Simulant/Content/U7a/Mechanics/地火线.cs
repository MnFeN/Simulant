using Simulant.Content.U7a.ActionDefs;
using Simulant.Content.U7a.Presets;
using Simulant.Core.Entity;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Mechanics
{
    /// <summary>光尘之剑的一条地火线，两侧从发光的线条各自推进，每 2.055 秒前进 5 米。</summary>
    internal sealed class 地火线
    {
        private const double CastAt = 0.13;
        private const double ArrowsAt = 7.01;
        private const double RemoveAfterFirstHit = 2.12;
        private const double StepInterval = 2.055;
        private const float StepDistance = 5;
        private const float LastOriginRadius = 22.001f;
        private static readonly ActionDef[] FirstHits = { Actions.光之波动_首段, Actions.暗之波动_首段 };
        private static readonly ActionDef[] Steps = { Actions.光之波动_推进, Actions.暗之波动_推进 };

        /// <summary>从发光到首段结算的秒数。</summary>
        internal const double Lead = 7.07;

        /// <summary>每一段的判定范围。首段与推进均为 5 米长、80 米宽的直线。</summary>
        internal static ActionArea Area => Actions.光之波动_推进.Area;

        internal Vector2 Position { get; }
        internal Vector2 Normal { get; }
        internal EventObject Object { get; private set; }
        internal IReadOnlyList<(double At, Vector2 Position, float Heading, int Side)> Segments { get; }

        internal 地火线(Vector2 position, Vector2 normal, float heading)
        {
            Position = position;
            Normal = normal;
            Segments = Plan(position, heading).ToArray();
        }

        internal void Spawn(Scene scene, ushort index)
            => Object = scene.SpawnEObj(index, 2014199, new Vector3(Position, 0), Segments[0].Heading);

        /// <summary>走位与判定共用每段的落点和朝向，时间相对首段结算。</summary>
        private static IEnumerable<(double At, Vector2 Position, float Heading, int Side)> Plan(Vector2 origin, float heading)
        {
            for (var side = 0; side < FirstHits.Length; side++)
            {
                var facing = heading + side * πf;
                var advance = Polar(StepDistance, facing);
                for (var step = 0; ; step++)
                {
                    var point = origin + step * advance;
                    if (Vector2.DistanceSquared(point, Scene.Center) > LastOriginRadius * LastOriginRadius)
                        break;
                    yield return (step * StepInterval, point, facing, side);
                }
            }
        }

        /// <summary>从线条发光开始，光、暗两侧各由一名假人推进。</summary>
        internal SimTimeline Build(U7aPreset preset)
        {
            var scene = preset.Scene;
            var timeline = new SimTimeline();
            timeline.At(0, () => scene.PlayEObjAnimation(Object, 0x20, 0x10), "地火线发光");
            timeline.At(ArrowsAt, () => scene.PlayEObjAnimation(Object, 4, 8), "地火双向箭头");
            timeline.At(Lead + RemoveAfterFirstHit, () => scene.RemoveEObj(Object), "地火线消失");

            foreach (var segments in Segments.GroupBy(segment => segment.Side))
            {
                var side = segments.Key;
                var facing = segments.First().Heading;
                // 同一个假人从读条一直用到最后一段推进。
                SimActor caster = null;
                timeline.At(0, () => caster = scene.NextDummy(Position, facing), "放置地火假人");
                timeline.At(CastAt, () => caster.BeginCast(FirstHits[side], facing), "地火光暗预兆");

                foreach (var segment in segments)
                {
                    var first = segment.At == 0;
                    var action = first ? FirstHits[side] : Steps[side];
                    var name = first ? "地火首段" : "地火推进";
                    timeline.At(Lead + segment.At, Hit, name);

                    void Hit() => scene.Run(preset.Avoid(name, action, segment.Position, facing, caster,
                        MechanicFailureSeverity.Warning));
                }
            }
            return timeline;
        }
    }
}
