using System;
using Soroka.Core;
using UnityEngine;

/// <summary>
/// The small panel that the patient sees during a round: the score, the coins and the End button.
/// End asks first, because the patient could press it by accident. The round goes on meanwhile.
/// </summary>
public class ScorePanel : MonoBehaviour
{
    private const float Width = 720f;
    private const float Edge = 30f;

    // Without an answer the question goes away, so that an accidental press does not hide the score.
    private const float QuestionSeconds = 10f;

    [SerializeField] private MenuPanel panel;

    private RoundState round;
    private string order = "";
    private string note = "";
    private Action whenEnded;
    private float askUntil;
    private bool isAsking;

    /// <param name="newOrder">The coin order, large enough for the patient to notice. May be empty.</param>
    /// <param name="newNote">One extra line, for example how many objects fit. May be empty.</param>
    /// <param name="onEnd">Called when someone chooses to end the round.</param>
    public void Show(RoundState newRound, string newOrder, string newNote, Action onEnd)
    {
        round = newRound;
        order = newOrder;
        note = newNote;
        whenEnded = onEnd;
        // A new score must not replace the question while someone is pressing its buttons.
        if (!isAsking) Draw();
    }

    public void Hide()
    {
        isAsking = false;
        panel.Hide();
    }

    private void Update()
    {
        if (isAsking && Time.time >= askUntil) Ask(false);
    }

    private void Ask(bool ask)
    {
        isAsking = ask;
        askUntil = Time.time + QuestionSeconds;
        Draw();
    }

    private void Draw()
    {
        if (isAsking) DrawQuestion();
        else DrawScore();
    }

    private void DrawScore()
    {
        const float orderHeight = 96f;
        float noteTop = order.Length > 0 ? 146f + orderHeight : 146f;
        float height = note.Length > 0 ? noteTop + 50f : noteTop + 4f;
        panel.Show("score", Width, height, page =>
        {
            page.Text(Edge, 20f, 150f, 26f, "SCORE", 18f, MenuLook.Accent, true);
            page.Text(Edge, 46f, 150f, 84f, round.Score.ToString(), 62f, MenuLook.Ink, true);

            page.Text(200f, 32f, 320f, 40f, $"Coins {round.CoinsCollected} of {round.TotalCoins}", 28f, MenuLook.Ink);
            page.Bar(200f, 92f, 320f, 14f, round.TotalCoins > 0 ? (float)round.CoinsCollected / round.TotalCoins : 0f);

            page.Button(Width - Edge - 130f, 33f, 130f, 84f, "End", () => Ask(true));
            if (order.Length > 0) page.Text(Edge, 146f, Width - 2 * Edge, orderHeight, order, 32f, MenuLook.Accent, true);
            if (note.Length > 0) page.Text(Edge, noteTop, Width - 2 * Edge, 32f, note, 20f, MenuLook.Warning);
        });
    }

    private void DrawQuestion()
    {
        panel.Show("end?", Width, 150f, page =>
        {
            page.Text(Edge, 0f, 250f, 150f, "End the round?", 28f, MenuLook.Ink, true, TMPro.TextAlignmentOptions.Left);
            page.Button(290f, 33f, 190f, 84f, "Continue", () => Ask(false), ButtonLook.Main);
            page.Button(500f, 33f, 190f, 84f, "End", End);
        });
    }

    private void End()
    {
        isAsking = false;
        whenEnded();
    }
}
