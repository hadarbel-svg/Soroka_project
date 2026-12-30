using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum ButtonLook
{
    Normal,
    /// <summary>The chosen one of several buttons.</summary>
    Chosen,
    /// <summary>The button that goes on, such as Start.</summary>
    Main
}

/// <summary>
/// Puts texts, cards and buttons on a menu. All places are measured from the top left corner, in the menu's own units
/// (the size is in MenuPanel).
/// </summary>
public sealed class MenuPage
{
    private const float TextGrows = 1.14f;

    private readonly RectTransform root;
    private readonly Action<Action> press;

    /// <param name="press">Gets what a button does whenever one is pressed, and decides if it may.</param>
    public MenuPage(RectTransform root, Action<Action> press)
    {
        this.root = root;
        this.press = press;
    }

    /// <summary>A part of this page that can be filled again without touching the rest, so the buttons stay.</summary>
    public MenuPage Part(float x, float y, float width, float height) => new MenuPage(Place(root, "Part", x, y, width, height), press);

    public void Clear()
    {
        foreach (Transform child in root)
        {
            // Destroy waits until the end of the frame.
            child.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(child.gameObject);
        }
    }

    /// <summary>The small line, the title and the explanation at the top of a menu.</summary>
    public void Header(float width, string above, string title, string explanation)
    {
        Text(40f, 30f, width - 80f, 28f, above, 19f, MenuLook.Accent);
        Text(40f, 68f, width - 80f, 56f, title, 40f, MenuLook.Ink, true);
        Text(40f, 130f, width - 80f, 34f, explanation, 22f, MenuLook.Muted);
    }

    public void Card(float x, float y, float width, float height, string title)
    {
        Box(root, title, x, y, width, height, MenuLook.Card);
        Text(x + 24f, y + 18f, width - 48f, 34f, title, 24f, MenuLook.Ink, true);
    }

    public void Box(float x, float y, float width, float height, Color color) => Box(root, "Box", x, y, width, height, color);

    public void Circle(Vector2 middle, float size, Color color) => Centered("Circle", middle, new Vector2(size, size), 0f, color).sprite = MenuLook.Circle();

    /// <summary>A rectangle with sharp corners.</summary>
    /// <param name="turn">In degrees, to the left.</param>
    public void Rectangle(Vector2 middle, Vector2 size, float turn, Color color) => Centered("Rectangle", middle, size, turn, color);

    public void Line(Vector2 from, Vector2 to, float thickness, Color color)
    {
        Vector2 way = to - from;
        // Down is positive on the page, and up is positive for the turn.
        float turn = Mathf.Atan2(-way.y, way.x) * Mathf.Rad2Deg;
        Centered("Line", (from + to) / 2f, new Vector2(way.magnitude + thickness, thickness), turn, color);
    }

    /// <summary>A bar that is filled from the left.</summary>
    /// <param name="part">From 0 (empty) to 1 (full).</param>
    public void Bar(float x, float y, float width, float height, float part)
    {
        Box(x, y, width, height, MenuLook.Control);
        // Never narrower than its round ends.
        if (part > 0f) Box(x, y, Mathf.Max(height, width * Mathf.Min(part, 1f)), height, MenuLook.Accent);
    }

    /// <summary>A text that becomes a little smaller by itself when it does not fit.</summary>
    public TextMeshProUGUI Text(float x, float y, float width, float height, string text, float size, Color color, bool bold = false,
        TextAlignmentOptions alignment = TextAlignmentOptions.TopLeft)
        => AddText(root, x, y, width, height, text, size, color, bold, alignment);

    public void Button(float x, float y, float width, float height, string label, Action onPress, ButtonLook look = ButtonLook.Normal)
    {
        RectTransform button = AddButton(x, y, width, height, label, onPress, ColorOf(look));
        bool isMain = look == ButtonLook.Main;
        AddText(button, 10f, 0f, width - 20f, height, label, 23f, isMain ? MenuLook.Background : MenuLook.Ink, isMain, TextAlignmentOptions.Center);
        if (look == ButtonLook.Chosen) Box(button, "Chosen", 14f, height - 6f, width - 28f, 3f, MenuLook.Accent);
    }

    /// <summary>A large button with a name and one line of explanation.</summary>
    public void BigButton(float x, float y, float width, float height, string title, string explanation, Action onPress, Action onPoint = null)
    {
        RectTransform button = AddButton(x, y, width, height, title, onPress, MenuLook.Control);
        if (onPoint != null) button.gameObject.AddComponent<PointedAt>().WhenPointedAt = onPoint;
        AddText(button, 30f, height / 2f - 46f, width - 110f, 44f, title, 32f, MenuLook.Ink, true, TextAlignmentOptions.Left);
        AddText(button, 30f, height / 2f + 4f, width - 110f, 34f, explanation, 22f, MenuLook.Muted, false, TextAlignmentOptions.Left);
        AddText(button, width - 70f, 0f, 40f, height, ">", 32f, MenuLook.Accent, true, TextAlignmentOptions.Center);
    }

    /// <summary>Buttons next to each other, of which one is chosen.</summary>
    public void Options(float x, float y, float width, float height, params Choice[] choices)
    {
        const float gap = 10f;
        float each = (width - gap * (choices.Length - 1)) / choices.Length;
        for (int i = 0; i < choices.Length; i++)
        {
            Button(x + i * (each + gap), y, each, height, choices[i].Label, choices[i].OnPress,
                choices[i].Look);
        }
    }

    /// <summary>A name with a number, and buttons to make it smaller or larger.</summary>
    public void Counter(float x, float y, float width, string name, int value, int max, Action<int> change)
    {
        const float height = 64f, button = 84f, number = 90f;
        float right = x + width;
        Text(x, y, width - 2 * button - number, height, name, 25f, MenuLook.Ink, false, TextAlignmentOptions.Left);
        CounterButton(right - 2 * button - number, "-", value > 0, () => change(-1));
        Text(right - button - number, y, number, height, value.ToString(), 32f, MenuLook.Ink, true, TextAlignmentOptions.Center);
        CounterButton(right - button, "+", value < max, () => change(1));

        void CounterButton(float at, string sign, bool works, Action onPress)
        {
            RectTransform place = AddButton(at, y, button, height, sign + " " + name, onPress, MenuLook.Control);
            place.GetComponent<Button>().interactable = works;
            AddText(place, 0f, 0f, button, height, sign, 34f, works ? MenuLook.Ink : MenuLook.Muted, true, TextAlignmentOptions.Center);
        }
    }

    /// <summary>About how many lines a text needs. A text that is still too long becomes a little smaller by itself.</summary>
    public static int LineCount(string text, int lettersPerLine)
    {
        int lines = 0;
        foreach (string line in text.Split('\n')) lines += 1 + line.Length / lettersPerLine;
        return lines;
    }

    // ---------- The parts ----------

    private static Color ColorOf(ButtonLook look)
        => look == ButtonLook.Main ? MenuLook.Accent : look == ButtonLook.Chosen ? MenuLook.Chosen : MenuLook.Control;

    private RectTransform AddButton(float x, float y, float width, float height, string name, Action onPress, Color color)
    {
        Image image = Box(root, name, x, y, width, height, Color.white);
        image.raycastTarget = true;

        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        // Without this, the thumbstick could also move between the buttons.
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock colors = button.colors;
        colors.normalColor = color;
        colors.selectedColor = color;
        colors.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
        colors.pressedColor = Color.Lerp(color, MenuLook.Accent, 0.4f);
        colors.disabledColor = Color.Lerp(MenuLook.Control, MenuLook.Background, 0.5f);
        button.colors = colors;
        button.onClick.AddListener(() => press(onPress));
        return image.rectTransform;
    }

    private Image Centered(string name, Vector2 middle, Vector2 size, float turn, Color color)
    {
        RectTransform place = Place(root, name, middle.x, middle.y, size.x, size.y);
        place.pivot = new Vector2(0.5f, 0.5f);
        place.localRotation = Quaternion.Euler(0f, 0f, turn);
        var image = place.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Image Box(Transform parent, string name, float x, float y, float width, float height, Color color)
    {
        var image = Place(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
        image.sprite = MenuLook.Rounded();
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TextMeshProUGUI AddText(Transform parent, float x, float y, float width, float height, string text, float size, Color color,
        bool bold, TextAlignmentOptions alignment)
    {
        var label = Place(parent, "Text", x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.color = color;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.alignment = alignment;
        label.enableAutoSizing = true;
        label.fontSizeMax = size * TextGrows;
        label.fontSizeMin = size * 0.6f;
        label.raycastTarget = false;
        return label;
    }

    private static RectTransform Place(Transform parent, string name, float x, float y, float width, float height)
    {
        var place = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        place.SetParent(parent, false);
        place.anchorMin = place.anchorMax = place.pivot = new Vector2(0f, 1f);
        place.anchoredPosition = new Vector2(x, -y);
        place.sizeDelta = new Vector2(width, height);
        return place;
    }
}
