using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// Dungeon 2, the sewers (maps 47-51), played with real key presses.
/// --part=1: in from The Works, the first monsters, the maze with BarrelChan, and back out.
/// --part=2: Miza_Waltz's levers, the feather, 2B's rescue, and the Patamon Hat in the city.
/// --part=3: the Mayor's raid, ManaDryad joining, Digimon World 2, Crono's litter box, and the Mayor alone.
/// --part=4: the fights with a party of the strength it should have there: a thief, and not defending against Poop Rain.
/// --part=5: the boss, played properly, a few times over.
/// --part=6: the four digivolve scenes at full speed, filmed.
/// --part=7: the whole boss fight and the litter box at their real speed, to film: add  --write-movie DIR/f.png --fixed-fps 20  before the scene. It prints
/// which frames the fight is in.
/// Screenshots go to user://sewer_PART_N.png.
/// Run with a window: Godot --path . res://tests/sewer_test.tscn -- --part=1 (the parts can run at the same time)
/// </summary>
public partial class SewerTest : Node
{
    Main _main = null!;
    int _shot, _part;
    readonly List<string> _bad = new();
    Player P => _main.Map!.Player;
    static GameState S => GameState.I;
    static GameApi G => GameApi.I;

    public override async void _Ready()
    {
        _main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(_main);
        bool film = OS.GetCmdlineUserArgs().Contains("--part=7");
        if (!film) { Engine.PhysicsTicksPerSecond = 180; Engine.TimeScale = 3; } // game logic counts frames: this plays it three times as fast
        BattleRules.Rng = new System.Random(7);
        _main.DebugNoEncounters = true;
        await Wait(10);
        await _main.DebugLeaveTitle();
        _part = int.Parse(OS.GetCmdlineUserArgs().First(a => a.StartsWith("--part="))[7..]);
        if (_part == 1) await OutfallAndMaze();
        else if (_part == 2) await PumpRoom();
        else if (_part == 3) await RaidAndBoss();
        else if (_part == 4) await ThiefAndPoopRain();
        else if (_part == 5) await BeatTheBoss();
        else if (_part == 7) await Film();
        else await Digivolutions();
        GD.Print($"RESULT part {_part} " + (_bad.Count == 0 ? "PASS" : "FAIL " + string.Join("; ", _bad)));
        GetTree().Quit(_bad.Count);
    }

    void Check(bool ok, string what) { if (!ok) _bad.Add(what); }
    static void Strong() => S.LoveOfJrpgs = 5000; // enough to beat anything in a hit or two

    async Task OutfallAndMaze()
    {
        await Teleport("Big city: The Works");
        Strong();
        await Go(17, 9); await Through(Controls.Up); At("sewer mouth", 47, 13, 21); await Shot();
        await Go(9, 7); await Shot(); await Face(Controls.Up); await Talk(); Check(Gone("Sukamon"), "the Sukamon is beaten");
        await Go(18, 14); await Face(Controls.Up); await Talk(); Check(Gone("Numemon"), "the Numemon are beaten");
        Check(S.Dex.Count == 1 && S.LoveOfJrpgs == 5003, $"monsters give 1 Love each and no Dex entry after Suikoden: {S.Dex.Count}, {S.LoveOfJrpgs}");
        await Go(13, 4); await Shot(); await Through(Controls.Up); At("outfall tunnel", 48, 15, 27); await Shot();
        await Go(9, 17); await Shot();
        await Go(2, 5); await Shot(); await Face(Controls.Up); await Talk(); Check(G.HasItem("Barrel Hoop"), "BarrelChan's hoop");
        await Face(Controls.Up); await Talk(); Check(G.ItemCount("Barrel Hoop") == 1, "only one hoop");
        await Go(22, 17); await Go(21, 5); await Shot();
        await Go(27, 4); await Shot(); await Through(Controls.Up); At("maze tunnel", 49, 19, 22);
        await Through(Controls.Down); At("back to the maze", 48, 27, 4);
        await Go(15, 27); await Through(Controls.Down); At("back to the outfall", 47, 13, 4);
        await Go(13, 21); await Through(Controls.Down); At("back outside", 27, 17, 9);
        CheckData();
    }

    async Task PumpRoom()
    {
        await Teleport("Sewers: pump room");
        Strong();
        await Shot();
        await Go(11, 18); await Face(Controls.Up); await Talk();
        Check(!CanReach(7, 5), "the feather can't be reached at first");
        // Every setting of the levers: only all three together opens the way.
        await Pull(5); await Shot(); Check(!CanReach(7, 5), "A alone");
        await Pull(7); Check(!CanReach(7, 5), "A and B");
        await Pull(5); Check(!CanReach(7, 5), "B alone");
        await Pull(9); await Shot(); Check(!CanReach(7, 5), "B and C");
        await Pull(7); Check(!CanReach(7, 5), "C alone");
        await Pull(5); Check(!CanReach(7, 5), "A and C");
        await Pull(7); Check(CanReach(7, 5), "all three open the way");
        await Go(7, 8); await Shot();
        await Go(7, 5); await Shot(); await Face(Controls.Up); await Talk();
        Check(G.HasItem("Feather") && Gone("Feather") && Gone("Miza_Waltz"), "the feather, and Miza is off");
        await Go(19, 9);
        S.LoveOfJrpgs = 100; S.Members.First().RecoverAll();
        await Walk(Controls.Up, 1); await Talk(film: true);
        Check(G.Flag("Met2B") && Gone("Horde1") && Gone("2B") && P.Y == 12 && S.Members.All(m => m.Hp == m.Mhp), "2B saved the day");
        await Shot();
        await Go(19, 9); await Through(Controls.Up); At("pump room tunnel", 50, 12, 24);
        await Through(Controls.Down); At("back to the pump room", 49, 19, 9);

        await _main.Transfer(23, 13, 10, 8, 0); await Wait(30); await Shot();
        await Face(Controls.Up); await Talk();
        Check(!G.HasItem("Feather") && G.ItemCount("Patamon Hat") == 1, "the feather is traded for the hat");
        await Face(Controls.Up); await Talk();
        Check(G.ItemCount("Patamon Hat") == 1, "only one hat");
        var cracen = S.Members.First();
        cracen.Equip(EquipSlot.Head, "patamon_hat");
        Check(cracen.Skills.Any(s => s.Name == "Boom Bubble"), "the hat gives Boom Bubble");
        // In Onett he stays until the first trade is done, so its hat can't be missed.
        G.SetFlag("MizaSafeOpened");
        await _main.Transfer(15, 10, 12, 8, 0); await Wait(20); Check(!Gone("Miza_Waltz"), "still in Onett with the first hat");
        G.SetFlag("MizaMagikarpHat"); await Wait(5); Check(Gone("Miza_Waltz"), "gone from Onett after it");
    }

    async Task RaidAndBoss()
    {
        await Teleport("Sewers: overflow hall");
        Strong();
        int level = S.Members.First(m => m.Name == "Crono").Level;
        await Go(12, 13); await Walk(Controls.Up, 1); await Talk(film: true);
        Check(G.InParty("ManaDryad") && S.Members.First(m => m.Name == "ManaDryad").Level >= level, "ManaDryad joins at Crono's level");
        Check(Gone("Raider1") && Gone("ManaDryad") && Gone("Raid1"), "the raid is over");
        await Go(10, 11); await Go(10, 13); await Go(12, 11); Check(!_main.IsBusy, "and doesn't come back");
        await Go(12, 4); await Shot(); await Through(Controls.Up); At("boss door", 51, 11, 22);
        await Go(11, 9); await Shot(); await Face(Controls.Up); await Talk(film: true);
        await Wait(30);
        At("after the boss", 27, 17, 9); await Shot();
        Check(G.Flag("Dungeon2Cleared") && S.Dex.Contains(45) && !G.Flag("MayorAlone") && !P.Transparent, "the sewers are cleared");
        await Go(17, 9); await Through(Controls.Up); At("the sewers stay open", 47, 13, 21);
        await _main.Transfer(51, 11, 10, 8, 0); await Wait(30); await Shot();
        Check(Gone("Boss") && Gone("Crono") && _main.Map!.Events.First(e => e.EventName == "Litter") is { CharacterName: not "", Direction: 8 }, "the mound stays");
        await _main.Transfer(26, 11, 14, 8, 0); await Wait(30); Check(Gone("MayorAlone") && !Gone("Acolyte"), "the temple is back to normal"); await Shot();
    }

    async Task ThiefAndPoopRain()
    {
        await Teleport("Sewers: throne room");
        // A thief takes Bits and runs off with them; beaten in time, it gives them back.
        S.GainGold(100 - S.Gold);
        var fight = Fight("Sewer Rat", false);
        await Until(() => Log("steals 30"), each: Defend); await Shot();
        Check(S.Gold == 70, "30 Bits stolen");
        await Until(() => fight.IsCompleted, each: Defend);
        Check(S.Gold == 70 && S.LoveOfJrpgs == 105, $"it got away: {S.Gold} Bits, {S.LoveOfJrpgs} Love");
        fight = Fight("Sewer Rat", false);
        await Until(() => fight.IsCompleted, each: Attack);
        Check(S.Gold == 85 && S.LoveOfJrpgs == 106, $"beaten, it gives them back: {S.Gold} Bits, {S.LoveOfJrpgs} Love");

        // Not defending against Poop Rain finishes the party, Crono and all.
        foreach (var a in S.Members) a.RecoverAll();
        fight = Fight("Digimon World 2", true);
        await Until(() => Log("sniffing")); await Shot();
        await Until(() => Log("Poop Rain") || fight.IsCompleted, each: Attack);
        if (!fight.IsCompleted) { await Until(() => fight.IsCompleted, each: Attack); Check(fight.Result == BattleResult.Lost, "Poop Rain finishes the party"); }

    }

    /// Playing properly beats it, more often than not.
    async Task BeatTheBoss()
    {
        await Teleport("Sewers: throne room");
        Task<BattleResult> fight;
        int wins = 0, rounds = 0;
        const int Tries = 3;
        for (int i = 0; i < Tries; i++)
        {
            foreach (var a in S.Members) a.RecoverAll();
            S.Dex.Clear();
            _rounds = 0;
            fight = Fight("Digimon World 2", true);
            await Until(() => fight.IsCompleted, each: PlayWell);
            if (fight.Result == BattleResult.Won) wins++;
            rounds += _rounds;
            GD.Print($"BALANCE boss try {i + 1}: {fight.Result} after {_rounds} rounds, HP {string.Join(", ", S.Members.Select(m => $"{m.Name} {m.Hp}/{m.Mhp}"))}");
        }
        Check(wins >= 2, $"the boss was beaten {wins} times in {Tries}");
    }

    /// The fight as someone would play it, with time to read everything, to the end of Crono's litter box.
    async Task Film()
    {
        await Teleport("Sewers: throne room");
        await Go(11, 9); await Face(Controls.Up); await Wait(40);
        foreach (var a in S.Members) a.RecoverAll();
        ulong first = Engine.GetProcessFrames(), last = 0;
        bool named = true;                                              // each form by its own name, the game's only at the end
        var cuts = new List<string>();                                  // frames showing lines that aren't written yet
        string Line() => _main.Message.IsOpen ? _main.Message.FindChildren("*", "RichTextLabel", true, false).OfType<RichTextLabel>().First().Text : "";
        // Read straight from the game state: G.Flag is a scene command, and those close the message window.
        static bool Cleared() => S.GetSwitch(Keys.Find(Database.I.System.Flags, "Dungeon2Cleared"));
        for (int i = 0; i < 20 && !_main.IsBusy; i++) { Input.ActionPress(Controls.Confirm); await Wait(4); Input.ActionRelease(Controls.Confirm); await Wait(4); }
        Check(_main.IsBusy, "the boss didn't answer");
        if (_bad.Count > 0) return;
        for (int i = 0; i < 30000 && !Cleared(); i++)
        {
            if (_main.Battle?.Enemies.FirstOrDefault() is { } foe)
            {
                string want = foe.FinalForm ? foe.Game!.Name : foe.Boss!.Forms[foe.Form].Name;
                if (foe.Name != want || !foe.FinalForm && Log(foe.Game!.Name)) named = false;
            }
            if (_main.Message.IsOpen)
            {
                ulong from = Engine.GetProcessFrames();
                bool written = true;
                for (int t = 0; _main.Message.IsOpen && t < 900; t++)
                {
                    if (Line().Contains("Placeholder")) written = false;
                    if (written && t < 200) await Wait(1); else await Press(Controls.Confirm);
                }
                if (!written) cuts.Add($"{from}-{Engine.GetProcessFrames()}");
            }
            else if (Log("What will ")) { await Wait(24); await PlayWell(); await Wait(6); }
            else if (Log("Followers +") || Log("joins the") || Log("level") || Log("\"")) { await Wait(75); await Press(Controls.Confirm); }
            else await Wait(1);
            last = Engine.GetProcessFrames();
        }
        Check(G.Flag("Dungeon2Cleared"), "the filmed fight never got to the end of the litter box");
        Check(named, "a form went by the wrong name");
        GD.Print($"FILM {first} {last} rounds {_rounds} cut {string.Join(",", cuts)}");
    }

    int _rounds;
    Task<BattleResult> Fight(string name, bool boss) => _main.RunBattle(
        Database.I.Tour.Games.Where(g => g.Name == name).ToList(), false, true, Monster.All.Where(m => m.Name == name).ToList());

    /// Commands for whoever is choosing. The prompt names them.
    async Task Attack() { await Press(Controls.Confirm); }
    async Task Defend()
    {
        bool cracen = Log("What will Cracen");
        if (!Log("What will Crono")) for (int i = 0; i < (cracen ? 4 : 3); i++) await Press(Controls.Down);
        await Press(Controls.Confirm);
    }

    /// Cracen rates it 2, his real score; everyone defends when it sniffs, and Cracen when he is low.
    async Task PlayWell()
    {
        var boss = _main.Battle!.Enemies.First();
        if (Log("What will Cracen")) _rounds++;
        if (boss.Charging) { await Defend(); return; }
        if (!Log("What will Cracen")) { await Press(Controls.Confirm); return; }
        await Press(Controls.Down); await Press(Controls.Confirm); await Wait(4);
        for (int i = 5; i > 2; i--) await Press(Controls.Left);
        await Press(Controls.Confirm);
    }

    bool Log(string text) => _main.Battle?.LogText.Contains(text) == true;

    /// Waits for something, giving a command each time the battle asks for one.
    async Task Until(System.Func<bool> done, System.Func<Task>? each = null)
    {
        each ??= Attack;
        for (int i = 0; i < 9000 && !done(); i++)
        {
            // Confirm is held to hurry the messages along, and let go for every choice.
            bool ask = Log("What will "), page = Log("Followers +") || Log("joins the") || Log("level") || Log("\"");
            if (ask || page || _main.Battle == null) Input.ActionRelease(Controls.Confirm);
            if (ask) { await Wait(4); await each(); await Wait(6); }
            else if (page) await Press(Controls.Confirm);
            else { if (_main.Battle != null) Input.ActionPress(Controls.Confirm); await Wait(1); }
        }
        Input.ActionRelease(Controls.Confirm);
        Check(done(), $"stuck waiting, log says: {_main.Battle?.LogText}");
    }

    async Task Pull(int x) { await Go(x, 17); await Face(Controls.Up); await Press(Controls.Confirm); for (int i = 0; i < 900 && (i < 20 || _main.IsBusy); i++) await Wait(1); }

    bool CanReach(int x, int y) => _main.Map!.FindPath(P, P.X, P.Y, (a, b) => a == x && b == y)[^1] == new Vector2I(x, y);

    /// True when an event isn't there to be seen.
    bool Gone(string name) => _main.Map!.Events.First(e => e.EventName == name) is { } e && (!e.HasPage || e.CharacterName == "" && e.Through);

    async Task Teleport(string area)
    {
        await DebugMenu.Teleport(_main, System.Array.IndexOf(DebugMenu.Names, area));
        await Wait(30);
    }

    void CheckData()
    {
        // The rooms share out dungeon 2's games with no repeats, and every monster they name exists.
        var games = new List<int>();
        for (int id = 47; id <= 51; id++)
        {
            var d = Database.LoadMap(id);
            games.AddRange(d["dex_games"].Items().Select(n => n.Int()));
            Check((id < 51) == d["regions"].Items().Any(n => n.Int() == 1), $"regions on map {id}");
            foreach (var m in d["monsters"].Items().SelectMany(n => n!.GetValue<string>().Split(';'))) Check(Monster.Find(m) != null, $"no monster {m}");
        }
        var want = Database.I.Tour.Games.Where(g => g.Dungeon == 2 && g.Name != "Digimon World 2").Select(g => g.Number);
        Check(games.OrderBy(n => n).SequenceEqual(want.OrderBy(n => n)), "games per room");
        foreach (var m in Monster.All)
            Check(m.Sprite != "" ? Assets.Graphic("Characters", m.Sprite) != null : Assets.Graphic("Battlers", m.Picture) != null, $"no picture for {m.Name}");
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

    /// Talks to whatever is ahead and holds Confirm to the end of its scene, fights and all. film: a picture of each
    /// message, of the battles, and of each step of Crono's work.
    async Task Talk(bool film = false)
    {
        if (!_main.IsBusy) await Press(Controls.Confirm);
        await Wait(20);
        Check(_main.IsBusy, $"nothing happened at {P.X},{P.Y} on map {_main.Map!.MapId}");
        bool open = false; int litter = 0; string log = "";
        for (int i = 0; i < 6000 && _main.IsBusy; i++)
        {
            if (film)
            {
                if (_main.Message.IsOpen && !open) { await Wait(25); await Shot(); }
                open = _main.Message.IsOpen;
                int now = _main.Map!.Events.FirstOrDefault(e => e.EventName == "Litter") is { CharacterName: not "" } l ? l.Direction : 0;
                if (now != litter) { litter = now; await Wait(20); await Shot(); }
                string line = _main.Battle?.LogText ?? "";
                if (line != log && (line.Contains("What will Cracen") || line.Contains("drops in") || line.Contains("digivolves") || line.Contains("crawls"))) { await Wait(4); await Shot(); }
                log = line;
            }
            await Press(Controls.Confirm); await Wait(2);
        }
        Check(!_main.IsBusy, "the scene never ended");
        await Wait(8);
    }

    /// Rookie to Champion to Ultimate to Mega, without Confirm held: each lasts what it should and is filmed on the way.
    async Task Digivolutions()
    {
        var boss = BossFights();
        Check(boss.Forms.Select(f => f.Level).SequenceEqual(new[] { "Rookie", "Champion", "Ultimate", "Mega" }), "the levels are out of order");
        Check(boss.Forms.Sum(f => f.Hp) < 1, "no HP left for the box art");
        var layer = new CanvasLayer { Layer = 90 };
        AddChild(layer);
        var game = Database.I.Tour.Games.First(g => g.Name == "Digimon World 2");
        for (int i = 0; i < boss.Forms.Length; i++)
        {
            var scene = new DigivolveScene(boss.Shown(i, game), boss.Shown(i + 1, game), BossFight.Tints[i], game.BoxArt);
            layer.AddChild(scene);
            int heard = 0, frames = 0;
            var play = scene.Play(_main, _ => heard++);
            for (; !play.IsCompleted && frames < 700; frames++)
            {
                await Wait(1);
                if (frames is 40 or 100 or 160 or 200 or 250 or 285 or 330 or 385 or 480) await Shot();
            }
            Check(play.IsCompletedSuccessfully, $"digivolution {i + 1} didn't end: {play.Exception?.Message}");
            Check(heard == 7, $"digivolution {i + 1} made {heard} sounds");
            scene.QueueFree();
        }
    }

    static BossFight BossFights() => BossFight.Of(Database.I.Tour.Games.First(g => g.Name == "Digimon World 2"))!;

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
        GetViewport().GetTexture().GetImage().SavePng($"user://sewer_{_part}_{_shot++:00}.png");
    }
}
