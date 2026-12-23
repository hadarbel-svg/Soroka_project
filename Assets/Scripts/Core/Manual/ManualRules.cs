using System.Collections.Generic;

namespace Soroka.Core
{
    /// <summary>One kind of object the clinician can place.</summary>
    public readonly struct PlaceableKind
    {
        public readonly RehabObjectType Type;
        public readonly ObjectSize Size;
        public readonly string Name;

        public PlaceableKind(RehabObjectType type, ObjectSize size, string name)
        {
            Type = type;
            Size = size;
            Name = name;
        }
    }

    /// <summary>The numbers and choices behind building in Manual mode (Hadar, 2026-12-23).</summary>
    public static class ManualRules
    {
        /// <summary>In the order of the right thumbstick.</summary>
        public static readonly IReadOnlyList<PlaceableKind> Kinds = new[]
        {
            new PlaceableKind(RehabObjectType.Coin, ObjectSize.Medium, "Regular coin"),
            new PlaceableKind(RehabObjectType.Coin, ObjectSize.Big, "Big coin"),
            new PlaceableKind(RehabObjectType.Coin, ObjectSize.Small, "Small coin"),
            new PlaceableKind(RehabObjectType.Virus, ObjectSize.None, "Virus"),
            new PlaceableKind(RehabObjectType.Chair, ObjectSize.None, "Chair"),
            new PlaceableKind(RehabObjectType.MovingObstacle, ObjectSize.None, "Moving obstacle")
        };

        /// <summary>Free space between the controller and the nearest part of the preview, in metres.</summary>
        public const float PreviewGap = 0.10f;

        /// <summary>
        /// How close a controller must be to an object to move or delete it, in metres.
        /// Smaller than PreviewGap, so an object that was just placed does not count as touched.
        /// </summary>
        public const float ControllerReach = 0.07f;

        /// <summary>
        /// Once a patient was too close to an object, they must be this much further than the 40 cm, in metres.
        /// Without it, the message would flicker while the patient sways on the limit.
        /// </summary>
        public const float StepAwayExtra = 0.05f;

        /// <summary>A moving obstacle's line is checked at places this far apart, in metres.</summary>
        public const float LineStep = 0.10f;
    }
}
