using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The Persona 5 cave (maps 17-20), played with real key presses: from the entrance round the pit to the palace door,
/// into the side room to meet Quest 64 and BarrelChan, up to the throne room and Persona 5, and all the way back out.
/// It comes in two halves that can run at the same time: --part=1 (entrance and side room), --part=2 (throne room and
/// the way out). Screenshots go to user://cave_PART_N.png.
/// Run with a window: Godot --path . res://tests/cave_test.tscn -- --part=1
/// </summary>
public partial class CaveTest : Node
{
    Main _main = null!;
    int _shot, _part;
    readonly List<string> _bad = new();
    Player P => _main.Map!.Player;

    public override async void _Ready()
    {
        _main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(_main);
        Engine.PhysicsTicksPerSecond = 180; Engine.TimeScale = 3; // game logic counts frames: this plays it three times as fast
        _main.DebugNoEncounters = true; // BattleTest covers those
        await Wait(10);
        await _main.DebugLeaveTitle();
        _part = OS.GetCmdlineUserArgs().Contains("--part=2") ? 2 : 1;
        await DebugMenu.Teleport(_main, System.Array.IndexOf(DebugMenu.Names, _part == 1 ? "Persona 5 cave" : "Persona 5 cave: palace hall"));
        await Wait(30);
        GameState.I.LoveOfJrpgs = 5000; // strong enough to beat a boss in one hit
        if (_part == 1) await EntranceAndSideRoom();
        else await ThroneRoomAndOut();
        GD.Print($"RESULT part {_part} " + (_bad.Count == 0 ? "PASS" : "FAIL " + string.Join("; ", _bad)));
        GetTree().Quit(_bad.Count);
    }

    async Task EntranceAndSideRoom()
    {
        At("start", 17, 13, 24);
        await Shot();
        await Go(7, 14); await Shot();
        await Go(13, 9); await Shot();
        await Go(13, 4); await Shot();
        await Through(Controls.Up); At("palace door", 18, 14, 23); await Shot();
        await Go(14, 14); await Shot();
        await Go(6, 16); await Shot();
        await Go(22, 6); await Shot();
        await Go(22, 4); await Through(Controls.Up); At("side door", 19, 9, 12);
        await Go(9, 7); await Shot();
        await Fight("Quest64", Controls.Up);
        await Go(6, 11); await Face(Controls.Left); await Talk(shot: true);
        await Go(9, 12); await Through(Controls.Down); At("out of the side room", 18, 22, 4);
        CheckData();
    }

    async Task ThroneRoomAndOut()
    {
        At("hall start", 18, 14, 23);
        await Go(14, 4); await Through(Controls.Up); At("throne door", 20, 10, 19); await Shot();
        await Go(10, 8); await Shot();
        await Fight("Persona5", Controls.Up);
        if (!GameApi.I.HasItem("HM04 Strength") || !GameApi.I.Flag("CronoStrength")) _bad.Add("no HM04 from the cave");
        await Go(10, 19); await Through(Controls.Down); At("out of the throne room", 18, 14, 4);
        await Go(14, 23); await Through(Controls.Down); At("out of the hall", 17, 13, 4);
        await Go(13, 24); await Through(Controls.Down); At("out of the cave", 1, 27, 82);
    }

    void CheckData()
    {
        // Region 1 (random battles) is set, and the rooms share out dungeon 1's games with no repeats.
        var games = new List<int>();
        for (int id = 17; id <= 20; id++)
        {
            var d = Database.LoadMap(id);
            games.AddRange(d["dex_games"].Items().Select(n => n.Int()));
            if ((id < 20) != d["regions"].Items().Any(n => n.Int() == 1)) _bad.Add($"regions on map {id}");
        }
        var want = Database.I.Tour.Games.Where(g => g.Dungeon == 1 && g.Name != "Persona 5" && g.Name != "Quest 64").Select(g => g.Number);
        if (!games.OrderBy(n => n).SequenceEqual(want.OrderBy(n => n))) _bad.Add("games per room");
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

    /// Talks to a boss: the placeholder shows, holding Confirm wins the battle by attacking, and the boss is gone.
    async Task Fight(string name, string dir)
    {
        await Face(dir);
        await Talk(shot: false);
        if (_main.Map!.Events.First(e => e.EventName == name).CharacterName != "") _bad.Add($"{name} is still there after the win");
    }

    async Task Talk(bool shot)
    {
        await Press(Controls.Confirm); await Wait(40);
        if (!_main.Message.IsOpen) _bad.Add($"nothing said at {P.X},{P.Y} on map {_main.Map!.MapId}");
        if (shot) await Shot();
        for (int i = 0; i < 900 && _main.IsBusy; i++) { await Press(Controls.Confirm); await Wait(2); }
        await Wait(5);
    }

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
        GetViewport().GetTexture().GetImage().SavePng($"user://cave_{_part}_{_shot++}.png");
    }
}
