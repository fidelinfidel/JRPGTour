using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The Cult of the Circle. --part=1 (needs a window): the city is empty, the argument in the temple plays (dialogue/cult.dialogue)
/// with all sixteen numbers in order, everyone leaves, and it never plays again. --part=2: afterwards everyone is back,
/// robed, each with a number; nothing on show gives BGG away; and beating dungeon 2 gives them their own looks again.
/// Screenshots go to user://cult_N.png. Run: Godot --path . res://tests/cult_test.tscn -- --part=1
/// To film the argument: --write-movie DIR/f.png --fixed-fps 20 before the scene and  -- --part=1 --film  after it.
/// </summary>
public partial class CultTest : Node
{
    static readonly int[] City = { 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 40, 41, 42, 43, 44, 45 };
    static readonly string[] Order = { "Two!", "Thirteen", "Fifteen", "Three", "Eleven", "One", "Sixteen", "Eight", "Twelve", "Five", "Fourteen", "Nine", "Four", "Seven", "Ten", "Six" };

    Main _main = null!;
    int _shot;
    readonly bool _film = OS.GetCmdlineUserArgs().Contains("--film");
    readonly List<string> _heard = new(), _bad = new();
    readonly HashSet<string> _reacted = new();
    bool _watching;
    GameMap Map => _main.Map!;
    static bool Member(MapEvent e) => Cult.IsMember(e.Map, e.Data);

    public override async void _Ready()
    {
        _main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(_main);
        await Wait(10);
        await _main.DebugLeaveTitle();
        int part = OS.GetCmdlineUserArgs().Contains("--part=2") ? 2 : 1;
        if (part == 1) await Argument(); else await Afterwards();
        GD.Print($"RESULT part {part} " + (_bad.Count == 0 ? "PASS" : "FAIL " + string.Join("; ", _bad.Distinct())));
        GetTree().Quit(_bad.Count);
    }

    async Task To(string area) { await DebugMenu.Teleport(_main, System.Array.IndexOf(DebugMenu.Names, area)); await Wait(5); }

    async Task Argument()
    {
        if (!_film)
        {
            await To("Big city: Market Street");
            GameApi.I.SetFlag("TempleArgumentSeen", false);
            foreach (int id in City.Where(m => m != 26))
            {
                await Load(id);
                foreach (var e in Map.Events.Where(Member))
                    if (e.HasPage || e.CharacterName != "") _bad.Add($"{e.EventName} is out on map {id} before the argument");
                if (id == 22) await Shot();
            }
            foreach (var (id, name) in new[] { (23, "Nakuri"), (24, "Fidel"), (30, "Kolthor") })
            {
                await Load(id);
                if (Map.Events.First(e => e.EventName == name).CharacterName != "$" + name) _bad.Add($"{name} isn't at work");
            }
        }
        else { await To("Big city: Temple Square"); GameApi.I.SetFlag("TempleArgumentSeen", false); }
        ulong first = Engine.GetProcessFrames();
        _watching = true;
        await GameApi.I.GoTo("BigCityTemple", 11, 23, "up");
        for (int i = 0; i < 120 && !GameApi.SceneRunning; i++) await Wait(1);
        int frames = 0;
        while (GameApi.SceneRunning && frames < 9000)
        {
            await Wait(1); frames++;
            if (frames is 60 or 170 && !_film) await Shot();
            if (!_main.Message.IsOpen) { if (_heard.Count > 0 && _heard[^1].Contains("shape") && frames % 90 == 0) await Shot(); continue; }
            string text = Text();
            int hold = _film ? 40 + text.Length * 3 / 2 : 20;
            await Wait(hold); frames += hold;
            if (_heard.Count == 0 && Map.Events.First(e => e.EventName == "Mayor").Direction != 2) _bad.Add("the Mayor has his back to everyone");
            if (_heard.Count == 0 || _heard[^1] != text) { _heard.Add(text); await Shot(); }
            await Press(Controls.Confirm);
            for (int i = 0; i < 30 && _main.Message.IsOpen && Text() == text; i++) { await Wait(2); await Press(Controls.Confirm); }
        }
        _watching = false;
        if (_film) { await Wait(40); GD.Print($"FILM {first} {Engine.GetProcessFrames()}"); return; }
        if (GameApi.SceneRunning) _bad.Add("the argument never ended");
        await Wait(5);

        int at = -1;
        foreach (var n in Order)
        {
            int next = _heard.FindIndex(at + 1, t => t.Contains(n));
            if (next < 0) { _bad.Add($"{n} isn't argued in its place"); break; }
            at = next;
        }
        if (_heard.Count(t => !t.Contains("Circle")) < 20) _bad.Add($"only {_heard.Count} lines");
        if (_reacted.Count < 15) _bad.Add($"only {_reacted.Count} of the crowd reacted");
        if (!GameApi.I.Flag("TempleArgumentSeen")) _bad.Add("not marked as seen");
        if (Map.Events.Any(e => e.EventName.StartsWith("Cult") && e.CharacterName != "")) _bad.Add("some of the crowd are still there");
        if (!_main.CameraIsFree || _main.IsBusy) _bad.Add("the player isn't free");
        if (Map.Events.First(e => e.EventName == "Mayor").CharacterName != Cult.Robe) _bad.Add("the Mayor isn't there, robed");
        await Shot();

        await Load(25); await Load(26); await Quiet("on coming back");
        var data = new SaveData();
        GameState.I.Capture(data); GameState.I.NewGame(); GameState.I.Restore(data);
        await Load(25); await Load(26); await Quiet("after a save and load");
    }

    async Task Afterwards()
    {
        await To("Big city: Market Street");
        var numbers = new List<int>();
        int people = 0, viewers = 0;
        foreach (int id in City)
        {
            await Load(id);
            foreach (var e in Map.Events.Where(Member))
            {
                bool counter = e.Data["pages"]![0]!["graphic"]!.Str("character_name") == "", viewer = e.EventName.StartsWith("Viewer ");
                if (!e.HasPage || e.CharacterName != (counter ? "" : Cult.Robe)) _bad.Add($"{e.EventName} on map {id} looks like \"{e.CharacterName}\"");
                if (e.Scene != ("cult", "Cultist")) _bad.Add($"{e.EventName} on map {id} says {e.Scene}");
                if (Cult.Favorite(e) is < 1 or > 16) _bad.Add($"{e.EventName}'s number is {Cult.Favorite(e)}");
                if (counter) continue;
                if (viewer) viewers++; else people++;
                numbers.Add(Cult.Favorite(e));
            }
            foreach (var e in Map.Events.Where(e => e.CharacterName.StartsWith("Actor") || e.CharacterName.StartsWith("People") || e.CharacterName == "$BGG"))
                _bad.Add($"{e.EventName} on map {id} has no robe");
        }
        GD.Print($"{people} townspeople and {viewers} viewers; fans of each number: " + string.Join(" ", Enumerable.Range(1, 16).Select(n => $"{n}:{numbers.Count(m => m == n)}")));
        for (int n = 1; n <= 16; n++) if (!numbers.Contains(n)) _bad.Add($"nobody likes {n}");

        await Load(22);
        var red = Map.Events.First(e => e.EventName == "StallRed");
        if (Cult.Favorite(red) != Cult.Favorite(Map.Events.First(e => e.EventName == "StallRed2"))) _bad.Add("the counter disagrees with its stallholder");
        await GameApi.I.GoTo("BigCityMarket", 29, 20, "up"); await Wait(40);
        await Press(Controls.Confirm); await Wait(90);
        var complainer = Map.Events.First(e => e.EventName == "Complainer");
        if (!_main.Message.IsOpen || !Labels().Contains($"Number {Cult.Favorite(complainer)}") || !Text().Contains($"number is {Cult.Favorite(complainer)}.")) _bad.Add($"the complainer said \"{(_main.Message.IsOpen ? Text() : "")}\"");
        await Shot();
        for (int i = 0; i < 20 && _main.IsBusy; i++) await Press(Controls.Confirm);

        // Nothing the player reads in the city may name BGG before his reveal.
        foreach (var file in new[] { "big_city", "cult", "city_arrival" })
            foreach (var line in FileAccess.GetFileAsString($"res://dialogue/{file}.dialogue").Split('\n').Select(l => l.Trim()))
                if (line.Contains("BGG") && !line.StartsWith('#')) _bad.Add($"{file}: {line}");

        GameApi.I.SetFlag("Dungeon2Cleared"); await Wait(5);
        if (complainer.CharacterName != "Actor5" || complainer.Scene?.title != "BigCityMarket_Complainer_p0") _bad.Add($"the curse lifted, the complainer is \"{complainer.CharacterName}\", {complainer.Scene}");
        await Shot();
        GameApi.I.SetFlag("Dungeon2Cleared", false); await Wait(5);
        if (complainer.CharacterName != Cult.Robe) _bad.Add("the robe didn't go back on");
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_watching || _main.Map is not { MapId: 26 } map) return;
        foreach (var e in map.Events.Where(e => e.EventName.StartsWith("Cult")))
            if (e.GetChildren().OfType<Sprite2D>().Any(s => s.ZIndex == 10)) _reacted.Add(e.EventName);
    }

    async Task Load(int map)
    {
        var at = (map, 1, 1);
        await GameApi.I.GoTo(Database.I.System.Maps[map], at.Item2, at.Item3, "down");
        await Wait(3);
        if (Map.MapId != map) _bad.Add($"went to map {Map.MapId}, not {map}");
    }

    async Task Quiet(string when)
    {
        for (int i = 0; i < 60; i++) { await Wait(1); if (GameApi.SceneRunning) { _bad.Add($"it played again {when}"); return; } }
    }

    string Text() => _main.Message.FindChildren("*", "RichTextLabel", true, false).Cast<RichTextLabel>().FirstOrDefault()?.GetParsedText() ?? "";
    string Labels() => string.Join("|", _main.Message.FindChildren("*", "RichTextLabel", true, false).Cast<RichTextLabel>().Select(l => l.GetParsedText()));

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
        if (_film || DisplayServer.GetName() == "headless") return;
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng($"user://cult_{(OS.GetCmdlineUserArgs().Contains("--part=2") ? 2 : 1)}_{_shot++}.png");
    }
}
