using System;

namespace Simulant.Simulation.Runtime
{
    /// <summary>机制走位的计划到达时间（秒）。可由 (double earliest, double latest) 或 double latest 隐式转换。</summary>
    public readonly struct ArrivalWindow
    {
        public double? Earliest { get; }
        public double Latest { get; }

        private ArrivalWindow(double? earliest, double latest)
        {
            Earliest = earliest;
            Latest = latest;
        }

        public static implicit operator ArrivalWindow(double latest) => new ArrivalWindow(null, latest);

        public static implicit operator ArrivalWindow((double Earliest, double Latest) window)
            => new ArrivalWindow(window.Earliest, window.Latest);

        internal ArrivalWindow FromOrigin(double origin) => new ArrivalWindow(origin + Earliest, origin + Latest);

        internal double Sample(double fraction, double reachable)
        {
            if (!Earliest.HasValue)
                return Latest - 0.25 - fraction * 0.35;

            var start = Math.Min(Latest, Math.Max(Earliest.Value, reachable));
            return start + (Latest - start) * fraction;
        }
    }
}
