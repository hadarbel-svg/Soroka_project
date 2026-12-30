using System;
using System.Collections.Generic;

namespace Soroka.Core
{
    /// <summary>
    /// All settings of a round. Plain data: menus write it, SessionManager reads it.
    /// </summary>
    [Serializable]
    public class SessionConfig
    {
        /// <summary>Patient code. May be empty: logs are then named by the session start time.</summary>
        public string participantId = "";

        public SessionMode mode = SessionMode.Auto;
        public InputMode input = InputMode.Hands;

        // Auto mode only. Auto has no moving obstacles.
        public PlaySide side = PlaySide.Both;
        public Difficulty difficulty = Difficulty.Easy;
        public int coinCount;
        public int virusCount;
        public int chairCount;

        /// <summary>In Auto it starts as the order of the difficulty level, and the clinician can change it.</summary>
        public CoinOrder coinOrder = CoinOrder.Any;

        // Preset mode only.
        /// <summary>The saved layout this round came from (SavedLayout.LogName).</summary>
        public string layoutName = "";
        /// <summary>The clinician changed objects after loading and did not save them.</summary>
        public bool layoutChanged;
        /// <summary>The layout was saved in another room than this one.</summary>
        public bool layoutFromOtherRoom;
        /// <summary>Objects of the layout that do not fit in the room now.</summary>
        public int objectsLeftOut;

        public bool timerEnabled;
        public float timerSeconds;

        /// <summary>Preset mode never has a timer (DECISIONS.md), whatever the menu wrote.</summary>
        public bool HasTimer => timerEnabled && mode != SessionMode.Preset;

        /// <summary>Returns readable problems. An empty list means the settings can be used.</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();

            if (coinCount < 0) errors.Add("The number of coins cannot be negative.");
            if (virusCount < 0) errors.Add("The number of viruses cannot be negative.");
            if (chairCount < 0) errors.Add("The number of chairs cannot be negative.");
            if (HasTimer && !(timerSeconds > 0f)) errors.Add("The timer is on, so its length must be more than 0 seconds.");

            return errors;
        }

        public SessionConfig Clone() => (SessionConfig)MemberwiseClone();
    }
}
