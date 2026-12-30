using System.Collections.Generic;
using UnityEngine;

namespace Soroka.Core
{
    /// <summary>
    /// Turns places in the room into places on a small map, seen from above. The long side of the room stands upright,
    /// and what is in front of the person is up as far as that allows.
    /// In every room point, x is the room's x and y is the room's z.
    /// </summary>
    public sealed class MapView
    {
        // Otherwise a layout with one coin would fill the whole map.
        private const float MostUnitsPerMetre = 150f;

        private readonly Vector2 area;
        private readonly Vector2 middle;
        private readonly Vector2 up;
        private readonly Vector2 right;

        public float UnitsPerMetre { get; }

        /// <param name="points">Everything that must be on the map. At least one.</param>
        /// <param name="facing">Where the person looks.</param>
        /// <param name="area">Width and height of the map, in the units of the menu.</param>
        public MapView(IEnumerable<Vector2> points, Vector2 facing, Vector2 area)
        {
            this.area = area;
            var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            foreach (Vector2 p in points)
            {
                min = new Vector2(Mathf.Min(min.x, p.x), Mathf.Min(min.y, p.y));
                max = new Vector2(Mathf.Max(max.x, p.x), Mathf.Max(max.y, p.y));
            }
            middle = (min + max) / 2f;

            Vector2 size = max - min;
            bool isLongInZ = size.y >= size.x;
            up = isLongInZ ? new Vector2(0f, 1f) : new Vector2(1f, 0f);
            if (Vector2.Dot(facing, up) < 0f) up = -up;
            right = new Vector2(up.y, -up.x);

            float width = isLongInZ ? size.x : size.y, length = isLongInZ ? size.y : size.x;
            UnitsPerMetre = Mathf.Min(MostUnitsPerMetre, Mathf.Min(area.x / Mathf.Max(width, 0.01f), area.y / Mathf.Max(length, 0.01f)));
        }

        /// <summary>Measured from the top left corner of the map, to the right and down.</summary>
        public Vector2 ToMap(Vector2 point)
        {
            Vector2 d = (point - middle) * UnitsPerMetre;
            return new Vector2(area.x / 2f + Vector2.Dot(d, right), area.y / 2f - Vector2.Dot(d, up));
        }

        /// <summary>How far to turn something that points up on the map, so that it points in this direction. In degrees, to the left.</summary>
        public float TurnOf(Vector2 direction)
            => Mathf.Atan2(-Vector2.Dot(direction, right), Vector2.Dot(direction, up)) * Mathf.Rad2Deg;
    }
}
