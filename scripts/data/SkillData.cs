using Godot;

namespace JRPGTour;

/// <summary>
/// A battle skill. The battle system arrives in phase 2: until then a skill is its name, what it does in words
/// (from the doc's Battle system section) and placeholder numbers.
/// </summary>
[GlobalClass]
public partial class SkillData : Resource
{
    public enum Targets { OneEnemy, AllEnemies, OneAlly, AllAllies, Self, None }

    [Export] public string Name { get; set; } = "";
    /// <summary>Shown in the skill menu. Player-facing text: written by Fidel.</summary>
    [Export(PropertyHint.MultilineText)] public string Description { get; set; } = "";
    /// <summary>What the skill does, for building the battle system. Not shown in game.</summary>
    [Export(PropertyHint.MultilineText)] public string DesignNote { get; set; } = "";
    [Export] public int Icon { get; set; }
    [Export] public int MpCost { get; set; }
    [Export] public Targets Target { get; set; } = Targets.OneEnemy;
}
