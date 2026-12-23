using System;
using System.Collections.Generic;
using System.Linq;

namespace JRPGTour;

/// <summary>
/// A headline boss: the forms it fights in before its last one. The last form is always the game's own box art,
/// and beating that is what adds it to the JRPGRPG List Dex.
/// </summary>
public class BossFight
{
    /// <summary>A form before the box art: its picture (assets/graphics/Battlers) and its part of the boss's HP.</summary>
    public record Form(string Battler, float Hp);

    public Form[] Forms = Array.Empty<Form>();
    /// <summary>Rounds to reach the final form before time runs out and the party falls; 0 = no calendar.</summary>
    public int Days;
    /// <summary>An attack on the whole party, announced a turn ahead. Defending halves it; Crono's Meow may stop it.</summary>
    public string BigAttack = "";
    /// <summary>Normal turns between big attacks, and the first form (0 = the first) that uses them.</summary>
    public int BigAttackEvery = 2, BigAttackFrom = 1;
    public float BigAttackPower = 2;

    /// <summary>
    /// The bosses, by tour game name. The Battler pictures are RPG Maker stand-ins until the boss art is made.
    /// Only Persona 5 has its own tricks so far; the others are forms and nothing else.
    /// (Quest 64, the joke boss, has just the one form: its box art.)
    /// </summary>
    static readonly Dictionary<string, BossFight> All = new()
    {
        ["Persona 5"] = new() { Forms = new Form[] { new("Vampire", 0.3f), new("Darklord", 0.3f) }, Days = 10, BigAttack = "All-Out Attack" },
        ["Digimon World 2"] = new() { Forms = new Form[] { new("Slime", 0.3f), new("Gayzer", 0.3f) } },
        ["Ephemeral Fantasia"] = new() { Forms = new Form[] { new("Ghost", 0.5f) } },
        ["Chrono Trigger"] = new() { Forms = new Form[] { new("Assassin", 0.5f) } },
    };

    public static BossFight? Of(TourGame g) => All.FirstOrDefault(b => Keys.Normalize(b.Key) == Keys.Normalize(g.Name)).Value;
}
