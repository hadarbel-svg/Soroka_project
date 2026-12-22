using System.IO;
using UnityEngine;

namespace Soroka.Core
{
    /// <summary>
    /// Connects the four loggers to a SessionManager. Only listens: it never changes the game.
    /// </summary>
    public class SessionLogging : MonoBehaviour
    {
        private const double FlushInterval = 1.0;

        [SerializeField] private SessionManager sessionManager;

        private SessionManager connected;
        private EventLogger events;
        private MotionLogger motion;
        private RoundReportLogger summary;
        private ObjectsLogger objects;
        private double nextFlushAt;

        /// <summary>Without it the events and summary are still written, but the motion file stays empty.</summary>
        public IPoseSource PoseSource { get; set; }

        /// <summary>Leave null for the normal place (see LogPaths.DefaultRoot).</summary>
        public string RootFolder { get; set; }

        /// <summary>The folder of the open session, or of the last one.</summary>
        public string SessionFolder { get; private set; }

        private void OnEnable()
        {
            if (sessionManager != null) Connect(sessionManager);
        }

        private void OnDisable() => Disconnect();

        public void Connect(SessionManager manager)
        {
            Disconnect();
            connected = manager;
            connected.SessionStarted += OpenFiles;
            connected.EventRaised += OnEvent;
            connected.RoundEnded += OnRoundEnded;
            connected.SessionEnded += OnSessionEnded;
            if (connected.Session != null) OpenFiles(connected.Session);
        }

        public void Disconnect()
        {
            if (connected is null) return;
            connected.SessionStarted -= OpenFiles;
            connected.EventRaised -= OnEvent;
            connected.RoundEnded -= OnRoundEnded;
            connected.SessionEnded -= OnSessionEnded;
            connected = null;
            CloseFiles();
        }

        private void OpenFiles(SessionInfo session)
        {
            SessionFolder = LogPaths.NewSessionFolder(RootFolder ?? LogPaths.DefaultRoot(), session);
            events = new EventLogger(Path.Combine(SessionFolder, LogPaths.FileName(session, "events")));
            motion = new MotionLogger(Path.Combine(SessionFolder, LogPaths.FileName(session, "motion")));
            summary = new RoundReportLogger(Path.Combine(SessionFolder, LogPaths.FileName(session, "summary")));
            objects = new ObjectsLogger(Path.Combine(SessionFolder, LogPaths.FileName(session, "objects")));
        }

        private void OnEvent(SessionEvent e)
        {
            if (e.Type == SessionEventType.RoundStart)
            {
                motion?.StartRound();
                objects?.Write(e.Session, e.RoundId, connected.Environment);
                nextFlushAt = 0;
            }
            events?.Write(e);
        }

        private void OnRoundEnded(RoundSummary round)
        {
            summary?.Write(round);
            FlushFiles();
        }

        private void OnSessionEnded(SessionInfo session) => CloseFiles();

        // After Update, so the head and hands already have this frame's positions.
        private void LateUpdate() => RecordFrame();

        internal void RecordFrame()
        {
            if (connected == null || !connected.IsRoundRunning) return;

            double roundSeconds = connected.Clock.RoundSeconds;
            if (motion != null && PoseSource != null && motion.IsSampleDue(roundSeconds) && PoseSource.TryGetSample(out PoseSample sample))
            {
                motion.Write(connected.Session, connected.RoundId, connected.Clock.UnixMs, roundSeconds, sample);
            }

            if (roundSeconds >= nextFlushAt)
            {
                FlushFiles();
                nextFlushAt = roundSeconds + FlushInterval;
            }
        }

        private void OnApplicationPause(bool isPaused)
        {
            // The Quest can close a paused app without warning.
            if (isPaused) FlushFiles();
        }

        private void FlushFiles()
        {
            events?.Flush();
            motion?.Flush();
            summary?.Flush();
            objects?.Flush();
        }

        private void CloseFiles()
        {
            events?.Dispose();
            motion?.Dispose();
            summary?.Dispose();
            objects?.Dispose();
            events = null;
            motion = null;
            summary = null;
            objects = null;
        }
    }
}
