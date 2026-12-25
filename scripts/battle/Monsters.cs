using System.Collections.Generic;
using System.Linq;

namespace JRPGTour;

/// <summary>
/// An enemy that isn't a tour game: it can't be rated, never joins the Dex, and gives 1 Love of JRPGs. Scenes start a
/// fight with one by name, like a game: StartBattle("Sukamon"). A map's "monsters" list puts them in its random battles
/// (each entry is one fight, with ; between several), "monster_chance" percent of the time.
/// </summary>
public record Monster(string Name, int Hp, int Atk, int Def, int Agi, int Bits, int Exp)
{
    /// <summary>Its picture in assets/graphics/Battlers...</summary>
    public string Picture = "";
    /// <summary>...or a walking sprite in assets/graphics/Characters, drawn larger, and which one on the sheet.</summary>
    public string Sprite = "";
    public int SpriteIndex;
    /// <summary>What it does when it attacks.</summary>
    public string Attack = "attacks";
    /// <summary>Chance that its attack leaves someone blind.</summary>
    public float Blinds;
    /// <summary>Takes this many Bits on its first turn and runs on its second. Beating it first gets them back.</summary>
    public int Steals;
    /// <summary>Can't be beaten: the fight is won when everyone else is down.</summary>
    public bool LastStanding;

    public static readonly Monster[] All =
    {
        // The sewers (dungeon 2).
        new("Sukamon", 170, 25, 10, 14, 12, 45) { Picture = "Sukamon", Attack = "throws poop", Blinds = 0.35f },
        new("Numemon", 80, 21, 4, 9, 6, 20) { Picture = "Numemon" },
        new("Sewer Rat", 95, 20, 6, 45, 15, 25) { Picture = "Rat", Steals = 30 },
        // The Mayor's small raid. They look like townspeople until there are sprites for them.
        new("Raider 1", 200, 25, 8, 18, 20, 60) { Sprite = "People1", SpriteIndex = 0 },
        new("Raider 2", 200, 24, 8, 16, 20, 60) { Sprite = "People2", SpriteIndex = 2 },
        new("Raider 3", 200, 24, 8, 14, 20, 60) { Sprite = "People3", SpriteIndex = 5 },
        new("ManaDryad", 400, 22, 13, 34, 0, 0) { Sprite = "$ManaDryad", LastStanding = true },
    };

    public static Monster? Find(string name) => All.FirstOrDefault(m => Keys.Normalize(m.Name) == Keys.Normalize(name));
}
