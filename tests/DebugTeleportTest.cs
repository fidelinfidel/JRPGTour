using System.Linq;
using Godot;

namespace JRPGTour;

/// <summary>
/// DEBUG: remove with scripts/debug. Starts the game, jumps to one debug area and lets it run for three
/// seconds. Run once per area: Godot --headless --path . res://tests/debug_teleport_test.tscn -- --area=N
/// Exit code 0 = arrived on the right map with the area's flags set.
/// </summary>
public partial class DebugTeleportTest : Node
{
    public override async void _Ready()
    {
        int area = OS.GetCmdlineUserArgs().Select(a => a.StartsWith("--area=") ? int.Parse(a[7..]) : -1).DefaultIfEmpty(-1).Max();
        var main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(main);
        for (int i = 0; i < 10; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        await main.DebugLeaveTitle();
        await DebugMenu.Teleport(main, area);
        int frames = OS.GetCmdlineUserArgs().Select(a => a.StartsWith("--frames=") ? int.Parse(a[9..]) : -1).DefaultIfEmpty(-1).Max();
        if (frames < 0) frames = 180;
        for (int i = 0; i < frames; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);

        // Read the window first: GameApi calls close the message window, as every scene command does.
        bool message = main.Message.IsOpen, scene = GameApi.SceneRunning;
        var g = GameApi.I;
        var p = main.Map!.Player;
        GD.Print($"RESULT area={area} name=\"{DebugMenu.Names[area]}\" map={main.Map.MapId} pos={p.X},{p.Y} hidden={p.Transparent} " +
                 $"party=[{string.Join(",", GameState.I.Party)}] ChronoAcq={g.Counter("ChronoAcq")} " +
                 $"flags={string.Join(",", new[] { "DidPetChrono", "OpenWindows", "TalkToCrono", "GetWakeup", "LeftouseFirstTime", "LostWoodsComplete" }.Where(f => g.Flag(f)))} " +
                 $"pizza={g.ItemCount("Pizza")} scene={scene} message={message}");
        GetTree().Quit(0);
    }
}
