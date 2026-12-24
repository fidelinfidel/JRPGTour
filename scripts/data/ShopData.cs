using Godot;

namespace JRPGTour;

/// <summary>A shop's stock (doc: Items and economy). Scenes open one with Shop("nakuri"), by file name.</summary>
[GlobalClass]
public partial class ShopData : Resource
{
    /// <summary>Items for sale, by item file name, at each item's own price.</summary>
    [Export] public string[] Goods { get; set; } = { };
    /// <summary>Show the goods in a new random order every visit (Nakuri rearranges his shop).</summary>
    [Export] public bool ShuffleEachVisit { get; set; }
    /// <summary>Add one gag item to the shelf each visit, picked at random from those not seen in a shop yet
    /// (any gag item once all have been seen).</summary>
    [Export] public bool GagShelf { get; set; }
    /// <summary>Gag items always on show in this shop, listed after the goods (the Buster Sword in the big city).
    /// They never turn up on any gag shelf.</summary>
    [Export] public string[] Display { get; set; } = { };
    /// <summary>Goods listed as sold out until a story flag is set: item file name -> flag name.</summary>
    [Export] public Godot.Collections.Dictionary<string, string> SoldOutUntil { get; set; } = new();
}
