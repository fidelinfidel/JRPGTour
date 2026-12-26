using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// Professor Yggdrasil's lab, played with the controls: from the south road into Onett, in through the sliding door, everything
/// looked at, and out again. Pictures go to user://lab_*.png.
/// Godot --path . res://tests/lab_test.tscn
/// </summary>
public partial class LabTest : Node
{
    Main _main = null!;
    int _shot;
    readonly List<string> _bad = new();
    readonly List<string> _heard = new();
    Player P => _main.Map!.Player;
    static GameState S => GameState.I;
    static GameApi G => GameApi.I;

    public override async void _Ready()
    {
        _main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(_main);
        Engine.PhysicsTicksPerSecond = 180; Engine.TimeScale = 3; // game logic counts frames: this plays it three times as fast
        _main.DebugNoEncounters = true;
        await Wait(10);
        await _main.DebugLeaveTitle();
        await Visit();
        GD.Print($"RESULT " + (_bad.Count == 0 ? "PASS" : "FAIL " + string.Join("; ", _bad)));
        GetTree().Quit(_bad.Count);
    }

    void Check(bool ok, string what) { if (!ok) _bad.Add(what); }

    async Task Visit()
    {
        await Teleport("JRPG Town #2 (Onett)");
        await Go(50, 65); await Shot();                                                    // the way in from the south road
        await Go(55, 66); await Face(Controls.Up); await Talk();                           // its sign
        await Go(53, 64); await Go(61, 64); await Shot();                                  // one can walk past it on both sides
        foreach (var c in new[] { (54, 61), (57, 62), (60, 64), (56, 64) }) Check(!_main.Map!.IsPassable(c.Item1, c.Item2, 8), $"one can walk through the lab at {c}");
        await Go(57, 65); await Shot(); await Through(Controls.Up); At("into the lab", 56, 10, 12); await Wait(60); await Shot();
        await Go(10, 7); await Face(Controls.Up);
        Check(!G.Flag("GotListDex"), "he gave it away early"); await Talk(true); Check(G.Flag("GotListDex"), "no List Dex");
        int first = _heard.Count; await Talk(); Check(_heard.Count - first == 1, "he gives it twice");
        foreach (var (x, y) in new[] { (12, 8), (13, 8), (14, 8), (5, 8), (6, 8), (4, 5), (6, 5), (8, 5), (10, 4), (11, 4), (12, 4), (13, 5), (15, 5) })
        {
            await Go(x, y); await Face(Controls.Up); await Talk();
        }
        await Shot(); await Go(6, 8); await Shot(); await Go(7, 11); await Shot();
        await Go(10, 12); await Through(Controls.Down); At("out of the lab", 14, 57, 65); await Shot();
        await Teleport("Professor Yggdrasil's lab"); At("the debug menu's lab", 56, 10, 12);
        await Teleport("Onett: outside the lab"); At("the debug menu's street", 14, 57, 66);
    }
    MapEvent Ev(string name) => _main.Map!.Events.First(e => e.EventName == name);

    /// Talks to whatever is ahead and presses Confirm to the end of its scene. film: a picture of each message.
    async Task Talk(bool film = false)
    {
        if (!_main.IsBusy) await Press(Controls.Confirm);
        await Wait(20);
        Check(_main.IsBusy, $"nothing happened at {P.X},{P.Y} on map {_main.Map!.MapId}");
        bool open = false;
        for (int i = 0; i < 6000 && _main.IsBusy; i++)
        {
            if (_main.Message.IsOpen && !open) { if (film || _main.Map!.MapId == 53 && P.X == 17) { await Wait(25); await Shot(); } _heard.Add("message"); }
            open = _main.Message.IsOpen;
            if (open) { await Press(Controls.Confirm); await Wait(2); } else await Wait(1);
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

    async Task Through(string dir) { await Walk(dir, 1); await Wait(70); for (int i = 0; i < 600 && _main.IsBusy && !_main.Message.IsOpen; i++) await Wait(1); }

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

    async Task Face(string dir) { Input.ActionPress(dir); await Wait(2); Input.ActionRelease(dir); await Wait(4); }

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
        GetViewport().GetTexture().GetImage().SavePng($"user://lab_{_shot++:00}.png");
    }
}
