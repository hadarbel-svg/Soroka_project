using System;
using Soroka.Core;
using Soroka.Quest;
using UnityEngine;

/// <summary>
/// Auto mode on the new core: reads the current settings menu and lets AutoGenerator choose the objects.
/// RoundFlow does the rest. It is in this folder, not in Core, because it uses the old menu scripts.
/// </summary>
public class AutoMode : MonoBehaviour, IRoundMode
{
    [Header("New core")]
    [SerializeField] private RoundFlow flow;
    [SerializeField] private ObjectSpawner spawner;
    [SerializeField] private QuestRoom room;

    [Header("Current menus")]
    [Tooltip("Still remembers the chosen side and difficulty. It no longer runs the game.")]
    [SerializeField] private SpawnerManager oldSettings;
    [SerializeField] private RowCounterController coins;
    [SerializeField] private RowCounterController viruses;
    [SerializeField] private RowCounterController chairs;
    [SerializeField] private MenuController menu;
    [SerializeField] private GameObject mainMenu;
    [SerializeField] private GameObject settingsMenu;

    private SessionConfig chosen;

    public string PatientNote => "";
    public string ClinicianNote => "";
    public bool HasSafeArea { get; private set; }

    /// <summary>The Start button of the Auto settings menu.</summary>
    public void PressStart()
    {
        if (flow.IsBusy) return;

        chosen = ReadMenus();
        if (chosen.coinCount < 1)
        {
            flow.ShowNotice("Choose at least 1 coin.");
            return;
        }
        if (!room.TryRead(out RoomShape shape))
        {
            flow.ShowNotice(QuestRoom.NoScanMessage);
            return;
        }

        HasSafeArea = shape.HasSafeArea;
        mainMenu.SetActive(false);
        settingsMenu.SetActive(false);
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

    public void ReturnFromHandOver(string problem)
    {
        menu.GoToAutoSettings();
        if (problem.Length > 0) flow.ShowNotice(problem);
    }

    private SessionConfig ReadMenus() => new SessionConfig
    {
        mode = SessionMode.Auto,
        side = SideFrom(oldSettings.currentSide),
        difficulty = DifficultyFrom(oldSettings.currentDifficulty),
        coinCount = coins.currentNumber,
        virusCount = viruses.currentNumber,
        chairCount = chairs.currentNumber
    };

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
