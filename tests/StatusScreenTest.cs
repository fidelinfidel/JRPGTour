using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// Opens the Status menu for Cracen (with some Love of JRPGs, followers and the ring on) and Crono, saving
/// screenshots to user://status_screen_N.png. Run with a window: Godot --path . res://tests/status_screen_test.tscn
/// Exit code 0 = Love of JRPGs raised Cracen's stats as the doc says and the screen closed.
/// </summary>
public partial class StatusScreenTest : Node
{
    Main _main = null!;
    int _shot;

    public override async void _Ready()
    {
        _main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(_main);
        await Wait(10);
        await _main.DebugLeaveTitle();
        await DebugMenu.Teleport(_main, 5); // JRPG Town: Cracen and Crono
        DebugMenu.GiveEveryItem();
        var cracen = GameState.I.Actor(1);
        int atk = cracen.Param(Stat.Atk), def = cracen.Param(Stat.Def), hp = cracen.Mhp;
        GameApi.I.GiveLove(25);        // two lots of 10: +4 ATK, +4 DEF, +20 HP
        GameApi.I.GiveFollowers(120);
        cracen.Equip(EquipSlot.Special, "cracen_s_old_pc");
        bool love = cracen.Param(Stat.Atk) == atk + 4 && cracen.Param(Stat.Def) == def + 4 && cracen.Mhp == hp + 20;

        var screen = new StatusScreen(_main);
        _main.AddChild(screen);
        var run = screen.Run();
        await Wait(10); await Shot();               // Cracen
        await Press(Controls.Right); await Shot();  // Crono
        await Press(Controls.Cancel);
        await Wait(5);
        GD.Print($"RESULT love={love} closed={run.IsCompleted}");
        GetTree().Quit(love && run.IsCompleted ? 0 : 1);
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
        GetViewport().GetTexture().GetImage().SavePng($"user://status_screen_{_shot++}.png");
    }
}
