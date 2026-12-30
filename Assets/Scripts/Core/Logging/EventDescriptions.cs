using System.Collections.Generic;
using System.Globalization;

namespace Soroka.Core
{
    /// <summary>
    /// One plain English sentence per event, so the events file can be read without knowing the codes.
    /// For people only: analysis should use the other columns.
    /// </summary>
    public static class EventDescriptions
    {
        public static string RoundStarted(int roundId, SessionConfig c, EnvironmentData env)
        {
            string text = $"Round {roundId} started. {c.mode} mode";
            if (c.mode == SessionMode.Auto) text += $", {c.difficulty} difficulty, {SideText(c.side)}";
            if (c.mode == SessionMode.Preset)
            {
                text += $", {c.layoutName}";
                if (c.layoutChanged) text += " with unsaved changes";
                if (c.layoutFromOtherRoom) text += ", saved in another room";
            }
            text += c.coinOrder.Matters ? $", coin order: {c.coinOrder.Describe(env)}" : ", coins in any order";
            text += $". In the room: {Count(env, RehabObjectType.Coin, "coin")}, {Count(env, RehabObjectType.Virus, "virus", "viruses")}, " +
                    $"{Count(env, RehabObjectType.Chair, "chair")}, {Count(env, RehabObjectType.MovingObstacle, "moving obstacle")}. ";

            int asked = c.coinCount + c.virusCount + c.chairCount;
            if (c.mode == SessionMode.Auto && env.objects.Count < asked)
            {
                text += $"Asked for {asked} objects, but only {env.objects.Count} fit. ";
            }

            if (c.objectsLeftOut > 0) text += $"Left out because they do not fit in the room: {c.objectsLeftOut}. ";

            text += c.HasTimer
                ? "Timer: " + c.timerSeconds.ToString("0.#", CultureInfo.InvariantCulture) + " seconds."
                : "No timer.";
            return text;
        }

        public static string Contact(ContactResult result, BodyPart part, IReadOnlyList<string> allowedCoins)
        {
            EnvironmentObject o = result.Object;
            string who = PartText(part);
            switch (result.Type)
            {
                case SessionEventType.CoinCollected:
                    return $"{who} collected {o.id} ({SizeText(o.size)} coin).";
                case SessionEventType.WrongOrder:
                    return $"{who} touched {o.id} ({SizeText(o.size)} coin) too early, so it stays. Allowed now: {string.Join(" or ", allowedCoins)}.";
                case SessionEventType.VirusHit:
                    return $"{who} touched {o.id}. The virus disappears.";
                case SessionEventType.ChairCollision:
                    return $"{who} bumped into {o.id}. No points lost.";
                case SessionEventType.ObstacleHit:
                    return $"{who} was hit by {o.id}.";
                default:
                    return "";
            }
        }

        public static string RoundEnded(int roundId, RoundEndReason reason, RoundState round)
        {
            string why;
            switch (reason)
            {
                case RoundEndReason.AllCoins: why = "all coins were collected"; break;
                case RoundEndReason.EndButton: why = "the End button was pressed"; break;
                case RoundEndReason.Timer: why = "the time was up"; break;
                default: why = "the app was closed"; break;
            }
            return $"Round {roundId} ended because {why}. Final score {round.Score}, coins {round.CoinsCollected} of {round.TotalCoins}.";
        }

        /// <summary>What a layout holds, for example "4 coins, 1 chair". Kinds that are not in it are left out.</summary>
        public static string Contents(EnvironmentData env)
        {
            var parts = new List<string>();
            Add(RehabObjectType.Coin, "coin");
            Add(RehabObjectType.Virus, "virus", "viruses");
            Add(RehabObjectType.Chair, "chair");
            Add(RehabObjectType.MovingObstacle, "moving obstacle");
            return string.Join(", ", parts);

            void Add(RehabObjectType type, string one, string many = null)
            {
                if (env.CountOf(type) > 0) parts.Add(Count(env, type, one, many));
            }
        }

        /// <summary>For the clinician, when fewer objects fit than asked for. Empty when everything fits.</summary>
        public static string DoesNotFit(SessionConfig asked, EnvironmentData env)
        {
            if (asked.coinCount > 0 && env.CountOf(RehabObjectType.Coin) == 0) return "There is no space for coins here.";

            var parts = new List<string>();
            Add(asked.coinCount, RehabObjectType.Coin, "coin", "coins");
            Add(asked.virusCount, RehabObjectType.Virus, "virus", "viruses");
            Add(asked.chairCount, RehabObjectType.Chair, "chair", "chairs");
            return parts.Count == 0 ? "" : $"This room is too small for everything. About {string.Join(", ", parts)} will fit.";

            void Add(int wanted, RehabObjectType type, string one, string many)
            {
                int fits = env.CountOf(type);
                if (fits < wanted) parts.Add($"{fits} of {wanted} {(wanted == 1 ? one : many)}");
            }
        }

        private static string Count(EnvironmentData env, RehabObjectType type, string one, string many = null)
        {
            int n = env.CountOf(type);
            return n + " " + (n == 1 ? one : many ?? one + "s");
        }

        private static string SideText(PlaySide side)
        {
            switch (side)
            {
                case PlaySide.Left: return "left side";
                case PlaySide.Right: return "right side";
                default: return "both sides";
            }
        }

        /// <summary>Minutes and seconds, for example "2:05".</summary>
        public static string TimeText(double seconds)
        {
            int whole = (int)System.Math.Round(seconds);
            return $"{whole / 60}:{whole % 60:00}";
        }

        public static string SizeText(ObjectSize size) => size == ObjectSize.Medium ? "regular" : LogNames.Of(size);

        private static string PartText(BodyPart part)
        {
            switch (part)
            {
                case BodyPart.LeftHand: return "Left hand";
                case BodyPart.RightHand: return "Right hand";
                default: return "Body";
            }
        }
    }
}
