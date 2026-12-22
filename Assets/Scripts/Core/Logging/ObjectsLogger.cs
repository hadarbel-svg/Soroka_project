using System;
using UnityEngine;

namespace Soroka.Core
{
    /// <summary>objects.csv: one row for every object of every round, with its place at the start of the round.</summary>
    public sealed class ObjectsLogger : IDisposable
    {
        private readonly CsvFile file;

        public ObjectsLogger(string path)
        {
            file = new CsvFile(path,
                "session_id", "participant_id", "round_id",
                "object_id", "object_type", "object_size", "collection_order",
                "px", "py", "pz", "turn_deg");
        }

        public void Write(SessionInfo session, int roundId, EnvironmentData environment)
        {
            foreach (EnvironmentObject o in environment.objects)
            {
                file.WriteRow(
                    session.SessionId,
                    session.ParticipantId,
                    CsvFile.Number(roundId),
                    o.id,
                    LogNames.Of(o.type),
                    LogNames.Of(o.size),
                    CsvFile.Number(o.collectionOrder),
                    CsvFile.Number(o.position.x, 4),
                    CsvFile.Number(o.position.y, 4),
                    CsvFile.Number(o.position.z, 4),
                    CsvFile.Number(TurnDegrees(o.rotation), 1));
            }
        }

        /// <summary>The turn around the vertical axis, from 0 to 360. Objects are never tilted.</summary>
        private static float TurnDegrees(Quaternion q)
        {
            float degrees = 2f * Mathf.Atan2(q.y, q.w) * Mathf.Rad2Deg;
            return degrees < 0f ? degrees + 360f : degrees;
        }

        public void Flush() => file.Flush();
        public void Dispose() => file.Dispose();
    }
}
