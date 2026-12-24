using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;

namespace JRPGTour;

/// <summary>
/// The numbers behind Axelrod's useless stats (doc: Humor and running gags). Scenes show them with {{Stat("steps")}}.
/// What the game doesn't track elsewhere is counted here, in named counters, so saves keep it.
/// </summary>
public static class PlaythroughStats
{
    public const string Walls = "walls", Quits = "quits", InnNights = "inn_nights", Timeouts = "timeouts", Bans = "bans";

    static string CounterName(string name) => $"stat_{name}";
    public static int Count(string name) => GameState.I.GetCounter(CounterName(name));
    public static void Add(string name, int amount = 1) => GameState.I.SetCounter(CounterName(name), Count(name) + amount);

    static readonly Dictionary<string, Func<GameMap?, string>> All = new()
    {
        // This playthrough
        ["steps"] = _ => Number(GameState.I.Steps),
        ["playtime"] = _ => SaveSystem.FormatPlaytime(GameState.I.PlaytimeFrames),
        ["saves"] = _ => Number(GameState.I.SaveCount),
        ["bits"] = _ => Number(GameState.I.Gold),
        ["bits_short"] = _ => Number(Math.Max(0, (Database.I.Item("buster_sword")?.Price ?? 0) - GameState.I.Gold)), // of the Buster Sword
        ["followers"] = _ => Number(GameState.I.Followers),
        ["love"] = _ => Number(GameState.I.LoveOfJrpgs),
        ["dex"] = _ => Number(GameState.I.Dex.Count),
        [Walls] = _ => Number(Count(Walls)),
        [Quits] = _ => Number(Count(Quits)),
        [InnNights] = _ => Number(Count(InnNights)),
        [Timeouts] = _ => Number(Count(Timeouts)),
        [Bans] = _ => Number(Count(Bans)),
        // Pointless facts
        ["axelrod_average"] = _ => Database.I.Tour.Games.Where(g => g.PickedBy == "Axelrod")
            .Average(g => (double)g.Rating).ToString("0.0", CultureInfo.InvariantCulture),
        ["map_tiles"] = map => Number(map != null ? map.Width * map.Height : 0),
        ["title_letters"] = _ => Number(Database.I.Tour.Games.Sum(g => g.Name.Count(char.IsLetter))),
        ["tour_games"] = _ => Number(Database.I.Tour.Games.Count),
    };

    static string Number(long n) => n.ToString("N0", CultureInfo.InvariantCulture);

    public static string Get(string name, GameMap? map)
    {
        if (All.TryGetValue(name, out var stat)) return stat(map);
        GD.PushError($"Scene: no stat called \"{name}\"");
        return "?";
    }

    static string _last = "";

    /// <summary>A random stat this character hasn't given yet. Once they've all been given it starts over, never with
    /// the one that came last.</summary>
    public static string Pick(string who, IReadOnlyList<string> names)
    {
        string Heard(string n) => $"stat_heard_{who}_{n}";
        var left = names.Where(n => !GameState.I.GetFlag(Heard(n))).ToList();
        if (left.Count == 0)
        {
            foreach (var n in names) GameState.I.SetFlag(Heard(n), false);
            left = names.Where(n => n != _last || names.Count == 1).ToList();
        }
        if (left.Count == 0) return "";
        _last = left[(int)(GD.Randi() % left.Count)];
        GameState.I.SetFlag(Heard(_last), true);
        return _last;
    }
}
