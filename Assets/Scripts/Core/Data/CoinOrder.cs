using System;
using System.Collections.Generic;

namespace Soroka.Core
{
    /// <summary>
    /// The order in which the patient must collect the coin sizes chosen by the clinician.
    /// Never changes after it is made: MoveUp gives a new one.
    /// </summary>
    public sealed class CoinOrder
    {
        /// <summary>Every coin may be collected at any time.</summary>
        public static readonly CoinOrder Any = new CoinOrder();

        /// <summary>The list as the clinician first sees it.</summary>
        public static readonly CoinOrder BiggerFirst = new CoinOrder(ObjectSize.Big, ObjectSize.Medium, ObjectSize.Small);

        /// <summary>First to last. Empty when the order does not matter.</summary>
        public IReadOnlyList<ObjectSize> Sizes { get; }

        public bool Matters => Sizes.Count > 0;

        private CoinOrder(params ObjectSize[] sizes) => Sizes = Array.AsReadOnly(sizes);

        /// <summary>For a level that does not use every size.</summary>
        public static CoinOrder InOrder(params ObjectSize[] sizes) => new CoinOrder(sizes);

        /// <summary>From a saved layout. Empty means any order. Returns false when the list is not every size once.</summary>
        public static bool TryFromSizes(IReadOnlyList<ObjectSize> sizes, out CoinOrder order)
        {
            order = Any;
            if (sizes == null) return false;
            if (sizes.Count == 0) return true;
            if (sizes.Count != BiggerFirst.Sizes.Count) return false;

            var list = new List<ObjectSize>(sizes);
            foreach (ObjectSize size in BiggerFirst.Sizes)
            {
                if (!list.Contains(size)) return false;
            }
            order = new CoinOrder(list.ToArray());
            return true;
        }

        /// <summary>The same list with this row one place earlier. Rows start at 0.</summary>
        public CoinOrder MoveUp(int row)
        {
            if (row < 1 || row >= Sizes.Count) return this;

            var sizes = new List<ObjectSize>(Sizes);
            (sizes[row - 1], sizes[row]) = (sizes[row], sizes[row - 1]);
            return new CoinOrder(sizes.ToArray());
        }

        /// <summary>The collectionOrder to give a coin of this size. 0 means no order rule.</summary>
        public int CollectionOrderFor(ObjectSize size)
        {
            for (int i = 0; i < Sizes.Count; i++)
            {
                if (Sizes[i] == size) return i + 1;
            }
            return 0;
        }

        /// <summary>For people, for example "big, then small". Only the sizes that are in the room.</summary>
        public string Describe(EnvironmentData environment)
            => Describe(size => environment.objects.Exists(o => o.type == RehabObjectType.Coin && o.size == size));

        public string Describe(Predicate<ObjectSize> isUsed)
        {
            var names = new List<string>();
            foreach (ObjectSize size in Sizes)
            {
                if (isUsed(size)) names.Add(EventDescriptions.SizeText(size));
            }
            return string.Join(", then ", names);
        }

        /// <summary>One line for the patient before the round. Empty when there is nothing to tell.</summary>
        public string PatientNote(Predicate<ObjectSize> isUsed)
        {
            string text = Describe(isUsed);
            return text.Contains(",") ? $"Collect the coins in this order: {text}." : "";
        }

        /// <summary>For the log: "any", or for example "big>medium>small".</summary>
        public string ToLogText()
        {
            if (!Matters) return "any";
            var names = new List<string>();
            foreach (ObjectSize size in Sizes) names.Add(LogNames.Of(size));
            return string.Join(">", names);
        }
    }
}
