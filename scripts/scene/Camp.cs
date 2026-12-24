using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DialogueManagerRuntime;
using Godot;

namespace JRPGTour;

/// <summary>
/// The party's camp (map 46; doc: Area designs, Camp): set up from the menu anywhere on the world map, left for the
/// same tile. Who is there this time is decided as it's set up and kept in the map's self switches and in named
/// counters, so a save made at camp keeps it.
/// </summary>
public static class Camp
{
    public const int MapId = 46, EntryX = 9, EntryY = 12, WorldId = 1;

    // ---- the numbers to tune
    /// <summary>How often Deformed is off getting coffee, and how often Axelrod turns up.</summary>
    public const float CoffeeRun = 0.3f, AxelrodVisits = 0.25f;
    /// <summary>ManaDryad's workout: lifts, and how many must be on time for the party to feel it.</summary>
    public const int Lifts = 5, LiftsNeeded = 3;

    /// <summary>The party members whose event at camp has their name and can be away (self switch A).</summary>
    static readonly string[] CanLeave = { "Deformed", "MisterJRPG", "ManaDryad" };

    static Random Rng => BattleRules.Rng;

    public static bool Available(GameMap map) => map.MapId == WorldId;

    public static int ReturnX => GameState.I.GetCounter("camp x");
    public static int ReturnY => GameState.I.GetCounter("camp y");
    public static int ReturnDirection => GameState.I.GetCounter("camp direction");

    /// <summary>Who will try to say where to go this visit, for Axelrod to catch (an actor number, 0 for nobody).</summary>
    public static int Backseater
    {
        get => GameState.I.GetCounter("camp backseater");
        set => GameState.I.SetCounter("camp backseater", value);
    }

    /// <summary>Remembers the tile to go back to and decides who is there. Call it before going to the map.</summary>
    public static void SetUp(int x, int y, int direction)
    {
        var s = GameState.I;
        s.SetCounter("camp x", x);
        s.SetCounter("camp y", y);
        s.SetCounter("camp direction", direction);

        // Someone who wants to talk about a pick is always there, and never the one who gets a timeout.
        var free = CanLeave.Where(n => s.Party.Contains(Database.I.FindActor(n)) && Viewers.New(TourName(n)).Count == 0).ToList();
        string? away = free.Contains("Deformed") && Rng.NextSingle() < CoffeeRun ? "Deformed" : null;
        foreach (var n in CanLeave) SetAway(n, n == away);
        if (away != null) free.Remove(away);

        bool axelrod = free.Count > 0 && Rng.NextSingle() < AxelrodVisits;
        Backseater = axelrod ? Database.I.FindActor(free[Rng.Next(free.Count)]) : 0;
        SetSwitch("Axelrod", axelrod);
    }

    /// <summary>What the tour sheet calls a party member.</summary>
    public static string TourName(string member) => Keys.Normalize(member) == "deformed" ? "DeformedFactotum" : member;

    public static void SetAway(string who, bool away) => SetSwitch(who, away);

    static int EventId(string name) =>
        Database.LoadMap(MapId)["events"].Items().First(e => e.Str("name") == name).Int("id");

    static void SetSwitch(string who, bool on) => GameState.I.SetSelfSwitch(MapId, EventId(who), "A", on);

    public static bool IsAway(string who) =>
        !GameState.I.Party.Contains(Database.I.FindActor(who)) || GameState.I.GetSelfSwitch(MapId, EventId(who), "A");
}

/// <summary>What the camp's scenes can use, on top of the rest of the game API.</summary>
public partial class GameApi
{
    /// <summary>Packs up: back to the tile on the world map where camp was set up.</summary>
    public async Task BreakCamp()
    {
        Cmd();
        AudioManager.I.PlayBgs(null); // the fire
        await M.Transfer(Camp.WorldId, Camp.ReturnX, Camp.ReturnY, Camp.ReturnDirection, 0);
    }

    /// <summary>True if that party member is in the party and at camp right now.</summary>
    public bool AtCamp(string member) { Cmd(); return !Camp.IsAway(member); }

    /// <summary>One of Fidel's meals over the fire: the inn's price, dinners and effects, without the night's stay.
    /// Returns false (and does nothing) if the party can't pay. LastMeal() then names the meal.</summary>
    public Task<bool> CampMeal() { Cmd(); return M.StayAtInn(); }

    /// <summary>A rest in the tent: uses up a Tent and heals everyone. Returns false (and does nothing) without one.</summary>
    public async Task<bool> RestInTent()
    {
        Cmd();
        if (ItemCount("Tent") == 0) return false;
        TakeItem("Tent");
        await M.FadeTo(1f, 30);
        AudioManager.I.PlayMe(Database.I.Inn.Music?.ToJson());
        for (int i = 0; i < 180; i++) await M.NextFrame();
        HealParty();
        await M.FadeTo(0f, 30);
        return true;
    }

    /// <summary>True if this member is the one who tries to say where to go this visit, with Axelrod around.</summary>
    public bool Backseating(string member)
    {
        Cmd();
        return Camp.Backseater != 0 && Camp.Backseater == ActorId(member);
    }

    /// <summary>Axelrod's timeout for a party member: they vanish until the next time camp is set up.</summary>
    public async Task CampTimeout(string member)
    {
        Cmd();
        if (Who(member) is not { } c) return;
        Camp.Backseater = 0;
        PlaythroughStats.Add(PlaythroughStats.Timeouts);
        for (int i = 20; i >= 0; i--)
        {
            c.Opacity = 255 * i / 20;
            await M.NextFrame();
        }
        Camp.SetAway(member, true);
    }

    /// <summary>ManaDryad's workout. If enough lifts were on time the party starts its next battle with ATK and DEF up
    /// (never twice for one battle) and this returns true.</summary>
    public async Task<bool> Workout()
    {
        Cmd();
        int hits = await M.OpenWorkout();
        if (hits < Camp.LiftsNeeded) return false;
        var buffs = GameState.I.NextBattleBuffs;
        foreach (var stat in new[] { JRPGTour.Stat.Atk, JRPGTour.Stat.Def })
            if (!buffs.Contains(stat)) buffs.Add(stat);
        return true;
    }

    /// <summary>MisterJRPG swings at the training dummy and one of his puns pops up over his head. The puns are the lines
    /// of a scene in this file's own language, one line each: they come in a shuffled order and none comes back
    /// until all of them have been used.</summary>
    public async Task HitDummy(string file, string puns)
    {
        Cmd();
        if (Who("MisterJRPG") is not { } hitter || Who("Dummy") is not { } dummy) return;
        var lines = await LinesOf(file, puns);
        hitter.SetDirection(6);
        string sheet = hitter.CharacterName;
        void Pose(int p) { hitter.Pattern = hitter.OriginalPattern = p; }
        Pose(0);
        hitter.SetGraphic("$MisterJRPG_Attack", 0);
        await Frames60(14);
        AudioManager.I.PlaySe(Audio("Slash1", 80, 100));
        Pose(1);
        await Frames60(4);
        AudioManager.I.PlaySe(Audio("Blow1", 80, 100));
        if (lines.Count > 0)
        {
            int pick = int.Parse(PlaythroughStats.Pick($"puns {puns}", Enumerable.Range(0, lines.Count).Select(i => i.ToString()).ToList()));
            PunPopup.Show(hitter, lines[pick]);
        }
        // It rocks back and forth and settles, while he follows through.
        int[] rock = { 2, 2, 1, 0, 0, 1, 2, 1, 0, 1 };
        for (int i = 0; i < rock.Length; i++)
        {
            dummy.Pattern = dummy.OriginalPattern = rock[i];
            if (i == 2) Pose(2);
            if (i == 7) { Pose(1); hitter.SetGraphic(sheet, 0); }
            await Frames60(5);
        }
    }

    static async Task Frames60(int n) { for (int i = 0; i < n; i++) await M.NextFrame(); }

    /// <summary>Every line of a scene, as plain text.</summary>
    static async Task<List<string>> LinesOf(string file, string title)
    {
        var found = new List<string>();
        var resource = GD.Load<Resource>($"res://dialogue/{file}.dialogue");
        var line = await DialogueManager.GetNextDialogueLine(resource, title);
        while (line != null)
        {
            found.Add(line.Character == "" ? line.Text : $"{line.Character}: {line.Text}"); // a colon in a pun isn't a speaker
            line = await DialogueManager.GetNextDialogueLine(resource, line.NextId);
        }
        return found;
    }
}
