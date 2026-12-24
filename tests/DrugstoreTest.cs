using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// Onett's drugstore, played: in through the door on the Onett map, up to the counter to open Nakuri's shop, the ATM,
/// the payphone's save screen, and back out. Screenshots go to user://drugstore_N.png.
/// Run with a window: Godot --path . res://tests/drugstore_test.tscn
/// </summary>
public partial class DrugstoreTest : Node
{
    Main _main = null!;
    int _shot;
    Player P => _main.Map!.Player;

    public override async void _Ready()
    {
        _main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(_main);
        await Wait(10);
        await _main.DebugLeaveTitle();
        await DebugMenu.Teleport(_main, 9); // Onett, story state as on arrival
        await Wait(30);

        // From just below the door, walk up into it.
        P.MoveTo(21, 10); P.Direction = 8;
        await Wait(5);
        await Walk(Controls.Up, 1);
        for (int i = 0; i < 300 && _main.Map!.MapId != 15; i++) await Wait(1); // the door swings open first
        for (int i = 0; i < 100 && _main.IsBusy; i++) await Wait(1);
        await Wait(10);
        bool entered = _main.Map!.MapId == 15 && P.X == 10 && P.Y == 15;
        await Shot();                                                     // 0: just inside

        // Up the middle aisle to the counter and talk to Nakuri across it.
        await Walk(Controls.Up, 6);
        await Press(Controls.Confirm); await Wait(20);
        bool shop = _main.GetChildren().OfType<ShopScreen>().Any();
        await Shot();                                                     // 1: the shop
        await Press(Controls.Cancel); await Wait(20);
        bool shopClosed = !_main.GetChildren().OfType<ShopScreen>().Any(s => !s.IsQueuedForDeletion());

        // Over to the ATM (nothing happens yet), then up the left side to the payphone.
        await Walk(Controls.Left, 5);
        await Face(Controls.Left);
        await Press(Controls.Confirm); await Wait(20);
        bool atmQuiet = !_main.IsBusy;
        await Walk(Controls.Up, 2); await Walk(Controls.Left, 1); await Walk(Controls.Up, 2);
        await Shot();                                                     // 2: at the payphone
        await Face(Controls.Up);
        await Press(Controls.Confirm); await Wait(20);
        bool save = _main.GetChildren().OfType<SaveFileScreen>().Any();
        await Shot();                                                     // 3: save screen
        await Press(Controls.Cancel); await Wait(20);

        // Back down to the entrance and out.
        await Walk(Controls.Down, 1); await Walk(Controls.Right, 1); await Walk(Controls.Down, 3); await Walk(Controls.Right, 5); await Walk(Controls.Down, 10);
        await Wait(60);
        bool left = _main.Map!.MapId == 14 && P.X == 21 && P.Y == 10;
        await Shot();                                                     // 4: back in Onett

        GD.Print($"RESULT entered={entered} shop={shop} shopClosed={shopClosed} atmQuiet={atmQuiet} save={save} left={left} at={_main.Map!.MapId}:{P.X},{P.Y}");
        GetTree().Quit(entered && shop && shopClosed && atmQuiet && save && left ? 0 : 1);
    }

    async Task Walk(string dir, int tiles)
    {
        for (int i = 0; i < tiles; i++)
        {
            int x = P.X, y = P.Y;
            Input.ActionPress(dir);
            for (int f = 0; f < 40 && P.X == x && P.Y == y && !_main.IsBusy; f++) await Wait(1);
            Input.ActionRelease(dir);
            for (int f = 0; f < 40 && P.IsMoving; f++) await Wait(1);
            await Wait(2);
        }
    }

    async Task Face(string dir) { Input.ActionPress(dir); await Wait(1); Input.ActionRelease(dir); await Wait(4); }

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
        GetViewport().GetTexture().GetImage().SavePng($"user://drugstore_{_shot++}.png");
    }
}
