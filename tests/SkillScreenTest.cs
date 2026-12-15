using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// Opens the Skills menu, steps through it and saves screenshots to user://skill_screen_N.png.
/// Run with a window (not headless): Godot --path . res://tests/skill_screen_test.tscn
/// Exit code 0 = the screen opened, switched members and closed.
/// </summary>
public partial class SkillScreenTest : Node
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

        var screen = new SkillScreen(_main);
        _main.AddChild(screen);
        var run = screen.Run();
        await Wait(10); await Shot();               // Cracen
        await Press(Controls.Down); await Shot();   // Follower Strike
        await Press(Controls.Right); await Shot();  // Crono
        await Press(Controls.Cancel);
        await Wait(5);
        GD.Print($"RESULT closed={run.IsCompleted}");
        GetTree().Quit(run.IsCompleted ? 0 : 1);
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
        GetViewport().GetTexture().GetImage().SavePng($"user://skill_screen_{_shot++}.png");
    }
}
