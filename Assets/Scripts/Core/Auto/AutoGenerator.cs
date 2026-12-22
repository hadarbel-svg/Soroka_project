using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace Soroka.Core
{
    /// <summary>Where the patient stands when the round starts, relative to the room anchor.</summary>
    public readonly struct StartPlace
    {
        public readonly Vector3 Head;

        /// <summary>Where the patient faces, seen from above. x is the room's x and y is the room's z.</summary>
        public readonly Vector2 Facing;

        public StartPlace(Vector3 head, Vector3 facing)
        {
            Head = head;
            Facing = new Vector2(facing.x, facing.z).normalized;
        }

        /// <summary>How far a point is to the patient's right, in metres. Negative: to the left.</summary>
        public float RightOf(Vector2 point) => (point.x - Head.x) * Facing.y - (point.y - Head.z) * Facing.x;
    }

    /// <summary>
    /// Chooses the objects of an Auto round and their places, by the rules in DECISIONS.md.
    /// Every call gives a new random layout. When not everything fits, chairs are left out first, then viruses, then coins.
    /// </summary>
    public sealed class AutoGenerator
    {
        private const int Layouts = 20;
        private const int TriesPerObject = 200;

        private sealed class Item
        {
            public RehabObjectType Type;
            public ObjectSize Size;
            public float Radius;
            public Vector2 Point;
        }

        private readonly RoomShape room;
        private readonly Func<RehabObjectType, ObjectSize, float> footprintOf;
        private readonly Random random;

        /// <param name="footprintOf">Distance from an object's pivot to its furthest part, seen from above.</param>
        public AutoGenerator(RoomShape room, Func<RehabObjectType, ObjectSize, float> footprintOf, Random random)
        {
            this.room = room;
            this.footprintOf = footprintOf;
            this.random = random;
        }

        /// <summary>May contain fewer objects than the settings ask for, when the room is too small.</summary>
        public EnvironmentData Generate(SessionConfig config, StartPlace start, string roomId)
        {
            DifficultyRules rules = DifficultyRules.For(config.difficulty);
            List<Item> wanted = WantedItems(config, rules);
            List<Item> placed = Place(wanted, config.side, rules.MinSpacing, start);

            var environment = new EnvironmentData { roomId = roomId };
            foreach (Item item in placed)
            {
                bool onFloor = item.Type == RehabObjectType.Chair;
                float height = onFloor ? 0f : Between(AutoRules.LowestHeight, AutoRules.HighestHeight);
                environment.Add(item.Type, item.Size,
                    item.Type == RehabObjectType.Coin ? rules.CollectionOrderFor(item.Size) : 0,
                    new Vector3(item.Point.x, height, item.Point.y),
                    onFloor ? TurnedBy(Between(0f, 360f)) : Quaternion.identity);
            }
            return environment;
        }

        /// <summary>Splits the coins evenly over the sizes. Extra coins go to regular first, then big, then small.</summary>
        public static Dictionary<ObjectSize, int> SplitCoins(int count, IReadOnlyList<ObjectSize> sizes)
        {
            var split = new Dictionary<ObjectSize, int>();
            foreach (ObjectSize size in sizes) split[size] = count / sizes.Count;

            int extra = count % sizes.Count;
            foreach (ObjectSize size in new[] { ObjectSize.Medium, ObjectSize.Big, ObjectSize.Small })
            {
                if (extra == 0) break;
                if (!split.ContainsKey(size)) continue;
                split[size]++;
                extra--;
            }
            return split;
        }

        /// <summary>The most important first: coins (big before small), viruses, chairs.</summary>
        private List<Item> WantedItems(SessionConfig config, DifficultyRules rules)
        {
            var items = new List<Item>();
            Dictionary<ObjectSize, int> coins = SplitCoins(config.coinCount, rules.CoinSizes);
            foreach (ObjectSize size in new[] { ObjectSize.Big, ObjectSize.Medium, ObjectSize.Small })
            {
                if (coins.TryGetValue(size, out int count)) Add(RehabObjectType.Coin, size, count);
            }
            Add(RehabObjectType.Virus, ObjectSize.None, config.virusCount);
            Add(RehabObjectType.Chair, ObjectSize.None, config.chairCount);
            return items;

            void Add(RehabObjectType type, ObjectSize size, int count)
            {
                if (count <= 0) return;
                float radius = footprintOf(type, size);
                for (int i = 0; i < count; i++) items.Add(new Item { Type = type, Size = size, Radius = radius });
            }
        }

        private List<Item> Place(List<Item> wanted, PlaySide side, float spacing, StartPlace start)
        {
            var reach = new ReachMap(room, new Vector2(start.Head.x, start.Head.z));

            // Large objects first is the best way to fit everything.
            var largestFirst = new List<Item>(wanted);
            largestFirst.Sort((a, b) => b.Radius.CompareTo(a.Radius));
            for (int i = 0; i < Layouts; i++)
            {
                List<Item> layout = TryLayout(largestFirst, side, spacing, start, reach);
                if (layout.Count == wanted.Count) return layout;
            }

            // Not everything fits, so now the most important objects choose first.
            List<Item> best = null;
            for (int i = 0; i < Layouts; i++)
            {
                List<Item> layout = TryLayout(wanted, side, spacing, start, reach);
                if (best == null || IsBetter(layout, best)) best = layout;
            }
            return best;
        }

        private List<Item> TryLayout(List<Item> items, PlaySide side, float spacing, StartPlace start, ReachMap reach)
        {
            var layout = new List<Item>();
            foreach (Item item in items)
            {
                for (int i = 0; i < TriesPerObject; i++)
                {
                    var point = new Vector2(Between(room.Min.x, room.Max.x), Between(room.Min.y, room.Max.y));
                    if (!Fits(item, point, layout, side, spacing, start, reach)) continue;
                    layout.Add(new Item { Type = item.Type, Size = item.Size, Radius = item.Radius, Point = point });
                    break;
                }
            }
            return layout;
        }

        private bool Fits(Item item, Vector2 point, List<Item> others, PlaySide side, float spacing, StartPlace start, ReachMap reach)
        {
            // Nothing may cross the middle line.
            float right = start.RightOf(point);
            if (side == PlaySide.Left && right > -item.Radius) return false;
            if (side == PlaySide.Right && right < item.Radius) return false;

            if (!PlacementCheck.IsClear(start.Head, new Vector3(point.x, 0f, point.y), item.Radius)) return false;

            foreach (Item other in others)
            {
                float smallest = Mathf.Max(spacing, item.Radius + other.Radius + AutoRules.ObjectGap);
                if ((point - other.Point).magnitude < smallest) return false;
            }

            return room.IsFree(point, item.Radius + AutoRules.WallGap) && reach.CanReach(point, item.Radius);
        }

        private static bool IsBetter(List<Item> a, List<Item> b)
        {
            foreach (RehabObjectType type in new[] { RehabObjectType.Coin, RehabObjectType.Virus, RehabObjectType.Chair })
            {
                int difference = a.FindAll(i => i.Type == type).Count - b.FindAll(i => i.Type == type).Count;
                if (difference != 0) return difference > 0;
            }
            return false;
        }

        private float Between(float low, float high) => low + (float)random.NextDouble() * (high - low);

        private static Quaternion TurnedBy(float degrees)
        {
            float half = degrees * Mathf.Deg2Rad / 2f;
            return new Quaternion(0f, Mathf.Sin(half), 0f, Mathf.Cos(half));
        }
    }
}
