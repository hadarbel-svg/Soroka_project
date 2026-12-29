using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Soroka.Core
{
    /// <summary>A patient code that already has logs on this device.</summary>
    public sealed class EarlierPatient
    {
        public readonly string Code;
        public readonly int Sessions;
        public readonly DateTime LastSession;

        public EarlierPatient(string code, int sessions, DateTime lastSession)
        {
            Code = code;
            Sessions = sessions;
            LastSession = lastSession;
        }
    }

    /// <summary>Finds the earlier patients in the log folders, so there is no second list that could disagree with the logs.</summary>
    public static class EarlierPatients
    {
        private const string StampFormat = "yyyy-MM-dd_HH-mm-ss";

        /// <summary>The patient of the latest session first. Folders that cannot be read are skipped.</summary>
        public static List<EarlierPatient> Load(string root)
        {
            var patients = new List<EarlierPatient>();
            try
            {
                if (!Directory.Exists(root)) return patients;
                foreach (string folder in Directory.GetDirectories(root))
                {
                    if (Path.GetFileName(folder) != LogPaths.NoCodeFolder && TryRead(folder, out EarlierPatient patient)) patients.Add(patient);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[EarlierPatients] Cannot read {root}. {e.Message}");
            }
            patients.Sort((a, b) => b.LastSession.CompareTo(a.LastSession));
            return patients;
        }

        private static bool TryRead(string folder, out EarlierPatient patient)
        {
            patient = null;
            int sessions = 0;
            string lastFolder = null;
            DateTime last = DateTime.MinValue;
            foreach (string session in Directory.GetDirectories(folder))
            {
                if (!TryReadStamp(Path.GetFileName(session), out DateTime start)) continue;
                sessions++;
                if (lastFolder != null && start <= last) continue;
                last = start;
                lastFolder = session;
            }
            if (sessions == 0) return false;
            patient = new EarlierPatient(CodeIn(lastFolder) ?? Path.GetFileName(folder), sessions, last);
            return true;
        }

        // A second session in the same second has "_2" after the time.
        private static bool TryReadStamp(string name, out DateTime start)
        {
            start = default;
            return name.Length >= StampFormat.Length &&
                   DateTime.TryParseExact(name.Substring(0, StampFormat.Length), StampFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out start);
        }

        /// <summary>The code as it was typed. The folder name can differ, because a space in it became '_'. Null when it cannot be read.</summary>
        private static string CodeIn(string session)
        {
            try
            {
                string events = Directory.GetFiles(session, "*_events.csv").FirstOrDefault();
                string row = events == null ? null : File.ReadLines(events).Skip(1).FirstOrDefault();
                string code = row?.Split(',')[0].Trim('"');
                return string.IsNullOrEmpty(code) ? null : code;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[EarlierPatients] Cannot read the code in {session}. {e.Message}");
                return null;
            }
        }
    }
}
