using System;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// DEBUG ONLY - remove before handing the game over (delete this folder and the "Debug" lines in
/// Main.OpenMenu). Adds "Debug" to the main menu: jump to any area with the story state you'd have on
/// arriving there by playing. Every jump starts a fresh game, then sets that area's flags.
/// "Give every item" fills the bag for trying the Items menu.
/// </summary>
public static class DebugMenu
{
    public const bool Enabled = true;

    record Area(string Name, int MapId, int X, int Y, int Direction, Action Setup, bool HidePlayer = false);

    static GameApi G => GameApi.I;

    // Each area's setup runs the ones before it first, so the story state builds up in play order.
    static readonly Area[] Areas =
    {
        new("Apartment (start)", 8, 15, 12, 0, () => { }),
        new("Apartment: Crono's room", 9, 5, 4, 0, Pizza),
        new("Waking up", 10, 0, 12, 0, WakingUp, HidePlayer: true),
        new("Cracen's house 2F", 13, 9, 4, 0, House2F),
        new("Cracen's house 1F", 3, 11, 10, 0, House1F),
        new("JRPG Town", 2, 5, 7, 0, Town),
        new("Deformed's house", 5, 13, 15, 0, Town),
        new("JRPG Town bar", 6, 20, 12, 0, Town),
        new("Lost Woods", 11, 33, 6, 0, Town),
        new("JRPG Town #2 (Onett)", 14, 49, 69, 0, Onett),
        new("Onett drugstore", 15, 10, 15, 0, Onett),
        new("Onett inn", 16, 10, 13, 0, Onett),
        new("World map", 1, 35, 59, 2, World),
        new("Persona 5 cave", 17, 13, 24, 8, Onett),
        new("Persona 5 cave: palace hall", 18, 14, 23, 8, Onett),
        new("Persona 5 cave: throne room", 20, 10, 19, 8, Onett),
        new("Big city: South Gate", 21, 16, 24, 8, City),
        new("Big city: Market Street", 22, 27, 32, 8, City),
        new("Big city: Nakuri's shop", 23, 10, 15, 8, City),
        new("Big city: inn", 24, 10, 13, 8, City),
        new("Big city: Market Street after dungeon 2", 22, 27, 32, 8, CityClean),
        new("Big city: Temple Square", 25, 21, 36, 8, City),
        new("Big city: temple", 26, 11, 23, 8, City),
        new("Big city: The Works", 27, 17, 26, 8, Works),
        new("Big city: Tin Row", 28, 42, 16, 4, City),
        new("Big city: bar", 29, 9, 12, 8, City),
        new("Big city: Kolthor's forge", 30, 8, 12, 8, City),
        new("Big city: tenement flat", 31, 8, 12, 8, City),
        new("Big city: Temple Square after dungeon 2", 25, 21, 36, 8, CityClean),
        new("Big city: Topside", 32, 4, 23, 2, CityClean),
        new("Big city: mayor's office", 33, 8, 10, 8, CityClean),
        new("Onett: a viewers' home", 34, 10, 13, 8, Onett),
        new("Big city: a viewers' home", 45, 9, 11, 8, CityClean),
        new("Camp (everyone there)", 46, 9, 12, 8, InCamp),
        new("Big city: first arrival", 21, 16, 24, 8, CityArrival),
        new("Big city: temple argument", 26, 11, 23, 8, EmptyCity),
        new("World map with the airship", 1, 14, 67, 2, Airship),
        new("Sewers: outfall", 47, 13, 21, 8, Sewers),
        new("Sewers: maze", 48, 15, 27, 8, Sewers),
        new("Sewers: pump room", 49, 19, 22, 8, Sewers),
        new("Sewers: overflow hall", 50, 12, 24, 8, SewerRaid),
        new("Sewers: throne room", 51, 11, 22, 8, SewerThrone),
        new("World map: the boulder, with Strength", 1, 23, 63, 4, Boulder),
        new("The gym", 52, 8, 12, 8, Gym),
        new("World map: the boulder, with the badge", 1, 23, 63, 4, Badge),
    };

    // Fidel's pizza eaten (GotPizza goes on at the welcome and off once the slice is taken).
    static void Pizza() { G.GiveItem("Pizza"); }

    // Crono petted, then the cup of water: the isekai.
    static void WakingUp() { Pizza(); G.SetFlag("DidPetCrono"); }

    // Mom's wake-up scene is done; Cracen's "What the heck?" thoughts play on arrival.
    static void House2F() { WakingUp(); G.SetFlag("OpenWindows"); G.SetFlag("TalkToCrono"); G.SetFlag("GetWakeup"); }

    // Downstairs, about to talk to Crono.
    static void House1F() { House2F(); G.SetFlag("GetWakeup", false); }

    // Crono talked to, petted three times and in the party; out of the house.
    static void Town()
    {
        House1F();
        G.SetFlag("TalkToCrono", false);
        G.JoinParty("Crono", false);
        G.SetCounter("CronoAcq", 4);
        G.SetFlag("LeftouseFirstTime");
    }

    // Through the Lost Woods.
    static void Onett() { Town(); G.SetFlag("LostWoodsComplete"); }

    // Out of Onett by the north road; the cave is open.
    static void World() { Onett(); G.SetFlag("PersonaCaveOpen"); }

    // The Persona 5 cave beaten: Crono knows Strength, and the boulder is still in the way.
    static void Boulder() { World(); G.SetFlag("Dungeon1Cleared"); G.SetFlag("CronoStrength"); G.GiveItem("HM04 Strength"); }

    // Crono didn't listen, and the gym has turned up.
    static void Gym() { Boulder(); G.SetFlag("StrengthNeedsBadge"); G.SetFlag("GymOpen"); }

    // The gym leader beaten.
    static void Badge() { Gym(); G.SetFlag("GymBeaten"); G.GiveItem("Insect Badge"); }

    // The boulder boxed, but never been to the big city: its arrival scene plays.
    static void CityArrival() { Badge(); G.SetFlag("BoulderMoved"); G.GiveItem("Cardboard Box"); }

    // The arrival scene seen; everyone is in the temple, and their argument plays on going in.
    static void EmptyCity() { CityArrival(); G.SetFlag("CityArrivalSeen"); }

    // The argument heard: the townspeople are back in the streets, in their robes.
    static void City() { EmptyCity(); G.SetFlag("TempleArgumentSeen"); }

    // The Mayor (BGG) met in the temple; the way to The Works is open.
    static void Works() { City(); G.SetFlag("WorksOpen"); }

    // About as strong as someone who has beaten twenty of dungeon 1's games.
    static void Sewers()
    {
        Works();
        G.GiveLove(100);
        GameState.I.Actor(BattleRules.CronoId).GainExp(5000);
        G.HealParty();
    }

    // Saved by 2B.
    static void SewerRaid() { Sewers(); G.SetFlag("Met2B"); }

    // The raid beaten, and ManaDryad left behind.
    static void SewerThrone() { SewerRaid(); G.SetFlag("SewerRaidBeaten"); G.JoinParty("ManaDryad"); G.CatchUp("ManaDryad"); }

    // Its sewers beaten too: the curse is lifted, everyone is themselves again and the city is clean.
    static void CityClean() { Works(); G.SetFlag("Dungeon2Cleared"); }

    // The Mayor rescued and the Redemption handed over: the World Map screen is in the menu.
    static void Airship() { CityClean(); G.SetFlag("Dungeon3Cleared"); G.SetFlag(WorldMapScreen.AirshipFlag); }

    // Camp, set up outside the big city, with the whole party.
    static void InCamp()
    {
        CityClean();
        foreach (var n in new[] { "Deformed", "MisterJRPG", "ManaDryad" }) G.JoinParty(n);
        G.GiveItem("Tent", 3);
        Camp.SetUp(15, 66, 2);
    }

    /// <summary>Three of every item in the database, and everyone hurt to half HP so healing items can be tried.</summary>
    public static void GiveEveryItem()
    {
        foreach (var key in Database.I.Items.Keys) GameState.I.GainItem(key, 3);
        foreach (var a in GameState.I.Members) a.Hp = Math.Max(1, a.Mhp / 2);
    }

    /// <summary>Every other tour game marked beaten, so the Dex shows both kinds of card.</summary>
    public static void FillDex()
    {
        foreach (var g in Database.I.Tour.Games)
            if (g.Number % 2 == 1) GameState.I.Dex.Add(g.Number);
    }

    public static string[] Names => Array.ConvertAll(Areas, a => a.Name);

    public static async Task Teleport(Main main, int index)
    {
        var area = Areas[index];
        GameState.I.NewGame();
        area.Setup();
        await main.Transfer(area.MapId, area.X, area.Y, area.Direction, 0);
        if (main.Map != null)
        {
            main.Map.Player.Transparent = area.HidePlayer;
            main.Map.Player.RefreshFromParty();
        }
        GD.Print($"[debug] teleported to {area.Name}");
    }
}
