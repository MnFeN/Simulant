using System;
using System.Numerics;

namespace Simulant.Content.U6b.Presets
{
    // Slots follow the host MT ST H1 H2 D1 D2 D3 D4, not the guide priority.
    internal sealed class P1Pairs
    {
        internal static readonly string[] Roles = { "MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4" };
        private static readonly int[] Priority = { 2, 0, 1, 4, 5, 6, 7, 3 };
        private readonly int[] slots = new int[8];
        private readonly int[] number = new int[8];
        private readonly bool[] high = new bool[8];

        internal static void Shuffle(Random rng, int[] values)
        {
            for (int i = values.Length - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                int temp = values[i]; values[i] = values[j]; values[j] = temp;
            }
        }

        // Fix only the player's number; do not bias the partner or override priority.
        internal P1Pairs(Random rng, int self, int fixedNumber)
        {
            if (self < 0 || self >= 8) throw new ArgumentOutOfRangeException(nameof(self));
            if (fixedNumber < 0 || fixedNumber > 4) throw new ArgumentOutOfRangeException(nameof(fixedNumber));
            int[] bag = { 1, 1, 2, 2, 3, 3, 4, 4 };
            Shuffle(rng, bag);
            if (fixedNumber != 0 && bag[self] != fixedNumber)
            {
                int other = rng.Next(2) == 0 ? Array.IndexOf(bag, fixedNumber) : Array.LastIndexOf(bag, fixedNumber);
                bag[other] = bag[self]; bag[self] = fixedNumber;
            }
            var seen = new bool[5];
            foreach (int slot in Priority)
            {
                int n = number[slot] = bag[slot];
                high[slot] = !seen[n];
                slots[2 * (n - 1) + (seen[n] ? 1 : 0)] = slot;
                seen[n] = true;
            }
        }
        internal int Number(int slot) => number[slot];
        internal bool High(int slot) => high[slot];
        internal int Slot(int n, bool isHigh) => slots[2 * (n - 1) + (isHigh ? 0 : 1)];
        internal static int Opposite(int n) => (n - 1 + 2) % 4 + 1;
    }

    internal enum P1Duty { Wait, Tower, Line }

    internal sealed class P1Loop
    {
        internal static readonly Vector2 Center = new Vector2(100, 100);
        internal static readonly Vector2[] Cardinal = { -Vector2.UnitY, Vector2.UnitX, Vector2.UnitY, -Vector2.UnitX };
        internal static readonly string[] Marks = { "A北", "B东", "C南", "D西" };
        // Index 0 means random in the UI. Each bit represents A/B/C/D, clockwise.
        private static readonly int[] Layouts = { 0, 3, 5, 9, 6, 10, 12 };
        internal readonly P1Pairs Pairs;
        private readonly int[] masks = new int[4];
        private readonly int[] offsets = new int[4];
        internal P1Loop(Random rng, int self, int fixedNumber, int firstLayout)
        {
            if (firstLayout < 0 || firstLayout > 6) throw new ArgumentOutOfRangeException(nameof(firstLayout));
            Pairs = new P1Pairs(rng, self, fixedNumber);
            for (int i = 0; i < 4; i++)
            {
                masks[i] = Layouts[i == 0 && firstLayout != 0 ? firstLayout : rng.Next(1, 7)];
                offsets[i] = rng.Next(2) == 0 ? -3 : 3;
            }
        }
        // One-based rounds throughout. High takes the first matching cardinal from A;
        // low takes the last (D, C, B, A). A lateral offset never changes ownership.
        internal int Direction(int round, bool tower, bool high)
        {
            int mask = masks[round - 1];
            for (int i = 0; i < 4; i++)
            {
                int d = high ? i : 3 - i;
                if (((mask & (1 << d)) != 0) == tower) return d;
            }
            throw new InvalidOperationException("无效塔布局");
        }
        internal Vector2 Tower(int round, bool high)
        {
            int d = Direction(round, true, high);
            return Center + Cardinal[d] * 12 + Cardinal[(d + 1) % 4] * offsets[round - 1];
        }
        internal Vector2 Line(int round, bool high) => Center + 17 * Cardinal[Direction(round, false, high)];
        internal P1Duty Duty(int round, int slot)
        {
            int n = Pairs.Number(slot);
            return n == round ? P1Duty.Tower : n == P1Pairs.Opposite(round) ? P1Duty.Line : P1Duty.Wait;
        }
    }
}
