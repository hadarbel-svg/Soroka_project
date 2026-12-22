using System;
using UnityEngine;

namespace Soroka.Core
{
    /// <summary>motion.csv: head and hands, 50 times per second while a round runs.</summary>
    public sealed class MotionLogger : IDisposable
    {
        public const double SampleInterval = 0.02;

        private readonly CsvFile file;
        private double nextSampleAt;

        public MotionLogger(string path)
        {
            file = new CsvFile(path,
                "session_id", "participant_id", "round_id", "t_unix_ms", "t_round_s",
                "head_px", "head_py", "head_pz", "head_qx", "head_qy", "head_qz", "head_qw",
                "left_px", "left_py", "left_pz", "left_qx", "left_qy", "left_qz", "left_qw", "left_tracked",
                "right_px", "right_py", "right_pz", "right_qx", "right_qy", "right_qz", "right_qw", "right_tracked");
        }

        public void StartRound() => nextSampleAt = 0;

        /// <summary>
        /// Call once per drawn frame. True when a sample is due. Averages 50 per second when the app draws faster than that.
        /// After a slow frame the missed samples are skipped, not filled with copies.
        /// </summary>
        public bool IsSampleDue(double roundSeconds)
        {
            if (roundSeconds < nextSampleAt) return false;

            bool behind = roundSeconds - nextSampleAt >= SampleInterval;
            nextSampleAt = (behind ? roundSeconds : nextSampleAt) + SampleInterval;
            return true;
        }

        public void Write(SessionInfo session, int roundId, long unixMs, double roundSeconds, in PoseSample s)
        {
            var row = new string[28];
            row[0] = session.SessionId;
            row[1] = session.ParticipantId;
            row[2] = CsvFile.Number(roundId);
            row[3] = CsvFile.Number(unixMs);
            row[4] = CsvFile.Number(roundSeconds, 3);
            PutPose(row, 5, s.head, true);
            PutPose(row, 12, s.leftHand, s.leftTracked);
            row[19] = s.leftTracked ? "1" : "0";
            PutPose(row, 20, s.rightHand, s.rightTracked);
            row[27] = s.rightTracked ? "1" : "0";
            file.WriteRow(row);
        }

        // An untracked hand gets empty cells, so an old position can never look like real data.
        private static void PutPose(string[] row, int at, Pose pose, bool tracked)
        {
            if (!tracked) return;
            row[at] = CsvFile.Number(pose.position.x, 4);
            row[at + 1] = CsvFile.Number(pose.position.y, 4);
            row[at + 2] = CsvFile.Number(pose.position.z, 4);
            row[at + 3] = CsvFile.Number(pose.rotation.x, 5);
            row[at + 4] = CsvFile.Number(pose.rotation.y, 5);
            row[at + 5] = CsvFile.Number(pose.rotation.z, 5);
            row[at + 6] = CsvFile.Number(pose.rotation.w, 5);
        }

        public void Flush() => file.Flush();
        public void Dispose() => file.Dispose();
    }
}
