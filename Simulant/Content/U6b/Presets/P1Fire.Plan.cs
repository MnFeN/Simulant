using System;
using System.Numerics;

namespace Simulant.Content.U6b.Presets
{
    internal enum P1FireDuty { Missile, SplitTarget, Share }

    internal sealed class P1FireRoute
    {
        // P1_STATUS §02: seconds from 7B03, not from the debuff or the first cast.
        internal const double MarkSeconds = 58.29;
        internal const double FirstCastSeconds = 60.44;
        internal const double FirstFireSeconds = 64.40;
        internal const double FirstSnapshotSeconds = 67.96;
        internal const double FirstResolveSeconds = 70.41;
        internal const int FireRounds = 14;
        internal const double CastInterval = 2;
        internal const double ResolveInterval = 6;
        internal const double SweepRadians = Math.PI / 6;

        // Training waypoints, not measured ranges, player speeds or yellow-circle timings.
        internal const float InnerLeadRadius = 7;
        internal const float FollowRadius = 9;
        internal const float OuterDropRadius = 14;
        private const double ReturnDelay = 3.5;
        private readonly Vector2 center;
        private readonly double step;
        internal readonly int Number, SplitNumber, HighSlot, LowSlot, OwnSlot;
        internal readonly bool IsHigh, Clockwise;
        internal readonly double StartRadians, LaneRadians, SplitSeconds, MissileSeconds;
        internal readonly double DepartSeconds, LeadSeconds, FollowSeconds, RegroupSeconds;
        internal readonly Vector2 Lead, Follow, DropOutside, Regroup;

        internal static double Normalize(double a)
        {
            if (double.IsNaN(a) || double.IsInfinity(a)) throw new ArgumentOutOfRangeException(nameof(a));
            a %= Math.PI * 2;
            if (a < -Math.PI) a += 2 * Math.PI;
            if (a >= Math.PI) a -= 2 * Math.PI;
            return a;
        }

        // World XY: east = +X, south = +Y. With (cos,sin), north -> east increases θ.
        internal static Vector2 Polar(Vector2 center, double angle, float radius)
            => center + new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * radius;
        private static double Step(bool clockwise) => clockwise ? SweepRadians : -SweepRadians;

        internal static double FireTime(int round)
        {
            if (round < 1 || round > FireRounds) throw new ArgumentOutOfRangeException(nameof(round));
            return FirstFireSeconds + (round - 1) * CastInterval;
        }

        // Local elapsed = seconds since the first FIRE HIT. Hold the most recent heading
        // between samples; the last sample is at +26 s, never generate a fifteenth.
        internal static double FireHeading(double firstRadians, bool clockwise, double elapsedSeconds)
        {
            if (!(elapsedSeconds >= 0 && elapsedSeconds < FireRounds * CastInterval))
                throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
            int ticks = (int)(elapsedSeconds / CastInterval);
            return Normalize(firstRadians + Step(clockwise) * ticks);
        }
        internal static Vector2[] OpposedFireFronts(Vector2 center, double firstRadians, bool clockwise, double elapsedSeconds, float radius)
        {
            if (radius <= 0 || float.IsNaN(radius) || float.IsInfinity(radius)) throw new ArgumentOutOfRangeException(nameof(radius));
            double angle = FireHeading(firstRadians, clockwise, elapsedSeconds);
            return new[] { Polar(center, angle, radius), Polar(center, angle + Math.PI, radius) };
        }

        // 26: D60/DA7/DA8/DA9 and DB3..DB6, distinct from the 7B0E/0F hit.
        internal static double Countdown(int group)
        {
            CheckRound(group);
            return 12 + (group - 1) * ResolveInterval;
        }
        private static void CheckRound(int round)
        {
            if (round < 1 || round > 4) throw new ArgumentOutOfRangeException(nameof(round));
        }
        internal static double ResolveTime(int round)
        {
            CheckRound(round);
            return FirstResolveSeconds + (round - 1) * ResolveInterval;
        }
        internal P1FireDuty Duty(int round)
        {
            CheckRound(round);
            return round == Number ? P1FireDuty.Missile :
                round == SplitNumber ? P1FireDuty.SplitTarget : P1FireDuty.Share;
        }

        // Split once, perpendicular to the initial opposed cones. Reversing the axis
        // must not swap the two parties. For N/S fire choose west instead of north.
        private static double InitialLane(double first, bool high)
        {
            double a = first + Math.PI / 2;
            double y = Math.Sin(a);
            bool upper = Math.Abs(y) < 1e-6 ? Math.Cos(a) < 0 : y < 0;
            return Normalize(upper == high ? a : a + Math.PI);
        }

        internal P1FireRoute(P1Pairs pairs, int ownSlot, int number, double firstFireRadians, bool clockwise, Vector2 center)
        {
            if (pairs == null) throw new ArgumentNullException(nameof(pairs));
            if (ownSlot < 0 || ownSlot >= 8) throw new ArgumentOutOfRangeException(nameof(ownSlot));
            if (number < 1 || number > 4 || pairs.Number(ownSlot) != number)
                throw new ArgumentException("导弹号必须与自机点名号一致。", nameof(number));
            this.center = center;
            OwnSlot = ownSlot;
            IsHigh = pairs.High(ownSlot);
            HighSlot = pairs.Slot(number, true);
            LowSlot = pairs.Slot(number, false);
            Number = number; // missile order 1,2,3,4; personal line target order 3,4,1,2
            SplitNumber = P1Pairs.Opposite(number);
            MissileSeconds = ResolveTime(Number);
            SplitSeconds = ResolveTime(SplitNumber);
            Clockwise = clockwise;
            StartRadians = Normalize(firstFireRadians);
            LaneRadians = InitialLane(StartRadians, IsHigh);
            step = Step(clockwise);

            // 火追分摊 (16:34). #1 moves early; #2/3/4 stay for 1/2/3 shared hits.
            // Reuse #1's first yellow reference as a training offset, not a new event.
            DepartSeconds = number == 1 ? FireTime(2) : ResolveTime(number - 1);
            LeadSeconds = MissileSeconds - (FirstResolveSeconds - FirstSnapshotSeconds);
            FollowSeconds = MissileSeconds - 1.25;
            RegroupSeconds = MissileSeconds + ReturnDelay;
            Lead = PositionAt(LeadSeconds);
            Follow = PositionAt(FollowSeconds);
            DropOutside = PositionAt(MissileSeconds);
            Regroup = PositionAt(RegroupSeconds);
        }

        // Continuous training track, not the discrete damage headings. The stack trails
        // the rotating safe-sector midpoint by one step. Stop at the final midpoint.
        internal Vector2 PositionAt(double seconds)
        {
            if (!(seconds >= FirstFireSeconds && seconds <= ResolveTime(4) + ReturnDelay))
                throw new ArgumentOutOfRangeException(nameof(seconds));
            double turns = (seconds - FirstFireSeconds) / CastInterval - 1;
            double lane = LaneRadians + step * Math.Max(0, Math.Min(FireRounds - 1, turns));
            if (seconds <= DepartSeconds || seconds >= RegroupSeconds)
                return Polar(center, lane, FollowRadius);

            // Interpolate in the moving lane, not across the centre or the ±π seam.
            double ahead, radius;
            if (seconds < LeadSeconds)
            {
                double f = (seconds - DepartSeconds) / (LeadSeconds - DepartSeconds);
                ahead = f;
                radius = FollowRadius + (InnerLeadRadius - FollowRadius) * f;
            }
            else if (seconds < FollowSeconds)
            {
                double f = (seconds - LeadSeconds) / (FollowSeconds - LeadSeconds);
                ahead = 1 + 0.5 * f;
                radius = InnerLeadRadius + (FollowRadius - InnerLeadRadius) * f;
            }
            else if (seconds < MissileSeconds)
            {
                double f = (seconds - FollowSeconds) / (MissileSeconds - FollowSeconds);
                ahead = 1.5;
                radius = FollowRadius + (OuterDropRadius - FollowRadius) * f;
            }
            else
            {
                // Stay outside for another step, then come back to the moving stack.
                double elapsed = seconds - MissileSeconds;
                double back = Math.Max(0, (elapsed - CastInterval) / (ReturnDelay - CastInterval));
                ahead = 1.5 * (1 - elapsed / ReturnDelay);
                radius = OuterDropRadius + (FollowRadius - OuterDropRadius) * back;
            }
            return Polar(center, lane + step * ahead, (float)radius);
        }
    }
}
