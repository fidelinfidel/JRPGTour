using System.Linq;
using Godot;

namespace JRPGTour;

/// <summary>Every game on the tour, in list order (data/database/tour_list.tres).</summary>
[GlobalClass]
public partial class TourList : Resource
{
    [Export] public Godot.Collections.Array<TourGame> Games { get; set; } = new();

    public TourGame? Find(int number) => Games.FirstOrDefault(g => g.Number == number);
}
