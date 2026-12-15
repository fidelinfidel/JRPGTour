using Godot;

namespace JRPGTour;

/// <summary>One game from Cracen's Grand JRPG Tour: a JRPGRPG List Dex entry (and, later, a boss or encounter).</summary>
[GlobalClass]
public partial class TourGame : Resource
{
    /// <summary>Its number on the tour list.</summary>
    [Export] public int Number { get; set; }
    [Export] public string Name { get; set; } = "";
    /// <summary>The viewer who picked it.</summary>
    [Export] public string PickedBy { get; set; } = "";
    /// <summary>Cracen's overall rating out of 10; 0 = not rated yet (still being played).</summary>
    [Export] public float Rating { get; set; }
    /// <summary>Cracen's one-line verdict on replaying it.</summary>
    [Export] public string Verdict { get; set; } = "";
    /// <summary>Hours it took him to finish; 0 = not finished.</summary>
    [Export] public float Hours { get; set; }
    /// <summary>Where it's fought: 1-3 = dungeons 1-3, 4 = the Valkyrie Profile double dungeon, 5 = the tower.</summary>
    [Export(PropertyHint.Range, "1,5")] public int Dungeon { get; set; } = 1;
    /// <summary>Front cover; null until box art is added (the Dex shows a title card instead).</summary>
    [Export] public Texture2D? BoxArt { get; set; }

    public static readonly string[] DungeonNames = { "", "Dungeon 1", "Dungeon 2", "Dungeon 3", "Dungeon 4", "Tower" };
}
