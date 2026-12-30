using System.Collections.Generic;
using UnityEngine;

namespace Soroka.Core
{
    /// <summary>A circle on the floor, seen from above.</summary>
    public readonly struct FloorCircle
    {
        public readonly Vector2 Point;
        public readonly float Radius;

        public FloorCircle(Vector2 point, float radius)
        {
            Point = point;
            Radius = radius;
        }
    }

    /// <summary>
    /// Where the patient can walk from the starting place, as a grid over the floor.
    /// Keeps objects out of corners that are closed off by real furniture, and keeps a way free to every coin.
    /// </summary>
    public sealed class ReachMap
    {
        private const float Cell = 0.10f;
        private const float StartSearch = 1.0f;

        private readonly Vector2 min;
        private readonly int columns;
        private readonly int rows;
        private readonly float halfWay;
        private readonly bool[] free;
        private readonly bool[] reached;
        private readonly int first = -1;

        // Used again for every check, because there are many.
        private readonly bool[] open;
        private readonly bool[] visited;
        private readonly int[] waiting;

        /// <summary>False when there is no free floor of this width near the starting place.</summary>
        public bool StartFound => first >= 0;

        /// <param name="halfWay">Free space on each side of the middle of the way, in metres.</param>
        public ReachMap(RoomShape room, Vector2 start, float halfWay)
        {
            this.halfWay = halfWay;
            min = room.Min;
            columns = Mathf.Max(1, Mathf.CeilToInt((room.Max.x - min.x) / Cell));
            rows = Mathf.Max(1, Mathf.CeilToInt((room.Max.y - min.y) / Cell));
            int cells = columns * rows;
            free = new bool[cells];
            reached = new bool[cells];
            open = new bool[cells];
            visited = new bool[cells];
            waiting = new int[cells];

            float nearest = StartSearch;
            for (int i = 0; i < cells; i++)
            {
                Vector2 centre = Centre(i);
                free[i] = room.IsFree(centre, halfWay);
                if (!free[i]) continue;

                float distance = (centre - start).magnitude;
                if (distance > nearest) continue;
                nearest = distance;
                first = i;
            }

            if (StartFound) Walk(free, reached);
        }

        /// <summary>
        /// True when the patient can walk close enough to touch an object of this size, in the room without other objects.
        /// Always true when the starting place itself is not on free floor, because then nothing is known.
        /// </summary>
        public bool CanReach(Vector2 point, float objectRadius)
            => !StartFound || IsNear(reached, new FloorCircle(point, objectRadius));

        /// <summary>True when the patient can get to every coin without touching an obstacle, with the full width of the way.</summary>
        public bool CanReachAll(IReadOnlyList<FloorCircle> coins, IReadOnlyList<FloorCircle> obstacles)
        {
            if (!StartFound) return true;

            System.Array.Copy(free, open, free.Length);
            foreach (FloorCircle o in obstacles)
            {
                float distance = o.Radius + halfWay;
                CellsAround(o.Point, distance, out int left, out int right, out int bottom, out int top);
                for (int row = bottom; row <= top; row++)
                {
                    for (int column = left; column <= right; column++)
                    {
                        int i = row * columns + column;
                        if (open[i] && (Centre(i) - o.Point).magnitude < distance) open[i] = false;
                    }
                }
            }
            if (!open[first]) return false;

            System.Array.Clear(visited, 0, visited.Length);
            Walk(open, visited);
            foreach (FloorCircle coin in coins)
            {
                if (!IsNear(visited, coin)) return false;
            }
            return true;
        }

        private bool IsNear(bool[] walked, FloorCircle target)
        {
            float reach = target.Radius + AutoRules.ArmReach;
            CellsAround(target.Point, reach, out int left, out int right, out int bottom, out int top);
            for (int row = bottom; row <= top; row++)
            {
                for (int column = left; column <= right; column++)
                {
                    int i = row * columns + column;
                    if (walked[i] && (Centre(i) - target.Point).magnitude <= reach) return true;
                }
            }
            return false;
        }

        private void CellsAround(Vector2 point, float distance, out int left, out int right, out int bottom, out int top)
        {
            left = Mathf.Max(0, Mathf.FloorToInt((point.x - distance - min.x) / Cell));
            right = Mathf.Min(columns - 1, Mathf.FloorToInt((point.x + distance - min.x) / Cell));
            bottom = Mathf.Max(0, Mathf.FloorToInt((point.y - distance - min.y) / Cell));
            top = Mathf.Min(rows - 1, Mathf.FloorToInt((point.y + distance - min.y) / Cell));
        }

        /// <summary>Marks every cell that can be walked to from the start.</summary>
        private void Walk(bool[] allowed, bool[] walked)
        {
            int next = 0, count = 0;
            Visit(first);
            while (next < count)
            {
                int i = waiting[next++];
                int column = i % columns;
                if (column > 0) Visit(i - 1);
                if (column < columns - 1) Visit(i + 1);
                if (i >= columns) Visit(i - columns);
                if (i < allowed.Length - columns) Visit(i + columns);
            }

            void Visit(int i)
            {
                if (!allowed[i] || walked[i]) return;
                walked[i] = true;
                waiting[count++] = i;
            }
        }

        private Vector2 Centre(int i) => min + new Vector2((i % columns + 0.5f) * Cell, (i / columns + 0.5f) * Cell);
    }
}
