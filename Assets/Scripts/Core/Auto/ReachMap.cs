using System.Collections.Generic;
using UnityEngine;

namespace Soroka.Core
{
    /// <summary>
    /// Where the patient can walk from the starting place, as a grid over the floor.
    /// Keeps objects out of corners that are closed off by real furniture.
    /// </summary>
    public sealed class ReachMap
    {
        private const float Cell = 0.10f;
        private const float StartSearch = 1.0f;

        private readonly Vector2 min;
        private readonly int columns;
        private readonly int rows;
        private readonly bool[] reached;
        private readonly bool startFound;

        public ReachMap(RoomShape room, Vector2 start)
        {
            min = room.Min;
            columns = Mathf.Max(1, Mathf.CeilToInt((room.Max.x - min.x) / Cell));
            rows = Mathf.Max(1, Mathf.CeilToInt((room.Max.y - min.y) / Cell));
            reached = new bool[columns * rows];

            var free = new bool[columns * rows];
            int first = -1;
            float nearest = StartSearch;
            for (int i = 0; i < free.Length; i++)
            {
                Vector2 centre = Centre(i);
                free[i] = room.IsFree(centre, AutoRules.WalkingRadius);
                if (!free[i]) continue;

                float distance = (centre - start).magnitude;
                if (distance > nearest) continue;
                nearest = distance;
                first = i;
            }

            startFound = first >= 0;
            if (startFound) Fill(free, first);
        }

        /// <summary>
        /// True when the patient can walk close enough to touch an object of this size.
        /// Always true when the starting place itself is not on free floor, because then nothing is known.
        /// </summary>
        public bool CanReach(Vector2 point, float objectRadius)
        {
            if (!startFound) return true;

            float reach = objectRadius + AutoRules.ArmReach;
            int left = Mathf.Max(0, Mathf.FloorToInt((point.x - reach - min.x) / Cell));
            int right = Mathf.Min(columns - 1, Mathf.FloorToInt((point.x + reach - min.x) / Cell));
            int bottom = Mathf.Max(0, Mathf.FloorToInt((point.y - reach - min.y) / Cell));
            int top = Mathf.Min(rows - 1, Mathf.FloorToInt((point.y + reach - min.y) / Cell));

            for (int row = bottom; row <= top; row++)
            {
                for (int column = left; column <= right; column++)
                {
                    int i = row * columns + column;
                    if (reached[i] && (Centre(i) - point).magnitude <= reach) return true;
                }
            }
            return false;
        }

        private void Fill(bool[] free, int first)
        {
            var waiting = new Queue<int>();
            reached[first] = true;
            waiting.Enqueue(first);

            while (waiting.Count > 0)
            {
                int i = waiting.Dequeue();
                int column = i % columns;
                if (column > 0) Visit(i - 1);
                if (column < columns - 1) Visit(i + 1);
                if (i >= columns) Visit(i - columns);
                if (i < free.Length - columns) Visit(i + columns);
            }

            void Visit(int i)
            {
                if (!free[i] || reached[i]) return;
                reached[i] = true;
                waiting.Enqueue(i);
            }
        }

        private Vector2 Centre(int i) => min + new Vector2((i % columns + 0.5f) * Cell, (i / columns + 0.5f) * Cell);
    }
}
