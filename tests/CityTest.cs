using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The big city's streets and buildings (maps 21-33), played with real key presses. Ten parts that can run at the same time:
/// --part=1 the South Gate and the way up to Market Street and back, --part=2 Market Street's doors, people and signs,
/// --part=3 Nakuri's shop and the inn, --part=4 the streets after dungeon 2: no poop on any map, everyone unrobed,
/// --part=5 Temple Square before the temple scene, --part=6 the temple scene and through to The Works, --part=7 The Works,
/// --part=8 Tin Row, --part=9 the bar, the forge and the flat,
/// --part=10 after dungeon 2: the clean square, the temple lift, Topside and the mayor's office.
/// Screenshots go to user://city_PART_N.png. Run with a window: Godot --path . res://tests/city_test.tscn -- --part=1
/// </summary>
public partial class CityTest : Node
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
        await DebugMenu.Teleport(_main, System.Array.IndexOf(DebugMenu.Names, _part switch
        {
            1 => "Big city: South Gate", 4 => "Big city: Market Street after dungeon 2",
            5 => "Big city: Temple Square", 6 => "Big city: temple", 7 => "Big city: The Works", 8 => "Big city: Tin Row", 10 => "Big city: Temple Square after dungeon 2", _ => "Big city: Market Street",
        }));
        await Wait(30);
        await (_part switch { 1 => Gate(), 2 => Market(), 3 => ShopAndInn(), 4 => Clean(), 5 => Square(), 6 => Temple(), 7 => Works(), 8 => TinRow(), 9 => Indoors(), _ => Topside() });
        GD.Print($"RESULT part {_part} " + (_bad.Count == 0 ? "PASS" : "FAIL " + string.Join("; ", _bad)));
        GetTree().Quit(_bad.Count);
    }

    readonly Dictionary<MapEvent, int> _still = new();
    bool _strode;

    /// Everyone standing still must hold still: no walking on the spot. Watched on every map the test visits.
    public override void _PhysicsProcess(double delta)
    {
        if (_main?.Map == null || !Cult.InCity(_main.Map.MapId)) return; // the sewers' monsters do wriggle
        foreach (var e in _main.Map.Events)
        {
            if (!e.HasPage || e.CharacterName == "" || e.CharacterName.StartsWith("$!")) continue; // "$!" sprites are objects: the fountain's water runs
            _still[e] = e.IsMoving ? 0 : _still.GetValueOrDefault(e) + 1;
            if (e.IsMoving && e.Pattern != e.OriginalPattern) _strode = true;
            string what = $"{e.EventName} walks on the spot on map {_main.Map.MapId}";
            if (_still[e] > 40 && e.Pattern != e.OriginalPattern && !_bad.Contains(what)) _bad.Add(what);
        }
    }

    /// The viewers and the doors of their homes: the viewers test visits those.
    bool Homes(MapEvent e) => e.EventName.StartsWith("Viewer ") || (_main.Map!.MapId, e.EventName) is (22, "HouseMoss" or "TenementEast")
        or (25, "HouseEast" or "TenementSouthEast") or (28, "ShackMid") or (32, "VillaRose");

    async Task Gate()
    {
        At("start", 21, 16, 24); await Shot();
        await Go(16, 15); await Shot();                              // under the gate arch
        if (Poops() == 0) _bad.Add("no poop at the gate");
        await TalkTo("GuardLeft"); await TalkTo("GuardRight"); await TalkTo("Billboard"); await TalkTo("PoopSign");
        await TalkTo("House"); await Shot(); await TalkTo("StationHouse"); await Shot();
        await TalkTo("Driver"); await Shot(); await TalkTo("Passenger");
        await Go(16, 7); await Shot();
        await Go(16, 1); await Through(Controls.Up); At("north to the market", 22, 27, 32); await Shot();
        await Through(Controls.Down); At("back to the gate", 21, 16, 1);
        await Go(16, 24); await Through(Controls.Down); At("out to the world map", 1, 14, 66);
    }

    async Task Market()
    {
        await Go(27, 25); await Shot();
        await Strolls("Wanderer", 3); await Strolls("WandererEast", 5);
        if (!_strode) _bad.Add("the wanderers slide without walking");
        // Everyone and everything with something to say, but not the doors and exits that lead somewhere.
        foreach (var e in _main.Map!.Events.Where(e => !Homes(e) && !e.EventName.StartsWith("Poop") && !e.EventName.StartsWith("Exit") && !e.EventName.StartsWith("North")
                 && e.EventName is not ("Inn" or "NakuriShop" or "Tavern" or "Forge") && !e.EventName.StartsWith("West")).ToList())
        {
            await TalkTo(e.EventName);
            if (e.EventName is "TenementWest" or "HouseClay" or "HouseCorner" or "Complainer" or "StallBlue") await Shot();
        }
        await Go(27, 32); await Through(Controls.Down); At("south to the gate", 21, 16, 1);
    }

    async Task ShopAndInn()
    {
        await Go(37, 14); await Shot(); await Through(Controls.Up); At("into Nakuri's", 23, 10, 15); await Shot();
        await TalkTo("SwordDisplay"); await Shot();
        await Go(10, 9); await Face(Controls.Up);
        await Press(Controls.Confirm); await Wait(60); await Press(Controls.Confirm); await Shot(); // over the counter: the shop
        var shop = _main.GetChildren().OfType<ShopScreen>().FirstOrDefault();
        if (shop == null) _bad.Add("the shop didn't open");
        for (int i = 0; i < 20 && _main.IsBusy; i++) { await Press(Controls.Cancel); await Wait(10); }
        await Go(10, 15); await Through(Controls.Down); At("out of Nakuri's", 22, 37, 14);

        await Go(9, 14); await Shot(); await Through(Controls.Up); At("into the inn", 24, 10, 13); await Shot();
        await TalkTo("Guest");
        GameState.I.GainGold(500);
        int bits = GameState.I.Gold;
        await Go(10, 8); await Face(Controls.Up); await Talk(shot: true);
        if (GameState.I.Gold != bits - 20) _bad.Add($"the stay cost {bits - GameState.I.Gold} Bits");
        await Go(10, 13); await Through(Controls.Down); At("out of the inn", 22, 9, 14);
    }

    async Task Clean()
    {
        await Go(27, 24); await Shot();
        var left = _main.Map!.Events.Where(e => e.CharacterName.Contains("Poop")).Select(e => $"{e.X},{e.Y}").ToList();
        if (left.Count > 0) _bad.Add("left on the clean street: " + string.Join(",", left));
        await Go(27, 21); await Go(32, 16);                          // where heaps stood before
        await Shot();
        await TalkTo("Complainer");
        await Go(24, 27); await Shot();                              // the well
        foreach (var (map, x, y) in new[] { (21, 16, 18), (22, 8, 29), (23, 10, 15), (24, 10, 13), (25, 13, 27), (25, 4, 26), (26, 11, 14), (27, 17, 14), (27, 12, 14), (28, 15, 20), (28, 6, 20), (29, 9, 12), (30, 8, 12),
                     (31, 8, 12), (32, 16, 14), (33, 8, 10), (40, 8, 8), (41, 8, 8), (42, 8, 8), (43, 8, 8), (44, 8, 8), (45, 8, 8) })
        {
            await GameApi.I.GoTo(Database.I.System.Maps[map], x, y, "down"); await Wait(20);
            if (Poops() > 0) _bad.Add($"{Poops()} poops left on map {map}");
            foreach (var e in _main.Map!.Events.Where(e => e.CharacterName == Cult.Robe)) _bad.Add($"{e.EventName} is still robed on map {map}");
            foreach (var e in _main.Map!.Events.Where(e => Cult.IsMember(_main.Map!, e.Data) && (!e.HasPage || e.Scene?.file == "cult"))) _bad.Add($"{e.EventName} isn't back to normal on map {map}");
            await Shot();
        }
        // The pictures of the sludge: blue now, and green again in a game where the dungeon isn't beaten.
        if (Sludge().G > Sludge().B) _bad.Add("the sludge is still green");
        GameApi.I.SetFlag("Dungeon2Cleared", false); await Wait(5);
        if (Sludge().G < Sludge().B) _bad.Add("the sludge didn't come back in an earlier game");
    }

    /// The colour in the middle of the first sludge tile, as the map draws it.
    Color Sludge()
    {
        var tiles = _main.Map!.GetNode<TileMapLayer>("Ground").TileSet;
        var picture = Enumerable.Range(0, tiles.GetSourceCount()).Select(i => tiles.GetSource(tiles.GetSourceId(i))).OfType<TileSetAtlasSource>()
            .First(s => s.Texture.ResourcePath.EndsWith("city_terrain.png")).Texture.GetImage();
        if (picture.IsCompressed()) picture.Decompress();
        return picture.GetPixel(16, 5 * 32 + 16);
    }

    async Task Square()
    {
        At("start", 25, 21, 36); await Shot();
        await Go(21, 24); await Shot();
        await Strolls("Child", 8);
        for (int x = 36; x < 40; x++) if (Route(x, 0) != null) _bad.Add("a way past the barrier");
        foreach (var e in _main.Map!.Events.Where(e => !Homes(e) && !e.EventName.StartsWith("Poop") && !e.EventName.StartsWith("Exit") && !e.EventName.StartsWith("North")
                 && e.EventName != "Temple").ToList())
        {
            await TalkTo(e.EventName);
            if (e.EventName is "TenementWest" or "HouseEast" or "Barrier1" or "Preacher" or "Arguer3" or "Statue" or "HouseSouthWest" or "HouseSouthEast" or "WorksGuard") await Shot();
        }
        await Go(21, 13); await Through(Controls.Up); At("into the temple", 26, 11, 23);
        await Through(Controls.Down); At("out of the temple", 25, 21, 13);
        await Go(21, 36); await Through(Controls.Down); At("down to the market", 22, 27, 1);
        await Through(Controls.Up); At("back up to the square", 25, 21, 36);
    }

    async Task Temple()
    {
        At("start", 26, 11, 23); await Shot();
        await TalkTo("Acolyte"); await TalkTo("Worshipper"); await TalkTo("Lift"); await Shot();
        await Go(11, 10); await Face(Controls.Up); await Shot();
        await Talk(shot: true); await Wait(60); await Shot();
        if (!GameApi.I.Flag("WorksOpen")) _bad.Add("the temple scene didn't open The Works");
        if (_main.Map!.Events.First(e => e.EventName == "Mayor").CharacterName != "") _bad.Add("the Mayor is still there after the scene");
        await TalkTo("Altar");
        await Go(11, 23); await Through(Controls.Down); At("out of the temple", 25, 21, 13);
        await TalkTo("WorksGuard");
        await Go(37, 2); await Shot(); await Go(37, 1); await Through(Controls.Up); At("up to The Works", 27, 17, 26);
        await Through(Controls.Down); At("back to the square", 25, 37, 1);
    }

    async Task Works()
    {
        At("start", 27, 17, 26); await Shot();
        foreach (var name in new[] { "Foreman", "Stoker", "PowerPlant", "SewerGuard", "Engineer", "GaugeConsole" }) { await TalkTo(name); await Shot(); }
        await Go(31, 19); await Shot();
        await Go(17, 9); await Face(Controls.Up); await Press(Controls.Confirm); await Wait(150); // down into dungeon 2
        At("down the sewer mouth", 47, 13, 21); await Shot();
    }

    async Task TinRow()
    {
        At("start", 28, 42, 16); await Shot();
        await Strolls("Runner", 10);
        foreach (var e in _main.Map!.Events.Where(e => !Homes(e) && !e.EventName.StartsWith("Poop") && !e.EventName.StartsWith("East") && e.EventName != "TenementFlat").ToList())
        {
            await TalkTo(e.EventName);
            if (e.EventName is "TenementWest" or "ShackRust" or "TenementEast" or "ShackEast" or "LeanToSouth" or "ShackSouthMid" or "ShackCorner" or "FireWarmer" or "BridgeSitter" or "Runner") await Shot();
        }
        await Go(15, 24); await Go(15, 20); await Shot();            // over the planks
        await Go(22, 13); await Through(Controls.Up); At("into the flat", 31, 8, 12); await Shot();
        foreach (var n in new[] { "Parent", "Grandparent", "Kid" }) await TalkTo(n);
        await Go(8, 12); await Through(Controls.Down); At("out of the flat", 28, 22, 13);
        await Go(42, 16); await Through(Controls.Right); At("east to the market", 22, 1, 16); await Shot();
        await Through(Controls.Left); At("back to Tin Row", 28, 42, 16);
    }

    async Task Indoors()
    {
        await Go(16, 14); await Through(Controls.Up); At("into the bar", 29, 9, 12); await Shot();
        foreach (var n in new[] { "Regular", "CardPlayer", "CardPlayer2", "Pianist", "Sleeper", "Dartboard" }) await TalkTo(n);
        await Go(5, 8); await Face(Controls.Up); await Talk(shot: true);  // the barkeeper, over the counter
        await Go(9, 12); await Through(Controls.Down); At("out of the bar", 22, 16, 14);
        await Go(5, 28); await Shot(); await Through(Controls.Up); At("into the forge", 30, 8, 12); await Shot();
        foreach (var n in new[] { "Kolthor", "Anvil", "Axes", "ForgeFire" }) { await TalkTo(n); await Shot(); }
        await Go(8, 12); await Through(Controls.Down); At("out of the forge", 22, 5, 28);
    }

    async Task Topside()
    {
        await Go(21, 24); await Shot();
        if (Poops() != 0) _bad.Add("poop left on the square");
        if (!_main.Map!.Events.First(e => e.EventName == "Fountain").CharacterName.Contains("Fountain")) _bad.Add("the fountain still runs foul");
        foreach (var n in new[] { "Fountain", "Child", "DungCollector" }) await TalkTo(n);
        await Go(21, 13); await Through(Controls.Up); At("into the temple", 26, 11, 23);
        await Go(18, 8); await Face(Controls.Up); await Press(Controls.Confirm); await Wait(70); At("up the lift", 32, 4, 23); await Shot();
        await Strolls("Stroller", 4);
        foreach (var e in _main.Map!.Events.Where(e => !Homes(e) && e.EventName is not ("Lift" or "TownHall")).ToList())
        {
            await TalkTo(e.EventName);
            if (e.EventName is "VillaWest" or "VillaMid" or "VillaEast" or "Airship" or "Telescope" or "Gardener" or "Statue" or "Noble") await Shot();
        }
        await Go(16, 11); await Shot(); await Through(Controls.Up); At("into the office", 33, 8, 10); await Shot();
        foreach (var n in new[] { "Secretary", "Desk", "Trophies", "Portrait", "CityMap" }) await TalkTo(n);
        await Go(8, 10); await Through(Controls.Down); At("out of the office", 32, 16, 11);
        await Go(4, 23); await Face(Controls.Up); await Press(Controls.Confirm); await Wait(70); At("down the lift", 26, 18, 8);
    }

    /// Someone on a set walk visits every tile of it.
    async Task Strolls(string name, int tiles)
    {
        var e = _main.Map!.Events.First(e => e.EventName == name);
        var seen = new HashSet<(int, int)>();
        for (int i = 0; i < 1500 && seen.Count < tiles; i++) { seen.Add((e.X, e.Y)); await Wait(1); }
        if (seen.Count != tiles) _bad.Add($"{name} walked {seen.Count} of {tiles} tiles");
    }

    int Poops() => _main.Map!.Events.Count(e => e.CharacterName.Contains("Poop"));

    /// Walks up beside an event (or across a counter from it), faces it and talks.
    async Task TalkTo(string name)
    {
        var e = _main.Map!.Events.First(e => e.EventName == name);
        for (int tries = 0; tries < 12; tries++)
        {
            foreach (var (dx, dy, dir) in new[] { (0, 1, Controls.Up), (-1, 0, Controls.Right), (1, 0, Controls.Left), (0, -1, Controls.Down) })
            {
                int x = e.X + dx, y = e.Y + dy;
                if (Route(x, y) == null) continue;
                await Go(x, y, quiet: true);
                if (P.X != x || P.Y != y) break;                     // they stepped into the way
                if (e.X != x - dx || e.Y != y - dy) break;           // a wanderer moved on: walk up to them again
                await Face(dir);
                if (e.X != x - dx || e.Y != y - dy) break;           // or moved while Cracen was turning
                await Talk(shot: false);
                return;
            }
            await Wait(60);                                          // someone in the way: let them wander off
        }
        _bad.Add($"couldn't reach {name}");
    }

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
        GetViewport().GetTexture().GetImage().SavePng($"user://city_{_part}_{_shot++}.png");
    }
}
