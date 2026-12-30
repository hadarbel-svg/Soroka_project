using System;
using System.Collections.Generic;
using Soroka.Core;
using Soroka.Quest;
using UnityEngine;

/// <summary>
/// Preset mode: the list of saved layouts, opened by "Saved layouts" in the main menu.
/// A chosen layout opens in LayoutMenus.
/// </summary>
public class PresetMode : MonoBehaviour
{
    [SerializeField] private RoundFlow flow;
    [SerializeField] private QuestRoom room;
    [SerializeField] private LayoutMenus layouts;
    [SerializeField] private ChoicePanel panel;
    [SerializeField] private GameMenus menus;

    private PresetStore store;
    private List<SavedLayout> saved = new List<SavedLayout>();
    private int unreadable;
    private int page;
    private bool isListOpen;
    private RoomShape shape;
    private LayoutPreview preview;

    private void Awake() => store = new PresetStore(PresetStore.DefaultFolder());

    /// <summary>The "Saved layouts" button of the main menu.</summary>
    public void PressPresets()
    {
        if (isListOpen || layouts.IsOpen || flow.IsBusy) return;
        // The list needs to know which room this is.
        if (!room.TryRead(out _))
        {
            menus.GoToMain(QuestRoom.NoScanMessage);
            return;
        }

        page = 0;
        OpenList("");
    }

    /// <summary>Called by GameMenus whenever someone goes back to a menu.</summary>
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
        if (room.TryRead(out RoomShape now)) shape = now;
        saved = store.LoadAll(out unreadable);
        SavedLayout.SortForRoom(saved, room.RoomId);
        ShowPage(notice);
    }

    private void ShowPage(string notice)
    {
        int pages = Math.Max(1, (saved.Count + ChoicePanel.MaxRows - 1) / ChoicePanel.MaxRows);
        page = Mathf.Clamp(page, 0, pages - 1);

        string text = saved.Count == 0
            ? "Nothing is saved yet. Choose \"Build it yourself\" in the main menu, then save the layout."
            : "The layouts of this room come first.";
        if (pages > 1) text += $" Page {page + 1} of {pages}.";

        var notices = new List<string>();
        if (notice.Length > 0) notices.Add(notice);
        if (unreadable > 0) notices.Add($"Damaged files that could not be read: {unreadable}");

        var choices = new List<Choice>();
        for (int i = page * ChoicePanel.MaxRows; i < saved.Count && choices.Count < ChoicePanel.MaxRows; i++)
        {
            SavedLayout layout = saved[i];
            choices.Add(new Choice(LabelOf(layout), () => Open(layout), ButtonLook.Normal, EventDescriptions.Contents(layout.environment),
                () => ShowPreview(layout)));
        }

        panel.Show("Saved layouts", text, string.Join("\n", notices), choices,
            left: new Choice("<  Main menu", () => menus.GoToMain()), // This also calls Stop.
            middle: page > 0 ? new Choice("Previous page", () => Turn(-1)) : null,
            right: page < pages - 1 ? new Choice("Next page", () => Turn(1)) : null,
            fillSide: saved.Count == 0 ? (Action<MenuPage>)null
                : part => preview = new LayoutPreview(layouts.Spawner, part, ChoicePanel.SideWidth, ChoicePanel.SideHeight));
    }

    /// <summary>Someone points at a layout in the list. The list itself stays as it is, so pressing works as always.</summary>
    private void ShowPreview(SavedLayout layout)
    {
        bool isHere = layout.environment.roomId == room.RoomId;
        StartPlace? person = flow.TryGetStartPlace(out StartPlace place) ? place : (StartPlace?)null;
        preview.Show(layout, isHere ? shape : null, person);
    }

    private void Turn(int pages)
    {
        page += pages;
        ShowPage("");
    }

    private string LabelOf(SavedLayout layout)
    {
        string where = layout.environment.roomId == room.RoomId ? "" : ", other room";
        return $"{layout.Name}   <size=70%>{layout.SavedAtText}{where}</size>";
    }

    private void Open(SavedLayout layout)
    {
        // Read again, because the clinician may have walked to another room.
        if (!room.TryRead(out RoomShape now))
        {
            ShowPage("The room scan was lost. Try again.");
            return;
        }
        isListOpen = false;
        layouts.OpenSaved(now, layout, OpenList);
    }
}
