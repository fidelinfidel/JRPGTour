using System.Collections.Generic;
using Godot;

namespace JRPGTour;

/// <summary>
/// Headless check that Dialogue Manager scenes can drive the game API.
/// Run: Godot --headless --path . res://tests/scene_api_test.tscn  (exit code 0 = pass)
/// </summary>
public partial class SceneApiTest : Node
{
    public override async void _Ready()
    {
        var failures = new List<string>();
        void Check(bool ok, string what) { if (!ok) failures.Add(what); GD.Print((ok ? "PASS " : "FAIL ") + what); }

        GameState.I.NewGame();
        int gold = GameState.I.Gold;
        await GameApi.I.RunScene("tests/api_test");

        var g = GameApi.I;
        Check(g.Flag("api_test_flag"), "new flag set from a scene");
        Check(GameState.I.GetSwitch(6), "flag name matching switch DidPetChrono sets switch 6");
        Check(g.ItemCount("Potion") == 1, "GiveItem 2 then TakeItem 1 leaves 1 Potion");
        Check(GameState.I.Gold == gold + 50, "GiveBits(50)");
        Check(g.Counter("api_test_counter") == 4, "AddCounter 3 then 1 = 4");
        Check(g.InParty("Chrono"), "JoinParty(\"Chrono\")");
        Check(g.Counter("api_test_branch") == 1, "if/and conditions call C# methods");
        Check(g.Flag("api_test_battle_won"), "awaited Task<bool> StartBattle in a condition");
        Check(g.Flag("api_test_nested"), "RunScene can chain into another title");
        Check(!g.SceneRunning, "SceneRunning resets when the scene ends");
        Check(Keys.Find(Database.I.MapInfos, "JRPGTown") == 2, "map names resolve to ids");

        GD.Print(failures.Count == 0 ? "ALL PASSED" : $"{failures.Count} FAILED");
        GetTree().Quit(failures.Count == 0 ? 0 : 1);
    }
}
