namespace Soroka.Core
{
    /// <summary>
    /// The numbers behind the Auto mode layout that are the same for every difficulty (Hadar, 2026-12-22).
    /// What differs per difficulty is in DifficultyRules.
    /// </summary>
    public static class AutoRules
    {
        /// <summary>Lowest and highest middle point of a coin or virus above the floor, in metres.</summary>
        public const float LowestHeight = 0.90f;
        public const float HighestHeight = 1.30f;

        /// <summary>Smallest free space between the edges of two objects, seen from above, in metres.</summary>
        public const float ObjectGap = 0.20f;

        /// <summary>Smallest free space between an object and a wall or real furniture, in metres.</summary>
        public const float WallGap = 0.05f;

        /// <summary>Free space a patient needs to walk, measured from the middle of the body, in metres.</summary>
        public const float WalkingRadius = TouchRules.BodyRadius + 0.05f;

        /// <summary>How far in front of the body a patient can reach, in metres.</summary>
        public const float ArmReach = 0.50f;

        /// <summary>
        /// No bare hand may be raised for this long before a raised hand counts, in seconds.
        /// Otherwise the hands that put the headset on would start the countdown.
        /// </summary>
        public const double HandsDownSeconds = 1.0;

        /// <summary>A head that moves this far during the countdown starts it over, in metres. Taking the headset off does this too.</summary>
        public const float CountdownHeadMove = 0.40f;

        /// <summary>Countdown after the patient raised a bare hand, in seconds.</summary>
        public const double CountdownSeconds = 5.0;

        /// <summary>
        /// A hand counts as raised when it is at most this far below the eyes, in metres.
        /// Hands that are only putting the controllers down are lower, so they do not start the countdown.
        /// </summary>
        public const float RaisedHandBelowEyes = 0.50f;
    }
}
