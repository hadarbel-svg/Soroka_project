using System;
using System.Globalization;

namespace Soroka.Core
{
    /// <summary>events.csv: one row per event.</summary>
    public sealed class EventLogger : IDisposable
    {
        private readonly CsvFile file;

        public EventLogger(string path)
        {
            // The columns people read come first. The two for joining files come last.
            file = new CsvFile(path,
                "participant_id", "round_id", "clock_time", "t_round_s", "event", "description",
                "points", "score", "coins_left",
                "object_id", "object_type", "object_size", "body_part", "details",
                "session_id", "t_unix_ms");
        }

        public void Write(SessionEvent e)
        {
            file.WriteRow(
                e.Session.ParticipantId,
                CsvFile.Number(e.RoundId),
                e.LocalTime.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
                CsvFile.Number(e.RoundSeconds, 3),
                LogNames.Of(e.Type),
                e.Description,
                CsvFile.Number(e.Points),
                CsvFile.Number(e.Score),
                CsvFile.Number(e.CoinsLeft),
                e.Object != null ? e.Object.id : "",
                e.Object != null ? LogNames.Of(e.Object.type) : "",
                e.Object != null ? LogNames.Of(e.Object.size) : "",
                e.BodyPart.HasValue ? LogNames.Of(e.BodyPart.Value) : "",
                e.Details,
                e.Session.SessionId,
                CsvFile.Number(e.UnixMs));
        }

        public void Flush() => file.Flush();
        public void Dispose() => file.Dispose();
    }
}
