using Godot;

namespace JRPGTour;

/// <summary>One of Fidel's dinners and what it does.</summary>
[GlobalClass]
public partial class InnMeal : Resource
{
    public enum Heals { Full, Half }
    public enum Buffs { None, RandomStat, Atk }

    [Export] public string Name { get; set; } = "";
    /// <summary>Full: HP and MP to full. Half: half of max HP and MP back.</summary>
    [Export] public Heals Heal { get; set; } = Heals.Full;
    /// <summary>A buff for the next battle: a random stat (Mystery Stew) or ATK (Spicy Wings).</summary>
    [Export] public Buffs Buff { get; set; } = Buffs.None;
}
