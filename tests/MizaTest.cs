using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// Miza_Waltz's first puzzle, played with real key presses: he is by the safe, a wrong try resets it, walking away
/// changes nothing, the paintings' order opens it, he is gone and turns up in the drugstore, the Fish Scale becomes the
/// Magikarp Hat, and wearing it gives Cracen Splash (and only him). Screenshots go to user://miza_N.png.
/// Run with a window: Godot --path . res://tests/miza_test.tscn
/// </summary>
public partial class MizaTest : Node
{
    Main _main = null!;
    int _shot;
    readonly List<string> _bad = new();
    Player P => _main.Map!.Player;
    MapEvent Miza => _main.Map!.Events.First(e => e.EventName == "Miza_Waltz");
    bool SafeUp => _main.GetChildren().OfType<SafeScreen>().Any(s => !s.IsQueuedForDeletion());

    public override async void _Ready()
    {
        try { await Play(); }
        catch (System.Exception e) { _bad.Add(e.ToString()); } // quit at once instead of hanging
        GD.Print("RESULT " + (_bad.Count == 0 ? "PASS" : "FAIL " + string.Join("; ", _bad)));
        GetTree().Quit(_bad.Count);
    }

    async Task Play()
    {
        _main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(_main);
        Engine.PhysicsTicksPerSecond = 180; Engine.TimeScale = 3;
        _main.DebugNoEncounters = true;
        await Wait(10);
        await _main.DebugLeaveTitle();

        await DebugMenu.Teleport(_main, System.Array.IndexOf(DebugMenu.Names, "Onett drugstore"));
        await GameApi.I.GoTo("OnettDrugstore", 13, 10, "up"); await Wait(30);
        Check(Miza.CharacterName == "", "Miza isn't in the shop yet");

        await GameApi.I.GoTo("PersonaCavePalaceHall", 3, 7, "up"); await Wait(30);
        Check(Miza.CharacterName != "", "Miza is by the safe");
        await Face(Controls.Right); await Talk(shot: true); // 0

        // A wrong try, then walking away: nothing given, still locked.
        await Face(Controls.Up);
        await Press(Controls.Confirm); await Wait(20);
        Check(SafeUp, "the safe's dials open"); await Shot(); // 1
        await Press(Controls.Confirm); await Finish();
        await Press(Controls.Confirm); await Wait(20);
        Check(SafeUp, "the safe can be tried again");
        await Press(Controls.Cancel); await Wait(20);
        Check(!SafeUp && !_main.IsBusy, "Cancel walks away");
        Check(!GameApi.I.HasItem("Fish Scale") && Miza.CharacterName != "", "nothing happens until it is solved");

        // Mask, mask, mask to ship, king, mask.
        await Press(Controls.Confirm); await Wait(20);
        await Press(Controls.Down); await Press(Controls.Right); await Press(Controls.Down); await Press(Controls.Down);
        await Shot(); // 2
        await Press(Controls.Confirm); await Finish();
        Check(GameApi.I.ItemCount("Fish Scale") == 1, "one Fish Scale");
        Check(Miza.CharacterName == "", "Miza has vanished"); await Shot(); // 3
        await Press(Controls.Confirm); await Wait(20);
        Check(!SafeUp && !_main.IsBusy, "the open safe can't be used again");

        await GameApi.I.GoTo("OnettDrugstore", 13, 10, "up"); await Wait(30);
        Check(Miza.CharacterName != "", "Miza is in the shop"); await Shot(); // 4
        await Talk(shot: false);
        Check(!GameApi.I.HasItem("Fish Scale") && GameApi.I.ItemCount("Magikarp Hat") == 1, "the scale is traded for the hat");
        await Talk(shot: false);
        Check(GameApi.I.ItemCount("Magikarp Hat") == 1, "only one hat");

        // The hat: Cracen's Head slot only, and Splash comes and goes with it.
        var hat = Database.I.Item("magikarp_hat")!;
        Check(hat.CanEquip(1, EquipSlot.Head) && !hat.CanEquip(2, EquipSlot.Head) && !hat.CanEquip(1, EquipSlot.Special), "the hat is for Cracen's head");
        var cracen = GameState.I.Actor(1);
        bool Splash() => cracen.Skills.Any(s => s.Name == "Splash");
        Check(!Splash(), "no Splash in the bag");
        cracen.Equip(EquipSlot.Head, "magikarp_hat");
        Check(Splash() && cracen.Skills.Count == 4, "Splash while wearing it");
        var skills = new SkillScreen(_main); _main.AddChild(skills); await Wait(5); await Shot(); skills.QueueFree(); // 5
        await SplashFight(cracen);
        cracen.Equip(EquipSlot.Head, null);
        Check(!Splash() && GameApi.I.ItemCount("Magikarp Hat") == 1, "no Splash after taking it off");
    }

    /// Splash picked from the battle's Skills list: exactly its two lines, no damage, no MP.
    async Task SplashFight(GameActor cracen)
    {
        _ = _main.RunBattle(new[] { Database.I.Tour.Games.First(g => g.Name == "Yakuza: Like a Dragon") }, true, true);
        string Log() => _main.Battle?.LogText ?? "";
        async Task<bool> Until(System.Func<bool> done) { for (int i = 0; i < 3000 && !done(); i++) await Wait(1); return done(); }
        if (!await Until(() => Log().Contains("What will Cracen"))) { Check(false, $"the fight starts, log: {Log()}"); return; }
        await Wait(3);
        var foe = _main.Battle!.Enemies.First();
        int hp = -1, hpAfter = -2, mp = cracen.Mp;
        await Press(Controls.Down); await Press(Controls.Down); await Press(Controls.Confirm); await Wait(4); // Attack, Rate, Skills
        await Press(Controls.Down); await Wait(3); await Shot(); // 6: Follower Strike, Splash
        await Press(Controls.Confirm);
        if (!await Until(() => Log().Contains("What will Crono"))) { Check(false, $"Crono is next, log: {Log()}"); return; }
        await Wait(3); await Press(Controls.Confirm); // Meow
        var said = new List<string>();
        for (int i = 0; i < 3000 && !(said.Count > 0 && Log().Contains("What will")); i++)
        {
            string line = Log();
            if (line != "" && !line.Contains("What will") && (said.Count == 0 || said[^1] != line))
            {
                said.Add(line);
                if (line == "Cracen used splash") hp = foe.Hp;
                if (line == "but nothing happened") { hpAfter = foe.Hp; await Shot(); } // 7
            }
            await Wait(1);
        }
        GD.Print("SAID " + string.Join(" | ", said));
        int at = said.IndexOf("Cracen used splash");
        Check(at >= 0 && at + 1 < said.Count && said[at + 1] == "but nothing happened", "Splash's two lines, exactly");
        Check(!said.Any(l => l.Contains("uses Splash")), "no other Splash line");
        Check(hpAfter == hp && cracen.Mp == mp, "Splash does nothing");
    }

    void Check(bool ok, string what) { GD.Print((ok ? "PASS " : "FAIL ") + what); if (!ok) _bad.Add(what); }

    async Task Talk(bool shot)
    {
        await Press(Controls.Confirm); await Wait(40);
        Check(_main.Message.IsOpen, $"something is said on map {_main.Map!.MapId}");
        if (shot) await Shot();
        await Finish();
    }

    async Task Finish()
    {
        for (int i = 0; i < 300 && _main.IsBusy; i++) { await Press(Controls.Confirm); await Wait(2); }
        Check(!_main.IsBusy, "the scene ends");
        await Wait(5);
    }

    async Task Face(string dir) { Input.ActionPress(dir); await Wait(1); Input.ActionRelease(dir); await Wait(4); }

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
        GetViewport().GetTexture().GetImage().SavePng($"user://miza_{_shot++}.png");
    }
}
