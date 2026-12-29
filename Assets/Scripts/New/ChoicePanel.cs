using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// The screens around a layout: a text, up to five wide buttons, and a row of three small ones.
/// It fills the same MenuPanel as the other menus, so there is never more than one menu.
/// </summary>
public class ChoicePanel : MonoBehaviour
{
    public const int MaxRows = 5;

    private const float Width = 900f;
    private const float Edge = 40f;
    private const float Inside = Width - 2 * Edge;
    private const float LineHeight = 36f;
    private const float RowHeight = 78f;
    private const float RowGap = 12f;
    private const float BottomHeight = 62f;
    private const int LettersPerLine = 62;

    [SerializeField] private MenuPanel panel;

    /// <summary>Shows a screen, in place of the one that was open.</summary>
    /// <param name="choices">At most MaxRows. Null entries are skipped.</param>
    public void Show(string text, IEnumerable<Choice> choices, Choice left = null, Choice middle = null, Choice right = null)
    {
        var rows = new List<Choice>();
        foreach (Choice choice in choices)
        {
            if (choice != null) rows.Add(choice);
        }

        float textHeight = LineCount(text) * LineHeight;
        float firstRow = Edge + textHeight + 20f;
        float bottom = firstRow + rows.Count * (RowHeight + RowGap) + 10f;

        panel.Show(null, Width, bottom + BottomHeight + Edge, page =>
        {
            page.Text(Edge, Edge, Inside, textHeight, text, 25f, MenuLook.Ink);
            for (int i = 0; i < rows.Count; i++) AddButton(page, rows[i], Edge, firstRow + i * (RowHeight + RowGap), Inside, RowHeight);

            float width = (Inside - 2 * RowGap) / 3f;
            AddButton(page, left, Edge, bottom, width, BottomHeight);
            AddButton(page, middle, Edge + width + RowGap, bottom, width, BottomHeight);
            AddButton(page, right, Edge + 2 * (width + RowGap), bottom, width, BottomHeight);
        });
    }

    public void Hide() => panel.Hide();

    private static void AddButton(MenuPage page, Choice choice, float x, float y, float width, float height)
    {
        if (choice != null) page.Button(x, y, width, height, choice.Label, choice.OnPress, choice.IsChosen ? ButtonLook.Chosen : ButtonLook.Normal);
    }

    /// <summary>About how many lines the text needs. A text that is still too long becomes a little smaller by itself.</summary>
    private static int LineCount(string text)
    {
        int lines = 0;
        foreach (string line in Regex.Replace(text, "<.*?>", "").Split('\n')) lines += 1 + line.Length / LettersPerLine;
        return lines;
    }
}

/// <summary>What one button says and does.</summary>
public sealed class Choice
{
    public readonly string Label;
    public readonly Action OnPress;
    public readonly bool IsChosen;

    public Choice(string label, Action onPress, bool isChosen = false)
    {
        Label = label;
        OnPress = onPress;
        IsChosen = isChosen;
    }
}
