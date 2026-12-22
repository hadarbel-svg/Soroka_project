namespace Soroka.Core
{
    /// <summary>
    /// Decides when a touch on one object counts. No Unity objects in here, so it is easy to test.
    /// A new hit needs both: the patient moved away, and the pause is over.
    /// </summary>
    public sealed class TouchTracker
    {
        private bool started;
        private bool mustLeaveFirst;
        private double pausedUntil = double.NegativeInfinity;

        /// <summary>Call once per frame. Returns true when this touch is a new one.</summary>
        /// <param name="touching">The hand or body reaches the object.</param>
        /// <param name="near">Still too close to count as moved away. Always true while touching.</param>
        /// <param name="now">Seconds, from a clock that stops while the app is paused.</param>
        public bool IsNewTouch(bool touching, bool near, double now)
        {
            if (!started)
            {
                started = true;
                mustLeaveFirst = touching; // The object appeared on the patient, or the position jumped.
            }

            if (!touching && !near) mustLeaveFirst = false;
            if (!touching || mustLeaveFirst) return false;

            if (now < pausedUntil)
            {
                mustLeaveFirst = true; // Back during the pause: still the same hit.
                return false;
            }
            return true;
        }

        /// <summary>
        /// Call when the headset corrected the patient's position.
        /// What touches at that moment does not count until the patient moves away.
        /// </summary>
        public void Restart() => started = false;

        /// <summary>Call when the touch was counted.</summary>
        public void StartPause(double now)
        {
            pausedUntil = now + TouchRules.RepeatPause;
            mustLeaveFirst = true;
        }
    }
}
