using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// Axelrod's two gags in Onett, played: twelve useless stats without a repeat, then the helpful townsperson timed out,
/// kept out through a save and load, back after ten minutes of playtime, banned, and still banned after another save,
/// load and an hour. Uses save slot 14 and deletes it afterwards.
/// Screenshots go to user://axelrod_N.png. Run with a window: Godot --path . res://tests/axelrod_test.tscn
/// </summary>
public partial class AxelrodTest : Node
{
    const int Slot = 13;
    Main _main = null!;
    int _shot;
    bool _ok = true;
    Player P => _main.Map!.Player;
    GameState S => GameState.I;
    MapEvent Axelrod => _main.Map!.Events.First(e => e.EventName == "Axelrod");
    MapEvent Helper => _main.Map!.Events.First(e => e.EventName == "Backseater");

    public override async void _Ready()
    {
        if (SaveSystem.Exists(Slot)) { GD.Print($"Save slot {Slot + 1} is in use; not touching it."); GetTree().Quit(1); return; }
        _main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(_main);
        await Wait(10);
        await _main.DebugLeaveTitle();
        await DebugMenu.Teleport(_main, 9); // Onett

        // Walls: held against a planter it's one bump, and people don't count.
        await Enter(23, 11);
        await Hold(Controls.Up, 40); await Hold(Controls.Up, 40);
        await Enter(19, 11);
        await Hold(Controls.Up, 20);
        Check(PlaythroughStats.Count(PlaythroughStats.Walls) == 2, $"walls bumped: {PlaythroughStats.Count(PlaythroughStats.Walls)}, expected 2");

        // Useless stats: twelve talks, twelve different ones, then a thirteenth.
        S.Steps = 1234;
        var given = new List<string>();
        for (int i = 0; i < 13; i++)
        {
            await Press(Controls.Confirm);
            string text = "";
            for (int f = 0; f < 900 && (_main.IsBusy || f < 5); f++)
            {
                if (Text() is { } t && t.Contains("stat") | t.Contains("fact")) text = t;
                if (f % 40 == 39) { if (i < 2 && _main.Message.IsOpen) await Shot(); await Press(Controls.Confirm); }
                await Wait(1);
            }
            given.Add(text);
            await Wait(5);
        }
        foreach (var g in given) GD.Print("  " + g.Replace("\n", " "));
        string Kind(string t) => t.Split(':')[^2];
        Check(given.All(g => g != "") && given.Take(12).Select(Kind).Distinct().Count() == 12, "twelve different stats first");
        Check(Kind(given[12]) != Kind(given[11]), "no repeat straight after");
        Check(given.Any(g => g.Contains("1,234")) && given.Any(g => g.Contains("6.0")) && given.Any(g => g.Contains("5,950")), "real numbers");

        // First offence, with Axelrod off screen.
        await Enter(28, 11);
        Check(!_main.Map!.IsOnScreen(Axelrod.X, Axelrod.Y), "Axelrod starts off screen");
        await Backseat(true);
        Check(Gone() && S.Moderated["14:7"] is { Offences: 1, Banned: false }, "timed out");
        Check(Axelrod.X == 19 && Axelrod.Y == 10 && !Axelrod.Through && Axelrod.MoveSpeed == 3, "Axelrod back at his spot");

        Check(Axelrod.CharacterName == "$Axelrod", "and is back to the clipboard");
        await SaveAndLoad();
        Check(Gone(), "still timed out after a load");
        await Enter(28, 11);
        Check(Gone(), "still timed out when coming back early");
        S.PlaytimeFrames += 36000;
        await Wait(30);
        Check(Gone(), "doesn't pop back in while you're there");
        await SaveAndLoad();
        Check(Gone(), "nor after a load on the spot");
        await Enter(27, 10);
        Check(!Gone(), "back after ten minutes");
        await Shot();

        // Second offence, from the side, with Axelrod in view.
        P.SetDirection(6);
        Check(_main.Map!.IsOnScreen(Axelrod.X, Axelrod.Y), "Axelrod starts on screen");
        await Backseat(true);
        Check(Gone() && S.Moderated["14:7"].Banned, "banned");
        await SaveAndLoad();
        S.PlaytimeFrames += 216000;
        await Enter(28, 11);
        Check(Gone(), "still banned after a load and an hour");
        await Press(Controls.Confirm); await Wait(10);
        Check(!_main.IsBusy, "nobody left to talk to");
        Check(PlaythroughStats.Count("timeouts") == 1 && PlaythroughStats.Count("bans") == 1, "both counted");
        await Shot();

        S.NewGame();
        Check(S.Moderated.Count == 0, "a new game starts clean");

        DirAccess.RemoveAbsolute($"user://saves/save{Slot + 1:00}.json");
        GD.Print($"RESULT {(_ok ? "PASS" : "FAIL")}");
        GetTree().Quit(_ok ? 0 : 1);
    }

    void Check(bool ok, string what) { GD.Print($"{(ok ? "ok  " : "FAIL")} {what}"); _ok &= ok; }
    bool Gone() => !Helper.HasPage;

    /// Loads the map afresh, as walking in from another one does.
    async Task Enter(int x, int y)
    {
        await _main.Transfer(15, 10, 15, 8, 2);
        await _main.Transfer(14, x, y, 8, 2);
        await Wait(10);
    }

    async Task Backseat(bool shots)
    {
        await Press(Controls.Confirm);
        bool ran = false, adjacent = false;
        for (int i = 0; i < 2400 && (_main.IsBusy || i < 5); i++)
        {
            await Wait(1);
            if (!ran && Axelrod.IsMoving && _main.Map!.IsOnScreen(Axelrod.X, Axelrod.Y)) { ran = true; await Wait(12); if (shots) await Shot(); }
            if (!adjacent && Text()?.Contains("Axelrod gives") == true)
            {
                adjacent = System.Math.Abs(Axelrod.X - Helper.X) + System.Math.Abs(Axelrod.Y - Helper.Y) == 1 && (Axelrod.X, Axelrod.Y) != (P.X, P.Y);
                Check(Axelrod.CharacterName == "$Axelrod_Hammer", "he brings the hammer");
                Check(adjacent, $"Axelrod next to the townsperson, at {Axelrod.X},{Axelrod.Y}");
            }
            if (i % 70 == 69 && _main.Message.IsOpen) { if (shots) await Shot(); if (_main.Message.IsOpen && Text()?.Contains("tip about") != true && Text()?.Contains("same t") != true) await Press(Controls.Confirm); }
        }
        Check(ran && adjacent && !_main.IsBusy, "the scene played through");
        await Wait(5);
    }

    async Task SaveAndLoad()
    {
        var data = (SaveData)typeof(Main).GetMethod("BuildSaveData", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(_main, null)!;
        Check(SaveSystem.Write(Slot, data), "saved");
        S.NewGame();
        await (Task)typeof(Main).GetMethod("LoadGame", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(_main, new object[] { SaveSystem.Read(Slot)! })!;
        await Wait(10);
    }

    /// The text in the message window, or null when it's closed.
    string? Text() => _main.Message.IsOpen
        ? _main.Message.FindChildren("*", "RichTextLabel", true, false).Cast<RichTextLabel>().First().GetParsedText() : null;

    async Task Wait(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }
    async Task Hold(string action, int frames) { Input.ActionPress(action); await Wait(frames); Input.ActionRelease(action); await Wait(5); }
    async Task Press(string action) { Input.ActionPress(action); await Wait(2); Input.ActionRelease(action); await Wait(3); }

    async Task Shot()
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng($"user://axelrod_{_shot++}.png");
    }
}
