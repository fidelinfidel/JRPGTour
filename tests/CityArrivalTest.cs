using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The arrival in the big city (dialogue/city_arrival.dialogue), walked into from the world map: the desert is there from
/// the first frame, every line comes up in order, the city flickers in for longer each time, Poo comes out and leaves, and
/// Cracen can walk again. Then it must not play again: not from the market, not from the world map, not after a save and load.
/// Screenshots go to user://city_arrival_N.png. Run with a window: Godot --path . res://tests/city_arrival_test.tscn
/// To film it instead: add  --write-movie DIR/f.png --fixed-fps 20  before the scene and  -- --film  after it. Lines then stay up
/// long enough to read, and it stops when the scene does, printing which frames the scene is in.
/// </summary>
public partial class CityArrivalTest : Node
{
    static readonly string[] Lines =
    {
        "Hurray! It's a desert city!", "Wait, hold on, this is the wrong city.", "Aw man.", "Well, it did look like a desert city.",
        "That does look like a pile of ice cream", "That doesn't look like ice cream.", "Oh no, it is poo!",
    };

    Main _main = null!;
    int _shot;
    bool _watching;
    int _run;
    bool _wasDesert;
    bool _sawPoo, _sawSad, _sawZoom, _sawDesertPan, _sawCart;
    readonly bool _film = OS.GetCmdlineUserArgs().Contains("--film");
    readonly List<int> _cityRuns = new();
    readonly List<string> _heard = new(), _bad = new();
    Player P => _main.Map!.Player;
    MapEvent Ev(string name) => _main.Map!.Events.First(e => e.EventName == name);

    public override async void _Ready()
    {
        _main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(_main);
        await Wait(10);
        await _main.DebugLeaveTitle();
        await DebugMenu.Teleport(_main, System.Array.IndexOf(DebugMenu.Names, "World map"));
        GameApi.I.SetFlag("Dungeon1Cleared"); GameApi.I.SetFlag("BoulderMoved");
        await GameApi.I.GoTo("JRPG World", 14, 66, "up");
        await Wait(20);

        _watching = true;
        await Step(Controls.Up);
        await Until(() => _main.Map!.MapId == 21, 200, "into the city");
        ulong first = Engine.GetProcessFrames();
        await PlayScene();
        if (_film)
        {
            await Wait(60);
            GD.Print($"FILM {first} {Engine.GetProcessFrames()}");
            GetTree().Quit(_bad.Count);
            return;
        }
        _watching = false;

        for (int i = 0; i < Lines.Length; i++)
            if (i >= _heard.Count || !_heard[i].Contains(Lines[i])) _bad.Add($"line {i + 1} was \"{(i < _heard.Count ? _heard[i] : "")}\"");
        if (_heard.Count != Lines.Length) _bad.Add($"{_heard.Count} messages");
        // Looks at the city between looks at the desert: each longer than the one before.
        if (_cityRuns.Count != 3 || _cityRuns[0] >= _cityRuns[1] || _cityRuns[1] >= _cityRuns[2]) _bad.Add("flickers: " + string.Join(",", _cityRuns));
        if (!_sawPoo) _bad.Add("Poo never came out");
        if (!_sawSad) _bad.Add("no sad balloon");
        if (!_sawZoom) _bad.Add("no zoom");
        if (!_sawDesertPan) _bad.Add("the camera never looked round the desert");
        if (!_sawCart) _bad.Add("the camera never looked at the cart");
        if (!ResourceLoader.Exists("res://assets/audio/SE/Fart.wav")) _bad.Add("no fart");
        CheckOver("after the scene");
        await Shot();

        int y = P.Y;
        await Step(Controls.Up);
        if (P.Y != y - 1 && P.Y != y) _bad.Add("Cracen can't walk afterwards");
        await Step(Controls.Down);

        // Never again: from the north, from the world map, and after a save and load.
        await GameApi.I.GoTo("BigCityMarket", 27, 32, "down"); await Quiet("in the market");
        await GameApi.I.GoTo("BigCityGate", 16, 1, "down"); await Quiet("from the market");
        await GameApi.I.GoTo("JRPG World", 14, 66, "up"); await Quiet("on the world map");
        await Step(Controls.Up);
        await Until(() => _main.Map!.MapId == 21, 200, "into the city again"); await Quiet("from the world map again");
        var data = new SaveData();
        GameState.I.Capture(data);
        GameState.I.NewGame();
        if (GameApi.I.Flag("CityArrivalSeen")) _bad.Add("a new game has already seen it");
        GameState.I.Restore(data);
        await GameApi.I.GoTo("JRPG World", 14, 66, "up"); await Wait(20);
        await GameApi.I.GoTo("BigCityGate", 16, 24, "up"); await Quiet("after a save and load");

        GD.Print("RESULT " + (_bad.Count == 0 ? "PASS" : "FAIL " + string.Join("; ", _bad)));
        GetTree().Quit(_bad.Count);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_watching || _main.Map is not { MapId: 21 } map) return;
        bool desert = map.SceneryShown;
        if (_heard.Count == 0 && !desert) _bad.Add("the real city showed before the desert");
        if (desert && !_wasDesert && _run > 0) { _cityRuns.Add(_run); _run = 0; }
        if (!desert) _run++;
        if (desert && Ev("GuardLeft").Visible) _bad.Add("a guard in the desert");
        _wasDesert = desert;
        var poo = Ev("Poo");
        if (poo.HasPage && poo.Visible && !poo.Transparent && _heard.Count == Lines.Length && !_main.Message.IsOpen) _sawPoo = true;
        else if (poo.HasPage && poo.Visible && !poo.Transparent && _heard.Count < Lines.Length) _bad.Add("Poo gave himself away");
        if (poo.GetChildren().OfType<Sprite2D>().Any(s => s.RegionRect.Position.Y == 320 && s.Texture.GetHeight() == 352)) _sawSad = true;
        var camera = GetViewport().GetCamera2D();
        if (camera.Zoom.X > 1.99f) _sawZoom = true;
        if (desert && camera.Position.Y < 300) _sawDesertPan = true;
        if (!desert && camera.Position.DistanceTo(new Vector2(10 * 32 + 16, 5.5f * 32 + 16)) < 2) _sawCart = true;
    }

    /// Reads every line and presses on, with pictures of the parts worth looking at.
    async Task PlayScene()
    {
        await Until(() => GameApi.SceneRunning, 120, "the scene to start");
        await Wait(30); await Shot();                                 // walking in
        int frames = 0;
        bool pannedShot = false, pooShot = false;
        while (GameApi.SceneRunning && frames < 6000)
        {
            await Wait(1); frames++;
            if (!pannedShot && frames == 330) { pannedShot = true; await Shot(); }
            if (!pooShot && _sawSad) { pooShot = true; await Wait(35); await Shot(); }
            if (!_main.Message.IsOpen) continue;
            await Wait(50); frames += 50;
            string text = _main.Message.FindChildren("*", "RichTextLabel", true, false).Cast<RichTextLabel>().First().GetParsedText();
            if (text != "" && (_heard.Count == 0 || _heard[^1] != text)) { _heard.Add(text); await Shot(); }
            if (_film) await Wait(45 + text.Length);
            await Press(Controls.Confirm);
        }
        if (GameApi.SceneRunning) _bad.Add("the scene never ended");
        await Wait(20);
    }

    /// Nothing starts, nobody from the scene is there and the player is free.
    async Task Quiet(string when)
    {
        await Until(() => !_main.IsBusy || _main.Message.IsOpen || _main.Map!.SceneryShown, 120, "the doorway"); // the doorway's own scene
        for (int i = 0; i < 90; i++)
        {
            await Wait(1);
            if (GameApi.SceneRunning) { _bad.Add($"it played {when}"); return; }
        }
        CheckOver(when);
    }

    void CheckOver(string when)
    {
        if (_main.IsBusy) _bad.Add($"{when}: still busy");
        if (!_main.CameraIsFree) _bad.Add($"{when}: the camera isn't back");
        if (_main.Map!.SceneryShown) _bad.Add($"{when}: still a desert");
        if (_main.Map.MapId != 21) return;
        foreach (var n in new[] { "Crono", "Deformed", "MisterJRPG", "Poo" }) if (Ev(n).CharacterName != "") _bad.Add($"{when}: {n} is still there");
        if (!Ev("GuardLeft").Visible) _bad.Add($"{when}: the guards are gone");
    }

    async Task Until(System.Func<bool> done, int frames, string what)
    {
        for (int i = 0; i < frames; i++) { if (done()) return; await Wait(1); }
        _bad.Add($"waited too long for {what}");
    }

    async Task Step(string dir)
    {
        int x = P.X, y = P.Y, map = _main.Map!.MapId;
        Input.ActionPress(dir);
        for (int f = 0; f < 40 && _main.Map?.MapId == map && P.X == x && P.Y == y && !_main.IsBusy; f++) await Wait(1);
        Input.ActionRelease(dir);
        await Wait(20);
    }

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
        if (_film) return;
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng($"user://city_arrival_{_shot++}.png");
    }
}
