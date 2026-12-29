using System.Collections.Generic;
using Soroka.Core;
using UnityEngine;

/// <summary>The screen after every round. It stays until someone presses a button. Each mode gives its own buttons.</summary>
public class SummaryScreen : MonoBehaviour
{
    private const float Width = 1000f;
    private const float Edge = 40f;
    private const float Gap = 16f;

    // The patient may still be reaching for the last coin when this screen appears.
    private const float PressPause = 1f;

    [SerializeField] private MenuPanel panel;

    /// <param name="notice">One extra line, for example that a layout was saved. May be empty.</param>
    /// <param name="choices">The buttons from left to right. The first one stands out. Null entries are skipped.</param>
    public void Show(RoundSummary round, string notice, params Choice[] choices)
    {
        const float height = 620f, card = 164f;
        const float inside = Width - 2 * Edge, big = (inside - 2 * Gap) / 3f, small = inside / 4f;

        panel.Show(null, Width, height, page =>
        {
            page.Text(Edge, 28f, inside, 28f, "ROUND FINISHED", 19f, MenuLook.Accent);
            page.Text(Edge, 64f, inside, 64f, "Well done!", 46f, MenuLook.Ink, true);

            Large(0, "Score", round.Score.ToString());
            Large(1, "Coins", $"{round.CoinsCollected} of {round.TotalCoins}");
            Large(2, "Time", EventDescriptions.TimeText(round.DurationSeconds));

            page.Box(Edge, 334f, inside, 92f, MenuLook.Card);
            Small(0, "Viruses touched", round.VirusesHit);
            Small(1, "Chairs touched", round.ChairCollisions);
            Small(2, "Moving obstacles", round.ObstaclesHit);
            Small(3, "Wrong coin order", round.WrongOrderTouches);

            if (!string.IsNullOrEmpty(notice)) page.Text(Edge, 446f, inside, 40f, notice, 22f, MenuLook.Warning, true);
            Buttons(page);

            void Large(int place, string name, string value)
            {
                float x = Edge + place * (big + Gap);
                page.Box(x, 152f, big, card, MenuLook.Card);
                page.Text(x, 168f, big, 32f, name, 22f, MenuLook.Muted, alignment: TMPro.TextAlignmentOptions.Center);
                page.Text(x + 10f, 204f, big - 20f, 92f, value, 56f, MenuLook.Ink, true, TMPro.TextAlignmentOptions.Center);
            }

            void Small(int place, string name, int value)
            {
                float x = Edge + place * small;
                page.Text(x + 6f, 342f, small - 12f, 30f, name, 18f, MenuLook.Muted, alignment: TMPro.TextAlignmentOptions.Center);
                page.Text(x + 6f, 374f, small - 12f, 42f, value.ToString(), 27f, MenuLook.Ink, true, TMPro.TextAlignmentOptions.Center);
            }
        }, PressPause);

        void Buttons(MenuPage page)
        {
            var shown = new List<Choice>();
            foreach (Choice choice in choices)
            {
                if (choice != null) shown.Add(choice);
            }
            float width = (inside - (shown.Count - 1) * Gap) / shown.Count;
            for (int i = 0; i < shown.Count; i++)
            {
                page.Button(Edge + i * (width + Gap), 508f, width, 74f, shown[i].Label, shown[i].OnPress, i == 0 ? ButtonLook.Main : ButtonLook.Normal);
            }
        }
    }
}
