using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The Options screen, from the title and the menu: each action's key, alternate key and gamepad button. Confirm
/// on one waits for the new key or button; one already used elsewhere swaps places. Under them are
/// Stream-safe music (see <see cref="Settings"/>) and putting the default controls back.
/// </summary>
public partial class ControlsScreen : CanvasLayer
{
    const int W = 544, H = 416, Line = 24, P = RmWindow.Padding, HelpH = 72;
    const int NameW = 136, ColW = (W - P * 2 - NameW) / Controls.SlotCount, WideW = 252;
    const int WaitFrames = 5 * 60; // how long it listens for a new key before giving up
    static readonly string[] Headers = { "Key", "Alternate", "Gamepad" };
    static readonly int MusicRow = Controls.Actions.Length, ResetRow = MusicRow + 1;

    readonly Main _main;
    TextBox _help = null!;
    RmWindow _list = null!;
    Control _rows = null!;
    NinePatchRect _cursor = null!;
    int _row, _col;
    bool _listening;
    long? _heard;

    public ControlsScreen(Main main)
    {
        _main = main;
        Layer = 40;
    }

    public override void _Ready()
    {
        AddChild(new ColorRect { Color = Colors.Black, Size = new Vector2(W, H) });
        var help = new RmWindow { Size = new Vector2(W, HelpH) };
        AddChild(help);
        _help = new TextBox(new Vector2(W - P * 2 - 8, Line * 2)) { Position = new Vector2(P + 4, P - 2) };
        help.AddChild(_help);
        _list = new RmWindow { Position = new Vector2(0, HelpH), Size = new Vector2(W, H - HelpH) };
        AddChild(_list);
        _cursor = RmWindow.MakeCursor();
        _list.AddChild(_cursor);
        _rows = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        _list.AddChild(_rows);
        Refresh();
    }

    /// <summary>Shows the screen over everything until the player backs out.</summary>
    public static async Task Open(Main main)
    {
        var screen = new ControlsScreen(main);
        main.AddChild(screen);
        await screen.Run();
        screen.QueueFree();
    }

    async Task Run()
    {
        await _main.NextFrame(); // ignore the key press that opened the screen
        while (true)
        {
            await _main.NextFrame();
            int rows = ResetRow + 1;
            if (Input.IsActionJustPressed(Controls.Down)) _row = (_row + 1) % rows;
            else if (Input.IsActionJustPressed(Controls.Up)) _row = (_row + rows - 1) % rows;
            else if (_row == MusicRow && (Input.IsActionJustPressed(Controls.Right) || Input.IsActionJustPressed(Controls.Left) || Input.IsActionJustPressed(Controls.Confirm)))
                Settings.StreamSafeMusic = !Settings.StreamSafeMusic;
            else if (_row < MusicRow && Input.IsActionJustPressed(Controls.Right)) _col = (_col + 1) % Controls.SlotCount;
            else if (_row < MusicRow && Input.IsActionJustPressed(Controls.Left)) _col = (_col + Controls.SlotCount - 1) % Controls.SlotCount;
            else if (Input.IsActionJustPressed(Controls.Cancel)) { AudioManager.I.PlaySystemSe(2); return; }
            else if (Input.IsActionJustPressed(Controls.Confirm))
            {
                AudioManager.I.PlaySystemSe(1);
                if (_row == ResetRow) await AskReset();
                else await Rebind();
                Refresh();
                continue;
            }
            else continue;
            AudioManager.I.PlaySystemSe(0);
            Refresh();
        }
    }

    // ------------------------------------------------------------------ changing a binding

    async Task Rebind()
    {
        string action = Controls.Actions[_row];
        bool pad = _col == Controls.Pad;
        _heard = null;
        _listening = true;
        for (int left = WaitFrames; left > 0 && _heard == null; left--)
        {
            _help.Text = $"Press a new {(pad ? "gamepad button" : "key")} for {Controls.ActionName(action)}.\nKeeps the old one in {(left + 59) / 60}...";
            await _main.NextFrame();
        }
        _listening = false;
        if (_heard is not { } code) { AudioManager.I.PlaySystemSe(2); return; }

        // Bound only once it's let go, so the new key doesn't also act on this screen.
        while (pad ? PadHeld((JoyButton)code) : Input.IsPhysicalKeyPressed((Key)code)) await _main.NextFrame();
        Controls.Bind(action, _col, code);
        AudioManager.I.PlaySystemSe(4);
        await _main.NextFrame();
    }

    static bool PadHeld(JoyButton button)
    {
        foreach (int device in Input.GetConnectedJoypads())
            if (Input.IsJoyButtonPressed(device, button)) return true;
        return false;
    }

    public override void _Input(InputEvent e)
    {
        if (!_listening || _heard != null) return;
        if (_col == Controls.Pad)
        {
            if (e is InputEventJoypadButton { Pressed: true } b) _heard = (long)b.ButtonIndex;
        }
        // The Windows key belongs to the system, so it can't be bound.
        else if (e is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: not (Key.None or Key.Meta) } k)
            _heard = (long)k.PhysicalKeycode;
    }

    async Task AskReset()
    {
        _help.Text = "Put every control back to its default?";
        var choice = new CommandWindow(new[] { "Yes", "No" }, 120) { Index = 1 };
        choice.Position = new Vector2((W - choice.Size.X) / 2, HelpH + P + (ResetRow + 1) * Line - choice.Size.Y);
        AddChild(choice);
        int picked = await choice.Select(_main);
        choice.QueueFree();
        if (picked == 0) Controls.ResetToDefaults();
    }

    // ------------------------------------------------------------------ drawing

    static float RowY(int row) => P + (row + 1) * Line + (row >= MusicRow ? Line : 0); // a gap under the controls

    void Refresh()
    {
        foreach (var c in _rows.GetChildren()) { _rows.RemoveChild(c); c.QueueFree(); }
        for (int c = 0; c < Headers.Length; c++)
            Text(Headers[c], c, P).Modulate = RmWindow.TextColor(16);
        for (int r = 0; r < MusicRow; r++)
        {
            string action = Controls.Actions[r];
            Text(Controls.ActionName(action), -1, RowY(r)).Modulate = RmWindow.TextColor(16);
            for (int c = 0; c < Controls.SlotCount; c++) Text(Controls.SlotName(action, c), c, RowY(r));
        }
        Text("Stream-safe music", -1, RowY(MusicRow)).Modulate = RmWindow.TextColor(16);
        var state = Text(Settings.StreamSafeMusic ? "On" : "Off", -1, RowY(MusicRow));
        state.Position += new Vector2(WideW - 40, 0);
        Text("Reset controls to defaults", -1, RowY(ResetRow));

        bool wide = _row >= MusicRow;
        _cursor.Position = new Vector2(P + (wide ? 0 : NameW + _col * ColW), RowY(_row));
        _cursor.Size = new Vector2(wide ? WideW : ColW, Line);
        _help.Text = _row == MusicRow ? (Settings.StreamSafeMusic ? "On: battles only play music that's safe to stream." : "Off: battles can play the real games' music.\nDon't stream or record with this off.")
            : _row == ResetRow ? "Puts every control back to how it was at first."
            : "Pick one to change it.\nOne that's already in use swaps places.";
    }

    /// <summary>Text in a column, squeezed to fit; column -1 is the names on the left.</summary>
    Label Text(string text, int col, float y)
    {
        var l = RmWindow.MakeLabel(text);
        l.Position = new Vector2(P + 4 + (col < 0 ? 0 : NameW + col * ColW), y - 2);
        float w = RmWindow.Font.GetStringSize(text, HorizontalAlignment.Left, -1, RmWindow.FontSize).X;
        if (col >= 0 && w > ColW - 8) l.Scale = new Vector2((ColW - 8) / w, 1); // as VX Ace does
        _rows.AddChild(l);
        return l;
    }
}
