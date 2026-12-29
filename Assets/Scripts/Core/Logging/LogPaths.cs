using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Soroka.Core
{
    /// <summary>
    /// Where the log files go:
    /// Logs/P014/2026-12-22_15-18-33/P014_motion.csv, or without a patient code
    /// Logs/no-code/2026-12-22_15-18-33/2026-12-22_15-18-33_motion.csv.
    /// </summary>
    public static class LogPaths
    {
        public const string NoCodeFolder = "no-code";
        private const int MaxNameLength = 40;

        /// <summary>Quest: the app's files folder. Editor: Downloads, like the old loggers.</summary>
        public static string DefaultRoot()
        {
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return Path.Combine(profile, "Downloads", "Logs");
#else
            return Path.Combine(Application.persistentDataPath, "Logs");
#endif
        }

        /// <summary>True when this patient code already has a session folder. False without a code, or when the disk cannot be read.</summary>
        public static bool HasLogs(string root, string participantId)
        {
            string id = SessionInfo.NormalizeId(participantId);
            if (id.Length == 0) return false;
            try
            {
                string folder = Path.Combine(root, SafeName(id));
                return Directory.Exists(folder) && Directory.GetDirectories(folder).Length > 0;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[LogPaths] Cannot look for earlier logs. {e.Message}");
                return false;
            }
        }

        /// <summary>A folder path that does not exist yet, so an earlier session is never overwritten.</summary>
        public static string NewSessionFolder(string root, SessionInfo session)
        {
            string participantFolder = session.ParticipantId.Length == 0 ? NoCodeFolder : SafeName(session.ParticipantId);
            string first = Path.Combine(root, participantFolder, session.StartStamp);

            string folder = first;
            for (int n = 2; Directory.Exists(folder); n++) folder = first + "_" + n;
            return folder;
        }

        /// <param name="kind">motion, events, summary or objects.</param>
        public static string FileName(SessionInfo session, string kind)
        {
            string prefix = session.ParticipantId.Length == 0 ? session.StartStamp : SafeName(session.ParticipantId);
            return prefix + "_" + kind + ".csv";
        }

        /// <summary>Keeps letters (any language), digits, '-' and '_'. Everything else becomes '_'.</summary>
        public static string SafeName(string text)
        {
            var name = new StringBuilder();
            foreach (char c in text)
            {
                if (name.Length == MaxNameLength) break;
                name.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_');
            }
            return name.ToString();
        }
    }
}
