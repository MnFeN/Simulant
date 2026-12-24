using System;
using System.Numerics;

namespace Simulant.Content.U6b.Presets
{
    // Runtime refinement only: leave the original nominal plan and its regression fixtures intact.
    internal static class P1Path
    {
        private static Vector2 Segment(Vector2 a, Vector2 b, double t, double start, double stop)
            => Vector2.Lerp(a, b, (float)((t - start) / (stop - start)));

        internal static Vector2 At(P1Course course, int slot, double t)
        {
            if (t < P1FireRoute.FirstCastSeconds || t >= P1Course.FirstRed) return course.Position(slot,t);
            var r = course.Fire[slot];
            double sign = r.Clockwise ? 1 : -1;
            double hit = r.LaneRadians + sign * (r.Number * 3 - 1) * P1FireRoute.SweepRadians;
            Vector2 Point(double degrees, float radius) => P1FireRoute.Polar(P1Loop.Center,
                hit + sign * degrees * Math.PI / 180, radius);
            Vector2 Stack(double seconds) => P1FireRoute.Polar(P1Loop.Center, r.LaneRadians + sign *
                Math.Max(0, Math.Min(390, (seconds - P1FireRoute.FireTime(2)) * 15)) * Math.PI / 180, 9.7f);
            if (t < 63.8) return Segment(course.Position(slot,P1FireRoute.FirstCastSeconds), Stack(63.8),
                t, P1FireRoute.FirstCastSeconds, 63.8);
            double u = t - r.MissileSeconds;
            double end = P1FireRoute.ResolveTime(4) + 3.5;
            if (t > end) return course.Position(slot,end);
            // First group starts on the second fire; everyone else stays through the preceding stack.
            if (t >= r.DepartSeconds && u < 4.3)
            {
                var first = Point(12, 3.3f);
                var second = Point(64, 13.1f);
                var third = Point(99, 14f);
                if (u < -2.45)
                {
                    var from = Stack(r.DepartSeconds);
                    if (r.Number == 1) return Segment(from, first, t, r.DepartSeconds, r.LeadSeconds);
                    var bend = Point(-68, 9.5f);
                    if (u < -5.2) return Segment(from, bend, u, -6, -5.2);
                    return Segment(bend, first, u, -5.2, -2.45);
                }
                if (u < -.45) return Segment(first, second, u, -2.45, -.45);
                if (u < 1.55) return Segment(second, third, u, -.45, 1.55);
                if (r.Number == 4) return Segment(third, course.Position(slot,end), u, 1.55, 3.5);
                // Cut inward first to miss our own +2.54 s drop (rounds 2/5/8).
                // Turn back before the +3.55 s snapshot (4/7/10) so the next stack clears it.
                var inside = Point(91, 9.3f);
                var turn = Point(58, 9.7f);
                if (u < 2.5) return Segment(third, inside, u, 1.55, 2.5);
                if (u < 3.45) return Segment(inside, turn, u, 2.5, 3.45);
                return Segment(turn, Stack(r.MissileSeconds+4.3), u, 3.45, 4.3);
            }
            if (t > end - 1) return Segment(Stack(end - 1), course.Position(slot,end), t, end - 1, end);
            return Stack(t);
        }
    }
}
