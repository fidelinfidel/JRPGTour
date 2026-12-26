using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// MisterJRPG's lair, from the sealed cave to the seal opening, played with the controls. Pictures go to user://lair_*.png.
///   part 1: the whole story, from Onett's gate into the Persona 5 cave with MisterJRPG
///   part 2: everything in the lair that can be looked at; the empty pedestals after each dungeon; saves from before the seal
/// Godot --path . res://tests/lair_test.tscn -- --part=N
/// </summary>
public partial class LairTest : Node
{
    const int MisterJ = 4;
    Main _main = null!;
    int _shot, _part;
    readonly List<string> _bad = new();
    readonly List<string> _heard = new();
    Player P => _main.Map!.Player;
    static GameState S => GameState.I;
    static GameApi G => GameApi.I;

    public override async void _Ready()
    {
        _main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(_main);
        _part = int.Parse(OS.GetCmdlineUserArgs().First(a => a.StartsWith("--part="))[7..]);
        Engine.PhysicsTicksPerSecond = 180; Engine.TimeScale = 3; // game logic counts frames: this plays it three times as fast
        _main.DebugNoEncounters = true;
        await Wait(10);
        await _main.DebugLeaveTitle();
        if (_part == 1) await Story(); else await LookAround();
        GD.Print($"RESULT part {_part} " + (_bad.Count == 0 ? "PASS" : "FAIL " + string.Join("; ", _bad)));
        GetTree().Quit(_bad.Count);
    }

    void Check(bool ok, string what) { if (!ok) _bad.Add(what); }

    async Task Story()
    {
        await Teleport("JRPG Town #2 (Onett)"); G.SetFlag("GotListDex"); // or the gates are shut
        await Go(33, 6); await Shot(); await Face(Controls.Up); await Talk();
        Check(!G.Flag("LairKnown"), "the rumour in town gives the lair away");
        await Go(31, 1); await Through(Controls.Up); At("out of Onett", 1, 35, 59);
        Check(!G.Flag("PersonaCaveOpen") && !G.Flag("LairKnown") && Gone("Lair"), "the lair or the cave is there too early");
        await Go(52, 36);                                                 // where the lair will be: the edge of the woods
        await Go(27, 82); await Shot(); await Face(Controls.Up); await Talk(film: true);
        At("shut out of the cave", 1, 27, 82);
        Check(G.Flag("LairKnown") && !Gone("Lair") && !Gone("Traveller"), "the sign didn't put the lair on the map");
        await Go(26, 82); await Face(Controls.Left); await Talk();

        await Go(52, 38); await Shot(); await Go(52, 36); await Through(Controls.Up); At("into the lair", 53, 10, 13); await Shot();
        await Go(10, 5); await Shot(); await Go(17, 4); await Shot(); await Face(Controls.Up); await Talk(film: true);
        At("the PS2 wing", 53, 17, 4);
        await Go(10, 4); await Through(Controls.Up); At("into the PS1 wing", 54, 10, 13); await Shot();
        await Go(10, 4); await Shot(); await Face(Controls.Up); await Talk(film: true); At("the door without the disc", 54, 10, 4);
        foreach (int x in new[] { 4, 7, 13 }) { await Go(x, 8); await Face(Controls.Up); await Talk(); }
        Check(G.ItemCount("Disc 2") == 1, "no Disc 2");
        await Face(Controls.Up); await Talk(); Check(G.ItemCount("Disc 2") == 1, "a second Disc 2");
        await Go(10, 4); await Face(Controls.Up); await Talk();
        Check(G.Flag("LairDoorOpen") && !G.HasItem("Disc 2"), "the disc didn't open the door");
        await Shot(); await Through(Controls.Up); At("into the stream room", 55, 8, 11); await Shot();
        await Go(9, 5); await Go(8, 6); await Shot();
        Check(Ev("MisterJRPG").Direction == 8, "he isn't at his desk");
        await Face(Controls.Up); await Talk(film: true);
        Check(S.Party.Contains(MisterJ) && G.Flag("MisterJRPGJoined") && Gone("MisterJRPG"), "he didn't join");
        Check(S.Actor(MisterJ).Level >= S.Actor(BattleRules.CronoId).Level && S.Actor(MisterJ).Hp == S.Actor(MisterJ).Mhp, "he isn't caught up and healed");
        await Go(12, 7); await Shot(); await Face(Controls.Up); await Talk();

        await Go(8, 11); await Through(Controls.Down); At("out of the stream room", 54, 10, 4);
        await Go(10, 13); await Through(Controls.Down); At("out of the PS1 wing", 53, 10, 4); await Shot();
        await Go(10, 13); await Through(Controls.Down); At("out of the lair", 1, 52, 36);
        await Go(27, 82); await Shot(); await Face(Controls.Up); await Talk(film: true);
        await Wait(60);
        Check(G.Flag("PersonaCaveOpen"), "the seal didn't open"); At("into the cave", 17, 13, 24);
        await Through(Controls.Down); At("out of the cave", 1, 27, 82); Check(Gone("Traveller"), "the traveller is still waiting"); await Shot();
        await Through(Controls.Up); At("into the cave again", 17, 13, 24);
    }

    async Task LookAround()
    {
        foreach (var area in new[] { "Lair: SNES wing", "Lair: PS1 wing", "Lair: stream room" })
        {
            await Teleport(area);
            foreach (var e in _main.Map!.Events.Where(e => !e.EventName.StartsWith("Exit") && !e.EventName.EndsWith("Door") && e.EventName != "MisterJRPG").ToList())
            {
                // from below if one can stand there, or from above
                bool below = _main.Map.IsPassable(e.X, e.Y + 1, 2) || _main.Map.IsPassable(e.X, e.Y + 1, 4) || _main.Map.IsPassable(e.X, e.Y + 1, 6);
                await Go(e.X, below ? e.Y + 1 : e.Y - 1); await Face(below ? Controls.Up : Controls.Down);
                _heard.Clear(); await Talk();
                Check(_heard.Count > 0, $"{area}: {e.EventName} says nothing");
            }
        }
        foreach (var (n, flag) in new[] { (1, "Dungeon1Cleared"), (2, "Dungeon2Cleared"), (3, "Dungeon3Cleared") })
        {
            await Teleport("Lair: PS1 wing");
            Check(Ev($"Empty{n}").Direction == 4, $"pedestal {n} isn't empty");
            G.SetFlag(flag); await Wait(10); Check(Ev($"Empty{n}").Direction == 8, $"pedestal {n} is still empty after {flag}");
            await Go(10, 9); await Shot();
        }
        // The cave already open, as every save from before the seal has it: the lair turns up on leaving Onett.
        await Teleport("JRPG Town #2 (Onett)"); G.SetFlag("PersonaCaveOpen");
        await Go(31, 1); await Through(Controls.Up); At("out of Onett", 1, 35, 59); Check(!Gone("Lair"), "an old save never finds the lair");
        await Go(27, 82); await Through(Controls.Up); At("an old save's way into the cave", 17, 13, 24);
        foreach (var (area, joined) in new[] { ("World map: the seal, with MisterJRPG", true), ("World map: the sealed cave", false), ("Persona 5 cave", true), ("Sewers: outfall", true) })
        {
            await Teleport(area); Check(S.Party.Contains(MisterJ) == joined, $"{area}: MisterJRPG along: {!joined}");
        }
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
        GetViewport().GetTexture().GetImage().SavePng($"user://lair_{_part}_{_shot++:00}.png");
    }
}
