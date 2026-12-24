using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Presets;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>内外两组宽直线相隔一轮起手，随后窄直线每轮推进 5 米。</summary>
    internal static class 天箭直线
    {
        private const double FirstHit = 8.08;
        private const double Interval = 2.005;
        internal static double Hit(int wave) => FirstHit + Interval * wave;

        internal readonly struct Shot
        {
            internal readonly Vector2 Position;
            internal readonly float Heading;
            internal readonly ActionDef Action;

            internal Shot(Vector2 position, float heading, ActionDef action)
            {
                Position = position;
                Heading = heading;
                Action = action;
            }
        }

        /// <summary>宽直线各自读条，伤害按每轮的直线顺序结算。</summary>
        internal static SimTimeline Build(P61宇宙天箭 preset)
        {
            var scene = preset.Scene;
            var timeline = new SimTimeline();
            var mode = preset.ArrowMode;
            timeline.At(0, () => scene.OmegaP6.CastUntargeted(Actions.宇宙天箭_读条), "宇宙天箭读条");
            for (var wave = 0; wave < 8; wave++)
            {
                var name = $"第 {wave + 1} 次天箭";
                var lines = Wave(mode, wave);
                if (lines.Length == 0)
                    continue;

                foreach (var shot in lines)
                {
                    if (shot.Action.Id == Actions.宇宙天箭_首段.Id)
                    {
                        // 宽直线与预兆分别读条。
                        timeline.At(wave * Interval, () =>
                        {
                            scene.NextDummy(shot.Position, shot.Heading)
                                .BeginCastUntargeted(shot.Action, heading: shot.Heading);
                            scene.NextDummy(shot.Position, shot.Heading)
                                .CastUntargeted(Actions.宇宙天箭_预兆, heading: shot.Heading);
                        }, "天箭宽直条预兆");
                    }
                }
                timeline.At(Hit(wave), ResolveLines, name + "判定");

                void ResolveLines()
                {
                    var hits = new List<int>();
                    foreach (var shot in lines)
                    {
                        var line = scene.NextDummy(shot.Position, shot.Heading).ExecuteUntargeted(shot.Action, shot.Heading);
                        hits.AddRange(line.Hits.Select(member => member.Slot));
                    }

                    if (hits.Count > 0)
                        preset.Report(MechanicError.Fixed(name, Array.Empty<int>(), hits).WithAttribution(hits, "自身进入天箭伤害范围"));
                }
            }
            return timeline;
        }

        private static IEnumerable<Shot> InitialLines(bool inside)
        {
            var offsets = inside ? new[] { 0f } : new[] { -15f, 15f };
            foreach (var offset in offsets)
            {
                yield return new Shot(new Vector2(80, 100 + offset), 90f.Deg(), Actions.宇宙天箭_首段);
                yield return new Shot(new Vector2(100 + offset, 80), 0, Actions.宇宙天箭_首段);
            }
        }

        internal static Shot[] Wave(ArrowMode mode, int wave)
        {
            var shots = new List<Shot>();
            for (var set = 0; set < 2; set++)
            {
                var inside = (mode == ArrowMode.InsideFirst) == (set == 0);
                var step = wave - set;
                if (step < 0 || step > (inside ? 3 : 6))
                    continue;

                if (step == 0)
                {
                    shots.AddRange(InitialLines(inside));
                    continue;
                }

                var offset = inside ? 7.5f + 5 * (step - 1) : 7.5f - 5 * (step - 1);
                foreach (var sign in new[] { -1, 1 })
                {
                    shots.Add(new Shot(new Vector2(80, 100 + sign * offset), 90f.Deg(), Actions.宇宙天箭_后续));
                    shots.Add(new Shot(new Vector2(100 + sign * offset, 80), 0, Actions.宇宙天箭_后续));
                }
            }

            return shots.ToArray();
        }
    }
}
