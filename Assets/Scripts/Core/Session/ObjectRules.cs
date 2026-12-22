using System;

namespace Soroka.Core
{
    /// <summary>What a contact with one kind of object does.</summary>
    public readonly struct ObjectRule
    {
        public readonly int Points;
        public readonly bool HandsCount;
        public readonly bool BodyCounts;
        public readonly bool Disappears;

        public ObjectRule(int points, bool handsCount, bool bodyCounts, bool disappears)
        {
            Points = points;
            HandsCount = handsCount;
            BodyCounts = bodyCounts;
            Disappears = disappears;
        }

        public bool Counts(BodyPart part) => part == BodyPart.Body ? BodyCounts : HandsCount;
    }

    /// <summary>The object table of ARCHITECTURE.md. This is the only place where points are defined.</summary>
    public static class ObjectRules
    {
        // Provisional values (Hadar, 2026-12-22). Change them here only.
        public const int RegularCoinPoints = 1;
        public const int BigCoinPoints = 3;
        public const int SmallCoinPoints = 5;

        public static ObjectRule For(RehabObjectType type, ObjectSize size)
        {
            switch (type)
            {
                case RehabObjectType.Coin:
                    return new ObjectRule(CoinPoints(size), handsCount: true, bodyCounts: false, disappears: true);
                case RehabObjectType.Virus:
                    return new ObjectRule(-1, handsCount: true, bodyCounts: true, disappears: true);
                case RehabObjectType.Chair:
                    return new ObjectRule(0, handsCount: true, bodyCounts: true, disappears: false);
                case RehabObjectType.MovingObstacle:
                    return new ObjectRule(-1, handsCount: true, bodyCounts: true, disappears: false);
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), type, null);
            }
        }

        private static int CoinPoints(ObjectSize size)
        {
            switch (size)
            {
                case ObjectSize.Small: return SmallCoinPoints;
                case ObjectSize.Medium: return RegularCoinPoints;
                case ObjectSize.Big: return BigCoinPoints;
                default: throw new ArgumentOutOfRangeException(nameof(size), size, "A coin needs a size.");
            }
        }
    }
}
