using System.Linq;
using Godot;

namespace JRPGTour;

/// <summary>
/// Checks a character sprite in game: jumps to a debug area, turns the player to face each direction and
/// saves screenshots to user://sprite_check_N.png. Run with a window:
/// Godot --path . res://tests/sprite_check_test.tscn -- --area=N
/// </summary>
public partial class SpriteCheckTest : Node
{
    public override async void _Ready()
    {
        int area = OS.GetCmdlineUserArgs().Select(a => a.StartsWith("--area=") ? int.Parse(a[7..]) : -1).DefaultIfEmpty(-1).Max();
        if (area < 0) area = 5;
        var main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(main);
        for (int i = 0; i < 10; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        await main.DebugLeaveTitle();
        await DebugMenu.Teleport(main, area);
        for (int i = 0; i < 90; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        var p = main.Map!.Player;
        GD.Print($"SPRITE player={p.CharacterName}|{p.CharacterIndex} map={main.Map.MapId}");
        int shot = 0;
        foreach (int d in new[] { 2, 4, 6, 8 })
        {
            p.SetDirection(d);
            for (int i = 0; i < 10; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            GetViewport().GetTexture().GetImage().SavePng($"user://sprite_check_{shot++}.png");
        }
        GetTree().Quit(0);
    }
}
