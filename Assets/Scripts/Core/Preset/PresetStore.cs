using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Soroka.Core
{
    /// <summary>
    /// Saves, lists, renames, replaces and deletes layouts, one JSON file each. It keeps nothing in memory.
    /// A disk problem never stops the game: the methods return false, and the Console says why.
    /// </summary>
    public sealed class PresetStore
    {
        private const string Extension = ".json";

        private readonly string folder;
        private readonly Func<DateTime> localNow;

        /// <param name="localNow">Only for tests. Null: the device's clock.</param>
        public PresetStore(string folder, Func<DateTime> localNow = null)
        {
            this.folder = folder;
            this.localNow = localNow ?? (() => DateTime.Now);
        }

        /// <summary>The "Presets" folder next to the logs.</summary>
        public static string DefaultFolder() => Path.Combine(Path.GetDirectoryName(LogPaths.DefaultRoot()), "Presets");

        /// <summary>Every layout that can be read, in no fixed order.</summary>
        /// <param name="unreadable">How many files were skipped because they are damaged.</param>
        public List<SavedLayout> LoadAll(out int unreadable)
        {
            unreadable = 0;
            var layouts = new List<SavedLayout>();
            string[] files;
            try
            {
                if (!Directory.Exists(folder)) return layouts;
                files = Directory.GetFiles(folder, "*" + Extension);
            }
            catch (Exception e)
            {
                Report("Cannot open the folder " + folder, e);
                return layouts;
            }

            foreach (string file in files)
            {
                if (TryLoad(file, out SavedLayout layout)) layouts.Add(layout);
                else unreadable++;
            }
            return layouts;
        }

        /// <summary>The name that the next new layout gets when nobody types one.</summary>
        public string NextAutomaticName() => SavedLayout.AutomaticName(NextNumber());

        /// <summary>Saves a new layout with the next free number.</summary>
        /// <param name="name">Empty: the automatic name.</param>
        public bool TrySaveNew(EnvironmentData environment, CoinOrder order, out SavedLayout saved, string name = "")
            => TryWrite(NextNumber(), name, localNow(), environment, order, out saved);

        private int NextNumber()
        {
            int highest = 0;
            foreach (SavedLayout layout in LoadAll(out _)) highest = Math.Max(highest, layout.number);
            return highest + 1;
        }

        /// <summary>Saves other objects under the same number and name.</summary>
        public bool TryReplace(SavedLayout earlier, EnvironmentData environment, CoinOrder order, out SavedLayout saved)
            => TrySwap(earlier, earlier.customName, localNow(), environment, order, out saved);

        /// <summary>Changes only the name. The date stays.</summary>
        public bool TryRename(SavedLayout earlier, string name, out SavedLayout saved)
            => TrySwap(earlier, name, earlier.SavedAt, earlier.environment, earlier.Order, out saved);

        /// <summary>Removes the earlier file only after the new one is complete.</summary>
        private bool TrySwap(SavedLayout earlier, string name, DateTime savedAt, EnvironmentData environment, CoinOrder order, out SavedLayout saved)
        {
            if (!TryWrite(earlier.number, name, savedAt, environment, order, out saved)) return false;
            if (TryDelete(earlier)) return true;

            // Never two layouts with the same number: take the new one back.
            TryDelete(saved);
            saved = null;
            return false;
        }

        public bool TryDelete(SavedLayout layout)
        {
            try
            {
                File.Delete(layout.file);
                return true;
            }
            catch (Exception e)
            {
                Report("Cannot delete " + layout.file, e);
                return false;
            }
        }

        private bool TryWrite(int number, string name, DateTime savedAt, EnvironmentData environment, CoinOrder order, out SavedLayout saved)
        {
            // Its own copy, so building further never changes what was saved.
            var copy = JsonUtility.FromJson<EnvironmentData>(environment.ToJson());
            saved = new SavedLayout(number, name, savedAt, order, copy);

            List<string> problems = saved.Validate();
            if (problems.Count > 0)
            {
                Debug.LogError("[PresetStore] The layout cannot be saved. " + string.Join(" ", problems));
                saved = null;
                return false;
            }

            string file = FreePath(saved);
            string unfinished = file + ".tmp";
            try
            {
                Directory.CreateDirectory(folder);
                // Renamed only when it is complete, so a crash never leaves half a layout in the list.
                File.WriteAllText(unfinished, JsonUtility.ToJson(saved, true));
                File.Move(unfinished, file);
            }
            catch (Exception e)
            {
                Report("Cannot save " + file, e);
                saved = null;
                return false;
            }
            saved.file = file;
            return true;
        }

        private string FreePath(SavedLayout layout)
        {
            // For example Layout_3_Left_side_2026-12-23_14-40-05. Only for people: the game reads the name inside the file.
            string name = string.IsNullOrEmpty(layout.customName) ? "" : LogPaths.SafeName(layout.customName) + "_";
            string first = Path.Combine(folder,
                string.Format(CultureInfo.InvariantCulture, "Layout_{0}_{1}{2:yyyy-MM-dd_HH-mm-ss}", layout.number, name, layout.SavedAt));
            string path = first + Extension;
            for (int n = 2; File.Exists(path); n++) path = first + "_" + n + Extension;
            return path;
        }

        private static bool TryLoad(string file, out SavedLayout layout)
        {
            layout = null;
            try
            {
                SavedLayout loaded = JsonUtility.FromJson<SavedLayout>(File.ReadAllText(file));
                List<string> problems = loaded == null ? new List<string> { "The file is empty." } : loaded.Validate();
                if (problems.Count == 0)
                {
                    loaded.file = file;
                    layout = loaded;
                    return true;
                }
                Debug.LogWarning($"[PresetStore] {file} is skipped. {string.Join(" ", problems)}");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[PresetStore] {file} is skipped. {e.Message}");
            }
            return false;
        }

        private static void Report(string what, Exception e) => Debug.LogError($"[PresetStore] {what}. {e.Message}");
    }
}
