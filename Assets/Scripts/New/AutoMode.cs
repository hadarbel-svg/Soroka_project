using Soroka.Core;
using Soroka.Quest;
using UnityEngine;

/// <summary>
/// The automatic mode: takes the choices from the menu and lets AutoGenerator choose the objects.
/// RoundFlow does the rest.
/// </summary>
public class AutoMode : MonoBehaviour, IRoundMode
{
    [SerializeField] private RoundFlow flow;
    [SerializeField] private ObjectSpawner spawner;
    [SerializeField] private QuestRoom room;
    [SerializeField] private GameMenus menus;

    private SessionConfig chosen;

    public string PatientNote => "";
    public string ClinicianNote => "";
    public bool HasSafeArea { get; private set; }

    /// <summary>The Start button of the Automatic menu.</summary>
    public void PressStart()
    {
        if (flow.IsBusy) return;

        chosen = menus.Choices.ToAutoConfig();
        if (chosen.coinCount < 1)
        {
            menus.GoToAuto("Choose at least 1 coin.");
            return;
        }
        if (!room.TryRead(out RoomShape shape))
        {
            menus.GoToAuto(QuestRoom.NoScanMessage);
            return;
        }

        HasSafeArea = shape.HasSafeArea;
        menus.Hide();
        flow.HandOver(this);
    }

    // The objects are chosen when the round starts, always away from the patient.
    public bool IsPatientTooClose(StartPlace start) => false;

    public bool TryPrepare(RoomShape shape, StartPlace start, out SessionConfig config, out EnvironmentData environment,
        out string note, out string problem)
    {
        config = chosen;
        note = "";
        problem = "";

        var generator = new AutoGenerator(shape, spawner.FootprintOf, new System.Random());
        environment = generator.Generate(config, start, room.RoomId);
        if (environment.CountOf(RehabObjectType.Coin) == 0)
        {
            problem = "There is no space for coins here.\nMove to a more open place, or choose Both sides.";
            return false;
        }

        int asked = config.coinCount + config.virusCount + config.chairCount;
        int placed = environment.objects.Count;
        if (placed < asked) note = $"Placed {placed} of {asked} objects";
        return true;
    }

    public bool HasOwnMenus => false;

    // Never called, because Auto has no menus of its own.
    public void ShowAfterRound(string result) { }

    public void ReturnFromHandOver(string problem) => menus.GoToAuto(problem);
}
