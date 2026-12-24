using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6b.Presets
{
    internal static class P4Wave
    {
        // Seconds from the transition 7B47, 22:56:02.132. Never anchor at the first cast.
        internal const double MapOn = 1.917, Targetable = 7.128, Ready = 15.230;
        internal const double Cast = 16.520, CastEnd = 21.510;
        internal static readonly double[] Lock = { 21.598, 31.795, 42.041 };
        internal static readonly double[] Spread = { 22.133, 32.328, 42.574 };
        internal static readonly double[] Repeat = { 26.893, 37.055, 47.336 };
        internal static readonly double[] Stack = { 27.071, 37.234, 47.469 };
        internal static readonly double[] RapidCast = { 24.533, 42.041 };
        internal static readonly double[,] Rapid = {
            { 29.523, 31.616, 33.664, 35.717 },
            { 47.024, 49.118, 51.168, 53.222 }
        };
        internal const double BlueCast = 54.291, BlueEnd = 62.265, BlueSecond = 62.353,
            BlueHit = 63.335, MapOff = 64.270;
        internal static readonly string[] Roles = { "MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4" };
        internal static readonly Vector2 Center = new Vector2(100, 100);
        internal static readonly int[] Slots = Enumerable.Range(0, 8).ToArray();
        // Nominal practice geometry; logs give snapshots, not the exact collision boundary.
        internal const float HalfWidth = 2.5f;
        private static readonly float[] Bands = { 0, 8, 12, 16, 20 };
        internal static int Side(int slot) => slot % 2 == 0 ? -1 : 1;
        internal static string SideName(int side) => side < 0 ? "西" : "东";
        private static readonly int[] LaneSteps = { 5, 3, 2, 4 };
        internal static int Step(int slot) => LaneSteps[slot / 2];
        internal static string Lane(int slot) => SideName(Side(slot)) + (Step(slot) * 22.5) + "°";
        internal static Vector2 Polar(int side, double step, float radius = 14)
        {
            double a = step * Math.PI / 8;
            return Center + radius * new Vector2(side * (float)Math.Sin(a), (float)Math.Cos(a));
        }

        internal static Vector2 LanePos(int slot, float radius = 14) => Polar(Side(slot), Step(slot), radius);
        internal static Vector2 Regroup(int slot) => new Vector2(100 + (slot - 3.5f) * .38f, 108);
        internal static bool InArena(Vector2 pos) => Vector2.DistanceSquared(pos, Center) < 400;
        internal static bool InRapid(Vector2 pos, int pulse)
        {
            float r = Vector2.Distance(pos, Center);
            return r >= Bands[pulse] && r <= Bands[pulse + 1];
        }

        // The center has no bearing. Avoid a NaN heading, but reject center in the position checks.
        internal static Vector2 Ray(Vector2 target)
        {
            var v = target - Center;
            return v.LengthSquared() < .0001f ? Vector2.UnitY : Vector2.Normalize(v);
        }
        internal static float Heading(Vector2 ray) => (float)Math.Atan2(ray.X, ray.Y);
        internal static bool InLine(Vector2 pos, Vector2 ray)
        {
            var d = pos - Center;
            return Vector2.Dot(d, ray) >= 0 && Math.Abs(d.X * ray.Y - d.Y * ray.X) <= HalfWidth;
        }
        internal static int[] Hits(Vector2[] pos, Vector2 ray) => Slots.Where(s => InLine(pos[s], ray)).ToArray();

        // A route check, separate from collision: a clean but wrong lane is still a practice error.
        internal static bool InLane(Vector2 pos, int slot)
        {
            float r = Vector2.Distance(pos, Center);
            return r > 12 && r < 16 && Vector2.Dot(Ray(pos), Ray(LanePos(slot))) >= Math.Cos(Math.PI / 24);
        }
        internal static bool InStack(Vector2 pos, int side)
        {
            float r = Vector2.Distance(pos, Center);
            return r >= 10 && r < 16 && InLine(pos, Ray(Polar(side, 1)));
        }
    }

    internal sealed class P4Round
    {
        internal readonly int First, Second;
        internal readonly int Crossing = -1, Partner = -1;
        internal readonly int Index;

        internal P4Round(int index, int first, int second)
        {
            if (index < 0 || index >= 3 || first < 0 || second < 0 || first >= 8 || second >= 8 || first == second)
                throw new ArgumentException("每轮需要两个不同的有效分摊目标。");
            Index = index;
            First = first;
            Second = second;
            if (P4Wave.Side(first) != P4Wave.Side(second)) return;
            // Same half: closer to south of the two marks trades with the other half's melee.
            Crossing = P4Wave.Step(first) < P4Wave.Step(second) ? first : second;
            Partner = P4Wave.Side(first) < 0 ? 5 : 4;
        }

        internal static P4Round Draw(Random rng, int index)
        {
            int a = rng.Next(8), b = rng.Next(7);
            return new P4Round(index, a, b >= a ? b + 1 : b);
        }
        internal bool MovesAcross(int slot) => slot == Crossing || slot == Partner;
        internal int StackSide(int slot) => P4Wave.Side(slot) * (MovesAcross(slot) ? -1 : 1);
        internal int Target(int side) => StackSide(First) == side ? First : Second;
        internal int[] Group(int side) => P4Wave.Slots.Where(s => StackSide(s) == side).ToArray();
        internal Vector2 StackPos(int slot) => P4Wave.Polar(StackSide(slot), 1, 13.8f);
        internal string Exchange => Crossing == -1 ? "不换位" : P4Wave.Roles[Crossing] + " ↔ " + P4Wave.Roles[Partner];

        // The first return overlaps the central pulse. A long chord can cut through the center.
        internal Vector2[] ReturnVia(int slot)
        {
            int start = StackSide(slot), end = P4Wave.Side(slot) * P4Wave.Step(slot);
            if (Index != 0 || Math.Abs(end - start) < 4) return Array.Empty<Vector2>();
            return new[] { P4Wave.Polar(1, (start + end) / 2.0, 12.8f) };
        }
    }

    internal sealed class P4Plan
    {
        internal readonly int Self;
        internal readonly P4Round[] Rounds = new P4Round[3];
        internal P4Plan(int selection, Random rng)
        {
            if (selection < 0 || selection > 8) throw new ArgumentOutOfRangeException(nameof(selection));
            Self = PracticeRoleOption.Fixed(selection) - 1;
            for (int i = 0; i < Rounds.Length; i++) Rounds[i] = P4Round.Draw(rng, i);
        }
    }
}
