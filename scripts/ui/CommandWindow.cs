using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>A vertical list of commands with a cursor (Window_Command).</summary>
public partial class CommandWindow : RmWindow
{
    const int LineHeight = 24;
    readonly string[] _items;
    readonly bool[] _enabled;
    readonly NinePatchRect _cursor;
    public int Index;

    public CommandWindow(string[] items, float width, bool[]? enabled = null)
    {
        _items = items;
        _enabled = enabled ?? new bool[items.Length];
        if (enabled == null) for (int i = 0; i < items.Length; i++) _enabled[i] = true;
        Size = new Vector2(width, items.Length * LineHeight + Padding * 2);
        _cursor = MakeCursor();
        AddChild(_cursor);
        for (int i = 0; i < items.Length; i++)
        {
            var l = MakeLabel(items[i]);
            l.Position = new Vector2(Padding + 4, Padding + i * LineHeight - 2);
            if (!_enabled[i]) l.Modulate = new Color(1, 1, 1, 0.5f);
            AddChild(l);
        }
        UpdateCursor();
    }

    void UpdateCursor()
    {
        _cursor.Position = new Vector2(Padding, Padding + Index * LineHeight);
        _cursor.Size = new Vector2(Size.X - Padding * 2, LineHeight);
    }

    /// <summary>Waits for a choice. Returns the index, or -1 if cancelled (when allowed).</summary>
    public async Task<int> Select(Main main, bool cancellable = true)
    {
        UpdateCursor();
        await main.NextFrame(); // ignore the key press that opened this window
        while (true)
        {
            await main.NextFrame();
            if (Input.IsActionJustPressed(Controls.Down))
            {
                Index = (Index + 1) % _items.Length;
                AudioManager.I.PlaySystemSe(0);
            }
            else if (Input.IsActionJustPressed(Controls.Up))
            {
                Index = (Index + _items.Length - 1) % _items.Length;
                AudioManager.I.PlaySystemSe(0);
            }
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
