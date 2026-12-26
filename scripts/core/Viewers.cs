using System.Collections.Generic;
using System.Linq;

namespace JRPGTour;

/// <summary>
/// The viewers who picked the tour's games. Talking to one makes them a follower once a game they picked is in the
/// JRPGRPG List Dex, and again after each further pick of theirs. Which picks have counted is kept as named story flags,
/// so saves keep it. They never raid: only BGG does.
/// </summary>
public static class Viewers
{
    /// <summary>The same person however the tour sheet spells them: capitals, spaces, underscores and
    /// "(community decides)" don't matter.</summary>
    public static string Key(string name) => Keys.Normalize(name.Replace("(community decides)", ""));

    /// <summary>The games a viewer picked, in tour order.</summary>
    public static List<TourGame> Picks(string viewer) =>
        Database.I.Tour.Games.Where(g => Key(g.PickedBy) == Key(viewer)).ToList();

    static string FlagOf(TourGame g) => $"followed for pick {g.Number}";

    /// <summary>Picks in the Dex that they haven't followed Cracen for yet.</summary>
    public static List<TourGame> New(string viewer) =>
        Picks(viewer).Where(g => GameState.I.Dex.Contains(g.Number) && !GameState.I.GetFlag(FlagOf(g))).ToList();

    public static bool Following(string viewer) => Picks(viewer).Any(g => GameState.I.GetFlag(FlagOf(g)));

    /// <summary>Counts every new pick and returns how many followers that brought.</summary>
    public static int Follow(string viewer)
    {
        var picks = New(viewer);
        foreach (var g in picks) GameState.I.SetFlag(FlagOf(g), true);
        // The first follower ever comes alone (Audiogarden, in the story): that makes one.
        int gained = picks.Count > 0 && GameState.I.Followers == 0 ? 1 : picks.Count * BattleRules.FollowersPerPick;
        GameState.I.Followers += gained;
        return gained;
    }
}
