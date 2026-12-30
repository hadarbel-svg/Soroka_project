using System;
using System.Collections.Generic;
using UnityEngine;

namespace Soroka.Core
{
    /// <summary>
    /// The only owner of a round: starts it, applies contacts, ends it once, and tells everyone else through events.
    /// The scoring itself is in RoundState.
    /// </summary>
    public class SessionManager : MonoBehaviour
    {
        public event Action<SessionInfo> SessionStarted;
        public event Action<SessionInfo> SessionEnded;
        public event Action<SessionEvent> EventRaised;
        public event Action<RoundSummary> RoundEnded;

        private SessionClock clock;
        private SessionConfig config;
        private DateTime roundLocalStart;

        /// <summary>Optional. Without it the round runs, but nothing appears in the room.</summary>
        public IObjectSpawner Spawner { get; set; }

        /// <summary>Null when no session is open.</summary>
        public SessionInfo Session { get; private set; }

        /// <summary>The running round, or the last one. Null before the first round of the app.</summary>
        public RoundState Round { get; private set; }

        /// <summary>The objects of the running round as they were at its start, or of the last round.</summary>
        public EnvironmentData Environment { get; private set; }

        /// <summary>1 for the first round of a session.</summary>
        public int RoundId { get; private set; }

        public bool IsRoundRunning { get; private set; }

        /// <summary>True when controllers can touch objects in this round, next to bare hands.</summary>
        public bool ControllersTouch => config != null && config.input == InputMode.Controllers;

        public SessionClock Clock
        {
            get => clock ?? (clock = new SessionClock());
            internal set => clock = value;
        }

        /// <summary>
        /// Starts a round with its own copy of the settings and objects.
        /// Opens a new session first when none is open or the patient code changed.
        /// Returns false, with an error in the Console, when the round cannot start.
        /// </summary>
        public bool StartRound(SessionConfig newConfig, EnvironmentData environment)
        {
            if (IsRoundRunning)
            {
                Debug.LogError("[SessionManager] A round is already running. End it before starting another.");
                return false;
            }
            if (newConfig == null || environment == null)
            {
                Debug.LogError("[SessionManager] A round needs both settings and an environment.");
                return false;
            }

            List<string> problems = newConfig.Validate();
            problems.AddRange(environment.Validate());
            if (problems.Count > 0)
            {
                Debug.LogError("[SessionManager] The round cannot start. " + string.Join(" ", problems));
                return false;
            }

            config = newConfig.Clone();
            config.participantId = SessionInfo.NormalizeId(config.participantId);
            EnvironmentData ownEnvironment = JsonUtility.FromJson<EnvironmentData>(environment.ToJson());

            if (Session != null && Session.ParticipantId != config.participantId) EndSession();
            if (Session == null) BeginSession(config.participantId);

            RoundId++;
            Round = new RoundState(ownEnvironment);
            Environment = ownEnvironment;
            Clock.StartRound();
            roundLocalStart = Clock.LocalNow;
            IsRoundRunning = true;

            Spawner?.Spawn(ownEnvironment);
            Raise(new SessionEvent
            {
                Type = SessionEventType.RoundStart,
                Description = EventDescriptions.RoundStarted(RoundId, config, ownEnvironment),
                Details = DescribeSettings(config, ownEnvironment)
            });
            return true;
        }

        /// <summary>Called by RehabObject (step 2), once for each contact.</summary>
        public ContactResult ReportContact(string objectId, BodyPart part)
        {
            if (!IsRoundRunning) return ContactResult.Ignored;

            ContactResult result = Round.ReportContact(objectId, part);
            if (!result.Counted) return result;

            if (result.Disappears) Spawner?.Remove(objectId);
            Raise(new SessionEvent
            {
                Type = result.Type,
                Object = result.Object,
                BodyPart = part,
                Points = result.Points,
                Description = EventDescriptions.Contact(result, part, Round.AllowedCoins()),
                Details = result.Details
            });

            if (Round.AllCoinsCollected) EndRound(RoundEndReason.AllCoins);
            return result;
        }

        /// <summary>Ends the running round. Does nothing when no round is running, so a round can only end once.</summary>
        public void EndRound(RoundEndReason reason)
        {
            if (!IsRoundRunning) return;
            IsRoundRunning = false;

            double seconds = Clock.RoundSeconds;
            Raise(new SessionEvent
            {
                Type = SessionEventType.RoundEnd,
                Description = EventDescriptions.RoundEnded(RoundId, reason, Round),
                Details = $"reason={LogNames.Of(reason)};score={Round.Score};coins={Round.CoinsCollected}/{Round.TotalCoins};" +
                          $"viruses={Round.VirusesHit};chairs={Round.ChairCollisions};moving_obstacles={Round.ObstaclesHit};" +
                          $"wrong_order={Round.WrongOrderTouches}"
            }, seconds);

            RoundEnded?.Invoke(new RoundSummary
            {
                Session = Session,
                RoundId = RoundId,
                LocalStart = roundLocalStart,
                Config = config,
                Score = Round.Score,
                CoinsCollected = Round.CoinsCollected,
                TotalCoins = Round.TotalCoins,
                VirusesHit = Round.VirusesHit,
                ChairCollisions = Round.ChairCollisions,
                ObstaclesHit = Round.ObstaclesHit,
                WrongOrderTouches = Round.WrongOrderTouches,
                DurationSeconds = seconds,
                EndReason = reason
            });

            Spawner?.Clear();
        }

        /// <summary>
        /// Closes the session, so the next round gets a new folder. The menu must call this for a new patient,
        /// because two patients without a code look the same from here.
        /// </summary>
        /// <param name="reasonIfRunning">Logged as the end reason when a round is still running.</param>
        public void EndSession(RoundEndReason reasonIfRunning = RoundEndReason.EndButton)
        {
            if (Session == null) return;

            EndRound(reasonIfRunning);
            SessionInfo ended = Session;
            Session = null;
            SessionEnded?.Invoke(ended);
        }

        private void BeginSession(string participantId)
        {
            Session = new SessionInfo(participantId, Clock.LocalNow);
            RoundId = 0;
            SessionStarted?.Invoke(Session);
        }

        private void Raise(SessionEvent e, double? roundSeconds = null)
        {
            e.Session = Session;
            e.RoundId = RoundId;
            e.UnixMs = Clock.UnixMs;
            e.LocalTime = DateTimeOffset.FromUnixTimeMilliseconds(e.UnixMs).LocalDateTime;
            e.Score = Round.Score;
            e.CoinsLeft = Round.TotalCoins - Round.CoinsCollected;
            e.RoundSeconds = roundSeconds ?? Clock.RoundSeconds;
            EventRaised?.Invoke(e);
        }

        private static string DescribeSettings(SessionConfig c, EnvironmentData environment)
        {
            string text = $"mode={c.mode};input={c.input}";
            if (c.mode == SessionMode.Auto)
            {
                text += $";side={c.side};difficulty={c.difficulty}" +
                        $";asked_coins={c.coinCount};asked_viruses={c.virusCount};asked_chairs={c.chairCount}";
            }

            if (c.mode == SessionMode.Preset)
            {
                text += $";layout={c.layoutName};changed={YesNo(c.layoutChanged)};other_room={YesNo(c.layoutFromOtherRoom)};left_out={c.objectsLeftOut}";
            }

            text += ";coin_order=" + c.coinOrder.ToLogText();

            // Counts of the objects really in the room, which can be fewer than the clinician asked for.
            text += $";coins={environment.CountOf(RehabObjectType.Coin)}" +
                    $";viruses={environment.CountOf(RehabObjectType.Virus)}" +
                    $";chairs={environment.CountOf(RehabObjectType.Chair)}" +
                    $";moving_obstacles={environment.CountOf(RehabObjectType.MovingObstacle)}";

            text += ";timer_s=" + (c.HasTimer ? c.timerSeconds.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) : "off");
            return text + ";room=" + environment.roomId;
        }

        private static string YesNo(bool value) => value ? "yes" : "no";

        internal void CheckTimer()
        {
            if (IsRoundRunning && config.HasTimer && Clock.RoundSeconds >= config.timerSeconds) EndRound(RoundEndReason.Timer);
        }

        private void Update() => CheckTimer();

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused) Clock.Pause();
            else Clock.Resume();
        }

        private void OnApplicationQuit() => EndSession(RoundEndReason.AppClosed);

        private void OnDestroy() => EndSession(RoundEndReason.AppClosed);
    }
}
