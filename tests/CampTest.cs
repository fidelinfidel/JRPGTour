using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The party's camp, played. Part 1: the menu command (only on the world map), Crono's run to Filly's bowl, his clues for
/// every step of the story, chats that take turns, followers for a party member's pick, Deformed's coffee runs, Axelrod's
/// timeout, and the way back. Part 2: the dummy and its puns, the workout, Fidel's meals and the tent.
/// Screenshots go to user://camp_PART_N.png. Run both at once, each with a window:
///   Godot --path . --fixed-fps 60 --disable-vsync res://tests/camp_test.tscn -- --part=1   (and 2)
/// </summary>
public partial class CampTest : Node
{
    Main _main = null!;
    int _shot, _part = 1;
    readonly List<string> _failed = new();
    readonly List<string> _heard = new();
    Player P => _main.Map!.Player;
    static GameState S => GameState.I;
    MapEvent Ev(string name) => _main.Map!.Events.First(e => e.EventName == name);

    void Check(bool ok, string what) { GD.Print($"{(ok ? "ok  " : "FAIL")} {what}"); if (!ok) _failed.Add(what); }

    public override async void _Ready()
    {
        _part = OS.GetCmdlineUserArgs().Where(a => a.StartsWith("--part=")).Select(a => int.Parse(a[7..])).FirstOrDefault(1);
        _main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(_main);
        await Wait(10);
        await _main.DebugLeaveTitle();
        await DebugMenu.Teleport(_main, Array.IndexOf(DebugMenu.Names, "World map"));
        foreach (var n in new[] { "Deformed", "MisterJRPG", "ManaDryad" }) GameApi.I.JoinParty(n);
        await Wait(30);
        try { if (_part == 1) await People(); else await Things(); }
        catch (Exception e) { Check(false, e.ToString()); } // so a broken run ends at once
        GD.Print($"RESULT part {_part}: {(_failed.Count == 0 ? "PASS" : "FAIL: " + string.Join("; ", _failed))}");
        GetTree().Quit(_failed.Count == 0 ? 0 : 1);
    }

    // ------------------------------------------------------------------ part 1

    async Task People()
    {
        _main.DebugNoEncounters = true;
        P.Direction = 4;
        var (x, y) = (P.X, P.Y);
        Camp.SetUp(0, 0, 2); // the roll is random; the one below is the one that counts

        // Menu, up from the last command: Debug, Game End, Options, Save, Camp.
        await Press(Controls.Cancel); await Wait(10);
        for (int i = 0; i < 5; i++) await Press(Controls.Up);
        await Shot();                                                          // the menu with Camp in it
        await Press(Controls.Confirm);
        for (int i = 0; i < 200 && _main.Map!.MapId != Camp.MapId; i++) await Wait(1);
        Check(_main.Map!.MapId == Camp.MapId && P.X == Camp.EntryX && P.Y == Camp.EntryY, "Camp in the menu goes to camp");
        Check(Camp.ReturnX == x && Camp.ReturnY == y && Camp.ReturnDirection == 4, "the tile to go back to is remembered");
        Check(AudioManager.I.CurrentBgs.Str("name") == "Fire", "the fire crackles");
        bool reached = await Gag(shots: true);
        Check(reached, "Crono checked Filly's bowl and went back to bed");
        Check(!Camp.Available(_main.Map), "no Camp command inside camp");

        // Crono's clue at every step of the story.
        await Stand(7, 8, Controls.Up);
        var clues = new HashSet<string>();
        S.Dex.Clear();
        foreach (var f in new[] { "LostWoodsComplete", "GotListDex", "RivalMet", "LairKnown", "PersonaCaveOpen", "Dungeon1Cleared", "WorksOpen", "Dungeon2Cleared", "Dungeon3Cleared", "Dungeon4Cleared" }) S_SetFlag(f, false);
        foreach (var f in new[] { "", "LostWoodsComplete", "GotListDex", "Suikoden", "RivalMet", "LairKnown", "PersonaCaveOpen", "Dungeon1Cleared", "WorksOpen", "Dungeon2Cleared", "Dungeon3Cleared", "Dungeon4Cleared" })
        {
            if (f == "Suikoden") GameApi.I.AddToDex(f); else if (f != "") S_SetFlag(f, true);
            await Talk(shot: f == "Dungeon1Cleared" ? 2 : 0);
            Check(_heard.Count == 2, $"Crono meows and Cracen translates ({_heard.LastOrDefault()})");
            clues.Add(_heard.Last());
        }
        Check(clues.Count == 12, $"a different clue for each of the 12 steps ({clues.Count})");

        // Everyone home, nobody backseating: chats take turns.
        await Visit(deformed: true, axelrod: false);
        await Shot();                                                          // everyone at camp
        await Stand(12, 9, Controls.Down);
        var chats = new List<string>();
        for (int i = 0; i < 3; i++) { await Talk(); chats.Add(_heard.Single()); }
        Check(chats.Distinct().Count() == 3, "three different chats before one repeats");

        // A party member's pick brings followers once.
        int before = S.Followers;
        var pick = Viewers.Picks("DeformedFactotum")[0];
        Check(new[] { "DeformedFactotum", "MisterJRPG", "ManaDryad" }.All(n => Viewers.Picks(n).Count > 0), "all three have picks on the list");
        S.Dex.Add(pick.Number);
        bool always = true;
        for (int i = 0; i < 60; i++) { Camp.SetUp(x, y, 4); always &= !Camp.IsAway("Deformed") && Camp.Backseater != 3; }
        Check(always, "Deformed is always there while he has a new pick");
        await Stand(14, 7, Controls.Down);
        await Talk(shot: 1);
        Check(_heard[0].Contains(pick.Name) && S.Followers == before + BattleRules.FollowersPerPick, $"his pick brings followers ({before} -> {S.Followers})");
        await Talk();
        Check(S.Followers == before + BattleRules.FollowersPerPick, "and only once");

        // The rolls.
        int away = 0, visits = 0; const int N = 2000;
        for (int i = 0; i < N; i++)
        {
            Camp.SetUp(x, y, 4);
            if (Camp.IsAway("Deformed")) away++;
            if (Camp.Backseater != 0) visits++;
        }
        Check(Math.Abs(away / (float)N - Camp.CoffeeRun) < 0.05f, $"Deformed away {away}/{N}");
        Check(Math.Abs(visits / (float)N - Camp.AxelrodVisits) < 0.05f, $"Axelrod there {visits}/{N}");

        // Deformed getting coffee: gone, and the pot says so.
        await Visit(deformed: false, axelrod: false);
        Check(Ev("Deformed").CharacterName == "", "Deformed is missing");
        await Stand(15, 9, Controls.Up);
        await Talk(shot: 1);
        Check(_heard.Single().Contains("gone for coffee"), "the pot says where he is");

        // Axelrod catches someone.
        await Visit(deformed: true, axelrod: true, who: 4);
        long timeouts = PlaythroughStats.Count(PlaythroughStats.Timeouts);
        Check(Ev("Axelrod").CharacterName == "$Axelrod", "Axelrod is there");
        await Stand(12, 9, Controls.Down);
        await Talk(shot: 2);
        Check(_heard.Count == 2, "cut off, then Axelrod's timeout");
        await Wait(5);
        Check(Camp.IsAway("MisterJRPG") && Ev("MisterJRPG").CharacterName == "" && PlaythroughStats.Count(PlaythroughStats.Timeouts) == timeouts + 1, "MisterJRPG is gone, one more timeout");
        Check(Ev("Axelrod").X == 7 && Ev("Axelrod").Y == 9 && Ev("Axelrod").CharacterName == "$Axelrod", "Axelrod is back in his place");
        await Shot();
        // A save made here and loaded again (nothing is written to disk).
        object? Call(string name, params object[] args) => typeof(Main).GetMethod(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(_main, args);
        await (Task)Call("LoadGame", Call("BuildSaveData")!)!;
        await Wait(30);
        Check(!_main.IsBusy && Ev("MisterJRPG").CharacterName == "" && Ev("Axelrod").CharacterName == "$Axelrod" && Ev("Crono").CharacterName == "$Crono"
            && Camp.ReturnX == 35 && AudioManager.I.CurrentBgs.Str("name") == "Fire", "a save made at camp loads the same visit");
        await Stand(13, 9, Controls.Down);
        await Talk();
        Check(_heard.Single().Contains("without MisterJRPG"), "nobody to hit the dummy");
        await Stand(7, 10, Controls.Up);
        await Talk();
        Check(_heard.Count >= 1, "Axelrod has a useless stat");

        // Without them in the party they and their things aren't there.
        foreach (int id in new[] { 3, 4, 5 }) S.RemoveActor(id);
        await _main.Transfer(1, x, y, 4, 2);
        Camp.SetUp(x, y, 4);
        await _main.Transfer(Camp.MapId, 9, 12, 8, 2);
        await Gag();
        Check(new[] { "Deformed", "CoffeePot", "MisterJRPG", "Dummy", "ManaDryad", "Weights", "Axelrod" }.All(n => Ev(n).CharacterName == ""), "only Cracen and Crono: no one else's things");
        await Shot();

        // Out by the path.
        await Stand(9, 12, Controls.Down);
        Input.ActionPress(Controls.Down);
        for (int i = 0; i < 200 && _main.Map!.MapId != 1; i++) await Wait(1);
        Input.ActionRelease(Controls.Down);
        for (int i = 0; i < 100 && _main.IsBusy; i++) await Wait(1);
        Check(_main.Map!.MapId == 1 && P.X == x && P.Y == y && P.Direction == 4, $"back on the same tile ({P.X},{P.Y})");
        Check(AudioManager.I.CurrentBgs == null, "the fire is out of earshot");
    }

    static void S_SetFlag(string f, bool on) => GameApi.I.SetFlag(f, on);

    // ------------------------------------------------------------------ part 2

    async Task Things()
    {
        await Visit(deformed: true, axelrod: false);

        // The dummy: 15 hits, 15 different puns.
        await Stand(13, 9, Controls.Down);
        var puns = new List<string>();
        for (int i = 0; i < 16; i++)
        {
            bool swung = false, left = false, right = false;
            Input.ActionPress(Controls.Confirm); await Wait(2); Input.ActionRelease(Controls.Confirm);
            for (int f = 0; f < 200 && (f < 5 || _main.IsBusy); f++)
            {
                await Wait(1);
                swung |= Ev("MisterJRPG").CharacterName == "$MisterJRPG_Attack";
                left |= Ev("Dummy").Pattern == 0; right |= Ev("Dummy").Pattern == 2;
                if (i == 0 && f is 8 or 17 or 24 or 60) { if (i == 0) await Shot(); }
            }
            var pun = Ev("MisterJRPG").GetChildren().OfType<PunPopup>().LastOrDefault(p => !p.IsQueuedForDeletion());
            puns.Add(pun == null ? "" : string.Concat(pun.FindChildren("*", "Label", true, false).Cast<Label>().Select(l => l.Text)));
            if (i == 0) Check(swung && left && right, "he swings and the dummy wobbles");
            await Wait(3);
        }
        Check(puns.Take(15).Distinct().Count() == 15 && puns.All(p => p.StartsWith("(Placeholder: pun ")), $"15 hits, 15 different, whole puns ({puns[0]}, {puns[1]}, {puns[2]}...)");
        Check(puns[15] != puns[14] && Ev("Dummy").Pattern == 1 && Ev("MisterJRPG").CharacterName == "$MisterJRPG", "then they start over, and both stand as before");
        await Wait(300);
        Check(!Ev("MisterJRPG").GetChildren().OfType<PunPopup>().Any(), "the pun goes away");

        // The workout: well timed, twice, then badly.
        await Stand(5, 9, Controls.Down);
        await Lift(good: true, shot: true);
        Check(S.NextBattleBuffs.Count == 2 && S.NextBattleBuffs.Contains(JRPGTour.Stat.Atk) && S.NextBattleBuffs.Contains(JRPGTour.Stat.Def), "a good workout: ATK and DEF up next battle");
        await Lift(good: true);
        Check(S.NextBattleBuffs.Count == 2, "a second one doesn't stack");
        S.NextBattleBuffs.Clear();
        await Lift(good: false);
        Check(S.NextBattleBuffs.Count == 0 && _heard.Last().Contains("missed"), "badly timed: nothing");

        // Fidel: too poor, then a meal.
        await Stand(11, 7, Controls.Up);
        S.GainGold(-S.Gold + 5);
        foreach (var a in S.Members) { a.Hp = 1; a.Mp = 0; }
        await Talk(yes: true);
        Check(S.Gold == 5 && S.Members.All(a => a.Hp == 1), "no Bits, no meal");
        S.GainGold(100);
        int nights = PlaythroughStats.Count(PlaythroughStats.InnNights);
        await Talk(yes: true, shot: 1);
        Check(S.Gold == 105 - Database.I.Inn.Price && S.Members.All(a => a.Hp >= a.Mhp / 2) && _main.LastMeal != "", $"a paid meal: {_main.LastMeal}");
        Check(PlaythroughStats.Count(PlaythroughStats.InnNights) == nights, "it isn't a night at the inn");

        // The tent: none, then one.
        await Stand(4, 6, Controls.Up);
        GameApi.I.TakeItem("Tent", GameApi.I.ItemCount("Tent"));
        foreach (var a in S.Members) { a.Hp = 1; a.Mp = 0; }
        await Talk();
        Check(S.Members.All(a => a.Hp == 1), "no Tent, no rest");
        GameApi.I.GiveItem("Tent", 2);
        await Talk(yes: false);
        Check(GameApi.I.ItemCount("Tent") == 2, "saying no keeps the Tent");
        await Talk(yes: true, shot: 1);
        Check(GameApi.I.ItemCount("Tent") == 1 && S.Members.All(a => a.Hp == a.Mhp && a.Mp == a.Mmp), "a full heal for one Tent");

        // The pin on the World Map screen, and Filly.
        await Stand(4, 9, Controls.Up);
        await Press(Controls.Confirm); await Wait(120);
        Check(!_main.IsBusy, "Filly");
        GameApi.I.SetFlag(WorldMapScreen.AirshipFlag);
        await Press(Controls.Cancel); await Wait(10);
        for (int i = 0; i < 5; i++) await Press(Controls.Down);
        await Press(Controls.Confirm); await Wait(20);
        await Shot();
    }

    /// Accepts the workout and presses on the zone, or away from it.
    async Task Lift(bool good, bool shot = false)
    {
        _heard.Clear();
        await Press(Controls.Confirm);
        await Wait(90);
        await Press(Controls.Confirm); // Yes
        await Wait(10);
        var screen = _main.GetChildren().OfType<WorkoutScreen>().FirstOrDefault();
        if (screen == null) { Check(false, "the workout opens"); return; }
        for (int lift = 0; lift < Camp.Lifts; lift++)
        {
            for (int i = 0; i < 300 && screen.Lift < lift; i++) await Wait(1);
            await Wait(2);
            for (int i = 0; i < 400 && Math.Abs(screen.Marker - screen.Zone) < screen.Half * 0.6f != good; i++) await Wait(1);
            if (!good) while (Math.Abs(screen.Marker - screen.Zone) < screen.Half + 0.1f) await Wait(1);
            Input.ActionPress(Controls.Confirm); await Wait(2); Input.ActionRelease(Controls.Confirm);
            await Wait(12);
            if (shot && lift == 2) await Shot();
        }
        await Finish();
    }

    // ------------------------------------------------------------------ helpers

    /// Sets camp up until the roll is the one wanted, goes there and lets Crono finish.
    async Task Visit(bool deformed, bool axelrod, int who = 0)
    {
        await _main.Transfer(1, 35, 59, 2, 2);
        for (int i = 0; i < 5000; i++)
        {
            Camp.SetUp(35, 59, 4);
            if (Camp.IsAway("Deformed") != deformed && Camp.Backseater != 0 == axelrod && (who == 0 || Camp.Backseater == who)) break;
        }
        await _main.Transfer(Camp.MapId, Camp.EntryX, Camp.EntryY, 8, 2);
        await Gag();
    }

    /// Waits for Crono's run; true if he reached the bowl and is back in bed.
    async Task<bool> Gag(bool shots = false)
    {
        bool reached = false;
        for (int i = 0; i < 100 && !GameApi.SceneRunning; i++) await Wait(1); // the fade first
        for (int i = 0; i < 900 && _main.IsBusy; i++)
        {
            await Wait(1);
            var c = Ev("Crono");
            if (!reached && c.X == 6 && c.Y == 8 && !c.IsMoving) { reached = true; if (shots) { await Wait(30); await Shot(); } }
        }
        await Wait(5);
        return reached && !_main.IsBusy && Ev("Crono").X == 7 && Ev("Crono").Y == 7 && Ev("Crono").Direction == 2;
    }

    async Task Stand(int x, int y, string facing)
    {
        P.MoveTo(x, y);
        P.SetDirection(facing == Controls.Up ? 8 : facing == Controls.Down ? 2 : facing == Controls.Left ? 4 : 6);
        await Wait(3);
    }

    /// Presses Confirm and clicks through. shot: which message to photograph.
    async Task Talk(bool? yes = null, int shot = 0)
    {
        _heard.Clear();
        await Press(Controls.Confirm);
        if (yes != null)
        {
            await Wait(110);
            if (shot > 0) await Shot();
            if (yes == false) await Press(Controls.Down);
            await Press(Controls.Confirm);
        }
        await Finish(yes == null ? shot : 0);
    }

    async Task Finish(int shot = 0)
    {
        int quiet = 0;
        for (int i = 0; i < 3000 && quiet < 4; i++)
        {
            await Wait(1);
            quiet = _main.IsBusy ? 0 : quiet + 1;
            string text = _main.Message.FindChildren("*", "RichTextLabel", true, false).Cast<RichTextLabel>().FirstOrDefault()?.GetParsedText() ?? "";
            if (_main.Message.IsOpen && text != "" && (_heard.Count == 0 || _heard[^1] != text))
            {
                _heard.Add(text);
                await Wait(70);
                if (shot == _heard.Count) await Shot();
            }
            else if (_main.Message.IsOpen) { await Press(Controls.Confirm); await Wait(4); }
        }
        await Wait(5);
    }

    async Task Wait(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }

    async Task Press(string action)
    {
        Input.ActionPress(action);
        await Wait(2);
        Input.ActionRelease(action);
        await Wait(3);
    }

    async Task Shot()
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng($"user://camp_{_part}_{_shot++}.png");
    }
}
