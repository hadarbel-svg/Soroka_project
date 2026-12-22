using System.Collections.Generic;
using Soroka.Core;
using Soroka.Quest;
using TMPro;
using UnityEngine;

namespace Soroka.TestScene
{
    /// <summary>
    /// Runs the touch test scene: puts one of each object in front of the player, shows every hit on a panel,
    /// and starts a new round after the last one. For development only, never for patients.
    /// </summary>
    public class TouchTestRunner : MonoBehaviour
    {
        private const float SecondsBeforeFirstRound = 8f;
        private const float SecondsBetweenRounds = 5f;
        private const int PanelLines = 6;

        [SerializeField] private SessionManager sessionManager;
        [SerializeField] private SessionLogging logging;
        [SerializeField] private ObjectSpawner spawner;
        [SerializeField] private QuestPlayer player;

        [Tooltip("Stands in for the room anchor. Placed under the player when the app starts.")]
        [SerializeField] private Transform roomAnchor;

        [SerializeField] private TextMeshPro panel;

        [Tooltip("Plays when the objects appear, equally loud everywhere, to check that the headset's sound is on.")]
        [SerializeField] private AudioSource startSound;

        private readonly PlayerPoints points = new PlayerPoints();
        private readonly Queue<string> lines = new Queue<string>();
        private readonly EnvironmentData environment = CreateEnvironment();
        private readonly SessionConfig config = new SessionConfig { participantId = "TEST", mode = SessionMode.Manual };

        private readonly SoundCheck soundCheck = new SoundCheck();
        private string message = "";
        private bool anchorPlaced;
        private bool failed;
        private float nextRoundAt = float.PositiveInfinity;

        private void OnEnable()
        {
            logging.PoseSource = player;
            sessionManager.EventRaised += OnEvent;
        }

        private void OnDisable() => sessionManager.EventRaised -= OnEvent;

        private void LateUpdate()
        {
            bool playerSeen = player.TryGetPoints(points);
            if (playerSeen && !failed && !sessionManager.IsRoundRunning) PrepareRound();
            panel.text = $"Left: {player.LeftHandState}   Right: {player.RightHandState}\n" +
                         $"Sound: {soundCheck.Describe(startSound)}\n{message}";
        }

        private void PrepareRound()
        {

            if (!anchorPlaced)
            {
                // The first moments of tracking can jump, so the anchor follows the player until the first round.
                if (float.IsPositiveInfinity(nextRoundAt)) nextRoundAt = Time.time + SecondsBeforeFirstRound;
                PlaceAnchor();
                message = "Stand in the middle of your boundary and look straight ahead.\n" +
                          $"The objects appear in {Mathf.CeilToInt(nextRoundAt - Time.time)} seconds.";
            }

            if (Time.time < nextRoundAt) return;

            if (!spawner.IsClearOf(points.Head, environment))
            {
                message = "Step back to the place where you started.\nThe next round is waiting.";
                return;
            }

            anchorPlaced = true;
            lines.Clear();
            failed = !sessionManager.StartRound(config, environment);
            if (failed) message = "The round could not start. See the device log.";
            else startSound.Play();
        }

        private void PlaceAnchor()
        {
            Transform eyes = Camera.main.transform;
            Vector3 forward = Vector3.ProjectOnPlane(eyes.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.01f) return; // Looking straight up or down.

            roomAnchor.SetPositionAndRotation(
                new Vector3(points.Head.x, points.FloorHeight, points.Head.z),
                Quaternion.LookRotation(forward, Vector3.up));
        }

        private void OnEvent(SessionEvent e)
        {
            lines.Enqueue($"{e.RoundSeconds:0.0} s  {e.Description}");
            while (lines.Count > PanelLines) lines.Dequeue();
            message = $"<b>Score {e.Score}   Coins left {e.CoinsLeft}</b>\nOrder: big, regular, small\n\n" + string.Join("\n", lines);

            if (e.Type == SessionEventType.RoundEnd) nextRoundAt = Time.time + SecondsBetweenRounds;
        }

        /// <summary>
        /// Positions relative to the player's starting place: x is right, z is forward.
        /// Everything is as close as the 40 cm start gap allows, to fit in a small boundary.
        /// </summary>
        private static EnvironmentData CreateEnvironment()
        {
            var env = new EnvironmentData { roomId = "touch-test" };
            DifficultyRules order = DifficultyRules.For(Difficulty.Hard);

            void AddCoin(ObjectSize size, Vector3 position)
                => env.Add(RehabObjectType.Coin, size, order.CollectionOrderFor(size), position, Quaternion.identity);

            AddCoin(ObjectSize.Big, new Vector3(-1f, 1.1f, 0.2f));
            AddCoin(ObjectSize.Medium, new Vector3(-0.75f, 1.2f, 0.75f));
            AddCoin(ObjectSize.Small, new Vector3(0f, 1.2f, 0.85f));
            env.Add(RehabObjectType.Virus, ObjectSize.None, 0, new Vector3(0.65f, 1.2f, 0.75f), Quaternion.identity);
            env.Add(RehabObjectType.Chair, ObjectSize.None, 0, new Vector3(1.1f, 0f, 0.1f), Quaternion.identity);
            env.Add(RehabObjectType.MovingObstacle, ObjectSize.None, 0, new Vector3(0f, 1.1f, 1.3f), Quaternion.identity);
            return env;
        }
    }
}
