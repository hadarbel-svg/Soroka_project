using UnityEngine;

/// <summary>The colors and rounded corners of all menus. Taken from the lab's Soroka Hands project (RehabMenuSkin).</summary>
public static class MenuLook
{
    public static readonly Color Background = Hex(0x101D2D);
    public static readonly Color Card = Hex(0x1A2B40);
    public static readonly Color Control = Hex(0x253B53);
    public static readonly Color Chosen = Hex(0x247E79);
    public static readonly Color Accent = Hex(0x55DECB);
    public static readonly Color Ink = Hex(0xF2F7FC);
    public static readonly Color Shadow = Hex(0x7488A0);
    public static readonly Color Muted = Hex(0xAFBED0);
    public static readonly Color Warning = Hex(0xFFD166);

    private const int CornerSize = 64;
    private const float CornerRadius = 14f;
    private const float CornerBorder = 16f;

    private static Sprite rounded;

    /// <summary>A white rectangle with round corners. Its corners keep their size when it is stretched.</summary>
    public static Sprite Rounded()
    {
        if (rounded != null) return rounded;

        var texture = new Texture2D(CornerSize, CornerSize, TextureFormat.RGBA32, false)
        {
            name = "Menu rounded corners",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color[CornerSize * CornerSize];
        for (int y = 0; y < CornerSize; y++)
        {
            for (int x = 0; x < CornerSize; x++)
            {
                float dx = IntoCorner(x), dy = IntoCorner(y);
                pixels[y * CornerSize + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(CornerRadius - Mathf.Sqrt(dx * dx + dy * dy)));
            }
        }
        texture.SetPixels(pixels);
        texture.Apply(false, true);

        rounded = Sprite.Create(texture, new Rect(0f, 0f, CornerSize, CornerSize), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, Vector4.one * CornerBorder);
        return rounded;
    }

    private static float IntoCorner(int pixel)
        => Mathf.Max(Mathf.Abs(pixel - (CornerSize - 1) * 0.5f) - (CornerSize * 0.5f - CornerRadius), 0f);

    private static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
}
