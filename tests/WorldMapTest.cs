using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The world map, played with real key presses. Five parts that can run at the same time:
/// --part=1 JRPG Town's southern tree before and after the Lost Woods, and the woods' landmark, --part=2 out of Onett by
/// both roads and back, and to JRPG Town on foot, --part=3 the cave and the rocks on the way to the big city, then the
/// city after dungeon 1, --part=4 the World Map screen and fast travel, --part=5 the
/// party following Cracen: in and out of town, through a save and load, and a battle.
/// Screenshots go to user://world_PART_N.png. Run with a window: Godot --path . res://tests/world_map_test.tscn -- --part=1
/// </summary>
public partial class WorldMapTest : Node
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
        await Wait(10);
        await _main.DebugLeaveTitle();
        _part = OS.GetCmdlineUserArgs().Where(a => a.StartsWith("--part=")).Select(a => int.Parse(a[7..])).DefaultIfEmpty(1).Max();
        await To(_part switch { 1 => "JRPG Town", 2 => "JRPG Town #2 (Onett)", 3 or 5 => "World map", _ => "Persona 5 cave" });
        if (_part == 2) { GameApi.I.SetFlag("GotListDex"); GameApi.I.AddToDex("Suikoden"); GameApi.I.Follow("Audiogarden"); } // or the gates are shut, and Suikoden is about
        await (_part switch { 1 => Town(), 2 => Onett(), 3 => CaveAndCity(), 5 => Followers(), _ => Screen() });
        GD.Print($"RESULT part {_part} " + (_bad.Count == 0 ? "PASS" : "FAIL " + string.Join("; ", _bad)));
        GetTree().Quit(_bad.Count);
    }

    async Task To(string area) { await DebugMenu.Teleport(_main, System.Array.IndexOf(DebugMenu.Names, area)); await Wait(30); }

    void Is(bool ok, string what) { if (!ok) _bad.Add(what); }

    async Task Town()
    {
        await Go(10, 17); await Shot();
        Is(Route(10, 18) == null && Route(11, 18) == null, "the southern tree doesn't block the way");
        Is(!WorldMapScreen.Available, "World Map in the menu too early");
        GameApi.I.SetFlag("GotListDex"); await Wait(10); await Shot();
        Is(!WorldMapScreen.Available, "World Map in the menu before the airship");
        await Go(11, 18); await Through(Controls.Down); At("out of JRPG Town", 1, 64, 83); await Shot();
        await Through(Controls.Up); At("back into town", 2, 10, 18); await Shot();
        await Through(Controls.Down);
        await Go(61, 79); await Shot(); await Through(Controls.Up); At("into the Lost Woods", 11, 33, 6);
    }

    async Task Onett()
    {
        await Go(31, 1); await Shot(); await Through(Controls.Up); At("north out of Onett", 1, 35, 59); await Shot();
        await Through(Controls.Up); At("back into Onett", 14, 31, 1);
        await Go(1, 3); await Through(Controls.Left); At("west out of Onett", 1, 35, 59);
        foreach (var (x, y, what) in new[] { (44, 50, "the eye"), (56, 50, "its pupil"), (52, 33, "the woods"), (60, 76, "the woods by JRPG Town"), (44, 37, "the hills"), (42, 50, "the black woods") })
        {
            Is(Route(x, y) == null, $"one can walk into {what}");
            P.MoveTo(x, y); WorldMapScreen.FindTheWay(_main.Map!); await Wait(3);
            Is(Route(35, 59) != null, $"a save made in {what} is stuck at {P.X},{P.Y}"); await Shot();
        }
        await Go(66, 26);                                                // kept for a dungeon: the road still goes there
        await Go(65, 83); await Through(Controls.Up); At("to JRPG Town on foot", 2, 11, 18);
    }

    async Task CaveAndCity()
    {
        At("start", 1, 35, 59);
        await Go(27, 82); await Shot();
        GameApi.I.SetFlag("PersonaCaveOpen", false);
        await Walk(Controls.Up, 1); await Wait(40);
        Is(_main.Message.IsOpen && _main.Map!.MapId == 1, "the cave isn't shut before its time");
        for (int i = 0; i < 300 && _main.IsBusy; i++) { await Press(Controls.Confirm); await Wait(2); }
        GameApi.I.SetFlag("PersonaCaveOpen");
        await Go(27, 82); await Through(Controls.Up); At("into the cave", 17, 13, 24);
        await Through(Controls.Down); At("out of the cave", 1, 27, 82);

        Is(Route(14, 66) == null, "a way to the big city past the boulder");
        await Go(22, 63); await Face(Controls.Left); await Talk(shot: true);
        GameApi.I.SetFlag("BoulderMoved"); GameApi.I.SetFlag("CityArrivalSeen"); await Wait(10); await Shot();
        await Go(14, 66); await Shot(); await Through(Controls.Up); At("into the big city", 21, 16, 24);
        await Through(Controls.Down); At("out of the big city", 1, 14, 66);
        await Go(15, 66); await Shot();
    }

    async Task Screen()
    {
        await Press(Controls.Cancel); await Wait(20); await Shot();      // no airship: no World Map in the menu
        Is(!WorldMapScreen.Available, "World Map in the menu before the airship");
        await Close();
        GameApi.I.SetFlag(WorldMapScreen.AirshipFlag);
        await Open(); await Shot();                                      // in the cave: only looking
        await Press(Controls.Confirm); await Wait(10);
        Is(_main.Map!.MapId == 17, "fast travel out of a dungeon");
        await Close();
        await Go(13, 24); await Through(Controls.Down);
        await Open(); await Shot();
        Is(Towns() == 2, $"{Towns()} towns before the big city");
        await Press(Controls.Down); await Wait(5); await Shot(); await Press(Controls.Confirm); await Wait(80); At("fast travel to Onett", 14, 31, 1);
        await Shot();
        await Open(); await Press(Controls.Cancel); await Wait(10); await Press(Controls.Cancel); await Wait(10);
        Is(!_main.IsBusy, "the menu didn't close");
        await To("Big city: South Gate");
        GameApi.I.SetFlag(WorldMapScreen.AirshipFlag);
        await Open(); await Shot(); Is(Towns() == 3, $"{Towns()} towns after the big city");
        await Press(Controls.Down); await Wait(5); await Press(Controls.Confirm); await Wait(80); At("fast travel to JRPG Town", 2, 10, 18);
        await Open(); await Press(Controls.Up); await Wait(5); await Press(Controls.Confirm); await Wait(80); At("fast travel to the city", 21, 16, 24);
        await Go(16, 24); await Through(Controls.Down); At("onto the world map", 1, 14, 66);
    }

    async Task Followers()
    {
        while (GameState.I.Party.Count > 1) GameState.I.Party.RemoveAt(1);
        await Wait(5); InLine("alone", 0);
        var names = new[] { "Crono", "Deformed", "MisterJRPG", "ManaDryad" };
        foreach (var n in names) GameApi.I.JoinParty(n);
        await Wait(5); InLine("joined", 4); await Shot();
        Is(_main.Map!.Followers.All(f => f.Transparent), "followers stick out before the first step");
        await Watched(38, 49); InLine("walking", 4); await Shot();
        Is(_main.Map.Followers.Select(f => (f.X, f.Y)).Distinct().Count() == 4, "followers bunched up");
        Is(_main.Map.Followers.Select(f => f.CharacterName).SequenceEqual(names.Select(n => "$" + n)), "wrong looks or order");
        Input.ActionPress(Controls.Dash); await Watched(38, 52); await Shot(); await Watched(35, 59); Input.ActionRelease(Controls.Dash);
        InLine("dashing", 4); await Shot();
        var f1 = _main.Map.Followers[0]; int bx = f1.X, by = f1.Y;       // straight back through them
        await Go(bx, by); Is(P.X == bx && P.Y == by, "a follower blocks the way"); await Shot();

        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var data = typeof(Main).GetMethod("BuildSaveData", flags)!.Invoke(_main, null)!;
        GameState.I.NewGame();
        await (Task)typeof(Main).GetMethod("LoadGame", flags)!.Invoke(_main, new[] { data })!;
        await Wait(5); At("after loading", 1, bx, by); InLine("loaded", 4);
        Is(_main.Map!.Followers.All(f => f.X == bx && f.Y == by), "not gathered after loading");
        await Go(38, 52); InLine("walking after loading", 4);

        string before = Tiles();
        var fight = _main.RunBattle(new[] { Database.I.Tour.Games.First(g => g.Name == "Quest 64") }, true, true);
        for (int i = 0; i < 1500 && !fight.IsCompleted; i++) { await Press(Controls.Confirm); await Wait(2); }
        Is(fight.IsCompleted, "the battle never ended"); await Wait(20);
        Is(Tiles() == before, $"moved by a battle: {before} -> {Tiles()}"); await Shot();

        await Go(35, 59);
        await Through(Controls.Up); At("into Onett", 14, 31, 1);
        Is(_main.Map!.Followers.Count == 0, "followers in town");
        await Through(Controls.Up); At("out of Onett", 1, 35, 59);
        Is(_main.Map!.Followers.All(f => f.X == 35 && f.Y == 59 && f.Transparent), "not gathered after a transfer"); await Shot();
        await Go(39, 55); InLine("after a town", 4);
        GameApi.I.LeaveParty("Deformed"); await Wait(5); InLine("one left", 3);
        await Go(35, 59); InLine("three of them", 3);
        P.Transparent = true; await Wait(3); Is(_main.Map!.Followers.All(f => f.Transparent), "seen while Cracen is hidden"); P.Transparent = false;
        await _main.Transfer(1, 66, 26, 2, 0); await Wait(3);
        Is(_main.Map!.Followers.All(f => f.X == 66 && f.Y == 26), "not gathered after a jump on the same map");
    }

    string Tiles() => string.Join(" ", _main.Map!.Followers.Select(f => $"{f.X},{f.Y}"));

    /// Walks there, checking on the way that everyone stays a tile behind the one ahead.
    async Task Watched(int x, int y)
    {
        bool done = false;
        async Task Walking() { await Go(x, y); done = true; }
        var walk = Walking();
        while (!done)
        {
            foreach (var f in _main.Map!.Followers)
            {
                float gap = Mathf.Abs(f.RealX - f.Ahead.RealX) + Mathf.Abs(f.RealY - f.Ahead.RealY);
                if (gap > 1.01f && !_bad.Contains("a follower fell behind")) _bad.Add("a follower fell behind");
            }
            await Wait(1);
        }
        await walk;
    }

    void InLine(string when, int count)
    {
        var fs = _main.Map!.Followers;
        Is(fs.Count == count, $"{when}: {fs.Count} followers, wanted {count}");
        foreach (var f in fs) Is(Mathf.Abs(f.X - f.Ahead.X) + Mathf.Abs(f.Y - f.Ahead.Y) <= 1, $"{when}: {f.CharacterName} is away from the one ahead ({Tiles()})");
    }

    int Towns() => _main.GetChildren().OfType<WorldMapScreen>().First().GetChildren().OfType<CommandWindow>().First().GetChildren().OfType<Label>().Count();

    async Task Open()
    {
        await Press(Controls.Cancel); await Wait(20);
        for (int i = 0; i < 5; i++) { await Press(Controls.Down); await Wait(4); }
        await Press(Controls.Confirm); await Wait(15);
        Is(_main.GetChildren().OfType<WorldMapScreen>().Any(), "the World Map screen didn't open");
    }

    async Task Close() { for (int i = 0; i < 10 && _main.IsBusy; i++) { await Press(Controls.Cancel); await Wait(10); } }

    void At(string what, int map, int x, int y)
    {
        if (_main.Map!.MapId != map || P.X != x || P.Y != y) _bad.Add($"{what}: at {_main.Map.MapId}:{P.X},{P.Y}, wanted {map}:{x},{y}");
    }

    /// Walks to a tile by the shortest route the game's own passability allows.
    async Task Go(int tx, int ty, bool quiet = false)
    {
        for (int tries = 0; tries < 6 && (P.X != tx || P.Y != ty); tries++) // a wanderer may step into the way
        {
            if (Route(tx, ty) is not { } path) { await Wait(20); continue; }
            foreach (int d in path) await Walk(d switch { 2 => Controls.Down, 4 => Controls.Left, 6 => Controls.Right, _ => Controls.Up }, 1);
        }
        if (!quiet && (P.X != tx || P.Y != ty)) _bad.Add($"stopped at {P.X},{P.Y} on the way to {tx},{ty}, map {_main.Map!.MapId}");
        await Wait(5);
    }

    Stack<int>? Route(int tx, int ty)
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
                if (_main.Map.EventsAt(n.Item1, n.Item2).Any(e => e.HasPage && !e.Through && (e.PriorityType == 1 || !e.CharacterName.Contains("Poop")))) continue;
                from[n] = ((x, y), d); todo.Enqueue(n);
            }
        }
        if (!from.ContainsKey((tx, ty))) return null;
        var path = new Stack<int>();
        for (var c = (tx, ty); c != start; c = from[c].prev) path.Push(from[c].dir);
        return path;
    }

    async Task Through(string dir) { await Walk(dir, 1); await Wait(70); }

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
        GetViewport().GetTexture().GetImage().SavePng($"user://world_{_part}_{_shot++}.png");
    }
}
