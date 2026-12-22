using System;

namespace Soroka.Core
{
    public enum SessionEventType
    {
        RoundStart,
        CoinCollected,
        WrongOrder,
        VirusHit,
        ChairCollision,
        ObstacleHit,
        RoundEnd
    }

    /// <summary>One patient sitting: from the first round until EndSession or a new patient code.</summary>
    public sealed class SessionInfo
    {
        /// <summary>The patient code as typed, without spaces around it. Empty when none was typed.</summary>
        public string ParticipantId { get; }

        /// <summary>Local start time, for example 2026-12-22_15-18-33.</summary>
        public string StartStamp { get; }

        public string SessionId { get; }

        public SessionInfo(string participantId, DateTime localStart)
        {
            ParticipantId = NormalizeId(participantId);
            StartStamp = localStart.ToString("yyyy-MM-dd_HH-mm-ss", System.Globalization.CultureInfo.InvariantCulture);
            SessionId = ParticipantId.Length == 0
                ? StartStamp
                : LogPaths.SafeName(ParticipantId) + "_" + StartStamp;
        }

        public static string NormalizeId(string participantId) => (participantId ?? "").Trim();
    }

    /// <summary>One row of the events file.</summary>
    public sealed class SessionEvent
    {
        public SessionEventType Type { get; internal set; }
        public SessionInfo Session { get; internal set; }
        public int RoundId { get; internal set; }
        public long UnixMs { get; internal set; }
        public double RoundSeconds { get; internal set; }

        /// <summary>The same moment as UnixMs, in the local time of the device.</summary>
        public DateTime LocalTime { get; internal set; }

        /// <summary>The touched object. Null for RoundStart and RoundEnd.</summary>
        public EnvironmentObject Object { get; internal set; }

        /// <summary>Null for RoundStart and RoundEnd.</summary>
        public BodyPart? BodyPart { get; internal set; }

        /// <summary>Points won or lost by this event. 0 for RoundStart and RoundEnd.</summary>
        public int Points { get; internal set; }

        /// <summary>The score right after this event.</summary>
        public int Score { get; internal set; }

        /// <summary>Coins still in the room right after this event.</summary>
        public int CoinsLeft { get; internal set; }

        /// <summary>One plain sentence for people who read the file.</summary>
        public string Description { get; internal set; } = "";

        /// <summary>Extra facts as key=value pairs separated by semicolons.</summary>
        public string Details { get; internal set; } = "";
    }

    /// <summary>The totals of a finished round: one row of the summary file.</summary>
    public sealed class RoundSummary
    {
        public SessionInfo Session { get; internal set; }
        public int RoundId { get; internal set; }
        public DateTime LocalStart { get; internal set; }
        public SessionConfig Config { get; internal set; }
        public int Score { get; internal set; }
        public int CoinsCollected { get; internal set; }
        public int TotalCoins { get; internal set; }
        public int VirusesHit { get; internal set; }
        public int ChairCollisions { get; internal set; }
        public int ObstaclesHit { get; internal set; }
        public int WrongOrderTouches { get; internal set; }
        public double DurationSeconds { get; internal set; }
        public RoundEndReason EndReason { get; internal set; }
    }
}
