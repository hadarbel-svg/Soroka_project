using System;
using UnityEngine;

namespace Soroka.Core
{
    /// <summary>
    /// Decides when an Auto round may begin: the patient wears the headset, had the hands down, raised a bare hand,
    /// and stood still until the countdown was over. No Unity scene objects in here, so it is easy to test.
    /// </summary>
    public sealed class ReadyCheck
    {
        private double readyAt = double.PositiveInfinity;
        private double handsDownSince = double.PositiveInfinity;
        private bool handsWereDown;
        private Vector3 headAtStart;

        public bool IsCountingDown => !double.IsPositiveInfinity(readyAt);

        /// <summary>True when a hand is up, but does not count because it was not down first.</summary>
        public bool MustLowerHands { get; private set; }

        /// <summary>Forgets the raised hand, for example when the headset is taken off.</summary>
        public void Restart()
        {
            readyAt = double.PositiveInfinity;
            handsDownSince = double.PositiveInfinity;
            handsWereDown = false;
            MustLowerHands = false;
        }

        /// <summary>Call once per frame. Returns true when the round may begin.</summary>
        /// <param name="now">Seconds, from any clock that only goes forward.</param>
        public bool Update(bool headsetWorn, bool handRaised, Vector3 head, double now)
        {
            // The headset does not always report that it was taken off, so a large move counts as well.
            if (!headsetWorn || IsCountingDown && (head - headAtStart).magnitude > AutoRules.CountdownHeadMove)
            {
                Restart();
                return false;
            }
            if (IsCountingDown) return now >= readyAt;

            if (!handRaised)
            {
                if (double.IsPositiveInfinity(handsDownSince)) handsDownSince = now;
                if (now - handsDownSince >= AutoRules.HandsDownSeconds) handsWereDown = true;
            }
            else if (handsWereDown)
            {
                readyAt = now + AutoRules.CountdownSeconds;
                headAtStart = head;
            }
            else
            {
                handsDownSince = double.PositiveInfinity;
            }
            MustLowerHands = handRaised && !handsWereDown;
            return false;
        }

        /// <summary>The number to show: 5, 4, 3, 2, 1. 0 when there is no countdown.</summary>
        public int SecondsLeft(double now) => IsCountingDown ? Math.Max(0, (int)Math.Ceiling(readyAt - now)) : 0;
    }
}
