using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>A vertical list of commands with a cursor (Window_Command). One too long for the screen scrolls: Up and Down can be
/// held, and Left and Right go a page at a time.</summary>
public partial class CommandWindow : RmWindow
{
    const int LineHeight = 24, MaxRows = 16;
    readonly string[] _items;
    readonly bool[] _enabled;
    readonly NinePatchRect _cursor;
    readonly Label[] _labels;
    readonly Control _up, _down;
    readonly int _rows;
    int _top, _held;
    public int Index;
    bool Scrolls => _items.Length > _rows;
    internal string Selected => _items[Index];

    public CommandWindow(string[] items, float width, bool[]? enabled = null)
    {
        _items = items;
        _enabled = enabled ?? new bool[items.Length];
        if (enabled == null) for (int i = 0; i < items.Length; i++) _enabled[i] = true;
        _rows = Mathf.Min(items.Length, MaxRows);
        _labels = new Label[items.Length];
        Size = new Vector2(width, _rows * LineHeight + Padding * 2);
        _cursor = MakeCursor();
        AddChild(_cursor);
        for (int i = 0; i < items.Length; i++)
        {
            var l = MakeLabel(items[i]);
            float room = width - Padding * 2 - 8, w = Font.GetStringSize(items[i], HorizontalAlignment.Left, -1, FontSize).X;
            if (w > room) l.Scale = new Vector2(room / w, 1); // squeeze long commands, as VX Ace does
            if (!_enabled[i]) l.Modulate = new Color(1, 1, 1, 0.5f);
            AddChild(_labels[i] = l);
        }
        AddChild(_up = Arrow(16, 2));
        AddChild(_down = Arrow(40, Size.Y - 10));
        UpdateCursor();
    }

    /// <summary>One of the skin's little arrows, for when there is more above or below.</summary>
    TextureRect Arrow(int skinY, float y) => new()
    {
        Texture = new AtlasTexture { Atlas = Skin, Region = new Rect2(88, skinY, 16, 8) },
        Position = new Vector2((Size.X - 16) / 2, y),
        MouseFilter = MouseFilterEnum.Ignore,
    };

    void UpdateCursor()
    {
        _top = Mathf.Clamp(_top, Index - _rows + 1, Index);
        for (int i = 0; i < _labels.Length; i++)
        {
            _labels[i].Visible = i >= _top && i < _top + _rows;
            _labels[i].Position = new Vector2(Padding + 4, Padding + (i - _top) * LineHeight - 2);
        }
        _up.Visible = _top > 0;
        _down.Visible = _top + _rows < _items.Length;
        _cursor.Position = new Vector2(Padding, Padding + (Index - _top) * LineHeight);
        _cursor.Size = new Vector2(Size.X - Padding * 2, LineHeight);
    }

    /// <summary>Pressed just now, or, in a list that scrolls, held long enough to repeat.</summary>
    bool Repeats(string action) => Input.IsActionJustPressed(action) || Scrolls && Input.IsActionPressed(action) && _held > 20 && _held % 4 == 0;

    void MoveTo(int index)
    {
        if (index == Index) return;
        Index = index;
        AudioManager.I.PlaySystemSe(0);
    }

    /// <summary>Waits for a choice. Returns the index, or -1 if cancelled (when allowed).</summary>
    public async Task<int> Select(Main main, bool cancellable = true)
    {
        UpdateCursor();
        await main.NextFrame(); // ignore the key press that opened this window
        while (true)
        {
            await main.NextFrame();
            _held = Input.IsActionPressed(Controls.Down) || Input.IsActionPressed(Controls.Up) ? _held + 1 : 0;
            // Held, it stops at the ends; a new press goes round to the other one.
            if (Repeats(Controls.Down)) MoveTo(Index + 1 < _items.Length ? Index + 1 : Input.IsActionJustPressed(Controls.Down) ? 0 : Index);
            else if (Repeats(Controls.Up)) MoveTo(Index > 0 ? Index - 1 : Input.IsActionJustPressed(Controls.Up) ? _items.Length - 1 : Index);
            else if (Scrolls && Input.IsActionJustPressed(Controls.Right)) MoveTo(Mathf.Min(Index + _rows, _items.Length - 1));
            else if (Scrolls && Input.IsActionJustPressed(Controls.Left)) MoveTo(Mathf.Max(Index - _rows, 0));
            else if (Input.IsActionJustPressed(Controls.Confirm))
            {
                if (!_enabled[Index]) { AudioManager.I.PlaySystemSe(3); continue; }
                AudioManager.I.PlaySystemSe(1);
                return Index;
            }
            else if (cancellable && Input.IsActionJustPressed(Controls.Cancel))
            {
                AudioManager.I.PlaySystemSe(2);
                return -1;
            }
            UpdateCursor();
        }
    }
}
