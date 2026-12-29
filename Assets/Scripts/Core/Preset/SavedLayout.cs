using System;
using System.Collections.Generic;
using System.Globalization;

namespace Soroka.Core
{
    /// <summary>One saved layout: the objects, the coin order, its number and when it was saved. PresetStore writes it as JSON.</summary>
    [Serializable]
    public class SavedLayout
    {
        public const int CurrentFormatVersion = 1;
        public const int MaxNameLength = 24;
        private const string SavedAtFormat = "yyyy-MM-dd'T'HH:mm:ss";

        public int formatVersion = CurrentFormatVersion;
        public int number;

        /// <summary>The typed name. Empty for the automatic one, also in files from before names could be typed.</summary>
        public string customName = "";

        /// <summary>Local time, for example "2026-12-23T14:40:05".</summary>
        public string savedAt = "";

        /// <summary>First to last. Empty: any order.</summary>
        public List<ObjectSize> coinOrder = new List<ObjectSize>();

        public EnvironmentData environment = new EnvironmentData();

        /// <summary>The full path of its file. Set by PresetStore, not written into the file.</summary>
        [NonSerialized] public string file;

        public SavedLayout() { }

        public SavedLayout(int number, string customName, DateTime savedAt, CoinOrder order, EnvironmentData environment)
        {
            this.number = number;
            this.customName = customName;
            this.savedAt = savedAt.ToString(SavedAtFormat, CultureInfo.InvariantCulture);
            coinOrder = new List<ObjectSize>(order.Sizes);
            this.environment = environment;
        }

        /// <summary>The typed name, or for example "Layout 3".</summary>
        public string Name => string.IsNullOrEmpty(customName) ? AutomaticName(number) : customName;

        public static string AutomaticName(int number) => "Layout " + number.ToString(CultureInfo.InvariantCulture);

        public DateTime SavedAt => DateTime.ParseExact(savedAt, SavedAtFormat, CultureInfo.InvariantCulture);

        /// <summary>For the screens, for example "23 Dec 14:40".</summary>
        public string SavedAtText => SavedAt.ToString("d MMM HH:mm", CultureInfo.InvariantCulture);

        /// <summary>For the screens, for example "Layout 3, 23 Dec 14:40".</summary>
        public string Title => $"{Name}, {SavedAtText}";

        /// <summary>For the log, for example "Layout 3 2026-12-23 14:40:05". The date tells apart layouts that got the same number after a delete.</summary>
        public string LogName => $"{Name} {SavedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)}";

        public CoinOrder Order => CoinOrder.TryFromSizes(coinOrder, out CoinOrder order) ? order : CoinOrder.Any;

        /// <summary>Returns readable problems. An empty list means the layout can be used.</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            if (formatVersion < 1 || formatVersion > CurrentFormatVersion)
            {
                errors.Add($"Layout format {formatVersion} is not supported (this app supports up to {CurrentFormatVersion}).");
            }
            if (number < 1) errors.Add("The layout has no number.");
            if (!DateTime.TryParseExact(savedAt, SavedAtFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            {
                errors.Add("The layout has no valid date.");
            }
            if (!CoinOrder.TryFromSizes(coinOrder, out _)) errors.Add("The layout has an unknown coin order.");

            if (environment == null) errors.Add("The layout has no objects.");
            else
            {
                List<string> problems = environment.Validate();
                errors.AddRange(problems);
                if (problems.Count == 0 && environment.CountOf(RehabObjectType.Coin) == 0) errors.Add("The layout has no coins.");
            }
            return errors;
        }

        /// <summary>The layouts of this room first, then the others. Inside each group the newest first.</summary>
        public static void SortForRoom(List<SavedLayout> layouts, string roomId)
        {
            layouts.Sort((a, b) =>
            {
                bool aHere = a.environment.roomId == roomId, bHere = b.environment.roomId == roomId;
                if (aHere != bHere) return aHere ? -1 : 1;
                int byDate = string.CompareOrdinal(b.savedAt, a.savedAt); // This format sorts by time.
                return byDate != 0 ? byDate : b.number.CompareTo(a.number);
            });
        }
    }
}
