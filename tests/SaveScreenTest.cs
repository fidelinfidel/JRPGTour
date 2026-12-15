using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// Opens the save screen in JRPG Town and saves to File 1, saving screenshots to user://save_screen_N.png.
/// Run with a window: Godot --path . res://tests/save_screen_test.tscn
/// </summary>
public partial class SaveScreenTest : Node
{
    Main _main = null!;
    int _shot;

    public override async void _Ready()
    {
        _main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(_main);
        await Wait(10);
        await _main.DebugLeaveTitle();
        await DebugMenu.Teleport(_main, 5);
        await Wait(30);

        GameApi.I.GiveLove(12);
        GameApi.I.GiveFollowers(340);
        GameApi.I.AddToDex("Suikoden");
        GameApi.I.AddToDex("Chrono Trigger");

        // Save to File 16 (empty): no question, then the saved note.
        var save = _main.OpenSaveScreen();
        await Wait(10); await Shot();                                  // 0: list from File 1
        await Press(Controls.Up); await Shot();                        // 1: wrapped to File 16
        await Press(Controls.Confirm); await Wait(5); await Shot();    // 2: saved note
        await Press(Controls.Confirm); await Wait(5);
        bool first = save.IsCompleted && save.Result && SaveSystem.Read(15)?.Followers == 340;

        // Save over it: the overwrite question, No keeps the list open, Yes saves.
        GameApi.I.GiveFollowers(10);
        save = _main.OpenSaveScreen();
        await Wait(10);
        await Press(Controls.Up);
        await Press(Controls.Confirm); await Shot();                   // 3: overwrite? (No)
        await Press(Controls.Confirm); await Wait(5);
        bool kept = !save.IsCompleted && SaveSystem.Read(15)?.Followers == 340;
        await Press(Controls.Confirm);
        await Press(Controls.Up); await Shot();                        // 4: Yes highlighted
        await Press(Controls.Confirm); await Wait(5); await Shot();    // 5: saved note, updated slot
        await Press(Controls.Cancel); await Wait(5);
        bool over = save.IsCompleted && save.Result && SaveSystem.Read(15)?.Followers == 350;

        // Load list, with the area names worked out from the map (a shop shows "JRPG Town").
        var load = new SaveFileScreen(saveMode: false);
        _main.AddChild(load);
        await Wait(10); await Shot();                                  // 6
        load.QueueFree();
        bool area = Database.AreaName(6) == "JRPG Town" && Database.AreaName(2) == "JRPG Town" && Database.AreaName(8) == "";

        GD.Print($"RESULT first={first} kept={kept} over={over} area={area}");
        GetTree().Quit(first && kept && over && area ? 0 : 1);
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
        GetViewport().GetTexture().GetImage().SavePng($"user://save_screen_{_shot++}.png");
    }
}
