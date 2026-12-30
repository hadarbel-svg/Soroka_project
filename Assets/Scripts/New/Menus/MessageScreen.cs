using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Messages without buttons, in the panel of the menus: before a round, the countdown, and short notices.
/// They can be shown on every frame, because the panel only changes when the message does.
/// </summary>
public class MessageScreen : MonoBehaviour
{
    private const string Screen = "message";
    private const float Width = 1000f;
    private const float Edge = 40f;
    private const float Inside = Width - 2 * Edge;
    private const float LineHeight = 36f;
    private const int LettersPerLine = 100;

    [SerializeField] private MenuPanel panel;

    private string shown;

    /// <summary>Asks to hand over the headset. The patient reads the lower card.</summary>
    /// <param name="patientNote">May be empty.</param>
    /// <param name="clinicianNote">May be empty.</param>
    /// <param name="warning">May be empty.</param>
    public void ShowStart(string patientNote, string clinicianNote, string warning)
    {
        const float clinicianCard = 142f, first = 88f;
        float patientCard = patientNote.Length > 0 ? 218f : 164f;
        float small = first + clinicianCard + patientCard + 36f;
        string ending = "To end the round early: press End next to the score, or hold Y or B on a controller for 2 seconds.";
        if (clinicianNote.Length > 0) ending += "\n" + clinicianNote;
        float endingHeight = MenuPage.LineCount(ending, LettersPerLine) * LineHeight;
        float warningHeight = warning.Length > 0 ? MenuPage.LineCount(warning, LettersPerLine) * LineHeight : 0f;

        Show("start|" + patientNote + "|" + clinicianNote + "|" + warning, small + endingHeight + warningHeight + 30f, page =>
        {
            page.Text(Edge, 34f, Inside, 28f, "BEFORE THE ROUND", 19f, MenuLook.Accent);

            page.Card(Edge, first, Inside, clinicianCard, "1.  Clinician");
            page.Text(Edge + 24f, first + 66f, Inside - 48f, 50f, "Put the controllers down and give the headset to the patient.", 26f, MenuLook.Ink);

            float y = first + clinicianCard + 14f;
            page.Card(Edge, y, Inside, patientCard, "2.  Patient");
            page.Text(Edge + 24f, y + 66f, Inside - 48f, 60f, "Look straight ahead and raise a hand.", 38f, MenuLook.Accent, true);
            page.Text(Edge + 24f, y + 144f, Inside - 48f, 50f, patientNote, 26f, MenuLook.Ink);

            page.Text(Edge, small, Inside, endingHeight, ending, 20f, MenuLook.Muted);
            page.Text(Edge, small + endingHeight, Inside, warningHeight, warning, 20f, MenuLook.Warning, true);
        });
    }

    /// <param name="patientNote">May be empty.</param>
    public void ShowCountdown(int seconds, string patientNote)
        => Show("countdown|" + seconds + "|" + patientNote, patientNote.Length > 0 ? 480f : 420f, page =>
        {
            Centered(page, 44f, 60f, "Look straight ahead", 36f, MenuLook.Ink);
            Centered(page, 120f, 250f, seconds.ToString(), 190f, MenuLook.Accent);
            Centered(page, 390f, 60f, patientNote, 32f, MenuLook.Ink);
        });

    /// <param name="explanation">May be empty.</param>
    public void Show(string title, string explanation = "")
        => Show("text|" + title + "|" + explanation, explanation.Length > 0 ? 220f : 150f, page =>
        {
            Centered(page, 42f, 66f, title, 38f, MenuLook.Ink);
            page.Text(Edge, 122f, Inside, 56f, explanation, 25f, MenuLook.Muted, alignment: TextAlignmentOptions.Center);
        });

    /// <summary>Hides only a message. A menu that opened in its place stays.</summary>
    public void Hide()
    {
        if (panel.IsShowing(Screen)) panel.Hide();
    }

    private void Show(string message, float height, Action<MenuPage> build)
    {
        if (panel.IsShowing(Screen) && shown == message) return;
        shown = message;
        panel.Show(Screen, Width, height, build);
    }

    private static void Centered(MenuPage page, float y, float height, string text, float size, Color color)
        => page.Text(Edge, y, Inside, height, text, size, color, true, TextAlignmentOptions.Center);
}
