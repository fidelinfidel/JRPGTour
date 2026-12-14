using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>The save / load file list (Scene_Save / Scene_Load + Window_SaveFile).</summary>
public partial class SaveFileScreen : CanvasLayer
{
    const int VisibleSlots = 4;
    const int HelpHeight = 48;
    const float SlotHeight = (416f - HelpHeight) / VisibleSlots;

    readonly bool _saveMode;
    readonly SaveData?[] _headers = new SaveData?[SaveSystem.MaxSlots];
    readonly RmWindow[] _slots = new RmWindow[VisibleSlots];
    NinePatchRect _cursor = null!;
    int _index, _top;

    public SaveFileScreen(bool saveMode)
    {
        _saveMode = saveMode;
        Layer = 40;
    }

    public override void _Ready()
    {
        AddChild(new ColorRect { Color = new Color(0, 0, 0, 0.6f), Size = new Vector2(544, 416) });
        var help = new RmWindow { Size = new Vector2(544, HelpHeight) };
        AddChild(help);
        var label = RmWindow.MakeLabel(_saveMode ? "Save to which file?" : "Load which file?");
        label.Position = new Vector2(RmWindow.Padding + 4, RmWindow.Padding - 2);
        help.AddChild(label);

        for (int i = 0; i < SaveSystem.MaxSlots; i++) _headers[i] = SaveSystem.Read(i);
        for (int i = 0; i < VisibleSlots; i++)
        {
            _slots[i] = new RmWindow { Size = new Vector2(544, SlotHeight), Position = new Vector2(0, HelpHeight + i * SlotHeight) };
            AddChild(_slots[i]);
        }
        _cursor = RmWindow.MakeCursor();
        _index = _saveMode ? 0 : SaveSystem.LatestSlot();
        _top = Mathf.Clamp(_index - VisibleSlots + 1, 0, SaveSystem.MaxSlots - VisibleSlots);
        Redraw();
    }

    void Redraw()
    {
        _cursor.GetParent()?.RemoveChild(_cursor);
        for (int i = 0; i < VisibleSlots; i++)
        {
            var w = _slots[i];
            foreach (var c in w.GetChildren())
                if (c is Label or Sprite2D) c.QueueFree();
            int slot = _top + i;
            var h = _headers[slot];

            var title = RmWindow.MakeLabel($"File {slot + 1}");
            title.Position = new Vector2(RmWindow.Padding + 4, RmWindow.Padding - 2);
            w.AddChild(title);

            if (h == null)
            {
                title.Modulate = new Color(1, 1, 1, _saveMode ? 1 : 0.5f);
            }
            else
            {
                var where = RmWindow.MakeLabel(h.MapName);
                where.Position = new Vector2(RmWindow.Padding + 120, RmWindow.Padding - 2);
                w.AddChild(where);
                var time = RmWindow.MakeLabel(SaveSystem.FormatPlaytime(h.PlaytimeFrames));
                time.HorizontalAlignment = HorizontalAlignment.Right;
                time.Position = new Vector2(544 - RmWindow.Padding - 160, SlotHeight - RmWindow.Padding - 26);
                time.Size = new Vector2(152, 24);
                w.AddChild(time);
                for (int m = 0; m < h.PartyGraphics.Count; m++)
                    if (CharacterIcon(h.PartyGraphics[m]) is { } icon)
                    {
                        icon.Position = new Vector2(RmWindow.Padding + 40 + m * 48, SlotHeight - RmWindow.Padding - 4);
                        w.AddChild(icon);
                    }
            }
            if (slot == _index)
            {
                w.AddChild(_cursor);
                _cursor.Position = new Vector2(RmWindow.Padding, RmWindow.Padding);
                _cursor.Size = new Vector2(112, 24);
            }
        }
    }

    /// <summary>Front-facing standing frame of a character sheet, bottom-centered on its position.</summary>
    static Sprite2D? CharacterIcon(CharacterGraphic g)
    {
        var tex = Assets.Graphic("Characters", g.Name);
        if (tex == null) return null;
        bool single = g.Name.Contains('$');
        int cw = tex.GetWidth() / (single ? 3 : 12), ch = tex.GetHeight() / (single ? 4 : 8);
        int n = single ? 0 : g.Index;
        return new Sprite2D
        {
            Texture = tex,
            Centered = false,
            RegionEnabled = true,
            RegionRect = new Rect2((n % 4 * 3 + 1) * cw, n / 4 * 4 * ch, cw, ch),
            Offset = new Vector2(-cw / 2f, -ch),
        };
    }

    /// <summary>Returns the chosen slot, or -1 if cancelled.</summary>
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
}
