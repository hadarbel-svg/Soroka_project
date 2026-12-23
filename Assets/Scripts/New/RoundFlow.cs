using Soroka.Core;
using Soroka.Quest;
using TMPro;
using UnityEngine;

/// <summary>What a mode decides itself. Everything else about a round is the same for all modes and is in RoundFlow.</summary>
public interface IRoundMode
{
    /// <summary>Extra lines for the "raise a hand" message. May be empty.</summary>
    string PatientNote { get; }
    string ClinicianNote { get; }

    bool HasSafeArea { get; }

    /// <summary>
    /// True: the mode shows its own menu after a round and when the hand-over is stopped.
    /// False: RoundFlow shows the result and goes to the main menu.
    /// </summary>
    bool HasOwnMenus { get; }

    /// <summary>Only for modes with their own menus: the round ended and is saved.</summary>
    void ShowAfterRound(string result);

    /// <summary>Called on every frame until the round starts. While it returns true, the countdown does not run.</summary>
    /// <param name="start">Where the patient is now, relative to the room anchor.</param>
    bool IsPatientTooClose(StartPlace start);

    /// <summary>Gives the settings and objects of the round. Returns false with a readable problem when it cannot start.</summary>
    /// <param name="note">Shown under the score for a few seconds. May be empty.</param>
    bool TryPrepare(RoomShape shape, StartPlace start, out SessionConfig config, out EnvironmentData environment,
        out string note, out string problem);

    /// <summary>The round did not start, so the mode must show its own screen again.</summary>
    /// <param name="problem">Why, to show to the clinician. May be empty.</param>
    void ReturnFromHandOver(string problem);
}

/// <summary>
/// Everything around a round that all modes share: handing over the headset, the countdown,
/// the score line, the result, and the button that stops a round. Simple messages until the new screens (migration step 7).
/// </summary>
public class RoundFlow : MonoBehaviour
{
    private enum Stage { Menu, WaitingForPatient, Playing, ShowingResult }

    private const float ResultSeconds = 4f;
    private const float NoticeSeconds = 4f;
    private const float NoteSeconds = 6f;
    private const float HoldToStopSeconds = 2f;

    // How far in front of the eyes, and how much above them, the text appears. In metres.
    private const float MessageDistance = 1.5f;
    private const float ScoreDistance = 1.5f;
    private const float ScoreAboveEyes = 0.2f;

    private const float ScoreMayLag = 0.8f;

    [SerializeField] private SessionManager sessionManager;
    [SerializeField] private SessionLogging logging;
    [SerializeField] private QuestPlayer player;
    [SerializeField] private QuestRoom room;
    [SerializeField] private TextMeshPro text;
    [SerializeField] private MenuController menu;

    private readonly ReadyCheck ready = new ReadyCheck();
    private Stage stage = Stage.Menu;
    private IRoundMode mode;
    private float textUntil = float.PositiveInfinity;
    private float noteUntil;
    private string note = "";
    private TextInView score;
    private bool stopWasReleased;
    private float stopHeldSince = float.PositiveInfinity;

    /// <summary>True from the hand-over until the menu is back.</summary>
    public bool IsBusy => stage != Stage.Menu;

    public bool IsWaitingForPatient => stage == Stage.WaitingForPatient;
    public bool IsCountingDown => ready.IsCountingDown;

    private void Awake()
    {
        score = new TextInView(text.transform, player, ScoreDistance, 0f, ScoreAboveEyes, ScoreMayLag);
        HideText();
    }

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

    /// <summary>Asks to hand over the headset. The round begins when the patient is ready.</summary>
    public void HandOver(IRoundMode newMode)
    {
        if (IsBusy) return;
        mode = newMode;
        ready.Restart();
        stage = Stage.WaitingForPatient;
        textUntil = float.PositiveInfinity;
        // The clinician may still hold B from finishing the layout. That must not stop the round.
        stopWasReleased = false;
        stopHeldSince = float.PositiveInfinity;
    }

    /// <summary>Goes back from the hand-over to the mode's own screen, before the round started.</summary>
    public void CancelHandOver()
    {
        if (!IsWaitingForPatient) return;
        LeaveHandOver("");
    }

    /// <summary>Called by MenuController whenever someone goes back to a menu. A running round is saved.</summary>
    public void Stop()
    {
        if (stage == Stage.Menu) return;
        stage = Stage.Menu; // First, so that OnRoundEnded does not show a result.
        sessionManager.EndRound(RoundEndReason.EndButton);
        HideText();
    }

    /// <summary>Shows a message for a few seconds.</summary>
    public void ShowNotice(string message)
    {
        text.text = message;
        ShowInFront();
        textUntil = Time.time + NoticeSeconds;
    }

    // After Update, so the head and hands already have this frame's positions.
    private void LateUpdate()
    {
        if (HandleStopButton()) return;

        if (stage == Stage.WaitingForPatient) WaitForPatient();
        else if (stage == Stage.Playing)
        {
            if (note.Length > 0 && Time.time >= noteUntil)
            {
                note = "";
                ShowScore();
            }
            score.Follow();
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
        bool down = IsTopButtonDown(OVRInput.Controller.LTouch) || IsTopButtonDown(OVRInput.Controller.RTouch);
        if (!down) stopWasReleased = true;

        bool held = down && stopWasReleased && (stage == Stage.WaitingForPatient || stage == Stage.Playing);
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
        ShowInFront();

        if (Time.time - stopHeldSince >= HoldToStopSeconds)
        {
            stopHeldSince = float.PositiveInfinity;
            if (!mode.HasOwnMenus) menu.ResetAndGoToMainMenu(); // This also calls Stop.
            else if (stage == Stage.Playing) sessionManager.EndRound(RoundEndReason.EndButton);
            else CancelHandOver();
        }
        return true;
    }

    // Asked for one controller, Meta calls its upper button "Two": Y on the left, B on the right.
    private static bool IsTopButtonDown(OVRInput.Controller controller)
        => OVRInput.IsControllerConnected(controller) && OVRInput.Get(OVRInput.Button.Two, controller);

    private void WaitForPatient()
    {
        double now = Time.timeAsDouble;
        bool hasHead = player.TryGetHead(out Vector3 head, out Vector3 facing);
        if (hasHead && mode.IsPatientTooClose(room.ToStartPlace(head, facing)))
        {
            ready.Restart();
            text.text = "Too close to an object.\nStep away from the object you see.";
            ShowInFront();
            return;
        }

        bool begin = ready.Update(player.IsHeadsetWorn, player.IsBareHandRaised(), head, now);

        text.text = ready.IsCountingDown
            ? $"Look straight ahead.\n<size=200%>{ready.SecondsLeft(now)}</size>"
            : ready.MustLowerHands ? "Lower both hands first, then raise one."
            : "Put the controllers down and give the headset to the patient.\n\nPatient: look straight ahead and raise a hand." +
              Line(mode.PatientNote) +
              "\n\n<size=60%>To stop at any time: hold Y or B on a controller for 2 seconds." + Line(mode.ClinicianNote) +
              (mode.HasSafeArea ? "" : "\nNo safety boundary was found. Objects can appear anywhere in the scanned room.") + "</size>";
        ShowInFront();

        if (begin) Begin();
    }

    private static string Line(string extra) => extra.Length > 0 ? "\n" + extra : "";

    private void Begin()
    {
        // Read again, because the clinician may have pressed Start in another room.
        if (!player.TryGetHead(out Vector3 head, out Vector3 facing) || !room.TryRead(out RoomShape shape))
        {
            LeaveHandOver("The room scan was lost. Try again.");
            return;
        }
        if (!mode.TryPrepare(shape, room.ToStartPlace(head, facing), out SessionConfig config, out EnvironmentData environment,
                out string newNote, out string problem))
        {
            LeaveHandOver(problem);
            return;
        }

        note = newNote.Length > 0 ? $"\n<size=60%>{newNote}</size>" : "";
        noteUntil = Time.time + NoteSeconds;

        text.gameObject.SetActive(true);
        score.Place();
        stage = Stage.Playing;
        if (!sessionManager.StartRound(config, environment)) LeaveHandOver("The round could not start. See the device log.");
    }

    private void LeaveHandOver(string problem)
    {
        stage = Stage.Menu;
        HideText();
        mode.ReturnFromHandOver(problem);
    }

    private void OnEvent(SessionEvent e)
    {
        if (stage == Stage.Playing && e.Type != SessionEventType.RoundEnd) ShowScore();
    }

    private void OnRoundEnded(RoundSummary round)
    {
        if (stage != Stage.Playing || round.EndReason == RoundEndReason.AppClosed) return;

        string result = $"Well done!\nFinal score: {round.Score}\nCoins: {round.CoinsCollected} of {round.TotalCoins}";
        if (mode.HasOwnMenus)
        {
            stage = Stage.Menu;
            HideText();
            mode.ShowAfterRound(result);
            return;
        }

        stage = Stage.ShowingResult;
        text.text = result;
        ShowInFront();
        textUntil = Time.time + ResultSeconds;
    }

    private void ShowScore()
        => text.text = $"Score: {sessionManager.Round.Score}   Coins: {sessionManager.Round.CoinsCollected} of {sessionManager.Round.TotalCoins}{note}";

    private void ShowInFront()
    {
        text.gameObject.SetActive(true);
        if (!player.TryGetHead(out Vector3 head, out Vector3 facing)) return;
        text.transform.SetPositionAndRotation(head + facing * MessageDistance, Quaternion.LookRotation(facing, Vector3.up));
    }

    private void HideText()
    {
        text.gameObject.SetActive(false);
        textUntil = float.PositiveInfinity;
    }
}
