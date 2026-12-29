using System;
using System.Collections.Generic;

namespace Soroka.Core
{
    /// <summary>
    /// The fixed rules behind each Auto difficulty level. The clinician picks a level, not these values.
    /// </summary>
    public sealed class DifficultyRules
    {
        public IReadOnlyList<ObjectSize> CoinSizes { get; }

        /// <summary>True when bigger coins must be collected before smaller ones.</summary>
        public bool BiggerCoinsFirst { get; }

        /// <summary>Smallest allowed distance between two objects, in metres.</summary>
        public float MinSpacing { get; }

        /// <summary>One line for the clinician, shown under the chosen level.</summary>
        public string Description { get; }

        private DifficultyRules(string description, bool biggerCoinsFirst, float minSpacing, params ObjectSize[] coinSizes)
        {
            Description = description;
            BiggerCoinsFirst = biggerCoinsFirst;
            MinSpacing = minSpacing;
            CoinSizes = Array.AsReadOnly(coinSizes);
        }

        // Coin sizes and order: DECISIONS.md. Spacing: the values of the old SpawnerManager, to be finalised in step 8.
        private static readonly DifficultyRules Easy = new DifficultyRules("Regular coins only, in any order.",
            false, 0.6f, ObjectSize.Medium);
        private static readonly DifficultyRules Medium = new DifficultyRules("Regular and big coins. The big ones first.",
            true, 0.6f, ObjectSize.Medium, ObjectSize.Big);
        private static readonly DifficultyRules Hard = new DifficultyRules("Small, regular and big coins, closer together. Bigger ones first.",
            true, 0.4f, ObjectSize.Small, ObjectSize.Medium, ObjectSize.Big);

        public static DifficultyRules For(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return Easy;
                case Difficulty.Medium: return Medium;
                case Difficulty.Hard: return Hard;
                default: throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, null);
            }
        }

        /// <summary>The collectionOrder to give a coin of this size. 0 means no order rule.</summary>
        public int CollectionOrderFor(ObjectSize size)
        {
            if (!BiggerCoinsFirst) return 0;

            switch (size)
            {
                case ObjectSize.Big: return 1;
                case ObjectSize.Medium: return 2;
                case ObjectSize.Small: return 3;
                default: return 0;
            }
        }
    }
}
