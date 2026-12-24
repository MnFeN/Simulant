using System;
using System.Numerics;

namespace Simulant.Content.U6b.Presets
{
    // Training tolerances, not client constants. Only the two 0054 lines use this rule.
    internal sealed class BladeTransfer
    {
        internal const double Open = 84.841, Lock = 87.4;
        private double next;
        private int touching;

        private Vector2[] previous;
        private Vector2 previousSource;
        private int previousOwner;
        internal void Reset() { touching = 0; next = Open; previous = null; }

        // Use both endpoint samples so that a moving holder cannot leave a stale catch axis.
        private bool Crossed(Vector2 source, Vector2[] positions, int owner, int slot, out float along)
        {
            along = 0;
            if (previous == null || previousOwner != owner) return false;
            Vector2 oldAxis = previous[owner]-previousSource, axis = positions[owner]-source;
            if (oldAxis.LengthSquared()<4 || axis.LengthSquared()<4) return false;
            var oldDelta = previous[slot]-previousSource;
            var delta = positions[slot]-source;
            float a = Vector2.Dot(oldDelta,P2Plan.Right(Vector2.Normalize(oldAxis)));
            float b = Vector2.Dot(delta,P2Plan.Right(Vector2.Normalize(axis)));
            if (a*b >= 0) return false;
            float t = a/(a-b);
            return Contact(Vector2.Lerp(previousSource,source,t), Vector2.Lerp(previous[owner],positions[owner],t),
                Vector2.Lerp(previous[slot],positions[slot],t),out _,out along);
        }

        // Do not count the clump around the holder or someone behind either endpoint.
        internal static bool Contact(Vector2 source, Vector2 holder, Vector2 point,
            out float gap, out float along, bool lingering = false)
        {
            gap = along = 0;
            var path = holder - source;
            float length = path.Length();
            if (length < 2) return false;
            var unit = path / length;
            var offset = point - source;
            along = Vector2.Dot(offset, unit);
            gap = (offset - along * unit).Length();
            return along > 0 && along < length - (lingering ? 1 : 1.5f) && gap < (lingering ? 2.3f : 2);
        }

        internal int Sample(double now, Vector2 source, Vector2[] positions, int owner, int otherOwner)
        {
            if (owner < 0 || now < Open || now >= Lock) return owner;
            if (now < next) { previous = null; return owner; }
            int winner = owner, inside = 0;
            float bestGap = float.MaxValue, bestAlong = float.MaxValue;
            for (int i = 0; i < positions.Length; i++)
            {
                if (i == owner || i == otherOwner) continue;
                int bit = 1 << i;
                bool held = (touching & bit) != 0;
                if (!Contact(source, positions[owner], positions[i], out var gap, out var along, held))
                {
                    if (held || !Crossed(source,positions,owner,i,out along)) continue;
                    gap = 2; // swept-only contacts rank after live contacts
                }
                inside |= bit;
                // Simultaneous entries: nearest line, then nearer source, then lower slot.
                if (held || gap > bestGap || (gap == bestGap && along >= bestAlong)) continue;
                bestGap = gap; bestAlong = along; winner = i;
            }
            previous = (Vector2[])positions.Clone();
            previousSource = source;
            previousOwner = owner;
            touching = inside;
            if (winner != owner)
            {
                // Require the old owner and losing contenders to leave before re-entering.
                touching |= 1 << owner;
                next = now + 0.30 - 1e-6;
            }
            return winner;
        }
    }
}
