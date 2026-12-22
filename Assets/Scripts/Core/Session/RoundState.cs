using System;
using System.Collections.Generic;

namespace Soroka.Core
{
    /// <summary>What happened after a contact was reported.</summary>
    public readonly struct ContactResult
    {
        public static readonly ContactResult Ignored = default;

        /// <summary>False when the contact has no meaning (body on a coin, object already gone).</summary>
        public readonly bool Counted;

        public readonly SessionEventType Type;
        public readonly EnvironmentObject Object;
        public readonly int Points;

        /// <summary>True when the object must be removed from the room.</summary>
        public readonly bool Disappears;

        public readonly string Details;

        public ContactResult(SessionEventType type, EnvironmentObject obj, int points, bool disappears, string details = "")
        {
            Counted = true;
            Type = type;
            Object = obj;
            Points = points;
            Disappears = disappears;
            Details = details;
        }
    }

    /// <summary>
    /// The score and counters of one round. No Unity objects and no time in here, so it is easy to test.
    /// </summary>
    public sealed class RoundState
    {
        private readonly Dictionary<string, EnvironmentObject> remaining = new Dictionary<string, EnvironmentObject>();

        public int Score { get; private set; }
        public int CoinsCollected { get; private set; }
        public int TotalCoins { get; }
        public int VirusesHit { get; private set; }
        public int ChairCollisions { get; private set; }
        public int ObstaclesHit { get; private set; }
        public int WrongOrderTouches { get; private set; }

        /// <summary>False when the round has no coins, so such a round does not end by itself.</summary>
        public bool AllCoinsCollected => TotalCoins > 0 && CoinsCollected == TotalCoins;

        public RoundState(EnvironmentData environment)
        {
            foreach (EnvironmentObject o in environment.objects) remaining.Add(o.id, o);
            TotalCoins = environment.CountOf(RehabObjectType.Coin);
        }

        /// <summary>The ids of the coins that may be collected now.</summary>
        public List<string> AllowedCoins()
        {
            int lowest = LowestRemainingOrder();
            var ids = new List<string>();
            foreach (EnvironmentObject o in remaining.Values)
            {
                if (o.type == RehabObjectType.Coin && o.collectionOrder <= lowest) ids.Add(o.id);
            }
            return ids;
        }

        /// <summary>Applies one contact. The pause between repeated hits belongs to RehabObject (step 2).</summary>
        public ContactResult ReportContact(string objectId, BodyPart part)
        {
            if (objectId == null || !remaining.TryGetValue(objectId, out EnvironmentObject obj)) return ContactResult.Ignored;

            ObjectRule rule = ObjectRules.For(obj.type, obj.size);
            if (!rule.Counts(part)) return ContactResult.Ignored;

            SessionEventType type;
            switch (obj.type)
            {
                case RehabObjectType.Coin:
                    int expected = LowestRemainingOrder();
                    if (obj.collectionOrder > 0 && obj.collectionOrder > expected)
                    {
                        WrongOrderTouches++;
                        return new ContactResult(SessionEventType.WrongOrder, obj, 0, false,
                            $"order={obj.collectionOrder};expected={expected}");
                    }
                    CoinsCollected++;
                    type = SessionEventType.CoinCollected;
                    break;

                case RehabObjectType.Virus:
                    VirusesHit++;
                    type = SessionEventType.VirusHit;
                    break;

                case RehabObjectType.Chair:
                    ChairCollisions++;
                    type = SessionEventType.ChairCollision;
                    break;

                case RehabObjectType.MovingObstacle:
                    ObstaclesHit++;
                    type = SessionEventType.ObstacleHit;
                    break;

                default:
                    throw new InvalidOperationException($"Unknown object type {obj.type}.");
            }

            Score += rule.Points;
            if (rule.Disappears) remaining.Remove(objectId);
            return new ContactResult(type, obj, rule.Points, rule.Disappears);
        }

        /// <summary>The order number that is allowed now. Coins with order 0 have no rule and are skipped.</summary>
        private int LowestRemainingOrder()
        {
            int lowest = int.MaxValue;
            foreach (EnvironmentObject o in remaining.Values)
            {
                if (o.type == RehabObjectType.Coin && o.collectionOrder > 0 && o.collectionOrder < lowest) lowest = o.collectionOrder;
            }
            return lowest;
        }
    }
}
