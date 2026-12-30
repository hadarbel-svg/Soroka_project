using System;
using System.Collections.Generic;
using Soroka.Core;
using Soroka.Quest;
using UnityEngine;

/// <summary>
/// Everything around one open layout, new or loaded: playing, repeating, changing, saving, deleting and leaving it.
/// ManualMode opens a new one and PresetMode a saved one. RoundFlow runs the round.
/// </summary>
public class LayoutMenus : MonoBehaviour, IRoundMode
{
    private enum Stage { Closed, Layout, Building, HandedOver, AfterRound }

    [SerializeField] private RoundFlow flow;
    [SerializeField] private QuestRoom room;
    [SerializeField] private LayoutEditor editor;
    [SerializeField] private ChoicePanel panel;
    [SerializeField] private SummaryScreen summary;
    [SerializeField] private Keyboard keyboard;

    private PresetStore store;
    private Stage stage = Stage.Closed;
    private bool isPreset;
    private Action<string> whenLeft;
    private string roomId;
    private RoundSummary lastRound;
    private bool wasTooClose;

    // The file this layout was loaded from or last saved in. Null when it was never saved.
    private SavedLayout saved;

    private CoinOrder order;
    // Kept while "Any order" is chosen, so that "In order" brings the same list back.
    private CoinOrder orderList;

    public bool IsOpen => stage != Stage.Closed;

    /// <summary>For the sizes of the objects.</summary>
    public ObjectSpawner Spawner => editor.Spawner;

    private bool IsSaved => saved != null && !editor.HasChanges;
    private bool IsFromOtherRoom => saved != null && saved.environment.roomId != roomId;

    private void Awake() => store = new PresetStore(PresetStore.DefaultFolder());

    /// <summary>Starts building an empty layout.</summary>
    /// <param name="left">Called when the clinician leaves the layout.</param>
    public void OpenNew(RoomShape shape, CoinOrder coinOrder, Action<string> left)
    {
        Open(shape, null, coinOrder, left);
        Build();
    }

    /// <summary>Shows a saved layout in the room.</summary>
    /// <param name="left">Called when the clinician leaves the layout, with a message to show. It may be empty.</param>
    public void OpenSaved(RoomShape shape, SavedLayout layout, Action<string> left)
    {
        Open(shape, layout, layout.Order, left);
        ShowLayout();
    }

    private void Open(RoomShape shape, SavedLayout layout, CoinOrder coinOrder, Action<string> left)
    {
        isPreset = layout != null;
        saved = layout;
        whenLeft = left;
        roomId = room.RoomId;
        HasSafeArea = shape.HasSafeArea;
        SetOrder(coinOrder);
        orderList = coinOrder.Matters ? coinOrder : CoinOrder.BiggerFirst;
        editor.Open(shape, layout?.environment);
    }

    /// <summary>Called by GameMenus whenever someone goes back to a menu. Unsaved changes are lost.</summary>
    public void Close()
    {
        if (!IsOpen) return;
        stage = Stage.Closed;
        editor.Close();
        panel.Hide();
        saved = null;
        whenLeft = null;
    }

    private void LateUpdate()
    {
        // A shortcut from the hand-over straight back to building.
        if (stage != Stage.HandedOver || isPreset || !flow.IsWaitingForPatient || flow.IsCountingDown ||
            !OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.RTouch)) return;
        flow.CancelHandOver();
        Build();
    }

    // ---------- The screens ----------

    private void ShowLayout(string notice = "")
    {
        stage = Stage.Layout;
        editor.ShowAll(true);

        string title = saved != null ? saved.Name : "New layout", text = Describe(), notices = Notices(notice);
        Choice play = editor.Builder.HasFittingCoin ? new Choice("Play", Play, ButtonLook.Main) : null;
        if (isPreset)
        {
            panel.Show(title, text, notices,
                new[] { play, SaveChoice(), new Choice("Coin order", () => ShowCoinOrder()), new Choice("Change the objects", Build) },
                left: new Choice("<  Saved layouts", Leave), middle: RenameChoice(), right: new Choice("Delete", AskDelete));
        }
        else
        {
            panel.Show(title, text, notices, new[] { play, SaveChoice(), new Choice("Back to building", Build) },
                left: new Choice("<  Main menu", Leave), middle: RenameChoice());
        }
    }

    public void ShowAfterRound(RoundSummary round)
    {
        lastRound = round;
        ShowAfterRoundAgain("");
    }

    private void ShowAfterRoundAgain(string notice)
    {
        stage = Stage.AfterRound;
        editor.ShowAll(false);
        summary.Show(lastRound, notice, new Choice("Repeat", Play), SaveChoice(), new Choice(isPreset ? "Saved layouts" : "Main menu", Leave));
    }

    /// <summary>Back from a question to the screen that asked it.</summary>
    private void ShowCurrent(string notice = "")
    {
        if (stage == Stage.AfterRound) ShowAfterRoundAgain(notice);
        else ShowLayout(notice);
    }

    private void ShowCoinOrder()
    {
        var choices = new List<Choice>
        {
            new Choice("Any order", () => ChooseOrder(CoinOrder.Any), !order.Matters),
            new Choice("In order", () => ChooseOrder(orderList), order.Matters)
        };
        for (int row = 1; order.Matters && row < order.Sizes.Count; row++)
        {
            int moved = row;
            choices.Add(new Choice($"Move \"{EventDescriptions.SizeText(order.Sizes[row])}\" up", () => ChooseOrder(order.MoveUp(moved))));
        }
        panel.Show("Coin order", OrderText(), "", choices, right: new Choice("Done", () => ShowLayout(), ButtonLook.Main));
    }

    private void ChooseOrder(CoinOrder chosen)
    {
        SetOrder(chosen);
        ShowCoinOrder();
    }

    private void SetOrder(CoinOrder chosen)
    {
        order = chosen;
        if (chosen.Matters) orderList = chosen;
    }

    private string Describe()
    {
        string state = saved == null ? "Not saved yet" : $"Saved {saved.SavedAtText}" + (IsSaved ? "" : ", with changes that are not saved");
        return state + "\n" + EventDescriptions.Contents(editor.Builder.Finish(order, roomId)) + "\n" + OrderText();
    }

    private string Notices(string notice)
    {
        ManualBuilder builder = editor.Builder;
        int all = builder.Objects.Count, fit = builder.FittingCount;
        var lines = new List<string>();
        if (!string.IsNullOrEmpty(notice)) lines.Add(notice);
        if (IsFromOtherRoom) lines.Add("Saved in another room. Objects can be shifted or turned.");
        if (fit < all) lines.Add($"{fit} of {all} objects fit. The red ones are left out.");
        if (!builder.HasFittingCoin) lines.Add("To play, at least 1 coin must fit.");
        return string.Join("\n", lines);
    }

    // Three sizes in the list, also those without a coin, because the list itself can be changed.
    private string OrderText()
    {
        if (!order.Matters) return "Coins in any order";
        var names = new List<string>();
        foreach (ObjectSize size in order.Sizes) names.Add(EventDescriptions.SizeText(size));
        return "Coin order: " + string.Join(", then ", names);
    }

    // ---------- What the buttons do ----------

    private void Build()
    {
        stage = Stage.Building;
        panel.Hide();
        editor.StartBuilding(() => ShowLayout());
    }

    private void Play()
    {
        stage = Stage.HandedOver;
        wasTooClose = false;
        panel.Hide();
        editor.ShowAll(false);

        EnvironmentData round = editor.Builder.FinishForRound(order, roomId);
        PatientNote = order.PatientNote(size => round.objects.Exists(o => o.type == RehabObjectType.Coin && o.size == size));
        flow.HandOver(this);
    }

    /// <summary>Null when there is nothing to save.</summary>
    private Choice SaveChoice() => IsSaved ? null : new Choice("Save this layout", Save);

    private void Save()
    {
        // A layout from another room stays as it is, because it is right for that room.
        if (saved == null || IsFromOtherRoom)
        {
            AskName();
            return;
        }
        panel.Show("Save this layout", $"Replace {saved.Name}, or save this as a new layout?", "", new[]
        {
            new Choice($"Replace {saved.Name}", Replace),
            new Choice("Save as new", AskName)
        }, left: new Choice("<  Back", () => ShowCurrent()));
    }

    private void AskName() => TypeName("Name this layout", store.NextAutomaticName(), SaveNew);

    private void SaveNew(string name)
        => AfterSaving(store.TrySaveNew(editor.Builder.Finish(order, roomId), order, out SavedLayout layout, name), layout);

    /// <summary>The name in grey is used when nothing is typed.</summary>
    private void TypeName(string title, string shadow, Action<string> done)
        => keyboard.Show(new Keyboard.Request
        {
            Title = title,
            Explanation = "Type a name, or press Done to use the name in grey.",
            Shadow = shadow,
            MaxLength = SavedLayout.MaxNameLength,
            Done = done,
            Back = () => ShowCurrent()
        });

    /// <summary>Null for a layout that was never saved.</summary>
    private Choice RenameChoice() => saved == null ? null : new Choice("Rename", () => TypeName("Rename this layout", saved.Name, Rename));

    private void Rename(string name)
    {
        if (name.Length == 0)
        {
            ShowCurrent();
            return;
        }
        if (!store.TryRename(saved, name, out SavedLayout renamed))
        {
            ShowCurrent("The layout could not be renamed.");
            return;
        }
        saved = renamed;
        ShowCurrent($"The name is now {renamed.Name}.");
    }

    private void Replace() => AfterSaving(store.TryReplace(saved, editor.Builder.Finish(order, roomId), order, out SavedLayout layout), layout);

    private void AfterSaving(bool worked, SavedLayout layout)
    {
        if (!worked)
        {
            ShowCurrent("The layout could not be saved.");
            return;
        }
        saved = layout;
        editor.MarkSaved();
        ShowCurrent($"Saved as {layout.Name}.");
    }

    private void AskDelete()
    {
        panel.Show("Delete this layout?", $"{saved.Title}\nAre you sure? This cannot be undone.", "", new[]
        {
            new Choice("Keep it", () => ShowLayout(), ButtonLook.Main),
            new Choice("Delete it", Delete)
        });
    }

    private void Delete()
    {
        string name = saved.Name;
        if (store.TryDelete(saved)) LeaveNow($"{name} was deleted.");
        else ShowLayout("The layout could not be deleted.");
    }

    private void Leave()
    {
        if (IsSaved)
        {
            LeaveNow("");
            return;
        }
        panel.Show("This layout is not saved. Leave?", "If you leave, it is lost.", "", new[]
        {
            new Choice("Stay", () => ShowCurrent(), ButtonLook.Main),
            new Choice("Leave without saving", () => LeaveNow(""))
        });
    }

    private void LeaveNow(string message)
    {
        Action<string> left = whenLeft;
        Close();
        left(message);
    }

    // ---------- The round ----------

    public string PatientNote { get; private set; } = "";
    public string ClinicianNote => isPreset ? "" : "To change the layout: press A before the countdown starts.";
    public bool HasSafeArea { get; private set; }

    public bool MustWait(StartPlace start, out string reason, out string whatToDo)
    {
        reason = "Too close to an object";
        whatToDo = "Step away from the object you see.";
        List<EnvironmentObject> close = editor.Builder.TooCloseTo(start.Head, wasTooClose ? ManualRules.StepAwayExtra : 0f);
        editor.ShowOnly(close);
        wasTooClose = close.Count > 0;
        return wasTooClose;
    }

    public bool TryPrepare(RoomShape shape, StartPlace start, out SessionConfig config, out EnvironmentData environment,
        out string note, out string problem)
    {
        config = null;
        environment = null;
        note = "";
        problem = "";
        if (room.RoomId != roomId)
        {
            problem = "This is not the room where the layout was opened. Go back to that room, or open the layout again here.";
            return false;
        }

        // The furniture or the safety boundary may have changed since the layout was opened.
        editor.UpdateRoom(shape);
        HasSafeArea = shape.HasSafeArea;
        if (!editor.Builder.HasFittingCoin)
        {
            problem = "No coin fits in the room now.";
            return false;
        }

        environment = editor.Builder.FinishForRound(order, roomId);
        int all = editor.Builder.Objects.Count;
        int leftOut = all - environment.objects.Count;
        if (leftOut > 0) note = $"{environment.objects.Count} of {all} objects fit";

        config = new SessionConfig { mode = isPreset ? SessionMode.Preset : SessionMode.Manual, coinOrder = order, objectsLeftOut = leftOut };
        if (isPreset)
        {
            config.layoutName = saved.LogName;
            config.layoutChanged = editor.HasChanges;
            config.layoutFromOtherRoom = IsFromOtherRoom;
        }
        return true;
    }

    public void ReturnFromHandOver(string problem) => ShowLayout(problem);
}
