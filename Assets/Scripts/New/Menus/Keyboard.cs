using System;
using TMPro;
using UnityEngine;

/// <summary>The screen for typing a patient code or a layout name, in the panel of the menus. For hands and controllers.</summary>
public class Keyboard : MonoBehaviour
{
    private const float Width = 1100f;
    private const float Edge = 45f;
    private const float KeyWidth = 92f;
    private const float KeyHeight = 76f;
    private const float Gap = 10f;
    private const float Inside = 10 * KeyWidth + 9 * Gap;

    private static readonly string[] Rows = { "1234567890", "QWERTYUIOP", "ASDFGHJKL-", "ZXCVBNM" };

    [SerializeField] private MenuPanel panel;

    private Request request;
    private string typed;
    private TextMeshProUGUI field;
    private TextMeshProUGUI hint;

    /// <summary>What to type, and what happens then.</summary>
    public sealed class Request
    {
        public string Title = "";
        public string Explanation = "";
        /// <summary>Already typed when the keyboard opens.</summary>
        public string Text = "";
        /// <summary>Shown in grey while nothing is typed. The first key replaces it.</summary>
        public string Shadow = "";
        public int MaxLength;
        /// <summary>False: only the first letter is a capital.</summary>
        public bool AllCapitals;
        /// <summary>A line below the text that depends on what is typed. May be null.</summary>
        public Func<string, string> Hint;
        /// <summary>Gets the text without spaces around it. Empty when nothing was typed.</summary>
        public Action<string> Done;
        public Action Back;
    }

    public void Show(Request newRequest)
    {
        request = newRequest;
        typed = request.Text;

        const float firstRow = 296f, bottom = firstRow + 4 * (KeyHeight + Gap) + 8f;
        panel.Show(null, Width, bottom + KeyHeight + Edge, page =>
        {
            page.Text(Edge, 28f, Inside, 50f, request.Title, 36f, MenuLook.Ink, true);
            page.Text(Edge, 86f, Inside, 32f, request.Explanation, 21f, MenuLook.Muted);
            page.Box(Edge, 136f, Inside, 92f, MenuLook.Card);
            field = page.Text(Edge + 28f, 136f, Inside - 56f, 92f, "", 42f, MenuLook.Ink, true, TextAlignmentOptions.Left);
            hint = page.Text(Edge, 240f, Inside, 40f, "", 21f, MenuLook.Warning, true);

            for (int row = 0; row < Rows.Length; row++)
            {
                for (int i = 0; i < Rows[row].Length; i++)
                {
                    char key = Rows[row][i];
                    page.Button(Edge + i * (KeyWidth + Gap), firstRow + row * (KeyHeight + Gap), KeyWidth, KeyHeight, key.ToString(), () => Type(key));
                }
            }

            // Next to the 7 letters of the last row.
            float x = Edge + 7 * (KeyWidth + Gap), y = firstRow + 3 * (KeyHeight + Gap);
            float wide = (Inside - 7 * (KeyWidth + Gap) - Gap) / 2f;
            page.Button(x, y, wide, KeyHeight, "Delete", DeleteLast);
            page.Button(x + wide + Gap, y, wide, KeyHeight, "Clear", () => Change(""));

            const float side = 240f;
            page.Button(Edge, bottom, side, KeyHeight, "<  Back", request.Back);
            page.Button(Edge + side + Gap, bottom, Inside - 2 * (side + Gap), KeyHeight, "Space", () => Type(' '));
            page.Button(Edge + Inside - side, bottom, side, KeyHeight, "Done", () => request.Done(typed.Trim()), ButtonLook.Main);
        });
        Change(typed);
    }

    private void Type(char key)
    {
        if (typed.Length >= request.MaxLength || key == ' ' && (typed.Length == 0 || typed.EndsWith(" "))) return;
        Change(typed + (request.AllCapitals || typed.Length == 0 ? key : char.ToLowerInvariant(key)));
    }

    private void DeleteLast()
    {
        if (typed.Length > 0) Change(typed.Substring(0, typed.Length - 1));
    }

    // Changes only the texts. New keys would lose a press of the other hand.
    private void Change(string text)
    {
        typed = text;
        bool isEmpty = text.Length == 0;
        field.text = isEmpty ? request.Shadow : text + "<color=#55DECB>|</color>";
        field.color = isEmpty ? MenuLook.Shadow : MenuLook.Ink;
        hint.text = request.Hint?.Invoke(text.Trim()) ?? "";
    }
}
