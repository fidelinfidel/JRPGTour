using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace JRPGTour;

/// <summary>
/// A headline boss: the forms it fights in before its last one. The last form is always the game's own box art,
/// and beating that is what adds it to the JRPGRPG List Dex.
/// </summary>
public class BossFight
{
    /// <summary>A form before the box art: its picture (assets/graphics/Battlers) and its part of the boss's HP.
    /// The rest is for bosses that digivolve: its name, its level, and the sound as it strikes its pose.</summary>
    public record Form(string Battler, float Hp, string Name = "", string Level = "", string Sound = "Thunder9");

    public Form[] Forms = Array.Empty<Form>();
    /// <summary>Rounds to reach the final form before time runs out and the party falls; 0 = no calendar.</summary>
    public int Days;
    /// <summary>An attack on the whole party, announced a turn ahead. Defending halves it; Crono's Meow may stop it.</summary>
    public string BigAttack = "";
    /// <summary>Normal turns between big attacks, and the first form (0 = the first) that uses them.</summary>
    public int BigAttackEvery = 2, BigAttackFrom = 1;
    public float BigAttackPower = 2;
    /// <summary>What it does the turn before a big attack, when "is preparing its ..." won't do.</summary>
    public string Warning = "";
    /// <summary>The big attack finishes everyone who isn't defending. Crono, who can't, hides behind anyone who is.</summary>
    public bool Wipes;
    /// <summary>Changing form is a full screen cutscene (DigivolveScene), the box art included.</summary>
    public bool Digivolves;
    /// <summary>The level of the box art, when it digivolves into that.</summary>
    public string LastLevel = "";
    /// <summary>The colour of each digivolution.</summary>
    public static readonly Color[] Tints = { new("e07020"), new("8040e0"), new("e8b820"), new("2878e0") };
    /// <summary>How its forms change: after each but the last, and into the last. {0} is the new form's name, when it digivolves.</summary>
    public string NextForm = "changes form!", LastForm = "shows its final form!";

    /// <summary>A form as the digivolve scene shows it; the one after the last listed is the game itself, with no Battler picture.</summary>
    public Form Shown(int form, TourGame game) => form < Forms.Length ? Forms[form] : new("", 1 - Forms.Sum(f => f.Hp), game.Name, LastLevel);

    /// <summary>
    /// The bosses, by tour game name. The Battler pictures are RPG Maker stand-ins until the boss art is made.
    /// Persona 5 and Digimon World 2 have their own tricks so far; the others are forms and nothing else.
    /// (Quest 64, the joke boss, has just the one form: its box art.)
    /// </summary>
    static readonly Dictionary<string, BossFight> All = new()
    {
        ["Persona 5"] = new() { Forms = new Form[] { new("Vampire", 0.3f), new("Darklord", 0.3f) }, Days = 10, BigAttack = "All-Out Attack" },
        ["Digimon World 2"] = new()
        {
            // Placeholder names: yours to rename.
            Forms = new Form[]
            {
                new("Poop_Small", 0.15f, "Plopmon", "Rookie"),
                new("Poop_Large", 0.2f, "Dookimon", "Champion", "Monster3"),
                new("Poop_Metal", 0.2f, "MetalDookimon", "Ultimate", "Explosion3"),
                new("Poop_Mega", 0.25f, "OmniDookimon", "Mega", "Thunder9"),
            },
            Digivolves = true, LastLevel = "Ultra",
            BigAttack = "Poop Rain", BigAttackFrom = 0, BigAttackEvery = 1, BigAttackPower = 1.5f, Wipes = true, Warning = "starts sniffing...",
            NextForm = "digivolves into {0}! It is still poop.",
        },
        ["Ephemeral Fantasia"] = new() { Forms = new Form[] { new("Ghost", 0.5f) } },
        ["Chrono Trigger"] = new() { Forms = new Form[] { new("Assassin", 0.5f) } },
    };

    public static BossFight? Of(TourGame g) => All.FirstOrDefault(b => Keys.Normalize(b.Key) == Keys.Normalize(g.Name)).Value;
}
