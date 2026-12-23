using System.Linq;
using Godot;

namespace JRPGTour;

/// <summary>
/// Checks the database in data/database loads and holds what the game needs.
/// Run: Godot --headless --path . res://tests/database_test.tscn   (exit code 0 = all passed)
/// </summary>
public partial class DatabaseTest : Node
{
    int _failed;

    void Check(bool ok, string what)
    {
        GD.Print((ok ? "PASS " : "FAIL ") + what);
        if (!ok) _failed++;
    }

    public override void _Ready()
    {
        var db = Database.I;
        var sys = db.System;
        Check(sys.StartMapId == 8 && sys.StartPosition == new Vector2I(15, 12), "new game starts in the apartment");
        Check(sys.StartingParty.SequenceEqual(new[] { 1 }), "new game party is Cracen");
        Check(sys.Currency == "Bits", "money is Bits");
        Check(sys.SystemSounds.Count == 24 && sys.SystemSounds.All(s => s != null && s.Name != ""), "24 system sounds");
        Check(sys.Flags.Length > 9 && sys.Flags[6] == "DidPetCrono" && sys.Flags[9] == "LostWoodsComplete", "flag numbers unchanged");
        Check(sys.Counters.Length > 2 && sys.Counters[1] == "CronoAcq", "counter numbers unchanged");
        Check(db.FindMap("JRPGTown") == 2 && db.FindMap("Route1LostWoods") == 11, "maps by name");

        Check(db.Actors.Count == 5, "five party members");
        Check(new[] { "Cracen", "Crono", "Deformed", "MisterJRPG", "ManaDryad" }.Select(db.FindActor).SequenceEqual(new[] { 1, 2, 3, 4, 5 }), "party members by name");
        Check(db.Actors.Values.All(a => a.Skills.Count == (a == db.Actor(2) ? 1 : 3) && a.Skills.All(s => s != null && s.Name != "")) && db.Actor(2)!.Skills[0].Name == "Meow", "everyone has three skills, Crono only Meow");
        Check(db.Actor(1)!.MaxLevel == 1 && db.Actor(2)!.MaxLevel == 30, "Cracen stays level 1; others reach 30");
        Check(db.Actors.Values.All(a => a.StatsAtLevel1.Length == 8 && a.StatsAtMaxLevel.Length == 8 && a.StatAt(Stat.MaxHp, 1) > 0), "stats are set");

        foreach (var name in new[] { "Potion", "Coffee", "Pizza", "BarrelChan Promise Ring" })
            Check(db.FindItem(name) != null, $"scenes' item \"{name}\" exists");
        var gags = db.Items.Values.Where(i => i.Kind == ItemData.Kinds.Gag).ToList();
        Check(gags.Count == 58, $"58 gag items ({gags.Count})");
        Check(gags.All(g => g.FromGame != "" && g.Description != "" && g.Price > 0), "gag items have a game, description and price");
        Check(gags.Select(g => g.FromGame).Distinct().Count() == gags.Count, "one gag item per game");
        Check(db.Items.Values.Count(i => i.Kind == ItemData.Kinds.Equip && i.Slot == EquipSlot.Special && i.EquipFor > 0) == 6, "six equipment items made for party members");

        // Menu description boxes show two lines, 512 px wide.
        foreach (var it in db.Items.Values)
        {
            int lines = TextBox.Wrap(it.Description, 544 - RmWindow.Padding * 2 - 8).Count;
            if (lines > 2) Check(false, $"\"{it.Name}\" description fits in two lines ({lines})");
        }
        Check(true, "item descriptions checked for length");

        GD.Print(_failed == 0 ? "ALL PASSED" : $"{_failed} FAILED");
        GetTree().Quit(_failed == 0 ? 0 : 1);
    }
}
