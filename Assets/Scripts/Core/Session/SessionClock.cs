using System;
using System.Diagnostics;

namespace Soroka.Core
{
    /// <summary>
    /// The one clock behind all three log files.
    /// It counts with a stopwatch, so a change of the headset's clock cannot make time jump backwards.
    /// </summary>
    public sealed class SessionClock
    {
        private readonly Func<double> stopwatchSeconds;
        private readonly Func<DateTime> utcNow;

        private double anchorSeconds;
        private long anchorUnixMs;

        private double roundSecondsBefore;
        private double roundResumedAt;
        private bool paused;

        public SessionClock() : this(() => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency, () => DateTime.UtcNow) { }

        internal SessionClock(Func<double> stopwatchSeconds, Func<DateTime> utcNow)
        {
            this.stopwatchSeconds = stopwatchSeconds;
            this.utcNow = utcNow;
            anchorSeconds = stopwatchSeconds();
            anchorUnixMs = ReadUnixMs();
        }

        /// <summary>Real time, in milliseconds since 1 January 1970 UTC.</summary>
        public long UnixMs => anchorUnixMs + (long)Math.Round((stopwatchSeconds() - anchorSeconds) * 1000.0);

        /// <summary>The same moment as UnixMs, in the local time of the device.</summary>
        public DateTime LocalNow => DateTimeOffset.FromUnixTimeMilliseconds(UnixMs).LocalDateTime;

        /// <summary>Seconds since the round started, without the time the app was paused.</summary>
        public double RoundSeconds => paused ? roundSecondsBefore : roundSecondsBefore + (stopwatchSeconds() - roundResumedAt);

        public void StartRound()
        {
            roundSecondsBefore = 0;
            roundResumedAt = stopwatchSeconds();
        }

        public void Pause()
        {
            if (paused) return;
            roundSecondsBefore = RoundSeconds;
            paused = true;
        }

        public void Resume()
        {
            if (!paused) return;
            paused = false;
            roundResumedAt = stopwatchSeconds();

            // The stopwatch may stand still while the headset sleeps, so real time is read again, but never backwards.
            long unixMs = Math.Max(UnixMs, ReadUnixMs());
            anchorSeconds = roundResumedAt;
            anchorUnixMs = unixMs;
        }

        private long ReadUnixMs() => new DateTimeOffset(utcNow()).ToUnixTimeMilliseconds();
    }
}
