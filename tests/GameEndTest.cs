using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The Miza_Waltz quit gag: the only request is the Mimikyu hat, and the title's Shutdown and Game End's
/// To Title / Shutdown all show it and then carry on instead of quitting. Screenshots go to user://game_end_N.png.
/// Run with a window: Godot --path . res://tests/game_end_test.tscn
/// </summary>
public partial class GameEndTest : Node
{
    Main _main = null!;
    int _shot;

    public override async void _Ready()
    {
        _main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(_main);
        await Wait(60);

        // The request: only the Mimikyu hat, however many times the player tries to quit.
        var requests = Database.I.System.QuitRequests;
        bool request = requests.Length == 1 && requests[0].Contains("Mimikyu hat")
            && Enumerable.Range(0, 100).All(_ => QuitPrompt.NextIndex(requests.Length) == 0);

        // Title: Shutdown asks, Yes leaves the title up.
        var title = (TitleScreen)typeof(Main).GetField("_title", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(_main)!;
        for (int i = title.Commands.Index; i < TitleScreen.Shutdown; i++) await Press(Controls.Down);
        await Press(Controls.Confirm); await Wait(5); await Shot();     // 0: title prompt
        await Press(Controls.Confirm); await Wait(10); await Shot();    // 1: back on the title
        bool titleStays = IsInstanceValid(title) && title.IsInsideTree() && !Prompts();

        // In game: Game End > To Title, then Game End > Shutdown, both come back to the menu.
        await _main.DebugLeaveTitle();
        await DebugMenu.Teleport(_main, 5);
        await Wait(30);
        await Press(Controls.Cancel); await Wait(5);
        for (int i = 0; i < 7; i++) await Press(Controls.Down);
        await Press(Controls.Confirm); await Wait(3);                   // Game End window
        await Press(Controls.Confirm); await Wait(5); await Shot();     // 2: To Title prompt
        await Press(Controls.Confirm); await Wait(10); await Shot();    // 3: back in the menu
        bool toTitle = _main.Map != null && !Prompts() && _main.IsBusy;
        await Press(Controls.Confirm); await Wait(3);
        await Press(Controls.Down);
        await Press(Controls.Confirm); await Wait(5); await Shot();     // 4: Shutdown prompt
        await Press(Controls.Down); await Press(Controls.Confirm); await Wait(10);
        bool shutdown = _main.Map != null && !Prompts();
        await Press(Controls.Cancel); await Wait(10);
        bool closed = !_main.IsBusy;

        GD.Print($"RESULT request={request} title={titleStays} toTitle={toTitle} shutdown={shutdown} menuClosed={closed}");
        GetTree().Quit(request && titleStays && toTitle && shutdown && closed ? 0 : 1);
    }

    bool Prompts() => _main.GetChildren().OfType<QuitPrompt>().Any(p => !p.IsQueuedForDeletion());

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
        GetViewport().GetTexture().GetImage().SavePng($"user://game_end_{_shot++}.png");
    }
}
