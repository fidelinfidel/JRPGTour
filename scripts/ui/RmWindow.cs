using Godot;

namespace JRPGTour;

/// <summary>A window drawn with RPG Maker's Graphics/System/Window.png skin (background, pattern and frame).</summary>
public partial class RmWindow : Control
{
    public const int Padding = 12;
    static Font? _font;
    static Image? _skinImage;

    public static Texture2D Skin => Assets.Graphic("System", "Window")!;

    public static Font Font => _font ??= GD.Load<FontFile>("res://assets/fonts/VL-Gothic-Regular.ttf");
    /// <summary>Height of a row of window text, which is what RPG Maker calls font size 24.</summary>
    const int RowHeight = 24;
    /// <summary>The menu font's Godot size: the largest whose line height (23) fits a 24 px row. At 24 its lines
    /// are 31 px tall, so letters hang through the cursor and out of the window.</summary>
    public const int FontSize = 18;

    static Font? _messageFont;
    static int _messageFontSize;

    /// <summary>
    /// The message window's font, from Yanfly's message system in the original game:
    /// MESSAGE_WINDOW_FONT_NAME = ["Verdana", "Arial", "Courier New"], size 24, outline on, shadow off.
    /// </summary>
    public static Font MessageFont => _messageFont ??= new SystemFont
    {
        FontNames = ["Verdana", "Arial", "Courier New"],
        Fallbacks = [Font],
    };

    /// <summary>
    /// RPG Maker's font size is the height of a line of text, not the glyph size Godot uses, so "24"
    /// draws smaller letters there. This is the largest Godot size whose line height fits 24 pixels.
    /// </summary>
    public static int MessageFontSize
    {
        get
        {
            if (_messageFontSize == 0)
            {
                _messageFontSize = RowHeight;
                while (_messageFontSize > 8 && MessageFont.GetHeight(_messageFontSize) > RowHeight + 0.5f) _messageFontSize--;
            }
            return _messageFontSize;
        }
    }

    /// <summary>Text color n from the window skin palette (used by \C[n]).</summary>
    public static Color TextColor(int n)
    {
        _skinImage ??= Skin.GetImage();
        return _skinImage.GetPixel(64 + n % 8 * 8 + 4, 96 + n / 8 * 8 + 4);
    }

    public int BackOpacity = 192;

    public RmWindow()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        var back = new TextureRect
        {
            Texture = new AtlasTexture { Atlas = Skin, Region = new Rect2(0, 0, 64, 64) },
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            Modulate = new Color(1, 1, 1, BackOpacity / 255f),
            MouseFilter = MouseFilterEnum.Ignore,
        };
        var pattern = new TextureRect
        {
            Texture = new AtlasTexture { Atlas = Skin, Region = new Rect2(0, 64, 64, 64) },
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Tile,
            Modulate = new Color(1, 1, 1, BackOpacity / 255f),
            MouseFilter = MouseFilterEnum.Ignore,
        };
        var frame = new NinePatchRect
        {
            Texture = Skin,
            RegionRect = new Rect2(64, 0, 64, 64),
            PatchMarginLeft = 16, PatchMarginTop = 16, PatchMarginRight = 16, PatchMarginBottom = 16,
            DrawCenter = false,
            AxisStretchHorizontal = NinePatchRect.AxisStretchMode.Stretch,
            AxisStretchVertical = NinePatchRect.AxisStretchMode.Stretch,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        foreach (var c in new Control[] { back, pattern })
        {
            AddChild(c);
            c.SetAnchorsPreset(LayoutPreset.FullRect);
            c.OffsetLeft = 2; c.OffsetTop = 2; c.OffsetRight = -2; c.OffsetBottom = -2;
        }
        AddChild(frame);
        frame.SetAnchorsPreset(LayoutPreset.FullRect);
    }

    // Menus place labels 2 px above their row; this brings row-sized text back down to the row's middle.
    static readonly StyleBoxEmpty RowInset = new() { ContentMarginTop = 2 };

    public static Label MakeLabel(string text = "", int size = FontSize)
    {
        var l = new Label { Text = text, MouseFilter = MouseFilterEnum.Ignore };
        l.AddThemeFontOverride("font", Font);
        l.AddThemeFontSizeOverride("font_size", size);
        if (size == FontSize) l.AddThemeStyleboxOverride("normal", RowInset);
        l.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.5f));
        l.AddThemeConstantOverride("shadow_offset_x", 1);
        l.AddThemeConstantOverride("shadow_offset_y", 1);
        return l;
    }

    /// <summary>Selection highlight drawn from the window skin cursor area.</summary>
    public static NinePatchRect MakeCursor() => new()
    {
        Texture = Skin,
        RegionRect = new Rect2(64, 64, 32, 32),
        PatchMarginLeft = 4, PatchMarginTop = 4, PatchMarginRight = 4, PatchMarginBottom = 4,
        MouseFilter = MouseFilterEnum.Ignore,
    };
}
