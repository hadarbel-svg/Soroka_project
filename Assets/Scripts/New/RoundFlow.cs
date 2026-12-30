using Soroka.Core;
using Soroka.Quest;
using UnityEngine;

/// <summary>What a mode decides itself. Everything else about a round is the same for all modes and is in RoundFlow.</summary>
public interface IRoundMode
{
    /// <summary>The coin order. Shown before the round, during the countdown and in the first seconds of the round. May be empty.</summary>
    string PatientNote { get; }

    /// <summary>Extra lines for the "raise a hand" message. May be empty.</summary>
    string ClinicianNote { get; }

    bool HasSafeArea { get; }

    /// <summary>The round ended and is saved. The mode shows the summary, with its own buttons.</summary>
    void ShowAfterRound(RoundSummary round);

    /// <summary>Called on every frame until the round starts. While it returns true, the countdown does not run.</summary>
    /// <param name="start">Where the patient is now, relative to the room anchor.</param>
    /// <param name="reason">Shown to the patient, with what to do about it.</param>
    bool MustWait(StartPlace start, out string reason, out string whatToDo);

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
/// the score panel, and ending a round.
/// </summary>
public class RoundFlow : MonoBehaviour
{
    private enum Stage { Menu, WaitingForPatient, Playing }

    private const float NoticeSeconds = 4f;
    private const float NoteSeconds = 6f;
    private const float OrderSeconds = 5f;
    private const float HoldToStopSeconds = 2f;

    [SerializeField] private SessionManager sessionManager;
    [SerializeField] private SessionLogging logging;
    [SerializeField] private QuestPlayer player;
    [SerializeField] private QuestRoom room;
    [SerializeField] private MessageScreen message;
    [SerializeField] private ScorePanel score;
    [SerializeField] private GameMenus menus;

    private readonly ReadyCheck ready = new ReadyCheck();
    private Stage stage = Stage.Menu;
    private IRoundMode mode;
    private float messageUntil = float.PositiveInfinity;
    private float noteUntil;
    private string note = "";
    private float orderUntil;
    private string order = "";
    private bool stopWasReleased;
    private float stopHeldSince = float.PositiveInfinity;

    /// <summary>True from the hand-over until the menu is back.</summary>
    public bool IsBusy => stage != Stage.Menu;

    public bool IsWaitingForPatient => stage == Stage.WaitingForPatient;
    public bool IsCountingDown => ready.IsCountingDown;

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
        messageUntil = float.PositiveInfinity;
        // The clinician may still hold B from finishing the layout. That must not stop the round.
        stopWasReleased = false;
        stopHeldSince = float.PositiveInfinity;
    }

    /// <summary>Where the person with the headset stands now. Read the room first. False when the headset does not know it yet.</summary>
    public bool TryGetStartPlace(out StartPlace start)
    {
        bool found = player.TryGetHead(out Vector3 head, out Vector3 facing);
        start = room.ToStartPlace(head, facing);
        return found;
    }

    /// <summary>Goes back from the hand-over to the mode's own screen, before the round started.</summary>
    public void CancelHandOver()
    {
        if (!IsWaitingForPatient) return;
        LeaveHandOver("");
    }

    /// <summary>Called by GameMenus whenever someone goes back to a menu. A running round is saved.</summary>
    public void Stop()
    {
        if (stage == Stage.Menu) return;
        stage = Stage.Menu; // First, so that OnRoundEnded does not show the summary.
        sessionManager.EndRound(RoundEndReason.EndButton);
        score.Hide();
        HideMessage();
    }

    /// <summary>Shows a message for a few seconds.</summary>
    public void ShowNotice(string title, string explanation = "")
    {
        message.Show(title, explanation);
        messageUntil = Time.time + NoticeSeconds;
    }

    // After Update, so the head and hands already have this frame's positions.
    private void LateUpdate()
    {
        if (HandleStopButton()) return;

        if (stage == Stage.WaitingForPatient) WaitForPatient();
        else if (stage == Stage.Playing) RemoveOldNotes();

        if (Time.time >= messageUntil) HideMessage();
    }

    private void RemoveOldNotes()
    {
        bool noteIsOld = note.Length > 0 && Time.time >= noteUntil;
        bool orderIsOld = order.Length > 0 && Time.time >= orderUntil;
        if (!noteIsOld && !orderIsOld) return;

        if (noteIsOld) note = "";
        if (orderIsOld) order = "";
        ShowScore();
    }

    private void OnApplicationPause(bool isPaused)
    {
        // Taking the headset off pauses the app, so LateUpdate may never see that it was off.
        if (isPaused) ready.Restart();
    }

    /// <summary>
    /// Y on the left or B on the right controller, held for 2 seconds, ends and saves the round.
    /// This is the clinician's way, next to the End button of the score panel. Returns true while the button is held.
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
            if (stage == Stage.Playing) HideMessage();
            return false;
        }

        if (!wasHeld)
        {
            stopHeldSince = Time.time;
            ready.Restart();
            message.Show("Keep holding to stop the round...");
        }

        if (Time.time - stopHeldSince >= HoldToStopSeconds)
        {
            stopHeldSince = float.PositiveInfinity;
            if (stage == Stage.Playing) EndRound();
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
        if (hasHead && mode.MustWait(room.ToStartPlace(head, facing), out string reason, out string whatToDo))
        {
            ready.Restart();
            message.Show(reason, whatToDo);
            return;
        }

        bool begin = ready.Update(player.IsHeadsetWorn, player.IsBareHandRaised(), head, now);

        if (ready.IsCountingDown) message.ShowCountdown(ready.SecondsLeft(now), mode.PatientNote);
        else if (ready.MustLowerHands) message.Show("Lower both hands first, then raise one");
        else message.ShowStart(mode.PatientNote, mode.ClinicianNote,
            mode.HasSafeArea ? "" : "No safety boundary was found. Objects can appear anywhere in the scanned room.");

        if (begin) Begin();
    }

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

        config.participantId = menus.Choices.PatientCode;
        note = newNote;
        noteUntil = Time.time + NoteSeconds;
        order = mode.PatientNote;
        orderUntil = Time.time + OrderSeconds;

        HideMessage();
        stage = Stage.Playing;
        if (!sessionManager.StartRound(config, environment)) LeaveHandOver("The round could not start. See the device log.");
    }

    private void LeaveHandOver(string problem)
    {
        stage = Stage.Menu;
        score.Hide();
        HideMessage();
        mode.ReturnFromHandOver(problem);
    }

    private void OnEvent(SessionEvent e)
    {
        if (stage == Stage.Playing && e.Type != SessionEventType.RoundEnd) ShowScore();
    }

    private void OnRoundEnded(RoundSummary round)
    {
        if (stage != Stage.Playing || round.EndReason == RoundEndReason.AppClosed) return;

        stage = Stage.Menu;
        score.Hide();
        HideMessage();
        mode.ShowAfterRound(round);
    }

    private void ShowScore() => score.Show(sessionManager.Round, order, note, EndRound);

    private void EndRound() => sessionManager.EndRound(RoundEndReason.EndButton);

    private void HideMessage()
    {
        message.Hide();
        messageUntil = float.PositiveInfinity;
    }
}
