using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// Remaps controls with real key and gamepad events, from the title and the menu: a new key, one in use (swaps),
/// an empty alternate, a gamepad button, waiting it out, loading them again, a damaged file, and the reset.
/// Uses its own file, never the player's. Screenshots go to user://controls_screen_N.png.
/// Run with a window: Godot --path . res://tests/controls_screen_test.tscn
/// </summary>
public partial class ControlsScreenTest : Node
{
    const string TestFile = "user://controls_test.cfg";
    Main _main = null!;
    int _shot;
    bool _all = true;

    public override async void _Ready()
    {
        Controls.FilePath = TestFile;
        DirAccess.RemoveAbsolute(TestFile);
        Controls.Register();
        _main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(_main);
        await Wait(60);

        // Title > Controls.
        var title = _main.GetChildren().OfType<TitleScreen>().First();
        for (int i = title.Commands.Index; i < TitleScreen.ControlsCommand; i++) await Tap(Key.Down);
        await Shot();                                                          // 0: title
        await Tap(Key.Z); await Wait(5); await Shot();                         // 1: the screen
        Check("opens from title", Screen() != null);

        // Confirm's key becomes C: Z stops working, C works, and pressing C didn't act on the screen.
        for (int i = 0; i < 4; i++) await Tap(Key.Down);
        await Tap(Key.Z); await Wait(5); await Shot();                         // 2: waiting for a key
        await Tap(Key.C); await Wait(5);
        Check("new key", Is(Controls.Confirm, Controls.MainKey, Key.C) && Does(Key.C, Controls.Confirm) && !Does(Key.Z, Controls.Confirm));

        // Then X, which Cancel uses: they swap, and the screen stays open.
        await Tap(Key.C); await Wait(5); await Tap(Key.X); await Wait(5);
        Check("swap", Is(Controls.Confirm, Controls.MainKey, Key.X) && Is(Controls.Cancel, Controls.MainKey, Key.C) && Screen() != null);

        // Dash's empty alternate takes Escape; Cancel keeps its other key.
        await Tap(Key.Down); await Tap(Key.Down); await Tap(Key.Right);
        await Tap(Key.X); await Wait(5); await Tap(Key.Escape); await Wait(5);
        Check("empty alternate", Is(Controls.Dash, Controls.AltKey, Key.Escape) && Is(Controls.Cancel, Controls.AltKey, Key.None) && Is(Controls.Cancel, Controls.MainKey, Key.C));

        // Gamepad: Dash to B swaps with Cancel; a keyboard key isn't taken for it.
        await Tap(Key.Right); await Tap(Key.X); await Wait(5);
        await Tap(Key.Q); await TapPad(JoyButton.B); await Wait(5);
        Check("gamepad", Controls.Bound(Controls.Dash, Controls.Pad) == (long)JoyButton.B && Controls.Bound(Controls.Cancel, Controls.Pad) == (long)JoyButton.X);
        await Shot();                                                          // 3: everything changed

        // Waiting it out changes nothing.
        await Tap(Key.X); await Wait(5 * 60 + 20);
        Check("timeout", Controls.Bound(Controls.Dash, Controls.Pad) == (long)JoyButton.B && Screen() != null);

        // Loaded again as after a restart, then from damaged files.
        Controls.Register();
        Check("saved", Is(Controls.Confirm, Controls.MainKey, Key.X) && Is(Controls.Dash, Controls.AltKey, Key.Escape) && Does(Key.X, Controls.Confirm));
        string good = FileAccess.GetFileAsString(TestFile);
        Write("[confirm]\nkey=\"what\"\n");
        Controls.Register();
        Check("damaged file", Is(Controls.Confirm, Controls.MainKey, Key.Z) && Is(Controls.Cancel, Controls.MainKey, Key.X));
        Write(good);
        Controls.Register();

        // Back out with the new Cancel, then open it from the menu in game and move with a remapped world.
        await Tap(Key.C); await Wait(5);
        Check("cancel closes", Screen() == null);
        await _main.DebugLeaveTitle();
        await DebugMenu.Teleport(_main, 5);
        await Wait(30);
        await Tap(Key.C); await Wait(5);
        for (int i = 0; i < 6; i++) await Tap(Key.Down);
        await Shot();                                                          // 4: the menu
        await Tap(Key.X); await Wait(5);
        Check("opens from menu", Screen() != null);

        // Reset: No keeps them, Yes puts the defaults back.
        await Tap(Key.Up); await Tap(Key.X); await Wait(5); await Shot();      // 5: the question
        await Tap(Key.X); await Wait(5);
        Check("reset no", Is(Controls.Confirm, Controls.MainKey, Key.X));
        await Tap(Key.X); await Wait(5); await Tap(Key.Up); await Tap(Key.X); await Wait(5);
        Check("reset yes", Is(Controls.Confirm, Controls.MainKey, Key.Z) && Is(Controls.Dash, Controls.AltKey, Key.None)
            && Controls.Bound(Controls.Dash, Controls.Pad) == (long)JoyButton.X);
        await Shot();                                                          // 6: defaults again
        await Tap(Key.Escape); await Wait(5); await Tap(Key.Escape); await Wait(10);
        Check("back to the map", Screen() == null && !_main.IsBusy);

        DirAccess.RemoveAbsolute(TestFile);
        GD.Print($"RESULT all={_all}");
        GetTree().Quit(_all ? 0 : 1);
    }

    void Check(string what, bool ok) { _all &= ok; GD.Print($"{(ok ? "ok  " : "FAIL")} {what}"); }

    ControlsScreen? Screen() => _main.GetChildren().OfType<ControlsScreen>().FirstOrDefault(s => !s.IsQueuedForDeletion());
    static bool Is(string action, int slot, Key key) => Controls.Bound(action, slot) == (long)key;
    static bool Does(Key key, string action) => new InputEventKey { PhysicalKeycode = key, Pressed = true }.IsActionPressed(action);
    static void Write(string text) { using var f = FileAccess.Open(TestFile, FileAccess.ModeFlags.Write); f.StoreString(text); }

    async Task Tap(Key key)
    {
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = true });
        await Wait(3);
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = false });
        await Wait(3);
    }

    async Task TapPad(JoyButton button)
    {
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = button, Pressed = true });
        await Wait(3);
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = button, Pressed = false });
        await Wait(3);
    }

    async Task Wait(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }

    async Task Shot()
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng($"user://controls_screen_{_shot++}.png");
    }
}
