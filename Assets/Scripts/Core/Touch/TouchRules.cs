namespace Soroka.Core
{
    /// <summary>The numbers behind every touch (Hadar, 2026-12-22). Tune them here only.</summary>
    public static class TouchRules
    {
        /// <summary>How close the palm, a fingertip or a controller must be, in metres.</summary>
        public const float HandTolerance = 0.03f;

        /// <summary>Half the width of the body: 40 cm wide.</summary>
        public const float BodyRadius = 0.20f;

        /// <summary>From the eyes to the top of the head.</summary>
        public const float HeadTopAboveEyes = 0.10f;

        /// <summary>
        /// How much further than a touch counts as "moved away".
        /// Without it, a patient swaying against a chair would leave and touch it again and again.
        /// </summary>
        public const float LeaveGap = 0.05f;

        /// <summary>Pause after a hit, in seconds.</summary>
        public const double RepeatPause = 2.0;

        /// <summary>A hand that the headset loses is not seen as moved away for this long, in seconds.</summary>
        public const double LostHandMemory = 2.0;

        /// <summary>
        /// A head that moves this far and this fast did not walk: the headset corrected its position,
        /// for example after it was taken off and put on again. In metres and metres per second.
        /// </summary>
        public const float JumpDistance = 0.30f;
        public const float JumpSpeed = 5f;

        /// <summary>Smallest free gap between the body and an object when a round starts, in metres.</summary>
        public const float StartGap = 0.40f;

        public static bool IsJump(float distance, double seconds)
            => distance > JumpDistance && distance > JumpSpeed * seconds;
    }
}
