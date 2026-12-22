using System;

namespace Soroka.Core
{
    /// <summary>
    /// The exact words used in the CSV files. Kept apart from the C# names,
    /// so renaming something in code never changes the research data.
    /// </summary>
    public static class LogNames
    {
        public static string Of(RehabObjectType type)
        {
            switch (type)
            {
                case RehabObjectType.Coin: return "coin";
                case RehabObjectType.Virus: return "virus";
                case RehabObjectType.Chair: return "chair";
                case RehabObjectType.MovingObstacle: return "moving_obstacle";
                default: throw new ArgumentOutOfRangeException(nameof(type), type, null);
            }
        }

        public static string Of(ObjectSize size)
        {
            switch (size)
            {
                case ObjectSize.None: return "";
                case ObjectSize.Small: return "small";
                case ObjectSize.Medium: return "medium";
                case ObjectSize.Big: return "big";
                default: throw new ArgumentOutOfRangeException(nameof(size), size, null);
            }
        }

        public static string Of(BodyPart part)
        {
            switch (part)
            {
                case BodyPart.LeftHand: return "left_hand";
                case BodyPart.RightHand: return "right_hand";
                case BodyPart.Body: return "body";
                default: throw new ArgumentOutOfRangeException(nameof(part), part, null);
            }
        }

        public static string Of(RoundEndReason reason)
        {
            switch (reason)
            {
                case RoundEndReason.EndButton: return "end_button";
                case RoundEndReason.AllCoins: return "all_coins";
                case RoundEndReason.Timer: return "timer";
                case RoundEndReason.AppClosed: return "app_closed";
                default: throw new ArgumentOutOfRangeException(nameof(reason), reason, null);
            }
        }

        public static string Of(SessionEventType type)
        {
            switch (type)
            {
                case SessionEventType.RoundStart: return "round_start";
                case SessionEventType.CoinCollected: return "coin_collected";
                case SessionEventType.WrongOrder: return "wrong_order";
                case SessionEventType.VirusHit: return "virus_hit";
                case SessionEventType.ChairCollision: return "chair_collision";
                case SessionEventType.ObstacleHit: return "obstacle_hit";
                case SessionEventType.RoundEnd: return "round_end";
                default: throw new ArgumentOutOfRangeException(nameof(type), type, null);
            }
        }
    }
}
