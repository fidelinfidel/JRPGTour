using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// Checks the tour list loads, then drives the JRPGRPG List Dex with half the games beaten, saving screenshots
/// to user://dex_screen_N.png. Run with a window: Godot --path . res://tests/dex_screen_test.tscn
/// Exit code 0 = 204 games in list order with the expected dungeon counts, and the screen closed.
/// </summary>
public partial class DexScreenTest : Node
{
    Main _main = null!;
    int _shot;

    public override async void _Ready()
    {
        _main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(_main);
        await Wait(10);
        var tour = Database.I.Tour.Games;
        bool list = tour.Count == 204 && tour.Select(g => g.Number).SequenceEqual(Enumerable.Range(1, 204))
            && new[] { 35, 25, 40, 75, 29 }.SequenceEqual(Enumerable.Range(1, 5).Select(d => tour.Count(g => g.Dungeon == d)))
            && tour[0].Name == "Suikoden" && tour[0].Hours > 20 && tour[0].Rating == 6;
        GD.Print($"list ok={list}");

        await _main.DebugLeaveTitle();
        await DebugMenu.Teleport(_main, 5);
        DebugMenu.FillDex();
        GameApi.I.AddToDex("Chrono Trigger");

        var screen = new DexScreen(_main);
        _main.AddChild(screen);
        var run = screen.Run();
        await Wait(10); await Shot();                                 // All, #1 highlighted
        await Press(Controls.Confirm); await Shot();                  // #1 Suikoden entry
        await Press(Controls.Cancel);
        await Press(Controls.Right); await Shot();                    // #2: not beaten
        for (int i = 0; i < 4; i++) await Press(Controls.Down);
        await Shot();                                                 // scrolled
        for (int i = 0; i < 5; i++) await Press(Controls.Up);         // up to the tabs
        await Press(Controls.Right); await Press(Controls.Right); await Shot();   // Dungeon 2
        await Press(Controls.Down); await Shot();
        await Press(Controls.Cancel);
        await Wait(5);
        GD.Print($"RESULT list={list} closed={run.IsCompleted}");
        GetTree().Quit(list && run.IsCompleted ? 0 : 1);
    }

    async Task Wait(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }

    async Task Press(string action)
    {
        Input.ActionPress(action);
        await Wait(2);
        Input.ActionRelease(action);
        await Wait(3);
    }

    async Task Shot()
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng($"user://dex_screen_{_shot++}.png");
    }
}
