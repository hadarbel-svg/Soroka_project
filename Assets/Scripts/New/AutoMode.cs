using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Soroka.Core;
using Soroka.Quest;
using UnityEngine;

/// <summary>
/// The automatic mode: takes the choices from the menu and lets AutoGenerator choose the objects.
/// RoundFlow does the rest.
/// </summary>
public class AutoMode : MonoBehaviour, IRoundMode
{
    private const string NoSpaceMessage = "There is no space for coins here.\nMove to a more open place, or choose Both sides.";
    private const float SpaceCheckSeconds = 0.5f;

    [SerializeField] private RoundFlow flow;
    [SerializeField] private ObjectSpawner spawner;
    [SerializeField] private QuestRoom room;
    [SerializeField] private GameMenus menus;
    [SerializeField] private SummaryScreen summary;

    private SessionConfig chosen;
    private int lastCheck;
    private bool noSpaceForCoins;
    private bool isCheckingForCoins;
    private float nextCoinCheck;

    public string PatientNote { get; private set; } = "";
    public string ClinicianNote => "";
    public bool HasSafeArea { get; private set; }

    /// <summary>The Start button of the Automatic menu, and Repeat after a round. Every round gets new places.</summary>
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

        if (flow.TryGetStartPlace(out StartPlace start) && !NewGenerator(shape, MeasureFootprints()).HasSpaceForCoin(chosen, start))
        {
            menus.GoToAuto(NoSpaceMessage);
            return;
        }

        noSpaceForCoins = false;
        HasSafeArea = shape.HasSafeArea;
        Dictionary<ObjectSize, int> coins = DifficultyRules.For(chosen.difficulty).SplitCoins(chosen.coinCount);
        PatientNote = chosen.coinOrder.PatientNote(coins.ContainsKey);
        menus.Hide();
        flow.HandOver(this);
    }

    /// <summary>
    /// Tries the settings in this room, from where the person stands now. Works in the background, so the menu does not stop.
    /// </summary>
    /// <param name="whenDone">Gets a warning when not everything fits, or an empty text. Not called when a newer check has started.</param>
    public async void CheckSpace(SessionConfig config, Action<string> whenDone)
    {
        int check = ++lastCheck;
        if (flow.IsBusy || !room.TryRead(out RoomShape shape) || !flow.TryGetStartPlace(out StartPlace start))
        {
            whenDone("");
            return;
        }

        // Unity objects can only be read here, not in the background.
        Func<RehabObjectType, ObjectSize, float> footprintOf = MeasureFootprints();
        string warning = await Task.Run(() => EventDescriptions.DoesNotFit(config, NewGenerator(shape, footprintOf).Generate(config, start, "")));
        if (check == lastCheck) whenDone(warning);
    }

    /// <summary>For checks only. Always uses the same random numbers, so the same settings give the same answer.</summary>
    private static AutoGenerator NewGenerator(RoomShape shape, Func<RehabObjectType, ObjectSize, float> footprintOf)
        => new AutoGenerator(shape, footprintOf, new System.Random(1));

    private Func<RehabObjectType, ObjectSize, float> MeasureFootprints()
    {
        var coins = new Dictionary<ObjectSize, float>();
        foreach (ObjectSize size in CoinOrder.BiggerFirst.Sizes) coins[size] = spawner.FootprintOf(RehabObjectType.Coin, size);
        float virus = spawner.FootprintOf(RehabObjectType.Virus, ObjectSize.None);
        float chair = spawner.FootprintOf(RehabObjectType.Chair, ObjectSize.None);
        return (type, size) => type == RehabObjectType.Coin ? coins[size] : type == RehabObjectType.Virus ? virus : chair;
    }

    /// <summary>
    /// The patient may stand somewhere else, or look another way, than the clinician who pressed Start.
    /// So this looks twice a second if there is still space for coins, also during the countdown.
    /// </summary>
    public bool MustWait(StartPlace start, out string reason, out string whatToDo)
    {
        if (!isCheckingForCoins && Time.time >= nextCoinCheck) CheckForCoins();
        reason = "No space for coins here";
        whatToDo = (chosen.side == PlaySide.Both ? "Move to a more open place" : "Look another way or move")
            + ". To go back to the menu, hold Y or B.";
        return noSpaceForCoins;
    }

    private async void CheckForCoins()
    {
        nextCoinCheck = Time.time + SpaceCheckSeconds;
        // Reading the room can move its anchor, so the starting place comes after it.
        if (!room.TryRead(out RoomShape shape) || !flow.TryGetStartPlace(out StartPlace start)) return;

        SessionConfig config = chosen;
        Func<RehabObjectType, ObjectSize, float> footprintOf = MeasureFootprints();
        isCheckingForCoins = true;
        try
        {
            bool hasSpace = await Task.Run(() => NewGenerator(shape, footprintOf).HasSpaceForCoin(config, start));
            // An answer from before a new Start does not count.
            if (config == chosen) noSpaceForCoins = !hasSpace;
        }
        finally
        {
            isCheckingForCoins = false;
        }
    }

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
            problem = NoSpaceMessage;
            return false;
        }

        int asked = config.coinCount + config.virusCount + config.chairCount;
        int placed = environment.objects.Count;
        if (placed < asked) note = $"Placed {placed} of {asked} objects";
        return true;
    }

    public void ShowAfterRound(RoundSummary round)
        => summary.Show(round, "",
            new Choice("Repeat", PressStart),
            new Choice("Change settings", () => menus.GoToAuto()),
            new Choice("Main menu", () => menus.GoToMain()));

    public void ReturnFromHandOver(string problem) => menus.GoToAuto(problem);
}
