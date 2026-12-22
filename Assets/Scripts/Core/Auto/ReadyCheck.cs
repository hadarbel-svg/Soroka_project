using System;

namespace Soroka.Core
{
    /// <summary>
    /// Decides when an Auto round may begin: the patient wears the headset, raised a bare hand,
    /// and the countdown is over. No Unity objects in here, so it is easy to test.
    /// </summary>
    public sealed class ReadyCheck
    {
        private double readyAt = double.PositiveInfinity;

        public bool IsCountingDown => !double.IsPositiveInfinity(readyAt);

        /// <summary>Forgets the raised hand, for example when the headset is taken off.</summary>
        public void Restart() => readyAt = double.PositiveInfinity;

        /// <summary>Call once per frame. Returns true when the round may begin.</summary>
        /// <param name="now">Seconds, from any clock that only goes forward.</param>
        public bool Update(bool headsetWorn, bool handRaised, double now)
        {
            if (!headsetWorn)
            {
                Restart();
                return false;
            }
            if (!IsCountingDown && handRaised) readyAt = now + AutoRules.CountdownSeconds;
            return now >= readyAt;
        }

        /// <summary>The number to show: 5, 4, 3, 2, 1. 0 when there is no countdown.</summary>
        public int SecondsLeft(double now) => IsCountingDown ? Math.Max(0, (int)Math.Ceiling(readyAt - now)) : 0;
    }
}
