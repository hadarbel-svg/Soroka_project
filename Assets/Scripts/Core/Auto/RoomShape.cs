using System.Collections.Generic;
using UnityEngine;

namespace Soroka.Core
{
    /// <summary>
    /// The scanned room seen from above, in metres relative to the room anchor.
    /// In every point, x is the room's x and y is the room's z.
    /// </summary>
    public sealed class RoomShape
    {
        private readonly List<Vector2[]> floors = new List<Vector2[]>();
        private readonly List<Vector2[]> furniture = new List<Vector2[]>();
        private Vector2[] safeArea;

        /// <summary>The lowest and highest x and z of the floor.</summary>
        public Vector2 Min { get; private set; } = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        public Vector2 Max { get; private set; } = new Vector2(float.NegativeInfinity, float.NegativeInfinity);

        public bool HasFloor => floors.Count > 0;

        /// <summary>The corners of each part, for drawing.</summary>
        public IReadOnlyList<Vector2[]> Floors => floors;
        public IReadOnlyList<Vector2[]> Furniture => furniture;

        /// <summary>False when the headset gave no safety boundary, so only the room scan limits the objects.</summary>
        public bool HasSafeArea => safeArea != null;

        /// <param name="corners">In order around the floor, in either direction.</param>
        public void AddFloor(IReadOnlyList<Vector2> corners)
        {
            if (corners.Count < 3) return;
            floors.Add(Copy(corners));
            foreach (Vector2 c in corners)
            {
                Min = new Vector2(Mathf.Min(Min.x, c.x), Mathf.Min(Min.y, c.y));
                Max = new Vector2(Mathf.Max(Max.x, c.x), Mathf.Max(Max.y, c.y));
            }
        }

        /// <param name="corners">In order around the furniture, in either direction.</param>
        public void AddFurniture(IReadOnlyList<Vector2> corners)
        {
            if (corners.Count >= 3) furniture.Add(Copy(corners));
        }

        /// <summary>The area inside the headset's safety boundary. Everything outside it counts as not free.</summary>
        /// <param name="corners">In order around the area, in either direction.</param>
        public void SetSafeArea(IReadOnlyList<Vector2> corners)
        {
            if (corners.Count >= 3) safeArea = Copy(corners);
        }

        /// <summary>True when a circle around this point is on the floor, inside the safety boundary, and touches no wall. Furniture does not matter.</summary>
        public bool IsOnFloor(Vector2 point, float radius)
        {
            if (safeArea != null && !Contains(safeArea, point, radius)) return false;

            foreach (Vector2[] floor in floors)
            {
                if (Contains(floor, point, radius)) return true;
            }
            return false;
        }

        /// <summary>As IsOnFloor, and the circle also touches no furniture.</summary>
        public bool IsFree(Vector2 point, float radius)
        {
            if (!IsOnFloor(point, radius)) return false;
            foreach (Vector2[] item in furniture)
            {
                if (IsInside(item, point) || DistanceToEdge(item, point) < radius) return false;
            }
            return true;
        }

        private static bool Contains(Vector2[] corners, Vector2 point, float radius)
            => IsInside(corners, point) && DistanceToEdge(corners, point) >= radius;

        private static Vector2[] Copy(IReadOnlyList<Vector2> corners)
        {
            var copy = new Vector2[corners.Count];
            for (int i = 0; i < copy.Length; i++) copy[i] = corners[i];
            return copy;
        }

        // Counts how many edges a line from the point to the right crosses: an odd number means inside.
        private static bool IsInside(Vector2[] corners, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = corners.Length - 1; i < corners.Length; j = i++)
            {
                Vector2 a = corners[i], b = corners[j];
                if (a.y > p.y != b.y > p.y && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside;
        }

        private static float DistanceToEdge(Vector2[] corners, Vector2 p)
        {
            float nearest = float.PositiveInfinity;
            for (int i = 0, j = corners.Length - 1; i < corners.Length; j = i++)
            {
                Vector2 edge = corners[j] - corners[i];
                float length = edge.sqrMagnitude;
                float along = length > 0f ? Mathf.Clamp01(Vector2.Dot(p - corners[i], edge) / length) : 0f;
                nearest = Mathf.Min(nearest, (corners[i] + edge * along - p).magnitude);
            }
            return nearest;
        }
    }
}
