using System;
using System.Collections.Generic;

namespace Soroka.Core
{
    /// <summary>
    /// The fixed rules behind each Auto difficulty level (Hadar, 2026-12-29). The clinician picks a level, not these values.
    /// Where each number comes from is in DECISIONS.md.
    /// </summary>
    public sealed class DifficultyRules
    {
        /// <summary>Coins are split evenly over these sizes. Extra coins go to the first ones in the list.</summary>
        public IReadOnlyList<ObjectSize> CoinSizes { get; private set; }

        /// <summary>The coin order until the clinician changes it. "Any" on a level without an order.</summary>
        public CoinOrder StartOrder { get; private set; }

        /// <summary>Width of the way that stays free to every coin, between viruses, chairs, walls and real furniture, in metres.</summary>
        public float ClearWay { get; private set; }

        /// <summary>Smallest free space between the edges of two objects, seen from above, in metres.</summary>
        public float ObjectGap { get; private set; }

        /// <summary>Lowest and highest middle point of a coin or virus above the floor, in metres.</summary>
        public float LowestHeight { get; private set; }
        public float HighestHeight { get; private set; }

        /// <summary>For the clinician, shown under the chosen level.</summary>
        public string Description { get; private set; }

        private DifficultyRules() { }

        private static readonly DifficultyRules Easy = new DifficultyRules
        {
            CoinSizes = Array.AsReadOnly(new[] { ObjectSize.Medium }),
            StartOrder = CoinOrder.Any,
            ClearWay = 0.90f,
            ObjectGap = 0.40f,
            LowestHeight = 1.00f,
            HighestHeight = 1.20f,
            Description = "Regular coins in any order. Wide way, comfortable heights."
        };

        private static readonly DifficultyRules Medium = new DifficultyRules
        {
            CoinSizes = Array.AsReadOnly(new[] { ObjectSize.Medium, ObjectSize.Big }),
            StartOrder = CoinOrder.InOrder(ObjectSize.Big, ObjectSize.Medium),
            ClearWay = 0.65f,
            ObjectGap = 0.30f,
            LowestHeight = 0.90f,
            HighestHeight = 1.30f,
            Description = "Regular and big coins, in order. Narrower way."
        };

        private static readonly DifficultyRules Hard = new DifficultyRules
        {
            CoinSizes = Array.AsReadOnly(new[] { ObjectSize.Small, ObjectSize.Medium, ObjectSize.Big }),
            StartOrder = CoinOrder.BiggerFirst,
            ClearWay = 0.55f,
            ObjectGap = 0.20f,
            LowestHeight = 0.75f,
            HighestHeight = 1.45f,
            Description = "All three sizes, in order. Narrow way, low and high objects."
        };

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

        /// <summary>How many coins of each size a round gets. Sizes without a coin are not in it.</summary>
        public Dictionary<ObjectSize, int> SplitCoins(int count)
        {
            var split = new Dictionary<ObjectSize, int>();
            for (int i = 0; i < CoinSizes.Count; i++)
            {
                int ofThisSize = count / CoinSizes.Count + (i < count % CoinSizes.Count ? 1 : 0);
                if (ofThisSize > 0) split[CoinSizes[i]] = ofThisSize;
            }
            return split;
        }
    }
}
