using System;
using System.Numerics;

namespace Simulant.Content.U6b.Presets
{
    // One draw per session. No random calls from the timeline, AI or judgement callbacks.
    internal sealed class P1Course
    {
        internal static readonly string[] Axes = { "南北", "1–7点", "2–8点", "东西", "4–10点", "5–11点" };
        private static readonly double[] Towers = { 18.132, 27.171, 36.168, 45.149 };
        private static readonly double[] Lines = { 18.229, 27.192, 36.158, 45.125 };
        internal const double PullLead = 11; // Program Loop remains the zero of the mechanic clock.
        internal const double FirstTowers = 10.119, FireCast = 53.306, FirstRed = 91.981, SecondRed = 101.019;
        internal const double FirstSpread = 97.097, SecondSpread = 106.138, Enrage = 111.995;
        // 4.7 s cast + effect delay is inferred: the clears cancel it, as late as +116.991.
        internal const double Cut = 117.0;
        internal static double TowerTime(int n) => Towers[n - 1];
        internal static double LineTime(int n) => Lines[n - 1];
        internal static double ShowTime(int n) => n == 1 ? FirstTowers : Math.Max(TowerTime(n - 1), LineTime(n - 1)) + 0.25;
        private static readonly double[] FanTimes = { FirstSpread, 99.149, 101.243, 103.296, 105.398 };
        internal static double FanTime(int n, int k = 0) => FanTimes[n - 1] + ((n == 2 || n == 4) && k == 1 ? .044 : 0);
        internal static double SnapshotTime(int n) => P1FireRoute.FirstSnapshotSeconds + 2 * (n - 1);
        internal static double DropTime(int n) => 70.95 + 2 * (n - 1);

        internal readonly int Self, Axis;
        internal readonly bool Clockwise;
        internal readonly P1Loop Loop;
        internal readonly P1Pairs FirePairs;
        internal readonly P1FireRoute[] Fire = new P1FireRoute[8];
        internal readonly int[] Red = new int[8]; // tanks 0; first three 1; remaining three 2
        internal readonly Vector2[] EndPoints = new Vector2[8];
        private static readonly int[] WestToEast = { 6, 2, 4, 5, 3, 7 };
        internal static int SpreadSlot(int index) => WestToEast[index];
        private static Vector2 Center => P1Loop.Center;

        // UI convention: 0 = random. Role and axis are one-based in the UI only.
        internal P1Course(Random rng, int role, int loopNumber, int layout, int missile, int axis, int rotation, int red)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (role < 0 || role > 8) throw new ArgumentOutOfRangeException(nameof(role));
            if (axis < 0 || axis > 6) throw new ArgumentOutOfRangeException(nameof(axis));
            if (rotation < 0 || rotation > 2) throw new ArgumentOutOfRangeException(nameof(rotation));
            if (red < 0 || red > 2) throw new ArgumentOutOfRangeException(nameof(red));
            Self = role == 0 ? rng.Next(8) : role - 1;
            Loop = new P1Loop(rng, Self, loopNumber, layout);
            FirePairs = new P1Pairs(rng, Self, missile);
            Axis = axis == 0 ? rng.Next(6) : axis - 1;
            Clockwise = rotation == 0 ? rng.Next(2) == 0 : rotation == 1;
            double heading = (Axis - 3) * P1FireRoute.SweepRadians;
            for (int slot = 0; slot < 8; slot++)
                Fire[slot] = new P1FireRoute(FirePairs, slot, FirePairs.Number(slot), heading, Clockwise, Center);

            EndPoints[0] = EndPoints[1] = Center - 17 * Vector2.UnitY;
            var order = (int[])WestToEast.Clone();
            for (int i = 0; i < 6; i++)
                EndPoints[order[i]] = P1FireRoute.Polar(Center, (5 - i) * Math.PI / 5, 8);
            P1Pairs.Shuffle(rng, order);
            for (int i = 0; i < 6; i++) Red[order[i]] = i < 3 ? 1 : 2;
            if (Self >= 2 && red != 0 && Red[Self] != red)
            {
                int other = order[(red - 1) * 3 + rng.Next(3)];
                Red[other] = Red[Self];
                Red[Self] = red;
            }
        }

        internal Vector2 LoopPoint(int slot, int round)
        {
            bool high = Loop.Pairs.High(slot);
            switch (Loop.Duty(round, slot))
            {
                case P1Duty.Tower: return Loop.Tower(round, high);
                case P1Duty.Line: return Loop.Line(round, high);
                default: return Standby(slot);
            }
        }

        private static Vector2 Standby(int slot) => P1FireRoute.Polar(Center, slot * Math.PI / 4, 1.65f);
        private static Vector2 Between(Vector2 from, Vector2 to, double t, double begin, double end)
            => Vector2.Lerp(from, to, (float)Math.Max(0, Math.Min(1, (t - begin) / (end - begin))));

        // Smooth destinations for FollowForMechanic, never a source of actual player positions.
        // Loop: collapse after both hits, tower first, line through centre after others leave.
        internal Vector2 Position(int slot, double t)
        {
            Vector2 wait = Standby(slot);
            if (t < FirstTowers)
                return slot == 0 ? Between(Center - 5 * Vector2.UnitY, wait, t, 1, 3) : wait;
            for (int n = 1; n <= 4; n++)
            {
                double show = ShowTime(n);
                if (t >= Math.Max(TowerTime(n), LineTime(n)) + 0.25) continue;
                Vector2 start = n == 1 ? wait : LoopPoint(slot, n - 1);
                if (t < show + 3.1) return Between(start, wait, t, show, show + 3.1);
                Vector2 goal = LoopPoint(slot, n);
                if (Loop.Duty(n, slot) == P1Duty.Line)
                {
                    if (t < show + 4.55) return Between(wait, Center, t, show + 4.1, show + 4.55);
                    return Between(Center, goal, t, show + 4.55, LineTime(n) - 0.45);
                }
                return Between(wait, goal, t, show + 3.1, show + 5.9);
            }
            if (t < P1FireRoute.FirstCastSeconds)
                return Between(LoopPoint(slot, 4), wait, t, 45.42, 49);
            var route = Fire[slot];
            if (t < P1FireRoute.FirstFireSeconds)
                return Between(wait, route.PositionAt(P1FireRoute.FirstFireSeconds), t, P1FireRoute.FirstCastSeconds, 63.8);
            double end = Fire[FirePairs.Slot(4, true)].RegroupSeconds;
            if (t <= end) return route.PositionAt(t);
            if (t < FirstSpread) return Between(route.PositionAt(end), EndPoints[slot], t, FirstRed, FirstSpread - 0.35);
            return Between(EndPoints[slot], wait, t, SecondSpread + 0.3, 110.6);
        }
    }
}
