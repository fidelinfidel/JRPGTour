using Godot;

namespace JRPGTour;

/// <summary>Fidel's inn, the same at every town (doc: Items and economy): the price of a night and the dinner roll.</summary>
[GlobalClass]
public partial class InnData : Resource
{
    [Export] public int Price { get; set; } = 20;
    /// <summary>Played while the screen is dark, as RPG Maker's inns do.</summary>
    [Export] public AudioCue? Music { get; set; }
    /// <summary>Dinner: one of these at random each night, all equally likely.</summary>
    [Export] public Godot.Collections.Array<InnMeal> Meals { get; set; } = new();
}
