using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// DEBUG: remove with scripts/debug. The teleport list, longer than the screen, with real key presses: it scrolls, pages,
/// goes round at the ends, and its last area can be picked. Screenshots go to user://debug_menu_N.png.
/// Run with a window: Godot --path . res://tests/debug_menu_test.tscn
/// </summary>
public partial class DebugMenuTest : Node
{
    int _shot, _bad;
    Main _main = null!;
    CommandWindow List => _main.FindChildren("*", "Control", true, false).OfType<CommandWindow>().Last(w => !w.IsQueuedForDeletion());

    public override async void _Ready()
    {
        _main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(_main);
        await Wait(10);
        await _main.DebugLeaveTitle();
        await DebugMenu.Teleport(_main, System.Array.IndexOf(DebugMenu.Names, "World map")); // the opening scene has no menu
        await Wait(60);
        await Press(Controls.Cancel); await Wait(20);
        for (int i = 0; i < 20 && List.Selected != "Debug"; i++) await Press(Controls.Down);
        await Press(Controls.Confirm); await Wait(5);
        await Press(Controls.Confirm); await Wait(5);
        var names = DebugMenu.Names;
        var list = List;
        Check(list.Selected == names[0], "the list opens at the top"); await Shot();
        Check(list.Size.Y <= 416, "the list fits the screen");
        await Press(Controls.Right); Check(list.Index == 16, "Right goes a page down"); await Shot();
        await Press(Controls.Left); Check(list.Index == 0, "Left goes a page up");
        Input.ActionPress(Controls.Down); await Wait(60); Input.ActionRelease(Controls.Down); await Wait(3);
        Check(list.Index is > 5 and < 20, $"holding Down moves on ({list.Index})");
        Input.ActionPress(Controls.Down); await Wait(300); Input.ActionRelease(Controls.Down); await Wait(3);
        Check(list.Index == names.Length - 1, "held, it stops at the end"); await Shot();
        await Press(Controls.Down); Check(list.Index == 0, "a new press goes round");
        await Press(Controls.Up); Check(list.Selected == names[^1], "and back");
        await Press(Controls.Confirm); await Wait(60);
        Check(_main.Map!.MapId == 58, $"the last area opens (map {_main.Map.MapId})");
        GD.Print(_bad == 0 ? "RESULT PASS" : "RESULT FAIL");
        GetTree().Quit(_bad);
    }

    void Check(bool ok, string what) { GD.Print($"{(ok ? "ok" : "BAD")}: {what}"); if (!ok) _bad++; }
    async Task Wait(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }
    async Task Press(string action) { Input.ActionPress(action); await Wait(2); Input.ActionRelease(action); await Wait(3); }
    async Task Shot()
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng($"user://debug_menu_{_shot++}.png");
    }
}
