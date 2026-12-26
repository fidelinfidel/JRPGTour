using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The opening, played with the controls. Pictures go to user://opening_*.png.
///   part 1: the professor in the bar, the way to his lab, the List Dex, and where every exit leads before and after it
///   part 2: Suikoden on the world map, Audiogarden as the first follower, and the hooded figure at the lab
///   part 3: someone who finds the lab without having met the professor in the bar
/// Godot --path . res://tests/opening_test.tscn -- --part=N
/// </summary>
public partial class OpeningTest : Node
{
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
        Engine.PhysicsTicksPerSecond = 180; Engine.TimeScale = 3; // game logic counts frames: this plays it three times as fast
        _main.DebugNoEncounters = true;
        await Wait(10);
        await _main.DebugLeaveTitle();
        _part = int.Parse(OS.GetCmdlineUserArgs().First(a => a.StartsWith("--part="))[7..]);
        await (_part switch { 1 => ToTheLab(), 2 => FirstJrpg(), _ => OneProfessor() });
        GD.Print($"RESULT part {_part} " + (_bad.Count == 0 ? "PASS" : "FAIL " + string.Join("; ", _bad)));
        GetTree().Quit(_bad.Count);
    }

    void Check(bool ok, string what) { if (!ok) _bad.Add(what); }

    // From the bar to the List Dex, and where every exit leads before and after it.
    async Task ToTheLab()
    {
        await Teleport("JRPG Town");
        await Go(10, 17); await Walk(Controls.Down, 1); await Through(Controls.Down); Check(_main.Map!.MapId == 2, "south out of JRPG Town before the Dex");
        await Teleport("JRPG Town bar"); await Go(22, 7); await Shot(); await Face(Controls.Up); await Talk(true); await Wait(20);
        Check(G.Flag("ProfessorLeftBar") && Gone("Oak"), "the professor is still in the bar"); await Shot();
        await Go(22, 6); await Go(20, 12); await Through(Controls.Down); At("out of the bar", 2, 14, 13);
        await G.GoTo("JRPGTown", 10, 1, "up"); await Wait(30); await Through(Controls.Up); At("north to the Lost Woods", 11, 33, 6);
        await Through(Controls.Right); At("back from the Lost Woods", 2, 10, 0);
        await G.GoTo("Route1LostWoods", 9, 5, "up"); await Wait(30); await Through(Controls.Up); At("through the Lost Woods", 14, 49, 69);
        await Go(31, 1); await Walk(Controls.Up, 1); await Talk(); At("kept in by the north gate", 14, 31, 1);
        await Go(1, 3); await Walk(Controls.Left, 1); await Talk(); At("kept in by the west gate", 14, 1, 3);
        await Menu(false);
        await G.GoTo("JRPGTown#2 Onett", 57, 65, "up"); await Wait(30); await Through(Controls.Up); await Wait(40); await Go(10, 7); await Face(Controls.Up);
        await Talk(true); Check(G.Flag("GotListDex"), "no List Dex");
        await Talk(); Check(!G.Flag("RivalMet"), "the hooded figure is early");
        await Menu(true);
        await Go(10, 12); await Through(Controls.Down); At("out of the lab", 14, 57, 65);

        await G.GoTo("JRPGTown#2 Onett", 49, 68, "down"); await Wait(30); await Through(Controls.Down); At("south out of Onett", 1, 35, 59);
        await Through(Controls.Up); At("back into Onett", 14, 31, 1); Check(!_main.IsBusy && G.Followers() == 0, "Audiogarden is early");
        await Through(Controls.Up); At("north out of Onett", 1, 35, 59);
        await Through(Controls.Up); await Go(1, 3); await Through(Controls.Left); At("west out of Onett", 1, 35, 59);
        await Go(61, 79); await Through(Controls.Up); At("into the Lost Woods", 11, 33, 6);
        await Through(Controls.Right); At("east out of the Lost Woods", 1, 61, 79);
        await G.GoTo("Route1LostWoods", 9, 5, "up"); await Wait(30); await Through(Controls.Up); At("the far end of the Lost Woods", 1, 61, 79);
        await Go(64, 83); await Through(Controls.Up); At("into JRPG Town", 2, 10, 18); await Shot();
        await BackToTheBar("after he left for the lab");
        await G.GoTo("JRPGTown", 10, 18, "down"); await Wait(30);
        await Through(Controls.Down); At("south out of JRPG Town", 1, 64, 83);
        await G.GoTo("JRPGTown", 10, 1, "up"); await Wait(30); await Through(Controls.Up); At("north out of JRPG Town", 1, 64, 83);
    }

    // The professor is in the bar or in his lab, never both.
    async Task OneProfessor()
    {
        await Teleport("JRPG Town bar"); await Go(22, 7); Check(!Gone("Oak"), "a new game without the professor");
        // Someone who walks past the bar and finds the lab first: he can't be in both.
        await G.GoTo("JRPGTown#2 Onett", 57, 65, "up"); await Wait(30); await Through(Controls.Up); At("into the lab, past the bar", 56, 10, 12);
        await G.GoTo("JRPGTown", 14, 13, "up"); await Wait(30); await BackToTheBar("without having met him there");
        await Teleport("Professor Yggdrasil's lab"); await G.GoTo("JRPGTown", 14, 13, "up"); await Wait(30); await BackToTheBar("after the debug menu's lab");
    }

    /// Into the bar by its door: the professor must not be there. Ends outside again.
    async Task BackToTheBar(string when)
    {
        await Go(14, 13); await Through(Controls.Up); At($"into the bar {when}", 6, 20, 12);
        Check(Gone("Oak"), $"the professor is back in the bar {when}"); await Shot();
        await Through(Controls.Down); At($"out of the bar {when}", 2, 14, 13);
    }

    /// Opens the menu, checks whether the List Dex is in it, and closes it.
    async Task Menu(bool dex)
    {
        await Press(Controls.Cancel); await Wait(10);
        var texts = _main.GetNodeOrNull("Menu")?.FindChildren("*", "Label", true, false).Select(l => ((Label)l).Text).ToList();
        Check(texts != null && texts.Contains("Save"), "the menu didn't open");
        Check(texts?.Contains("JRPGRPG List Dex") == dex, dex ? "no List Dex in the menu" : "the List Dex is in the menu early"); await Shot();
        await Press(Controls.Cancel); await Wait(20); Check(!_main.IsBusy, "the menu didn't close");
    }

    // Suikoden, the first follower, and the hooded figure.
    async Task FirstJrpg()
    {
        await Teleport("JRPG Town #2 (Onett)"); await G.GoTo("JRPGWorld", 35, 60, "down"); await Wait(30);
        _main.DebugNoEncounters = false;
        for (int i = 0; i < 45 && _main.Battle == null; i++) await Walk(i % 10 < 5 ? Controls.Down : Controls.Up, 1);
        Check(_main.Battle == null, "a battle on the world map before the List Dex");
        await Teleport("World map: looking for Suikoden");
        int steps = 0;
        for (; steps < 80 && _main.Battle == null; steps++) { await Walk(steps % 10 < 5 ? Controls.Down : Controls.Up, 1); if (_main.IsBusy) await Wait(60); }
        Check(_main.Battle != null, "no Suikoden on the world map"); await Wait(60); await Shot();
        for (int i = 0; i < 9000 && _main.Battle != null; i++) { await Press(Controls.Confirm); await Wait(3); if (i == 25) await Shot(); }
        await Wait(60);
        GD.Print($"SUIKODEN after {steps} steps: {string.Join(", ", S.Members.Select(a => $"{a.Name} {a.Hp}/{a.Mhp} lv{a.Level}"))}");
        Check(_main.Map?.MapId == 1 && G.InDex("Suikoden") && S.Dex.Count == 1, "Suikoden isn't beaten"); Check(G.Followers() == 0, $"{G.Followers()} followers from a battle");
        for (int i = 0; i < 45; i++) await Walk(i % 10 < 5 ? Controls.Down : Controls.Up, 1);
        Check(_main.Battle == null, "a second Suikoden");
        _main.DebugNoEncounters = true;
        await Go(35, 59); await Walk(Controls.Up, 1); await Talk(true); await Wait(20);
        At("greeted at the gate", 14, 31, 1); Check(G.Followers() == 1 && G.Following("Audiogarden") && Gone("Audiogarden"), $"{G.Followers()} followers after Audiogarden"); await Shot();
        await Through(Controls.Up); await Through(Controls.Up); At("in again, nobody waiting", 14, 31, 1); Check(!_main.IsBusy, "greeted twice");
        await G.GoTo("JRPGTown#2 Onett", 57, 65, "up"); await Wait(30); await Through(Controls.Up); await Wait(40); await Go(10, 7); await Face(Controls.Up); await Talk(true); await Wait(20);
        Check(G.Flag("RivalMet") && Gone("Rival") && G.Followers() == 1, "the hooded figure hasn't been and gone"); At("after the entrance", 56, 10, 7); await Shot();
        int before = _heard.Count; await Talk(); Check(_heard.Count == before + 1, "he bursts in twice");
        foreach (var (x, y, dir) in new[] { (9, 6, Controls.Right), (10, 5, Controls.Down) })       // from the professor's other sides
        {
            await Teleport("Professor's lab: the hooded figure bursts in"); await Go(x, y); await Face(dir); await Talk();
            Check(G.Flag("RivalMet") && Gone("Rival"), $"stuck when talked to from {x},{y}");
        }
        await Teleport("World map: Suikoden beaten, outside Onett"); At("the debug menu's gate", 1, 35, 59);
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
        GetViewport().GetTexture().GetImage().SavePng($"user://opening_{_part}_{_shot++:00}.png");
    }
}
