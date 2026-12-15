using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The save / load file list (Scene_Save / Scene_Load + Window_SaveFile). Each filled slot shows the
/// party leader's face, where and how long ago in playtime, and the tour so far: level, Bits, Love of
/// JRPGs, followers and how many games are in the Dex. Saving over a filled slot asks first.
/// </summary>
public partial class SaveFileScreen : CanvasLayer
{
    const int W = 544, H = 416, Line = 24, P = RmWindow.Padding;
    const int VisibleSlots = 3;
    const int HelpHeight = 48;
    const float SlotHeight = (H - HelpHeight) / (float)VisibleSlots;
    const float X0 = P + 112, Room = W - P * 2 - 112, Half = 196, Col2 = 212;

    readonly bool _saveMode;
    readonly SaveData?[] _headers = new SaveData?[SaveSystem.MaxSlots];
    readonly string[] _areas = new string[SaveSystem.MaxSlots];
    readonly RmWindow[] _slots = new RmWindow[VisibleSlots];
    readonly Control[] _rows = new Control[VisibleSlots];
    NinePatchRect _cursor = null!;
    int _index, _top;

    public SaveFileScreen(bool saveMode)
    {
        _saveMode = saveMode;
        Layer = 40;
    }

    public override void _Ready()
    {
        AddChild(new ColorRect { Color = new Color(0, 0, 0, 0.6f), Size = new Vector2(W, H) });
        var help = new RmWindow { Size = new Vector2(W, HelpHeight) };
        AddChild(help);
        var label = RmWindow.MakeLabel(_saveMode ? "Save to which file?" : "Load which file?");
        label.Position = new Vector2(P + 4, P - 2);
        help.AddChild(label);

        for (int i = 0; i < SaveSystem.MaxSlots; i++) SetHeader(i, SaveSystem.Read(i));
        for (int i = 0; i < VisibleSlots; i++)
        {
            _slots[i] = new RmWindow { Size = new Vector2(W, SlotHeight), Position = new Vector2(0, HelpHeight + i * SlotHeight) };
            AddChild(_slots[i]);
            _rows[i] = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
            _slots[i].AddChild(_rows[i]);
        }
        _cursor = RmWindow.MakeCursor();
        _index = _saveMode ? 0 : SaveSystem.LatestSlot();
        _top = Mathf.Clamp(_index - VisibleSlots + 1, 0, SaveSystem.MaxSlots - VisibleSlots);
        Redraw();
    }

    // Older saves stored the raw map name, so the area is always worked out again from the map id.
    void SetHeader(int slot, SaveData? data)
    {
        _headers[slot] = data;
        _areas[slot] = data == null ? "" : Database.AreaName(data.MapId);
    }

    void Redraw()
    {
        _cursor.GetParent()?.RemoveChild(_cursor);
        for (int i = 0; i < VisibleSlots; i++)
        {
            var rows = _rows[i];
            foreach (var c in rows.GetChildren()) { rows.RemoveChild(c); c.QueueFree(); }
            int slot = _top + i;
            var h = _headers[slot];
            float x = h == null ? P + 4 : X0, y = P;

            var title = Text(rows, $"File {slot + 1}", new Vector2(x, y - 2));
            if (slot == _index)
            {
                _slots[i].AddChild(_cursor);
                _cursor.Position = new Vector2(x - 4, y);
                _cursor.Size = new Vector2(104, Line);
            }
            if (h == null)
            {
                title.Modulate = new Color(1, 1, 1, _saveMode ? 1 : 0.5f);
                continue;
            }

            // The leader's face, then where and when.
            var leader = h.Party.Count > 0 ? h.Actors.FirstOrDefault(a => a.Id == h.Party[0]) : null;
            if (leader != null && Assets.Graphic("Faces", leader.FaceName) is { } face)
                rows.AddChild(new TextureRect
                {
                    Texture = new AtlasTexture { Atlas = face, Region = new Rect2(leader.FaceIndex % 4 * 96, leader.FaceIndex / 4 * 96, 96, 96) },
                    Position = new Vector2(P + 2, P + 1),
                    Size = new Vector2(96, 96),
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                });
            var time = Text(rows, SaveSystem.FormatPlaytime(h.PlaytimeFrames), new Vector2(X0 + Room - 120, y - 2));
            time.Size = new Vector2(120, Line);
            time.HorizontalAlignment = HorizontalAlignment.Right;
            Squeezed(rows, _areas[slot], new Vector2(X0 + 112, y - 2), Room - 112 - 128);

            // The tour so far.
            y += Line;
            Pair(rows, "Lv", (leader?.Level ?? 0).ToString(), new Vector2(X0, y), 96);
            Pair(rows, Database.I.Currency, h.Gold.ToString(), new Vector2(X0 + Col2, y), Half);
            y += Line;
            Pair(rows, "Love of JRPGs", h.LoveOfJrpgs.ToString(), new Vector2(X0, y), Half);
            Pair(rows, "Followers", h.Followers.ToString(), new Vector2(X0 + Col2, y), Half);
            y += Line;
            Pair(rows, "Dex", h.Dex.Count.ToString(), new Vector2(X0, y), Half);
        }
    }

    /// <summary>A blue label and its value right-aligned within the given width.</summary>
    static void Pair(Control rows, string label, string value, Vector2 at, float width)
    {
        Text(rows, label, at - new Vector2(0, 2)).Modulate = RmWindow.TextColor(16);
        var v = Text(rows, value, at - new Vector2(0, 2));
        v.Size = new Vector2(width, Line);
        v.HorizontalAlignment = HorizontalAlignment.Right;
    }

    static Label Text(Node parent, string text, Vector2 at)
    {
        var l = RmWindow.MakeLabel(text);
        l.Position = at;
        parent.AddChild(l);
        return l;
    }

    static void Squeezed(Node parent, string text, Vector2 at, float room)
    {
        var l = Text(parent, text, at);
        float w = RmWindow.Font.GetStringSize(text, HorizontalAlignment.Left, -1, RmWindow.FontSize).X;
        if (w > room) l.Scale = new Vector2(room / w, 1); // squeeze long names, as VX Ace does
    }

    /// <summary>Returns the chosen slot, or -1 if cancelled. Saving over a filled slot asks first.</summary>
    public async Task<int> Choose(Main main)
    {
        await main.NextFrame();
        while (true)
        {
            await main.NextFrame();
            int old = _index;
            if (Input.IsActionJustPressed(Controls.Down)) _index = (_index + 1) % SaveSystem.MaxSlots;
            else if (Input.IsActionJustPressed(Controls.Up)) _index = (_index + SaveSystem.MaxSlots - 1) % SaveSystem.MaxSlots;
            else if (Input.IsActionJustPressed(Controls.Confirm))
            {
                if (!_saveMode && _headers[_index] == null) { AudioManager.I.PlaySystemSe(3); continue; }
                if (_saveMode && _headers[_index] != null)
                {
                    AudioManager.I.PlaySystemSe(1);
                    if (!await ConfirmOverwrite(main)) continue;
                }
                return _index;
            }
            else if (Input.IsActionJustPressed(Controls.Cancel))
            {
                AudioManager.I.PlaySystemSe(2);
                return -1;
            }
            if (old != _index)
            {
                AudioManager.I.PlaySystemSe(0);
                if (_index < _top) _top = _index;
                if (_index >= _top + VisibleSlots) _top = _index - VisibleSlots + 1;
                Redraw();
            }
        }
    }

    /// <summary>"Overwrite File N?" with Yes / No (No by default). Cancel means No.</summary>
    async Task<bool> ConfirmOverwrite(Main main)
    {
        var box = Notice($"Overwrite File {_index + 1}?", -Line);
        var choice = new CommandWindow(new[] { "Yes", "No" }, 120) { Index = 1 };
        choice.Position = new Vector2((W - choice.Size.X) / 2, box.Position.Y + box.Size.Y);
        AddChild(choice);
        int picked = await choice.Select(main);
        box.QueueFree();
        choice.QueueFree();
        return picked == 0;
    }

    /// <summary>After saving: the slot shows what was saved, under "Saved to File N." until a key is pressed.</summary>
    public async Task ShowSaved(Main main, int slot, SaveData? saved)
    {
        if (saved != null) { SetHeader(slot, saved); Redraw(); }
        var box = Notice(saved != null ? $"Saved to File {slot + 1}." : $"Couldn't save to File {slot + 1}.", 0);
        await main.NextFrame();
        for (int frames = 0; frames < 120; frames++)
        {
            await main.NextFrame();
            if (Input.IsActionJustPressed(Controls.Confirm) || Input.IsActionJustPressed(Controls.Cancel)) break;
        }
        box.QueueFree();
    }

    /// <summary>A one-line window in the middle of the screen, nudged up or down by offsetY.</summary>
    RmWindow Notice(string text, float offsetY)
    {
        var label = RmWindow.MakeLabel(text);
        float w = RmWindow.Font.GetStringSize(text, HorizontalAlignment.Left, -1, RmWindow.FontSize).X + P * 2 + 16;
        var box = new RmWindow { Size = new Vector2(w, Line + P * 2) };
        box.Position = new Vector2((W - w) / 2, (H - box.Size.Y) / 2 + offsetY);
        label.Position = new Vector2(P + 4, P - 2);
        box.AddChild(label);
        AddChild(box);
        return box;
    }
}
