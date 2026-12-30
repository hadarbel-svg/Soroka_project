using Soroka.Core;
using UnityEngine;

/// <summary>
/// The main menu with the patient code, the Automatic menu and the "Build it yourself" menu, all in the one MenuPanel.
/// Every way back to the main menu goes through GoToMain, which ends and saves a running round.
/// </summary>
public class GameMenus : MonoBehaviour
{
    public const string Above = "WALKING REHABILITATION";
    private const float Edge = 40f;
    private const float OrderRowHeight = 70f;

    [SerializeField] private MenuPanel panel;
    [SerializeField] private RoundFlow flow;
    [SerializeField] private LayoutMenus layouts;
    [SerializeField] private AutoMode autoMode;
    [SerializeField] private ManualMode manualMode;
    [SerializeField] private PresetMode presetMode;
    [SerializeField] private PatientMenu patient;
    [Tooltip("Shows the scanned room when the app opens. Switched off at the first return to the main menu.")]
    [SerializeField] private GameObject roomMesh;

    private string spaceWarning = "";

    /// <summary>What was chosen in these menus.</summary>
    public GameChoices Choices { get; } = new GameChoices();

    private void Start() => patient.Open(() => ShowMain(""));

    public void Hide() => panel.Hide();

    /// <summary>Ends and saves a running round, closes an open layout or list, and opens the main menu.</summary>
    /// <param name="notice">Shown at the bottom of the menu. May be empty.</param>
    public void GoToMain(string notice = "")
    {
        flow.Stop();
        layouts.Close();
        presetMode.Stop();
        roomMesh.SetActive(false);
        ShowMain(notice);
    }

    public void GoToAuto(string notice = "") => ShowAuto(notice);

    public void GoToManual(string notice = "") => ShowManual(notice);

    private void ShowMain(string notice)
    {
        const float width = 1000f, height = 760f, button = 124f, small = 200f;
        panel.Show("main", width, height, page =>
        {
            page.Header(width, Above, "How do you want to set up the room?", "Choose one. You can always come back to this menu.");
            page.Box(Edge, 180f, width - 2 * Edge, 84f, MenuLook.Card);
            string code = Choices.PatientCode;
            page.Text(Edge + 24f, 180f, width - 2 * (Edge + small) - 60f, 84f, code.Length > 0 ? "Patient: " + code : "No patient code", 26f, MenuLook.Ink, true,
                TMPro.TextAlignmentOptions.Left);
            if (patient.CanChangeCode)
            {
                page.Button(width - Edge - 2 * small - 22f, 192f, small, 60f, code.Length > 0 ? "Change code" : "Add code",
                    () => patient.Open(() => ShowMain(""), () => ShowMain("")));
            }
            page.Button(width - Edge - small - 12f, 192f, small, 60f, "New patient",
                () => patient.AskNew(() => ShowMain(""), () => ShowMain("")));

            BigButton(0, "Automatic", "The game places the coins and obstacles for you.", () => GoToAuto());
            BigButton(1, "Build it yourself", "Place each coin and obstacle by hand.", () => GoToManual());
            BigButton(2, "Saved layouts", "Play or change a layout you built before.", presetMode.PressPresets);
            Notice(page, 692f, width, notice);

            void BigButton(int row, string title, string explanation, System.Action onPress)
                => page.BigButton(Edge, 280f + row * (button + 12f), width - 2 * Edge, button, title, explanation, onPress);
        });
    }

    private void ShowAuto(string notice)
    {
        const float width = 1100f, height = 800f, cards = 184f, cardHeight = 436f, half = 500f;
        const float left = Edge + 24f, right = Edge + half + 20f, inside = half - 48f;
        TMPro.TextMeshProUGUI space = null;
        panel.Show("auto", width, height, page =>
        {
            page.Header(width, Above, "Automatic", "The game places the coins and obstacles for you.");

            page.Card(Edge, cards, half, cardHeight, "How many");
            Counter(0, "Coins", Choices.Coins, Choices.AddCoins);
            Counter(1, "Viruses", Choices.Viruses, Choices.AddViruses);
            Counter(2, "Chairs", Choices.Chairs, Choices.AddChairs);
            space = page.Text(left, cards + 312f, inside, 106f, "", 22f, MenuLook.Muted);
            ShowSpace();

            page.Card(right, cards, half, cardHeight, "Where and how hard");
            page.Text(right + 24f, cards + 66f, inside, 26f, "Side of the room, from where the patient looks", 19f, MenuLook.Muted);
            page.Options(right + 24f, cards + 98f, inside, 64f, Side("Left", PlaySide.Left), Side("Both", PlaySide.Both), Side("Right", PlaySide.Right));
            page.Text(right + 24f, cards + 184f, inside, 26f, "Difficulty", 19f, MenuLook.Muted);
            page.Options(right + 24f, cards + 216f, inside, 64f, Level("Easy", Difficulty.Easy), Level("Medium", Difficulty.Medium), Level("Hard", Difficulty.Hard));
            page.Text(right + 24f, cards + 296f, inside, 62f, DifficultyRules.For(Choices.Difficulty).Description, 21f, MenuLook.Ink);
            if (Choices.AutoOrder.Matters)
            {
                page.Text(right + 24f, cards + 362f, inside - 170f, 60f, "Coin order: " + Choices.AutoOrder.Describe(_ => true), 20f, MenuLook.Ink,
                    alignment: TMPro.TextAlignmentOptions.Left);
                page.Button(right + 24f + inside - 160f, cards + 362f, 160f, 60f, "Change order", ShowAutoOrder);
            }

            Bottom(page, width, height, notice, "Start  >", autoMode.PressStart);

            void Counter(int row, string name, int value, System.Action<int> add)
                => page.Counter(left, cards + 72f + row * 78f, inside, name, value, GameChoices.MaxCount, change => { add(change); ShowAuto(""); });
        });

        // Only the text changes when the answer comes, so a button that is being pressed stays.
        autoMode.CheckSpace(Choices.ToAutoConfig(), warning =>
        {
            spaceWarning = warning;
            if (space != null) ShowSpace();
        });

        void ShowSpace()
        {
            bool fits = spaceWarning.Length == 0;
            space.text = fits ? "What does not fit in the room is left out." : spaceWarning;
            space.color = fits ? MenuLook.Muted : MenuLook.Warning;
            space.fontStyle = fits ? TMPro.FontStyles.Normal : TMPro.FontStyles.Bold;
        }

        Choice Side(string label, PlaySide side)
            => new Choice(label, () => { Choices.Side = side; ShowAuto(""); }, Choices.Side == side);

        Choice Level(string label, Difficulty level)
            => new Choice(label, () => { Choices.Difficulty = level; ShowAuto(""); }, Choices.Difficulty == level);
    }

    /// <summary>The coin order of the chosen difficulty. A level with an order always keeps one.</summary>
    private void ShowAutoOrder()
    {
        const float width = 1000f, first = 184f, inside = width - 2 * Edge;
        CoinOrder order = Choices.AutoOrder;
        float bottom = first + order.Sizes.Count * OrderRowHeight + 24f;
        panel.Show("auto order", width, bottom + 68f + 34f, page =>
        {
            page.Header(width, Above, "Coin order", $"For the {Choices.Difficulty} level. The patient sees it before the round.");
            OrderRows(page, order, Edge, first, inside, row => { Choices.MoveAutoSizeUp(row); ShowAutoOrder(); });
            page.Button(width - Edge - 300f, bottom, 300f, 68f, "Done", () => ShowAuto(""), ButtonLook.Main);
        });
    }

    /// <summary>The sizes below each other, each with a button to move it up.</summary>
    private static void OrderRows(MenuPage page, CoinOrder order, float x, float y, float width, System.Action<int> moveUp)
    {
        for (int row = 0; row < order.Sizes.Count; row++)
        {
            float top = y + row * OrderRowHeight;
            string size = EventDescriptions.SizeText(order.Sizes[row]);
            page.Text(x, top, 260f, 60f, $"{row + 1}.  {char.ToUpperInvariant(size[0])}{size.Substring(1)}", 25f, MenuLook.Ink,
                alignment: TMPro.TextAlignmentOptions.Left);
            if (row == 0) continue;
            int moved = row;
            page.Button(x + width - 170f, top, 170f, 60f, "Move up", () => moveUp(moved));
        }
    }

    private void ShowManual(string notice)
    {
        const float width = 1100f, height = 740f, cards = 184f, cardHeight = 376f, half = 500f;
        const float left = Edge + 24f, right = Edge + half + 20f, inside = half - 48f;
        CoinOrder order = Choices.CoinOrder;
        panel.Show("manual", width, height, page =>
        {
            page.Header(width, Above, "Build it yourself", "Place each coin and obstacle by hand.");

            page.Card(Edge, cards, half, cardHeight, "Coin order for the patient");
            page.Options(left, cards + 72f, inside, 64f, Order("Any order", false), Order("In order", true));
            if (!order.Matters)
            {
                page.Text(left, cards + 160f, inside, 70f, "The patient may collect the coins in any order.", 21f, MenuLook.Muted);
            }
            OrderRows(page, order, left, cards + 154f, inside, row => { Choices.MoveSizeUp(row); ShowManual(""); });

            page.Card(right, cards, half, cardHeight, "How it works");
            page.Text(right + 24f, cards + 72f, inside, 280f,
                "1.  Hold both controllers and walk around the room.\n\n" +
                "2.  Place the objects. A list of the buttons stays in view.\n\n" +
                "3.  Press B when you are done. Then you can play or save.", 22f, MenuLook.Ink);

            Bottom(page, width, height, notice, "Start building  >", manualMode.PressPlay);
        });

        Choice Order(string label, bool matters)
            => new Choice(label, () => { Choices.SetOrderMatters(matters); ShowManual(""); }, order.Matters == matters);
    }

    private void Bottom(MenuPage page, float width, float height, string notice, string start, System.Action onStart)
    {
        const float button = 68f;
        float y = height - button - 34f;
        Notice(page, y - 62f, width, notice);
        page.Button(Edge, y, 240f, button, "<  Main menu", () => GoToMain());
        page.Button(width - Edge - 340f, y, 340f, button, start, onStart, ButtonLook.Main);
    }

    private static void Notice(MenuPage page, float y, float width, string notice)
    {
        if (notice.Length > 0) page.Text(Edge, y, width - 2 * Edge, 56f, notice, 22f, MenuLook.Warning, true);
    }
}
