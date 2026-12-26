using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The viewers who picked the tour's games, and their homes, played with real key presses. Parts that can run at the same
/// time: --part=1 Onett's streets, --part=2 Onett's doors and homes, --part=3 and 4 the big city's streets, --part=5 its homes,
/// --part=6 who follows when: new picks, second visits, saving, and that every line fits.
/// Every viewer is talked to before and after their games are in the Dex. Screenshots go to user://viewers_PART_N.png.
/// Run with a window: Godot --path . res://tests/viewers_test.tscn -- --part=1
/// </summary>
public partial class ViewersTest : Node
{
    Main _main = null!;
    int _shot, _part, _met;
    readonly List<string> _bad = new();
    Player P => _main.Map!.Player;
    static GameState S => GameState.I;

    public override async void _Ready()
    {
        _main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(_main);
        Engine.PhysicsTicksPerSecond = 180; Engine.TimeScale = 3; // game logic counts frames: this plays it three times as fast
        await Wait(10);
        await _main.DebugLeaveTitle();
        _part = OS.GetCmdlineUserArgs().Where(a => a.StartsWith("--part=")).Select(a => int.Parse(a[7..])).DefaultIfEmpty(1).Max();
        await To(_part switch { 1 or 2 or 6 => "JRPG Town #2 (Onett)", _ => "Big city: South Gate" });
        switch (_part)
        {
            case 1: await MeetAll(23); break;
            case 2: await OnettHomes(); break;
            case 3: await Streets(("Big city: South Gate", 3), ("Big city: Market Street", 6), ("Big city: The Works", 1)); break;
            case 4: await Streets(("Big city: Temple Square", 5), ("Big city: Tin Row", 4), ("Big city: Topside", 2)); break;
            case 5: await CityHomes(); break;
            default: await Rules(); break;
        }
        GD.Print($"RESULT part {_part} " + (_bad.Count == 0 ? "PASS" : "FAIL " + string.Join("; ", _bad)) + $" ({_met} met)");
        GetTree().Quit(_bad.Count);
    }

    async Task To(string area)
    {
        await DebugMenu.Teleport(_main, System.Array.IndexOf(DebugMenu.Names, area));
        if (area.StartsWith("Big city")) GameApi.I.SetFlag("Dungeon2Cleared"); // until then they are robed, with numbers for names
        await Wait(30);
    }

    void Is(bool ok, string what) { if (!ok) _bad.Add(what); }

    async Task OnettHomes()
    {
        foreach (var (x, y, map, ix, iy, people) in new[] { (21, 9, 15, 10, 15, 0), (26, 9, 16, 10, 13, 0), (5, 22, 34, 10, 13, 4), (2, 26, 35, 9, 13, 3),
                     (48, 27, 36, 10, 14, 4), (52, 26, 37, 9, 13, 3), (33, 53, 38, 10, 14, 4), (55, 51, 39, 9, 13, 3) })
        {
            await Go(x, y + 1);
            if (_shot < 16) await Shot();
            await Visit(x, y, 14, map, ix, iy, people);
        }
    }

    async Task CityHomes()
    {
        await To("Big city: Market Street"); await Home("HouseMoss", 40, 8, 11, 3); await Home("TenementEast", 41, 9, 11, 4);
        await To("Big city: Temple Square"); await Home("HouseEast", 42, 8, 11, 3); await Home("TenementSouthEast", 43, 9, 11, 4);
        await To("Big city: Tin Row"); await Home("ShackMid", 44, 8, 10, 3);
        await To("Big city: Topside"); await Home("VillaRose", 45, 9, 11, 8);
    }

    async Task Home(string door, int map, int ix, int iy, int people)
    {
        var e = _main.Map!.Events.First(e => e.EventName == door);
        await Go(e.X, e.Y + 1);
        await Visit(e.X, e.Y, _main.Map.MapId, map, ix, iy, people);
    }

    /// In through a door, everyone inside, and out again.
    async Task Visit(int x, int y, int street, int map, int ix, int iy, int people)
    {
        await Walk(Controls.Up, 1);
        if (_part == 2) { await Wait(8); if (map == 34) await Shot(); }
        await Wait(120); At($"in to map {map}", map, ix, iy); await Shot();
        if (_main.Map!.MapId != map) return;
        if (map == 16) for (int i = 0; i < 900 && _main.Map.Event(4) != null && (_main.IsBusy || i < 400); i++) await Wait(1);   // Crono sees to Filly's bowl
        if (people > 0) await MeetAll(people);
        await Go(ix, iy); await Walk(Controls.Down, 1); await Wait(100);
        if (_main.Map!.MapId == map) { await Walk(Controls.Down, 1); await Wait(100); }
        if (_main.Map!.MapId == map) { await Walk(Controls.Down, 1); await Wait(100); }
        At($"out of map {map}", street, x, y + 1);
    }

    async Task Streets(params (string area, int people)[] areas)
    {
        foreach (var (area, people) in areas) { await To(area); await MeetAll(people); }
    }

    /// Talks to every viewer on the map: with an empty Dex, with their games in it, and once more.
    async Task MeetAll(int count)
    {
        var people = _main.Map!.Events.Where(e => e.EventName.StartsWith("Viewer ")).ToList();
        Is(people.Count == count, $"{people.Count} viewers on map {_main.Map.MapId}, wanted {count}");
        foreach (var e in people)
        {
            string name = e.EventName[7..];
            S.Dex.Clear();
            if (S.Followers == 0) S.Followers = 1; // the first follower ever would come alone
            int before = S.Followers;
            string at = $"{name} on map {_main.Map.MapId}";
            if (!await Beside(e)) { _bad.Add($"can't get to {at}"); continue; }
            string text = await Talk(shot: people.IndexOf(e) % 8 == 0);
            Is(text.Contains("small talk") && S.Followers == before, $"{at}, no games yet: \"{text}\" {before}->{S.Followers}");
            var picks = Viewers.Picks(name);
            Is(picks.Count > 0, $"{at} picked nothing");
            foreach (var g in picks) S.Dex.Add(g.Number);
            text = await Talk(shot: people.IndexOf(e) % 8 == 0);
            Is(text.Contains(picks[^1].Name) && text.Contains("is following") && S.Followers == before + 5 * picks.Count, $"{at}, games beaten: \"{text}\" {before}->{S.Followers}");
            text = await Talk(shot: false);
            Is(text.Contains("already a follower") && S.Followers == before + 5 * picks.Count, $"{at}, again: \"{text}\"");
            Is(e.CharacterName != "", $"{at} is invisible");
            _met++;
        }
    }

    async Task Rules()
    {
        S.Dex.Clear(); S.Followers = 1; int start = S.Followers; // the first follower ever would come alone
        var picks = Viewers.Picks("Psychorider");
        Is(picks.Count == 13, $"Psychorider picked {picks.Count}");
        var api = GameApi.I;
        api.Follow("Psychorider"); Is(S.Followers == start && !api.Following("Psychorider"), "followed for nothing");
        S.Dex.Add(picks[0].Number); Is(api.NewPicks("psycho_rider") == 1, "names are fussy"); api.Follow("Psychorider");
        Is(S.Followers == start + 5 && api.Following("Psychorider"), "the first pick"); api.Follow("Psychorider"); Is(S.Followers == start + 5, "counted twice");
        S.Dex.Add(picks[4].Number); S.Dex.Add(picks[7].Number);
        Is(api.NewPicks("Psychorider") == 2 && api.NewPick("Psychorider") == picks[7].Name, "two more picks");
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        api.Follow("Psychorider");
        var data = typeof(Main).GetMethod("BuildSaveData", flags)!.Invoke(_main, null)!;
        S.NewGame(); Is(!api.Following("Psychorider"), "follows into a new game");
        await (Task)typeof(Main).GetMethod("LoadGame", flags)!.Invoke(_main, new[] { data })!; await Wait(10);
        Is(S.Followers == start + 15 && api.Following("Psychorider") && api.NewPicks("Psychorider") == 0, "forgotten by a save");
        Is(Viewers.Picks("Dayicide").Count == 2 && Viewers.Picks("wgarrison").Count == 4, "community picks count for the viewer named");

        // Every viewer on the tour list is somewhere, once, with a scene; and the longest lines fit the message window.
        var all = Enumerable.Range(1, 45).SelectMany(m => Database.LoadMap(m)["events"].Items().Where(e => e != null)).Select(e => e!.Str("name")).Where(n => n.StartsWith("Viewer ")).Select(n => Viewers.Key(n[7..])).ToList();
        Is(all.Count == 90 && all.Distinct().Count() == 90, $"{all.Count} viewers placed");
        var elsewhere = new[] { "DeformedFactotum", "Nakuri", "Fidelinfidel", "ManaDryad", "Axelrod", "miza_waltz", "MisterJRPG", "Kolthor_TheBarbarian", "JRPG Tour Community" }.Select(Viewers.Key).ToList();
        foreach (var k in Database.I.Tour.Games.Select(g => Viewers.Key(g.PickedBy)).Distinct().Where(k => !all.Contains(k) && !elsewhere.Contains(k))) _bad.Add($"{k} is nowhere");
        foreach (var g in Database.I.Tour.Games)
            Is(RmWindow.Font.GetStringSize(g.Name + ")", HorizontalAlignment.Left, -1, RmWindow.FontSize).X <= 510, $"{g.Name} is too long for the message window");
    }

    /// Walks up to someone and faces them.
    async Task<bool> Beside(MapEvent e)
    {
        foreach (var (dx, dy, dir) in new[] { (0, 1, Controls.Up), (-1, 0, Controls.Right), (1, 0, Controls.Left), (0, -1, Controls.Down) })
        {
            if (Route(e.X + dx, e.Y + dy) == null) continue;
            await Go(e.X + dx, e.Y + dy); await Face(dir);
            return true;
        }
        return false;
    }

    /// Everything said, page by page.
    async Task<string> Talk(bool shot)
    {
        var pages = new List<string>();
        await Press(Controls.Confirm); await Wait(30);
        if (shot) await Shot();
        void Note() { if (_main.Message.IsOpen && _main.Message.FindChildren("*", "RichTextLabel", true, false).Cast<RichTextLabel>().FirstOrDefault()?.GetParsedText() is { } t && !pages.Contains(t)) pages.Add(t); }
        for (int i = 0; i < 400 && _main.IsBusy; i++)
        {
            Note(); await Press(Controls.Confirm);
            for (int f = 0; f < 3; f++) { Note(); await Wait(1); }
        }
        await Wait(5);
        return string.Join(" / ", pages).Replace("\n", " ");
    }

    void At(string what, int map, int x, int y)
    {
        if (_main.Map!.MapId != map || P.X != x || P.Y != y) _bad.Add($"{what}: at {_main.Map.MapId}:{P.X},{P.Y}, wanted {map}:{x},{y}");
    }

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
        GetViewport().GetTexture().GetImage().SavePng($"user://viewers_{_part}_{_shot++}.png");
    }
}
