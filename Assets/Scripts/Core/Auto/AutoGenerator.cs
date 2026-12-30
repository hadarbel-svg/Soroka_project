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
    /// Every call gives a new random layout, with a clear way to every coin.
    /// When not everything fits, chairs are left out first, then viruses, then coins.
    /// </summary>
    public sealed class AutoGenerator
    {
        private const int Layouts = 30;
        private const int TriesPerObject = 300;
        // Looking for the way takes much longer than the other checks.
        private const int WayChecksPerObject = 12;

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
            List<Item> placed = Place(wanted, config.side, rules, start);

            var environment = new EnvironmentData { roomId = roomId };
            foreach (Item item in placed)
            {
                bool onFloor = item.Type == RehabObjectType.Chair;
                float height = onFloor ? 0f : Between(rules.LowestHeight, rules.HighestHeight);
                environment.Add(item.Type, item.Size,
                    item.Type == RehabObjectType.Coin ? config.coinOrder.CollectionOrderFor(item.Size) : 0,
                    new Vector3(item.Point.x, height, item.Point.y),
                    onFloor ? TurnedBy(Between(0f, 360f)) : Quaternion.identity);
            }
            return environment;
        }

        /// <summary>The most important first: coins (big before small), viruses, chairs.</summary>
        private List<Item> WantedItems(SessionConfig config, DifficultyRules rules)
        {
            var items = new List<Item>();
            Dictionary<ObjectSize, int> coins = rules.SplitCoins(config.coinCount);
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

        /// <summary>False when not even one coin fits. Then a round must not start.</summary>
        public bool HasSpaceForCoin(SessionConfig config, StartPlace start)
        {
            var oneCoin = new SessionConfig { coinCount = 1, side = config.side, difficulty = config.difficulty, coinOrder = config.coinOrder };
            return Generate(oneCoin, start, "").objects.Count > 0;
        }

        private List<Item> Place(List<Item> wanted, PlaySide side, DifficultyRules rules, StartPlace start)
        {
            var place = new Vector2(start.Head.x, start.Head.z);
            var reach = new ReachMap(room, place, rules.ClearWay / 2f);
            if (reach.StartFound)
            {
                List<Item> placed = BestLayout(wanted, side, rules, start, reach);
                if (placed.Exists(i => i.Type == RehabObjectType.Coin)) return placed;
            }

            // The room itself is too narrow for the way of this level.
            return BestLayout(wanted, side, rules, start, new ReachMap(room, place, Mathf.Min(rules.ClearWay / 2f, AutoRules.WalkingRadius)));
        }

        private List<Item> BestLayout(List<Item> wanted, PlaySide side, DifficultyRules rules, StartPlace start, ReachMap reach)
        {
            // Large objects first is the best way to fit everything. When that fails, the most important objects must choose first.
            var largestFirst = new List<Item>(wanted);
            largestFirst.Sort((a, b) => b.Radius.CompareTo(a.Radius));

            List<Item> best = null;
            for (int i = 0; i < Layouts; i++)
            {
                List<Item> layout = TryLayout(i % 2 == 0 ? largestFirst : wanted, side, rules, start, reach);
                if (best == null || IsBetter(layout, best)) best = layout;
                if (best.Count == wanted.Count) break;
            }
            return best;
        }

        private List<Item> TryLayout(List<Item> items, PlaySide side, DifficultyRules rules, StartPlace start, ReachMap reach)
        {
            var layout = new List<Item>();
            var coins = new List<FloorCircle>();
            var obstacles = new List<FloorCircle>();
            foreach (Item item in items)
            {
                List<FloorCircle> sameKind = item.Type == RehabObjectType.Coin ? coins : obstacles;
                int wayChecks = 0;
                for (int i = 0; i < TriesPerObject && wayChecks < WayChecksPerObject; i++)
                {
                    var point = new Vector2(Between(room.Min.x, room.Max.x), Between(room.Min.y, room.Max.y));
                    // In a corridor, a chair only leaves a way when it stands at a wall. So that is tried first.
                    bool mustBeAtWall = item.Type == RehabObjectType.Chair && i < TriesPerObject * 2 / 3 && wayChecks < WayChecksPerObject / 2;
                    if (mustBeAtWall && room.IsFree(point, item.Radius + AutoRules.WallGap + AutoRules.AtWall)) continue;
                    if (!Fits(item, point, layout, side, rules.ObjectGap, start, reach)) continue;

                    wayChecks++;
                    sameKind.Add(new FloorCircle(point, item.Radius));
                    if (!reach.CanReachAll(coins, obstacles))
                    {
                        sameKind.RemoveAt(sameKind.Count - 1);
                        continue;
                    }
                    layout.Add(new Item { Type = item.Type, Size = item.Size, Radius = item.Radius, Point = point });
                    break;
                }
            }
            return layout;
        }

        private bool Fits(Item item, Vector2 point, List<Item> others, PlaySide side, float gap, StartPlace start, ReachMap reach)
        {
            // Nothing may cross the middle line.
            float right = start.RightOf(point);
            if (side == PlaySide.Left && right > -item.Radius) return false;
            if (side == PlaySide.Right && right < item.Radius) return false;

            if (!PlacementCheck.IsClear(start.Head, new Vector3(point.x, 0f, point.y), item.Radius)) return false;

            foreach (Item other in others)
            {
                if ((point - other.Point).magnitude < item.Radius + other.Radius + gap) return false;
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
