using UnityEngine;

namespace Soroka.Core
{
    /// <summary>Objects must never start on the player. Used by the test scene now and by every mode later.</summary>
    public static class PlacementCheck
    {
        /// <summary>Free floor distance between the body and the nearest part of an object, in metres. Negative: they overlap.</summary>
        /// <param name="objectRadius">Distance from the object's pivot to its furthest part, seen from above.</param>
        public static float GapToBody(Vector3 head, Vector3 objectPosition, float objectRadius)
        {
            float x = objectPosition.x - head.x;
            float z = objectPosition.z - head.z;
            return Mathf.Sqrt(x * x + z * z) - objectRadius - TouchRules.BodyRadius;
        }

        public static bool IsClear(Vector3 head, Vector3 objectPosition, float objectRadius)
            => GapToBody(head, objectPosition, objectRadius) >= TouchRules.StartGap;
    }
}
