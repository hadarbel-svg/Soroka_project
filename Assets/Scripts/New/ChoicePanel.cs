using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The screens around a layout: a title with some lines, up to five wide buttons, and a row of three small ones.
/// It fills the same MenuPanel as the other menus, so there is never more than one menu.
/// </summary>
public class ChoicePanel : MonoBehaviour
{
    public const int MaxRows = 5;

    private const float Width = 1000f;
    private const float Edge = 40f;
    private const float Inside = Width - 2 * Edge;
    private const float LinesTop = 130f;
    private const float LineHeight = 34f;
    private const float RowHeight = 74f;
    private const float TallRowHeight = 96f;
    private const float Gap = 12f;
    private const float BottomHeight = 64f;
    private const int LettersPerLine = 90;

    [SerializeField] private MenuPanel panel;

    /// <summary>Shows a screen, in place of the one that was open.</summary>
    /// <param name="text">Lines below the title. May be empty.</param>
    /// <param name="notice">Yellow lines below the text, for warnings and results. May be empty.</param>
    /// <param name="choices">At most MaxRows. Null entries are skipped.</param>
    public void Show(string title, string text, string notice, IEnumerable<Choice> choices,
        Choice left = null, Choice middle = null, Choice right = null)
    {
        var rows = new List<Choice>();
        float rowsHeight = 0f;
        foreach (Choice choice in choices)
        {
            if (choice == null) continue;
            rows.Add(choice);
            rowsHeight += HeightOf(choice) + Gap;
        }

        float textHeight = HeightOf(text), noticeHeight = HeightOf(notice);
        float firstRow = LinesTop + textHeight + noticeHeight + 24f;
        float bottom = firstRow + rowsHeight + 14f;
        bool hasBottom = left != null || middle != null || right != null;

        panel.Show(null, Width, hasBottom ? bottom + BottomHeight + Edge : firstRow + rowsHeight - Gap + Edge, page =>
        {
            page.Header(Width, GameMenus.Above, title, "");
            page.Text(Edge, LinesTop, Inside, textHeight, text, 22f, MenuLook.Muted);
            page.Text(Edge, LinesTop + textHeight, Inside, noticeHeight, notice, 22f, MenuLook.Warning, true);

            float y = firstRow;
            foreach (Choice row in rows)
            {
                float height = HeightOf(row);
                if (row.Explanation.Length > 0) page.BigButton(Edge, y, Inside, height, row.Label, row.Explanation, row.OnPress);
                else page.Button(Edge, y, Inside, height, row.Label, row.OnPress, row.Look);
                y += height + Gap;
            }

            float width = (Inside - 2 * Gap) / 3f;
            AddSmall(page, left, 0, width);
            AddSmall(page, middle, 1, width);
            AddSmall(page, right, 2, width);
        });

        void AddSmall(MenuPage page, Choice choice, int place, float width)
        {
            if (choice != null) page.Button(Edge + place * (width + Gap), bottom, width, BottomHeight, choice.Label, choice.OnPress, choice.Look);
        }
    }

    public void Hide() => panel.Hide();

    private static float HeightOf(Choice row) => row.Explanation.Length > 0 ? TallRowHeight : RowHeight;

    private static float HeightOf(string lines) => string.IsNullOrEmpty(lines) ? 0f : MenuPage.LineCount(lines, LettersPerLine) * LineHeight;
}

/// <summary>What one button says and does.</summary>
public sealed class Choice
{
    public readonly string Label;
    public readonly Action OnPress;
    public readonly ButtonLook Look;
    /// <summary>A second line on the button. May be empty.</summary>
    public readonly string Explanation;

    public bool IsChosen => Look == ButtonLook.Chosen;

    public Choice(string label, Action onPress, bool isChosen = false)
        : this(label, onPress, isChosen ? ButtonLook.Chosen : ButtonLook.Normal) { }

    public Choice(string label, Action onPress, ButtonLook look, string explanation = "")
    {
        Label = label;
        OnPress = onPress;
        Look = look;
        Explanation = explanation;
    }
}
