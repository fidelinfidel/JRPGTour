using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The Miza_Waltz quit gag: random requests never repeat back to back, and the title's Shutdown and Game End's
/// To Title / Shutdown all show one and then carry on instead of quitting. Screenshots go to user://game_end_N.png.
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

        // The picker: 29 requests, 3000 picks, never the same twice in a row, every one shows up.
        int n = Database.I.System.QuitRequests.Length, last = -1;
        var seen = new System.Collections.Generic.HashSet<int>();
        bool repeats = false;
        for (int k = 0; k < 3000; k++)
        {
            int i = QuitPrompt.NextIndex(n);
            repeats |= i == last;
            seen.Add(i);
            last = i;
        }
        bool picker = n == 29 && !repeats && seen.Count == n;
        GD.Print($"picker requests={n} repeats={repeats} seen={seen.Count}");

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
        for (int i = 0; i < 6; i++) await Press(Controls.Down);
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

        GD.Print($"RESULT picker={picker} title={titleStays} toTitle={toTitle} shutdown={shutdown} menuClosed={closed}");
        GetTree().Quit(picker && titleStays && toTitle && shutdown && closed ? 0 : 1);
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
