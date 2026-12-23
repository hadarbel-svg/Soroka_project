using System;
using Soroka.Core;
using Soroka.Quest;
using TMPro;
using UnityEngine;

/// <summary>
/// Auto mode on the new core. Connects the current menus to AutoGenerator and SessionManager,
/// and shows simple messages until the new screens come (migration step 7).
/// It is in this folder, not in Core, because it uses the old menu scripts.
/// </summary>
public class AutoMode : MonoBehaviour
{
    private enum Stage { Menu, WaitingForPatient, Playing, ShowingResult }

    private const float ResultSeconds = 4f;
    private const float NoticeSeconds = 4f;
    private const float PlacedNoteSeconds = 6f;
    private const float HoldToStopSeconds = 2f;

    // How far in front of the eyes, and how much above them, the text appears. In metres.
    private const float MessageDistance = 1.5f;
    private const float ScoreDistance = 1.5f;
    private const float ScoreAboveEyes = 0.2f;

    // The score stays still until it is this far from its place in front of the patient, then glides back. In metres.
    private const float ScoreMayLag = 0.8f;
    private const float ScoreArrived = 0.05f;
    private const float ScoreGlideSpeed = 4f;

    [Header("New core")]
    [SerializeField] private SessionManager sessionManager;
    [SerializeField] private SessionLogging logging;
    [SerializeField] private ObjectSpawner spawner;
    [SerializeField] private QuestPlayer player;
    [SerializeField] private QuestRoom room;
    [SerializeField] private TextMeshPro text;

    [Header("Current menus")]
    [Tooltip("Still remembers the chosen side and difficulty. It no longer runs the game.")]
    [SerializeField] private SpawnerManager oldSettings;
    [SerializeField] private RowCounterController coins;
    [SerializeField] private RowCounterController viruses;
    [SerializeField] private RowCounterController chairs;
    [SerializeField] private MenuController menu;
    [SerializeField] private GameObject mainMenu;
    [SerializeField] private GameObject settingsMenu;

    private readonly ReadyCheck ready = new ReadyCheck();
    private Stage stage = Stage.Menu;
    private SessionConfig config;
    private float textUntil = float.PositiveInfinity;
    private float placedNoteUntil;
    private string placedNote = "";
    private bool hasSafeArea;
    private bool scoreIsGliding;
    private float stopHeldSince = float.PositiveInfinity;

    private void Awake() => HideText();

    private void OnEnable()
    {
        logging.PoseSource = player;
        sessionManager.EventRaised += OnEvent;
        sessionManager.RoundEnded += OnRoundEnded;
    }

    private void OnDisable()
    {
        sessionManager.EventRaised -= OnEvent;
        sessionManager.RoundEnded -= OnRoundEnded;
    }

    /// <summary>The Start button of the Auto settings menu.</summary>
    public void PressStart()
    {
        if (stage != Stage.Menu) return;

        config = ReadMenus();
        if (config.coinCount < 1)
        {
            ShowNotice("Choose at least 1 coin.");
            return;
        }
        if (!room.TryRead(out RoomShape shape))
        {
            ShowNotice("No room scan was found.\nScan the room in the headset settings, then open the app again.");
            return;
        }

        hasSafeArea = shape.HasSafeArea;
        mainMenu.SetActive(false);
        settingsMenu.SetActive(false);
        ready.Restart();
        stage = Stage.WaitingForPatient;
        textUntil = float.PositiveInfinity;
    }

    /// <summary>Called by MenuController whenever someone goes back to a menu. A running round is saved.</summary>
    public void Stop()
    {
        if (stage == Stage.Menu) return;
        stage = Stage.Menu; // First, so that OnRoundEnded does not show a result.
        sessionManager.EndRound(RoundEndReason.EndButton);
        HideText();
    }

    // After Update, so the head and hands already have this frame's positions.
    private void LateUpdate()
    {
        if (HandleStopButton()) return;

        if (stage == Stage.WaitingForPatient) WaitForPatient();
        else if (stage == Stage.Playing)
        {
            if (placedNote.Length > 0 && Time.time >= placedNoteUntil)
            {
                placedNote = "";
                ShowScore();
            }
            KeepScoreInView();
        }

        if (Time.time < textUntil) return;
        HideText();
        if (stage == Stage.ShowingResult) menu.ResetAndGoToMainMenu(); // This also calls Stop.
    }

    private void OnApplicationPause(bool isPaused)
    {
        // Taking the headset off pauses the app, so LateUpdate may never see that it was off.
        if (isPaused) ready.Restart();
    }

    /// <summary>
    /// Y on the left or B on the right controller, held for 2 seconds, ends and saves the round.
    /// A simple way out until the End button of step 7. Returns true while the button is held.
    /// </summary>
    private bool HandleStopButton()
    {
        bool held = (stage == Stage.WaitingForPatient || stage == Stage.Playing) &&
                    (IsTopButtonDown(OVRInput.Controller.LTouch) || IsTopButtonDown(OVRInput.Controller.RTouch));
        bool wasHeld = !float.IsPositiveInfinity(stopHeldSince);
        if (!held)
        {
            if (!wasHeld) return false;
            stopHeldSince = float.PositiveInfinity;
            if (stage == Stage.Playing) ShowScore();
            return false;
        }

        if (!wasHeld)
        {
            stopHeldSince = Time.time;
            ready.Restart();
            text.text = "Keep holding to stop the round...";
        }
        ShowInFront(MessageDistance, 0f);

        if (Time.time - stopHeldSince >= HoldToStopSeconds)
        {
            stopHeldSince = float.PositiveInfinity;
            menu.ResetAndGoToMainMenu(); // This also calls Stop.
        }
        return true;
    }

    // Asked for one controller, Meta calls its upper button "Two": Y on the left, B on the right.
    private static bool IsTopButtonDown(OVRInput.Controller controller)
        => OVRInput.IsControllerConnected(controller) && OVRInput.Get(OVRInput.Button.Two, controller);

    private SessionConfig ReadMenus() => new SessionConfig
    {
        mode = SessionMode.Auto,
        side = SideFrom(oldSettings.currentSide),
        difficulty = DifficultyFrom(oldSettings.currentDifficulty),
        coinCount = coins.currentNumber,
        virusCount = viruses.currentNumber,
        chairCount = chairs.currentNumber
    };

    private void WaitForPatient()
    {
        double now = Time.timeAsDouble;
        player.TryGetHead(out Vector3 head, out _);
        bool begin = ready.Update(player.IsHeadsetWorn, player.IsBareHandRaised(), head, now);

        text.text = ready.IsCountingDown
            ? $"Look straight ahead.\n<size=200%>{ready.SecondsLeft(now)}</size>"
            : ready.MustLowerHands ? "Lower both hands first, then raise one."
            : "Put the controllers down and give the headset to the patient.\n\nPatient: look straight ahead and raise a hand." +
              "\n\n<size=60%>To stop at any time: hold Y or B on a controller for 2 seconds." +
              (hasSafeArea ? "" : "\nNo safety boundary was found. Objects can appear anywhere in the scanned room.") + "</size>";
        ShowInFront(MessageDistance, 0f);

        if (begin) Begin();
    }

    private void Begin()
    {
        // Read again, because the clinician may have pressed Start in another room.
        if (!player.TryGetHead(out Vector3 head, out Vector3 facing) || !room.TryRead(out RoomShape shape))
        {
            BackToSettings("The room scan was lost. Press Start to try again.");
            return;
        }

        var generator = new AutoGenerator(shape, spawner.FootprintOf, new System.Random());
        EnvironmentData environment = generator.Generate(config, room.ToStartPlace(head, facing), room.RoomId);
        if (environment.CountOf(RehabObjectType.Coin) == 0)
        {
            BackToSettings("There is no space for coins here.\nMove to a more open place, or choose Both sides.");
            return;
        }

        int asked = config.coinCount + config.virusCount + config.chairCount;
        int placed = environment.objects.Count;
        placedNote = placed < asked ? $"\n<size=60%>Placed {placed} of {asked} objects</size>" : "";
        placedNoteUntil = Time.time + PlacedNoteSeconds;

        ShowInFront(ScoreDistance, ScoreAboveEyes);
        scoreIsGliding = false;
        stage = Stage.Playing;
        if (!sessionManager.StartRound(config, environment)) BackToSettings("The round could not start. See the device log.");
    }

    private void OnEvent(SessionEvent e)
    {
        if (stage == Stage.Playing && e.Type != SessionEventType.RoundEnd) ShowScore();
    }

    private void OnRoundEnded(RoundSummary round)
    {
        if (stage != Stage.Playing || round.EndReason == RoundEndReason.AppClosed) return;

        stage = Stage.ShowingResult;
        text.text = $"Well done!\nFinal score: {round.Score}\nCoins: {round.CoinsCollected} of {round.TotalCoins}";
        ShowInFront(MessageDistance, 0f);
        textUntil = Time.time + ResultSeconds;
    }

    private void BackToSettings(string notice)
    {
        stage = Stage.Menu;
        menu.GoToAutoSettings();
        ShowNotice(notice);
    }

    private void ShowScore()
        => text.text = $"Score: {sessionManager.Round.Score}   Coins: {sessionManager.Round.CoinsCollected} of {sessionManager.Round.TotalCoins}{placedNote}";

    private void KeepScoreInView()
    {
        if (!player.TryGetHead(out Vector3 head, out Vector3 facing)) return;

        Vector3 place = head + facing * ScoreDistance + Vector3.up * ScoreAboveEyes;
        float away = (place - text.transform.position).magnitude;
        if (away > ScoreMayLag) scoreIsGliding = true;
        else if (away < ScoreArrived) scoreIsGliding = false;
        if (!scoreIsGliding) return;

        Vector3 next = Vector3.Lerp(text.transform.position, place, 1f - Mathf.Exp(-ScoreGlideSpeed * Time.deltaTime));
        Vector3 away2D = Vector3.ProjectOnPlane(next - head, Vector3.up);
        if (away2D.sqrMagnitude < 0.01f) away2D = facing;
        text.transform.SetPositionAndRotation(next, Quaternion.LookRotation(away2D, Vector3.up));
    }

    private void ShowNotice(string message)
    {
        text.text = message;
        ShowInFront(MessageDistance, 0f);
        textUntil = Time.time + NoticeSeconds;
    }

    private void ShowInFront(float distance, float aboveEyes)
    {
        text.gameObject.SetActive(true);
        if (!player.TryGetHead(out Vector3 head, out Vector3 facing)) return;
        text.transform.SetPositionAndRotation(head + facing * distance + Vector3.up * aboveEyes, Quaternion.LookRotation(facing, Vector3.up));
    }

    private void HideText()
    {
        text.gameObject.SetActive(false);
        textUntil = float.PositiveInfinity;
    }

    private static PlaySide SideFrom(SideSelection side)
    {
        switch (side)
        {
            case SideSelection.Left: return PlaySide.Left;
            case SideSelection.Right: return PlaySide.Right;
            case SideSelection.Both: return PlaySide.Both;
            default: throw new ArgumentOutOfRangeException(nameof(side), side, null);
        }
    }

    private static Difficulty DifficultyFrom(DifficultyLevel level)
    {
        switch (level)
        {
            case DifficultyLevel.Easy: return Difficulty.Easy;
            case DifficultyLevel.Medium: return Difficulty.Medium;
            case DifficultyLevel.Hard: return Difficulty.Hard;
            default: throw new ArgumentOutOfRangeException(nameof(level), level, null);
        }
    }
}
