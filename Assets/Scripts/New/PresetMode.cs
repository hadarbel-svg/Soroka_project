using System;
using System.Collections.Generic;
using Soroka.Core;
using Soroka.Quest;
using UnityEngine;

/// <summary>
/// Preset mode: the list of saved layouts, opened by the Presets button of the main menu.
/// A chosen layout opens in LayoutMenus. It is in this folder, not in Core, because it uses the old menu scripts.
/// </summary>
public class PresetMode : MonoBehaviour
{
    [Header("New core")]
    [SerializeField] private RoundFlow flow;
    [SerializeField] private QuestRoom room;
    [SerializeField] private LayoutMenus layouts;
    [SerializeField] private ChoicePanel panel;

    [Header("Current menus")]
    [SerializeField] private MenuController menu;
    [SerializeField] private GameObject mainMenu;

    private PresetStore store;
    private List<SavedLayout> saved = new List<SavedLayout>();
    private int unreadable;
    private int page;
    private bool isListOpen;

    private void Awake() => store = new PresetStore(PresetStore.DefaultFolder());

    /// <summary>The Presets button of the main menu.</summary>
    public void PressPresets()
    {
        if (isListOpen || layouts.IsOpen || flow.IsBusy) return;
        // The list needs to know which room this is.
        if (!room.TryRead(out _))
        {
            flow.ShowNotice(QuestRoom.NoScanMessage);
            return;
        }

        mainMenu.SetActive(false);
        page = 0;
        OpenList("");
    }

    /// <summary>Called by MenuController whenever someone goes back to a menu.</summary>
    public void Stop()
    {
        if (!isListOpen) return;
        isListOpen = false;
        panel.Hide();
    }

    /// <summary>Reads the files again, so the list is right after saving or deleting.</summary>
    private void OpenList(string notice)
    {
        isListOpen = true;
        saved = store.LoadAll(out unreadable);
        SavedLayout.SortForRoom(saved, room.RoomId);
        ShowPage(notice);
    }

    private void ShowPage(string notice)
    {
        int pages = Math.Max(1, (saved.Count + ChoicePanel.MaxRows - 1) / ChoicePanel.MaxRows);
        page = Mathf.Clamp(page, 0, pages - 1);

        string text = "<b>Saved layouts</b>";
        if (pages > 1) text += $"\nPage {page + 1} of {pages}";
        if (saved.Count == 0) text += "\nNothing is saved yet. Build a layout in Manual mode and save it.";
        if (unreadable > 0) text += $"\n<color=yellow>Damaged files that could not be read: {unreadable}</color>";
        if (notice.Length > 0) text += $"\n<b>{notice}</b>";

        var choices = new List<Choice>();
        for (int i = page * ChoicePanel.MaxRows; i < saved.Count && choices.Count < ChoicePanel.MaxRows; i++)
        {
            SavedLayout layout = saved[i];
            choices.Add(new Choice(LabelOf(layout), () => Open(layout)));
        }

        panel.Show(text, choices,
            left: page > 0 ? new Choice("Previous", () => Turn(-1)) : null,
            middle: page < pages - 1 ? new Choice("Next", () => Turn(1)) : null,
            right: new Choice("Main menu", menu.ResetAndGoToMainMenu)); // This also calls Stop.
    }

    private void Turn(int pages)
    {
        page += pages;
        ShowPage("");
    }

    private string LabelOf(SavedLayout layout)
    {
        string where = layout.environment.roomId == room.RoomId ? "" : " (other room)";
        return $"{layout.Title}{where}\n<size=70%>{EventDescriptions.Contents(layout.environment)}</size>";
    }

    private void Open(SavedLayout layout)
    {
        // Read again, because the clinician may have walked to another room.
        if (!room.TryRead(out RoomShape shape))
        {
            ShowPage("The room scan was lost. Try again.");
            return;
        }
        isListOpen = false;
        layouts.OpenSaved(shape, layout, OpenList);
    }
}
