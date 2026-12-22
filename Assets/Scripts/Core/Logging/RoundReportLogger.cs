using System;
using System.Globalization;

namespace Soroka.Core
{
    /// <summary>summary.csv: one row per finished round.</summary>
    public sealed class RoundReportLogger : IDisposable
    {
        private readonly CsvFile file;

        public RoundReportLogger(string path)
        {
            file = new CsvFile(path,
                "session_id", "participant_id", "round_id", "start_time", "mode", "side", "difficulty",
                "final_score", "coins_collected", "total_coins", "viruses_hit", "chair_collisions", "obstacles_hit",
                "wrong_order", "duration_s", "end_reason");
        }

        public void Write(RoundSummary r)
        {
            // Side and difficulty exist only in Auto mode. "NaN" elsewhere, like the old report.
            bool auto = r.Config.mode == SessionMode.Auto;

            file.WriteRow(
                r.Session.SessionId,
                r.Session.ParticipantId,
                CsvFile.Number(r.RoundId),
                r.LocalStart.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                r.Config.mode.ToString(),
                auto ? r.Config.side.ToString() : "NaN",
                auto ? r.Config.difficulty.ToString() : "NaN",
                CsvFile.Number(r.Score),
                CsvFile.Number(r.CoinsCollected),
                CsvFile.Number(r.TotalCoins),
                CsvFile.Number(r.VirusesHit),
                CsvFile.Number(r.ChairCollisions),
                CsvFile.Number(r.ObstaclesHit),
                CsvFile.Number(r.WrongOrderTouches),
                CsvFile.Number(r.DurationSeconds, 1),
                LogNames.Of(r.EndReason));
        }

        public void Flush() => file.Flush();
        public void Dispose() => file.Dispose();
    }
}
