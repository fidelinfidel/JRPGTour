using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The message window (Window_Message + Yanfly Ace Message System name box).
/// Supports faces, \n&lt;Name&gt; name boxes, choices, and the common text codes:
/// \V[n] \N[n] \P[n] \G \C[n] \I[n] \. \| \! \&gt; \&lt; \^ \\
/// </summary>
public partial class MessageBox : CanvasLayer
{
    const int Width = 544, Lines = 4, LineHeight = 24;
    const int Height = Lines * LineHeight + RmWindow.Padding * 2;

    Main _main = null!;
    RmWindow _window = null!;
    Control _content = null!;
    ColorRect _dim = null!;
    TextureRect _face = null!;
    RichTextLabel _text = null!;
    RmWindow _nameWindow = null!;
    RichTextLabel _nameLabel = null!;
    RmWindow _choiceWindow = null!;
    VBoxContainer _choiceList = null!;
    NinePatchRect _cursor = null!;
    Sprite2D _pause = null!;

    public bool IsOpen => _content.Visible;

    public void Init(Main main)
    {
        _main = main;
        Layer = 10;

        _dim = new ColorRect { Color = new Color(0, 0, 0, 0.5f), Visible = false, Size = new Vector2(Width, Height) };
        AddChild(_dim);
        _window = new RmWindow { Size = new Vector2(Width, Height), Visible = false };
        AddChild(_window);
        _content = new Control { Size = new Vector2(Width, Height), Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(_content);

        _face = new TextureRect { Position = new Vector2(RmWindow.Padding, RmWindow.Padding), Size = new Vector2(96, 96) };
        _content.AddChild(_face);

        _text = new RichTextLabel
        {
            BbcodeEnabled = true,
            ScrollActive = false,
            AutowrapMode = TextServer.AutowrapMode.Off,
            ClipContents = false,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        // Yanfly's message font: outlined (RPG Maker's default outline colour), no shadow.
        _text.AddThemeFontOverride("normal_font", RmWindow.MessageFont);
        _text.AddThemeFontSizeOverride("normal_font_size", RmWindow.MessageFontSize);
        _text.AddThemeConstantOverride("line_separation", LineHeight - (int)RmWindow.MessageFont.GetHeight(RmWindow.MessageFontSize));
        _text.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.5f));
        _text.AddThemeConstantOverride("outline_size", 2);
        _content.AddChild(_text);

        _pause = new Sprite2D
        {
            Texture = new AtlasTexture { Atlas = RmWindow.Skin, Region = new Rect2(96, 64, 16, 16) },
            Position = new Vector2(Width / 2f, Height - 8),
            Visible = false,
        };
        _content.AddChild(_pause);

        _nameWindow = new RmWindow { Visible = false };
        AddChild(_nameWindow);
        // Yanfly's name box draws text codes too (BarrelChan's name has heart icons in it).
        _nameLabel = new RichTextLabel
        {
            BbcodeEnabled = true,
            ScrollActive = false,
            AutowrapMode = TextServer.AutowrapMode.Off,
            ClipContents = false,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = new Vector2(RmWindow.Padding, RmWindow.Padding - 2),
            Size = new Vector2(Width, LineHeight + 4),
        };
        _nameLabel.AddThemeFontOverride("normal_font", RmWindow.Font);
        _nameLabel.AddThemeFontSizeOverride("normal_font_size", RmWindow.FontSize);
        _nameLabel.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.5f));
        _nameLabel.AddThemeConstantOverride("shadow_offset_x", 1);
        _nameLabel.AddThemeConstantOverride("shadow_offset_y", 1);
        _nameWindow.AddChild(_nameLabel);

        _choiceWindow = new RmWindow { Visible = false };
        AddChild(_choiceWindow);
        _cursor = RmWindow.MakeCursor();
        _choiceWindow.AddChild(_cursor);
        _choiceList = new VBoxContainer { Position = new Vector2(RmWindow.Padding + 4, RmWindow.Padding) };
        _choiceList.AddThemeConstantOverride("separation", 0);
        _choiceWindow.AddChild(_choiceList);
    }

    public void Close()
    {
        _window.Visible = false;
        _content.Visible = false;
        _dim.Visible = false;
        _nameWindow.Visible = false;
        _choiceWindow.Visible = false;
    }

    /// <summary>
    /// Shows a message and waits for the player. With choices, returns the chosen index
    /// (or the cancel result: cancelType 1-4 = that choice, 5 = cancel branch (4)); otherwise -1.
    /// </summary>
    public async Task<int> Show(string text, string face, int faceIndex, int background, int position,
        string[]? choices = null, int cancelType = 0)
    {
        var (bbcode, controls, name, nameRight) = Convert(text);

        float y = position switch { 0 => 0, 1 => (416 - Height) / 2f, _ => 416 - Height };
        _window.Position = new Vector2(0, y);
        _content.Position = _window.Position;
        _dim.Position = _window.Position;
        _window.Visible = background == 0;
        _dim.Visible = background == 1;
        _content.Visible = true;

        var faceTex = Assets.Graphic("Faces", face);
        _face.Texture = faceTex == null ? null : new AtlasTexture
        {
            Atlas = faceTex,
            Region = new Rect2(faceIndex % 4 * 96, faceIndex / 4 * 96, 96, 96),
        };
        float textX = RmWindow.Padding + (faceTex != null ? 112 : 0);
        _text.Position = new Vector2(textX + 4, RmWindow.Padding);
        _text.Size = new Vector2(Width - textX - RmWindow.Padding, Height - RmWindow.Padding * 2);
        _text.Text = bbcode;
        _text.VisibleCharacters = 0;

        _nameWindow.Visible = name != "";
        if (name != "")
        {
            var (nameBbcode, _, _, _) = Convert(name);
            _nameLabel.Text = nameBbcode;
            float w = TextWidth(nameBbcode, RmWindow.Font, RmWindow.FontSize) + RmWindow.Padding * 2 + 8;
            _nameWindow.Size = new Vector2(w, LineHeight + RmWindow.Padding * 2);
            float nx = nameRight ? Width - w : 0;
            float ny = position == 0 ? y + Height : y - _nameWindow.Size.Y;
            _nameWindow.Position = new Vector2(nx, ny);
        }

        await _main.NextFrame(); // don't let the key press that started the event skip the text
        int total = _text.GetTotalCharacterCount();
        bool fast = false, lineFast = false, noWait = false;
        for (int i = 0; i <= total; i++)
        {
            if (controls.TryGetValue(i, out var list))
            {
                foreach (var c in list)
                {
                    switch (c)
                    {
                        case '.': if (!fast && !lineFast) await Wait(15); break;
                        case '|': if (!fast && !lineFast) await Wait(60); break;
                        case '!': _text.VisibleCharacters = i; await WaitForInput(); break;
                        case '>': lineFast = true; break;
                        case '<': lineFast = false; break;
                        case '^': noWait = true; break;
                    }
                }
            }
            _text.VisibleCharacters = i;
            if (Input.IsActionJustPressed(Controls.Confirm)) fast = true;
            if (!fast && !lineFast && i < total) await _main.NextFrame();
        }
        _text.VisibleCharacters = -1;

        if (choices != null && choices.Length > 0)
            return await Choose(choices, cancelType, position == 0 ? y + Height : y);
        if (!noWait) await WaitForInput();
        return -1;
    }

    async Task Wait(int frames)
    {
        for (int i = 0; i < frames; i++) await _main.NextFrame();
    }

    async Task WaitForInput()
    {
        _pause.Visible = true;
        await _main.NextFrame();
        while (!Input.IsActionJustPressed(Controls.Confirm) && !Input.IsActionJustPressed(Controls.Cancel))
            await _main.NextFrame();
        _pause.Visible = false;
    }

    async Task<int> Choose(string[] choices, int cancelType, float messageY)
    {
        foreach (var c in _choiceList.GetChildren()) c.QueueFree();
        float maxW = 96;
        foreach (var c in choices)
        {
            var (bb, _, _, _) = Convert(c);
            var label = new RichTextLabel { BbcodeEnabled = true, Text = bb, FitContent = true, AutowrapMode = TextServer.AutowrapMode.Off, ScrollActive = false };
            label.AddThemeFontOverride("normal_font", RmWindow.Font);
            label.AddThemeFontSizeOverride("normal_font_size", RmWindow.FontSize);
            label.CustomMinimumSize = new Vector2(0, LineHeight);
            _choiceList.AddChild(label);
            maxW = Mathf.Max(maxW, TextWidth(bb, RmWindow.Font, RmWindow.FontSize) + 16);
            label.Size = new Vector2(maxW, LineHeight);
        }
        foreach (var child in _choiceList.GetChildren()) ((Control)child).CustomMinimumSize = new Vector2(maxW, LineHeight);
        var size = new Vector2(maxW + RmWindow.Padding * 2 + 8, choices.Length * LineHeight + RmWindow.Padding * 2);
        _choiceWindow.Size = size;
        float cy = _content.Position.Y == 0 ? Height : messageY - size.Y;
        _choiceWindow.Position = new Vector2(Width - size.X, cy);
        _choiceWindow.Visible = true;

        int index = 0;
        while (true)
        {
            _cursor.Position = new Vector2(RmWindow.Padding, RmWindow.Padding + index * LineHeight);
            _cursor.Size = new Vector2(size.X - RmWindow.Padding * 2, LineHeight);
            await _main.NextFrame();
            if (Input.IsActionJustPressed(Controls.Down)) { index = (index + 1) % choices.Length; AudioManager.I.PlaySystemSe(0); }
            else if (Input.IsActionJustPressed(Controls.Up)) { index = (index + choices.Length - 1) % choices.Length; AudioManager.I.PlaySystemSe(0); }
            else if (Input.IsActionJustPressed(Controls.Confirm)) { AudioManager.I.PlaySystemSe(1); break; }
            else if (Input.IsActionJustPressed(Controls.Cancel))
            {
                if (cancelType == 0) { AudioManager.I.PlaySystemSe(3); continue; }
                AudioManager.I.PlaySystemSe(2);
                index = cancelType - 1;
                break;
            }
        }
        _choiceWindow.Visible = false;
        return index;
    }

    // ------------------------------------------------------------------ text codes

    static readonly Dictionary<int, string> IconPaths = new();

    /// <summary>A resource path for icon n of Graphics/System/IconSet, cut out as its own 24x24 texture
    /// and registered in the resource cache so BBCode [img] tags can load it.</summary>
    internal static string IconPath(int icon)
    {
        if (IconPaths.TryGetValue(icon, out var path)) return path;
        path = $"res://__icons/{icon}.tres";
        var sheet = GD.Load<Texture2D>("res://assets/graphics/System/IconSet.png").GetImage();
        var image = sheet.GetRegion(new Rect2I(icon % 16 * 24, icon / 16 * 24, 24, 24));
        var texture = ImageTexture.CreateFromImage(image);
        texture.TakeOverPath(path);
        IconPaths[icon] = path;
        _iconTextures.Add(texture); // keep it alive so the cache entry stays valid
        return path;
    }

    static readonly List<Texture2D> _iconTextures = new();

    static readonly Regex IconTag = new(@"\[img[^\]]*\].*?\[/img\]");

    /// <summary>Width of one line of converted text: its letters, plus 24 pixels per icon.</summary>
    internal static float TextWidth(string bbcode, Font font, int size)
    {
        int icons = IconTag.Matches(bbcode).Count;
        string plain = Regex.Replace(IconTag.Replace(bbcode, ""), @"\[lb\]", "[");
        plain = Regex.Replace(plain, @"\[/?[a-z]+[^\]]*\]", "");
        return font.GetStringSize(plain, HorizontalAlignment.Left, -1, size).X + icons * 24;
    }

    static readonly Regex NameBox = new(@"\\n(r?)<(.*?)>", RegexOptions.IgnoreCase);

    /// <summary>Converts RPG Maker text to BBCode, collecting wait/flow codes by visible-character index.</summary>
    internal static (string bbcode, Dictionary<int, List<char>> controls, string name, bool nameRight) Convert(string text)
    {
        var s = GameState.I;
        string name = "";
        bool right = false;
        text = text.Replace("\\\\", "\u001b");
        var m = NameBox.Match(text);
        if (m.Success)
        {
            right = m.Groups[1].Value != "";
            name = m.Groups[2].Value.Trim();
            text = text.Remove(m.Index, m.Length);
        }
        // Variables first (they may contain other codes), then names.
        for (int pass = 0; pass < 2; pass++)
            text = Regex.Replace(text, @"\\V\[(\d+)\]", x => s.GetVariable(int.Parse(x.Groups[1].Value)).ToString(), RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"\\N\[(\d+)\]", x => s.Actor(int.Parse(x.Groups[1].Value)).Name, RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"\\P\[(\d+)\]", x =>
        {
            int i = int.Parse(x.Groups[1].Value) - 1;
            return i >= 0 && i < s.Party.Count ? s.Actor(s.Party[i]).Name : "";
        }, RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"\\G", Database.I.Currency, RegexOptions.IgnoreCase);
        name = Regex.Replace(name, @"\\N\[(\d+)\]", x => s.Actor(int.Parse(x.Groups[1].Value)).Name, RegexOptions.IgnoreCase);

        var sb = new StringBuilder();
        var controls = new Dictionary<int, List<char>>();
        int visible = 0;
        bool colorOpen = false;
        void Control(char c)
        {
            if (!controls.TryGetValue(visible, out var l)) controls[visible] = l = new List<char>();
            l.Add(c);
        }

        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '\\' && i + 1 < text.Length)
            {
                char code = text[i + 1];
                var arg = Regex.Match(text.Substring(i + 2), @"^\[(\d+)\]");
                switch (char.ToUpperInvariant(code))
                {
                    case 'C' when arg.Success:
                        if (colorOpen) sb.Append("[/color]");
                        sb.Append($"[color=#{RmWindow.TextColor(int.Parse(arg.Groups[1].Value)).ToHtml(false)}]");
                        colorOpen = true;
                        i += 1 + arg.Length;
                        continue;
                    case 'I' when arg.Success:
                    {
                        int icon = int.Parse(arg.Groups[1].Value);
                        // Top-aligned like RPG Maker's draw_icon. Each icon is its own texture: drawing a region of
                        // the whole sheet let a sliver of the icon above show in taller lines (the name box).
                        sb.Append($"[img=top]{IconPath(icon)}[/img]");
                        visible++;
                        i += 1 + arg.Length;
                        continue;
                    }
                    case '.': case '|': case '!': case '>': case '<': case '^':
                        Control(code);
                        i++;
                        continue;
                    case '{': case '}': case '$':
                        i++;
                        continue;
                }
                // Unknown code (e.g. other Yanfly codes): drop the code and any [n]/<...> argument.
                var other = Regex.Match(text.Substring(i + 1), @"^[A-Za-z]+(\[[^\]]*\]|<[^>]*>)?");
                if (other.Success) { i += other.Length; continue; }
                continue;
            }
            if (c == '\u001b') c = '\\';
            if (c == '[') sb.Append("[lb]");
            else sb.Append(c);
            if (c != '\n') visible++;
        }
        if (colorOpen) sb.Append("[/color]");
        return (sb.ToString(), controls, name, right);
    }
}
