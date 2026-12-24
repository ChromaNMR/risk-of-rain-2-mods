// Where the portraits beside the live graph go in Colour Blind Mode: two columns, each portrait as near the end of its player's line as
// it can be with none covering another. All of them move in quarters of a portrait, so one that shares the space with another snaps
// beside it level, a quarter, half or three quarters down, and then goes under it.
using System;

namespace PartyDamage
{
    static class IconPlaces
    {
        // Every way of sharing the players between the columns is tried, which doubles with each player.
        public const int Most = 8;

        // Small next to being a quarter out of place, so they only settle what is otherwise close: the left column comes first, and
        // of two side by side the higher is on the left.
        const float RightCost = 0.012f, WrongSideCost = 0.006f;

        static readonly float[] tried = new float[Most], stackAt = new float[Most];
        static readonly int[] stackSize = new int[Most], members = new int[Most];

        // `want` is where the middle of each of the first `count` portraits would like to be, lowest first. That, `room` and `at` are in
        // portraits, up from the bottom. A column must have room for at least half of them.
        public static void Place(float[] want, int count, float room, bool[] right, float[] at)
        {
            float best = float.PositiveInfinity;
            int fits = (int)Math.Floor(room + 0.001f);
            // The highest player is the last bit, so on a tie they are the one on the left.
            for (int split = 0; split < 1 << count; split++)
            {
                float cost = 0f;
                for (int side = 0; side < 2 && cost < best; side++)
                {
                    int n = 0;
                    for (int i = 0; i < count; i++) if ((split >> i & 1) == side) members[n++] = i;
                    if (n > fits) { cost = float.PositiveInfinity; break; }
                    Column(want, n, room);
                    for (int k = 0; k < n; k++)
                    {
                        float off = tried[members[k]] - want[members[k]];
                        cost += off * off + side * RightCost;
                    }
                }
                if (cost >= best) continue;
                for (int high = 1; high < count; high++)
                    for (int low = 0; low < high; low++)
                        if ((split >> high & 1) == 1 && (split >> low & 1) == 0 && Math.Abs(tried[high] - tried[low]) < 0.99f) cost += WrongSideCost;
                if (cost >= best - 0.00001f) continue;
                best = cost;
                for (int i = 0; i < count; i++) { right[i] = (split >> i & 1) == 1; at[i] = tried[i]; }
            }
        }

        // One column. Portraits that would overlap become one stack, centred on where they would each like to be, and a stack that
        // then reaches the one below joins it. A stack's place is where its lowest would be with every portrait under it taken away.
        static void Column(float[] want, int n, float room)
        {
            int stacks = 0;
            for (int k = 0; k < n; k++)
            {
                float place = want[members[k]] - k;
                int size = 1;
                while (stacks > 0 && stackAt[stacks - 1] > place)
                {
                    stacks--;
                    place = (stackAt[stacks] * stackSize[stacks] + place * size) / (stackSize[stacks] + size);
                    size += stackSize[stacks];
                }
                stackAt[stacks] = place;
                stackSize[stacks++] = size;
            }
            double highest = Math.Floor((room - n) * 4f + 0.001f);
            int next = 0;
            for (int s = 0; s < stacks; s++)
            {
                double quarters = Math.Max(0.0, Math.Min(highest, Math.Floor((stackAt[s] - 0.5f) * 4f + 0.5f)));
                for (int k = 0; k < stackSize[s]; k++, next++) tried[members[next]] = 0.5f + (float)quarters / 4f + next;
            }
        }
    }
}
