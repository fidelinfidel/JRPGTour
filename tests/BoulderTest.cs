using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The Strength gag: the boulder on the way to the big city, the gym and its battle, played with real key presses.
/// --part=1: no HM, then HM04, no badge, a town, the gym, the leader, the badge, the box, and the road open.
/// --part=2: the gym battle's other answers (ITEM, RUN, CAT, STRENGTH, back out of FIGHT).
/// --part=3: the jumps in the debug menu, saves from before the boulder and from before HM04, and Strength in Crono's skills.
/// --part=4: Crono uses Strength at its real speed, to film: add  --write-movie DIR/f.png --fixed-fps 20  before the scene.
/// Screenshots go to user://boulder_PART_N.png.
/// Run with a window: Godot --path . res://tests/boulder_test.tscn -- --part=1 (the parts can run at the same time)
/// </summary>
public partial class BoulderTest : Node
{
    Main _main = null!;
    int _shot, _part;
    float _closest; // how far the camera zoomed in during the last Talk
    readonly List<string> _bad = new();
    Player P => _main.Map!.Player;
    static GameState S => GameState.I;
    static GameApi G => GameApi.I;

    public override async void _Ready()
    {
        _main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(_main);
        _part = int.Parse(OS.GetCmdlineUserArgs().First(a => a.StartsWith("--part="))[7..]);
        if (_part != 4) { Engine.PhysicsTicksPerSecond = 180; Engine.TimeScale = 3; } // game logic counts frames: this plays it three times as fast
        BattleRules.Rng = new System.Random(7);
        _main.DebugNoEncounters = true;
        await Wait(10);
        await _main.DebugLeaveTitle();
        if (_part == 1) await WholeGag();
        else if (_part == 2) await Answers();
        else if (_part == 4) await Film();
        else await SavesAndJumps();
        GD.Print($"RESULT part {_part} " + (_bad.Count == 0 ? "PASS" : "FAIL " + string.Join("; ", _bad)));
        GetTree().Quit(_bad.Count);
    }

    void Check(bool ok, string what) { if (!ok) _bad.Add(what); }
    bool GymThere => !Gone("Gym");
    static bool KnowsStrength => S.Actor(BattleRules.CronoId).Skills.Any(s => s.Name == "Strength");

    async Task WholeGag()
    {
        await Teleport("World map");
        Check(!KnowsStrength && !GymThere, "Strength or the gym too early");
        await Go(23, 63); await Go(22, 63); await Shot(); await Face(Controls.Left); await Talk();
        Check(!G.Flag("StrengthNeedsBadge") && !G.HasItem("HM04 Strength"), "the boulder gave something away");

        await RunLearn();
        Check(KnowsStrength && G.ItemCount("HM04 Strength") == 1, "HM04 not learned");

        await Face(Controls.Left); await Talk(film: true);                // yes, but he won't
        Check(G.Flag("StrengthNeedsBadge") && !G.Flag("GymOpen") && !Gone("Boulder") && !GymThere, "after no badge");
        Check(_main.Map!.Followers.All(f => !f.Out), "Crono isn't back in line");
        Check(_main.Map.Events.First(e => e.EventName == "BoulderCrono").Through, "an unseen Crono blocks the road");
        await Go(34, 60); await Shot(); Check(!GymThere, "the gym is there before leaving the map");
        await Go(35, 59); await Through(Controls.Up); Check(_main.Map.MapId == 14, "into Onett");
        await Through(Controls.Down); await Walk(Controls.Down, 1); await Wait(70);
        if (_main.Map.MapId != 1) await G.GoTo("JRPGWorld", 35, 59, "down");
        await Wait(30); Check(GymThere, "no gym after a town"); await Shot();
        await Go(30, 63); await Shot(); await Through(Controls.Up); At("into the gym", 52, 8, 12); await Shot();
        await Go(7, 10); await Face(Controls.Left); await Talk();         // a statue
        await Go(8, 6); await Shot(); await Face(Controls.Up); await Talk(film: true);
        Check(G.Flag("GymBeaten") && G.ItemCount("Insect Badge") == 1, "no badge");
        await Face(Controls.Up); await Talk(); Check(G.ItemCount("Insect Badge") == 1, "a second badge");
        await Go(8, 12); await Through(Controls.Down); At("out of the gym", 1, 30, 63);
        Check(!_main.IsBusy, "straight back in");
        await Go(23, 63); await Go(22, 63); await Face(Controls.Left); await Talk(film: true);
        Check(G.Flag("BoulderMoved") && Gone("Boulder") && G.ItemCount("Cardboard Box") == 1, "the box");
        Check(_closest == 3 && _main.CameraIsFree, $"the close-up: {_closest} times, free {_main.CameraIsFree}");
        await Shot();
        G.SetFlag("CityArrivalSeen");
        await Go(14, 66); await Through(Controls.Up); At("into the big city", 21, 16, 24);
        await Through(Controls.Down); Check(GymThere && Gone("Boulder") && S.Party.Contains(BattleRules.CronoId), "back out: gym, no boulder, Crono");
        await Go(20, 63); await Wait(20); await Shot();
        Check(_main.Map!.Followers.Count > 0 && !_main.Map.Followers[0].Transparent, "Crono isn't walking along again");
    }

    /// Crono uses Strength, with time to read everything. Leaves "(Placeholder)" off the messages, for show.
    async Task Film()
    {
        await Teleport("World map: the boulder, with the badge");
        await Go(26, 63);
        ulong first = Engine.GetProcessFrames();
        await Go(22, 63); await Face(Controls.Left); await Wait(20);
        for (int i = 0; i < 20 && !_main.IsBusy; i++) await Press(Controls.Confirm);
        int open = 0;
        for (int i = 0; i < 6000 && _main.IsBusy; i++)
        {
            open = _main.Message.IsOpen ? open + 1 : 0;
            foreach (var label in _main.Message.FindChildren("*", "RichTextLabel", true, false).OfType<RichTextLabel>())
                if (label.Text.Contains("(Placeholder) ")) label.Text = label.Text.Replace("(Placeholder) ", "");
            if (open > 130) { await Press(Controls.Confirm); open = 60; } else await Wait(1);
        }
        await Wait(50);
        Check(G.HasItem("Cardboard Box") && Gone("Boulder"), "the filmed box");
        GD.Print($"FILM {first} {Engine.GetProcessFrames()}");
    }

    /// What the throne room plays after Persona 5.
    async Task RunLearn()
    {
        var scene = G.RunScene("gym", "LearnStrength");
        for (int i = 0; i < 1500 && !scene.IsCompleted; i++) { await Press(Controls.Confirm); await Wait(2); }
        Check(scene.IsCompletedSuccessfully, "HM04's scene never ended");
        await Wait(10);
    }

    async Task Answers()
    {
        await Teleport("The gym");
        await Wait(20);
        var fight = _main.RunGymBattle();
        async Task<string> Until(params string[] what)
        {
            for (int i = 0; i < 900 && !fight.IsCompleted; i++)
            {
                string now = _main.Gym?.Showing ?? "";
                if (what.Any(w => now.Contains(w))) return now;
                if (now is not ("" or "Main" or "Moves")) await Press(Controls.Confirm); else await Wait(2);
            }
            Check(false, "never came to " + string.Join("/", what)); return "";
        }
        foreach (int wait in new[] { 60, 45, 60 }) { await Wait(wait); await Shot(); }
        await Until("Main"); await Shot();
        await Press(Controls.Right); await Press(Controls.Confirm); await Until("only"); await Shot(); await Press(Controls.Confirm); await Until("Main");
        await Press(Controls.Left); await Press(Controls.Down); await Press(Controls.Confirm); await Until("couch"); await Shot(); await Press(Controls.Confirm); await Until("Main");
        await Press(Controls.Right); await Press(Controls.Confirm); await Until("running"); await Shot(); await Press(Controls.Confirm); await Until("Main");
        await Press(Controls.Up); await Press(Controls.Left); await Press(Controls.Confirm); await Until("Moves"); await Shot();
        await Press(Controls.Cancel); await Until("Main"); await Press(Controls.Confirm); await Until("Moves");
        await Press(Controls.Down); await Shot(); await Press(Controls.Confirm); await Until("listening"); await Shot(); await Press(Controls.Confirm); await Until("Main");
        await Press(Controls.Confirm); await Until("Moves"); await Press(Controls.Up); await Press(Controls.Confirm);
        await Wait(100); await Shot();
        await Until("super"); await Shot(); await Until("fainted"); await Shot();
        await Until("defeated"); await Shot(); await Press(Controls.Confirm);
        for (int i = 0; i < 300 && !fight.IsCompleted; i++) await Wait(1);
        Check(fight.IsCompletedSuccessfully && !_main.IsBusy, $"the battle didn't end: {fight.Exception?.Message}");
    }

    async Task SavesAndJumps()
    {
        foreach (var (area, gym, boulder, knows) in new[] { ("World map: the boulder, with Strength", false, true, true), ("World map: the boulder, with the badge", true, true, true), ("World map with the airship", true, false, true) })
        {
            await Teleport(area);
            Check(GymThere == gym && Gone("Boulder") != boulder && KnowsStrength == knows, $"{area}: gym {GymThere}, boulder {!Gone("Boulder")}, knows {KnowsStrength}");
        }
        // Dungeon 1 beaten before HM04 existed: the boulder hands it over, then asks.
        await Teleport("World map"); G.SetFlag("Dungeon1Cleared");
        await Go(23, 63); await Go(22, 63); await Face(Controls.Left); await Talk(film: true);
        Check(KnowsStrength && !G.Flag("StrengthNeedsBadge"), "HM04 for an old save");

        // A save from before the boulder, made after seeing the big city.
        G.SetFlag("CityArrivalSeen");
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var data = typeof(Main).GetMethod("BuildSaveData", flags)!.Invoke(_main, null)!;
        S.NewGame();
        await (Task)typeof(Main).GetMethod("LoadGame", flags)!.Invoke(_main, new[] { data })!;
        await Wait(30);
        Check(Gone("Boulder"), "the boulder shuts an old save out of the city"); await Shot();
    }

    /// Talks to whatever is ahead and presses Confirm to the end of its scene. film: a picture of each message, of the
    /// gym battle now and then, and of each step of the boulder's fall.
    async Task Talk(bool film = false)
    {
        if (!_main.IsBusy) await Press(Controls.Confirm);
        await Wait(20);
        Check(_main.IsBusy, $"nothing happened at {P.X},{P.Y} on map {_main.Map!.MapId}");
        bool open = false; string was = "";
        _closest = 1;
        var crono = _main.Map!.Events.FirstOrDefault(e => e.EventName == "BoulderCrono");
        (int, int) stood = (0, 0);
        for (int i = 0; i < 6000 && _main.IsBusy; i++)
        {
            _closest = System.Math.Max(_closest, _main.CameraZoom);
            if (crono is { CharacterName: not "" })               // Crono, out in front: always on screen and close by
            {
                Check(System.Math.Abs(crono.X - P.X) <= 2 && System.Math.Abs(crono.Y - P.Y) <= 2, $"Crono wandered off to {crono.X},{crono.Y}");
                if (film && stood != (crono.X, crono.Y)) { stood = (crono.X, crono.Y); await Shot(); await Wait(5); await Shot(); }
            }
            if (film)
            {
                if (_main.Message.IsOpen && !open) { await Wait(25); await Shot(); }
                open = _main.Message.IsOpen;
                string now = _main.Map!.Events.FirstOrDefault(e => e.EventName == "Boulder") is { } b ? $"{b.Direction},{b.Pattern}" : "";
                string line = _main.Gym?.Showing ?? "";
                if (now + line != was) { was = now + line; await Shot(); }
            }
            if (_main.Message.IsOpen || _main.Gym != null) { await Press(Controls.Confirm); await Wait(2); } else await Wait(1);
        }
        Check(!_main.IsBusy, "the scene never ended");
        await Wait(8);
    }


    /// True when an event isn't there to be seen.
    bool Gone(string name) => _main.Map!.Events.First(e => e.EventName == name) is { } e && (!e.HasPage || e.CharacterName == "" && e.Through);

    async Task Teleport(string area)
    {
        await DebugMenu.Teleport(_main, System.Array.IndexOf(DebugMenu.Names, area));
        await Wait(30);
    }
    void At(string what, int map, int x, int y)
    {
        if (_main.Map!.MapId != map || P.X != x || P.Y != y) _bad.Add($"{what}: at {_main.Map.MapId}:{P.X},{P.Y}, wanted {map}:{x},{y}");
    }

    /// Walks to a tile by the shortest route the game's own passability allows.
    async Task Go(int tx, int ty)
    {
        var from = new Dictionary<(int, int), ((int, int) prev, int dir)>();
        var todo = new Queue<(int, int)>();
        var start = (P.X, P.Y);
        todo.Enqueue(start); from[start] = (start, 0);
        while (todo.Count > 0 && !from.ContainsKey((tx, ty)))
        {
            var (x, y) = todo.Dequeue();
            foreach (int d in new[] { 2, 4, 6, 8 })
            {
                var n = (x + (d == 6 ? 1 : d == 4 ? -1 : 0), y + (d == 2 ? 1 : d == 8 ? -1 : 0));
                if (from.ContainsKey(n) || !_main.Map!.IsPassable(x, y, d) || !_main.Map.IsPassable(n.Item1, n.Item2, 10 - d)) continue;
                if (_main.Map.EventsAt(n.Item1, n.Item2).Any(e => e.HasPage && !e.Through)) continue;
                from[n] = ((x, y), d); todo.Enqueue(n);
            }
        }
        if (!from.ContainsKey((tx, ty))) { _bad.Add($"no route to {tx},{ty} on map {_main.Map!.MapId}"); return; }
        var path = new Stack<int>();
        for (var c = (tx, ty); c != start; c = from[c].prev) path.Push(from[c].dir);
        foreach (int d in path) await Walk(d switch { 2 => Controls.Down, 4 => Controls.Left, 6 => Controls.Right, _ => Controls.Up }, 1);
        if (P.X != tx || P.Y != ty) _bad.Add($"stopped at {P.X},{P.Y} on the way to {tx},{ty}, map {_main.Map!.MapId}");
        await Wait(5);
    }

    async Task Through(string dir) { await Walk(dir, 1); await Wait(70); }

    async Task Walk(string dir, int tiles)
    {
        for (int i = 0; i < tiles; i++)
        {
            int x = P.X, y = P.Y;
            Input.ActionPress(dir);
            for (int f = 0; f < 40 && P.X == x && P.Y == y && !_main.IsBusy; f++) await Wait(1);
            Input.ActionRelease(dir);
            for (int f = 0; f < 40 && P.IsMoving; f++) await Wait(1);
            await Wait(2);
        }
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
        GetViewport().GetTexture().GetImage().SavePng($"user://boulder_{_part}_{_shot++:00}.png");
    }
}
