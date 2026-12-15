using Godot;

namespace JRPGTour;

/// <summary>Game-wide settings: title screen, where a new game starts, money, system sounds and the named story flags.</summary>
[GlobalClass]
public partial class SystemData : Resource
{
    [ExportGroup("Title screen")]
    [Export] public string GameTitle { get; set; } = "";
    /// <summary>Draw the game title over the title images.</summary>
    [Export] public bool DrawTitle { get; set; } = true;
    /// <summary>Title images in assets/graphics/Titles1 and Titles2.</summary>
    [Export] public string TitleBackground { get; set; } = "";
    [Export] public string TitleFrame { get; set; } = "";
    [Export] public AudioCue? TitleMusic { get; set; }

    [ExportGroup("New game")]
    [Export] public int StartMapId { get; set; } = 1;
    [Export] public Vector2I StartPosition { get; set; }
    /// <summary>Actor ids in the party at the start.</summary>
    [Export] public int[] StartingParty { get; set; } = { 1 };
    /// <summary>Money's name, shown after amounts and by \G in messages.</summary>
    [Export] public string Currency { get; set; } = "Bits";

    [ExportGroup("Quitting")]
    /// <summary>Miza_Waltz's requests: every quit prompt shows one at random (never the same one twice in a
    /// row) in place of "Are you sure you want to quit?", and neither answer quits.</summary>
    [Export] public string[] QuitRequests { get; set; } = { };

    [ExportGroup("Sounds")]
    [Export] public AudioCue? BattleMusic { get; set; }
    [Export] public AudioCue? VictoryMe { get; set; }
    [Export] public AudioCue? GameOverMe { get; set; }
    /// <summary>System sounds by number: 0 cursor, 1 ok, 2 cancel, 3 buzzer, 4 equip, 5 save, 6 load,
    /// 7 battle start, 8 escape, 9 enemy attack, 10 enemy damage, 11 enemy collapse, 12 boss collapse 1,
    /// 13 boss collapse 2, 14 actor damage, 15 actor collapse, 16 recovery, 17 miss, 18 evasion,
    /// 19 magic evasion, 20 reflection, 21 shop, 22 use item, 23 use skill.</summary>
    [Export] public Godot.Collections.Array<AudioCue> SystemSounds { get; set; } = new();

    [ExportGroup("Story flags")]
    /// <summary>Flag names by number. Map event pages check flags by number, scenes by name: never renumber.</summary>
    [Export] public string[] Flags { get; set; } = { "" };
    /// <summary>Counter names by number, the same way.</summary>
    [Export] public string[] Counters { get; set; } = { "" };

    [ExportGroup("Maps")]
    /// <summary>Map names by id, so scenes can say Transfer("JRPGTown").</summary>
    [Export] public Godot.Collections.Dictionary<int, string> Maps { get; set; } = new();
}
