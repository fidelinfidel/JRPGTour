using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// Upstairs in Cracen's house: the waking-up scene to its end, then everything one can walk to or use, the stairs both ways,
/// and the Chrono Trigger look that stays upstairs. Pictures go to user://bedroom_*.png.
/// Godot --path . res://tests/bedroom_test.tscn
/// </summary>
public partial class BedroomTest : Node
{
    Main _main = null!;
    int _shot;
    readonly List<string> _bad = new();
    Player P => _main.Map!.Player;
    static GameApi G => GameApi.I; // its commands close an open message

    public override async void _Ready()
    {
        _main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(_main);
        Engine.PhysicsTicksPerSecond = 180; Engine.TimeScale = 3; // game logic counts frames: this plays it three times as fast
        await Wait(10);
        await _main.DebugLeaveTitle();
        await DebugMenu.Teleport(_main, System.Array.IndexOf(DebugMenu.Names, "Waking up"));
        await WakeUp();
        await LookRound();
        await Stairs();
        GD.Print("RESULT " + (_bad.Count == 0 ? "PASS" : "FAIL " + string.Join("; ", _bad)));
        GetTree().Quit(_bad.Count);
    }

    void Check(bool ok, string what) { if (!ok) _bad.Add(what); }
    static string Look(Character c) => c.GetChildren().OfType<Sprite2D>().Last().Texture?.ResourcePath.GetFile() is { } f && c.GetChildren().OfType<Sprite2D>().Last().Texture.ResourcePath.Contains("Styles/Chrono") ? "Chrono " + f : "usual";

    async Task WakeUp()
    {
        bool reached = false, open = false, onStairs = false; int lines = 0, shut = 0;
        for (int i = 0; i < 9000 && _main.Map?.MapId != 13; i++)
        {
            await Wait(1);
            if (_main.Map?.MapId != 12) { if (_main.Message.IsOpen) await Press(Controls.Confirm); continue; }
            var mom = _main.Map.Events.First(e => e.EventName == "MomDialogue");
            Check(!P.IsVisibleInTree(), "Cracen stands on his bed"); if (_bad.Count > 0) return;
            if (!GameState.I.GetSwitch(Keys.Find(Database.I.System.Flags, "OpenWindows"))) shut++;
            if (mom.CharacterName == "$MomReaching" && !reached) { reached = true; await Wait(12); await Shot(); }
            if (mom.X == 7 && mom.Y == 7 && !onStairs) { onStairs = true; await Shot(); }
            if (_main.Message.IsOpen && !open) { lines++; await Wait(40); await Shot(); }
            open = _main.Message.IsOpen;
            if (open) { await Press(Controls.Confirm); await Wait(2); }
        }
        Check(reached && shut > 30, "Mom never opened the curtains"); Check(onStairs, "Mom didn't leave by the stairs"); Check(lines == 4, $"{lines} message windows, wanted 4");
        await Settle();
        At("awake", 13, 9, 4); Check(P.IsVisibleInTree() && !P.Transparent, "Cracen can't be seen once he's up");
        Check(Look(P) == "Chrono $Cracen.png", $"Cracen upstairs: {Look(P)}"); await Shot();
    }

    async Task LookRound()
    {
        await Go(12, 3); await Uses(Controls.Up, "the bookcase"); At("at the bookcase", 13, 12, 3);
        await Go(9, 4); await Uses(Controls.Right, "the bed");
        int potions = G.ItemCount("Potion"); await Go(5, 7); await Uses(Controls.Left, "the barrel"); Check(G.ItemCount("Potion") == potions + 1, "no potion in the barrel");
        foreach (var (x, y) in new[] { (8, 2), (9, 2), (4, 3), (6, 3), (12, 6), (8, 6), (5, 8), (4, 8) }) await Go(x, y);
        await Shot();
        Check(!_main.Map!.IsPassable(6, 5, 2) || !_main.Map.IsPassable(6, 6, 8), "the stairs' rail can be walked through");
    }

    async Task Stairs()
    {
        await Go(5, 7); await Walk(Controls.Right); await Wait(80); await Settle(); At("downstairs", 3, 11, 10); Check(Look(P) == "usual", $"Cracen downstairs: {Look(P)}"); await Shot();
        await G.GoTo("CracenHouse1F", 11, 10, "down"); await Wait(10);
        var up = _main.Map!.Events.First(e => e.EventName == "EV008"); 
        foreach (int d in new[] { 2, 4, 6, 8 })
        {
            int x = Character.XWith(up.X, d), y = Character.YWith(up.Y, d);
            if (_main.Map?.MapId != 3 || !_main.Map.IsPassable(x, y, Character.Reverse(d))) continue;
            if (P.X != x || P.Y != y) P.MoveTo(x, y);
            await Walk(d switch { 2 => Controls.Up, 8 => Controls.Down, 4 => Controls.Right, _ => Controls.Left }); await Wait(80); await Settle();
            if (_main.Map?.MapId == 13) break;
        }
        At("upstairs again", 13, 6, 7); Check(Look(P) == "Chrono $Cracen.png", $"Cracen back upstairs: {Look(P)}"); await Shot();
        if (_main.Map?.MapId == 13) { await Walk(Controls.Left); At("off the stairs", 13, 5, 7); }
    }

    void At(string what, int map, int x, int y) => Check(_main.Map!.MapId == map && P.X == x && P.Y == y, $"{what}: at {_main.Map.MapId}:{P.X},{P.Y}, wanted {map}:{x},{y}");

    async Task Uses(string dir, string what)
    {
        Input.ActionPress(dir); await Wait(3); Input.ActionRelease(dir); await Wait(6);
        if (!_main.IsBusy) await Press(Controls.Confirm);
        await Wait(10); Check(_main.IsBusy, $"nothing happens at {what}");
        for (int i = 0; i < 600 && _main.IsBusy; i++) await Press(Controls.Cancel);
        await Settle();
    }

    async Task Settle() { for (int i = 0; i < 3000 && _main.IsBusy; i++) { if (_main.Message.IsOpen) await Press(Controls.Confirm); await Wait(1); } await Wait(5); }

    async Task Go(int tx, int ty)
    {
        var path = _main.Map!.FindPath(P, P.X, P.Y, (x, y) => x == tx && y == ty);
        if (path[^1] != new Vector2I(tx, ty)) { _bad.Add($"no way to {tx},{ty}"); return; }
        foreach (var to in path.Skip(1)) await Walk(to.X > P.X ? Controls.Right : to.X < P.X ? Controls.Left : to.Y > P.Y ? Controls.Down : Controls.Up);
    }

    async Task Walk(string dir)
    {
        int x = P.X, y = P.Y;
        Input.ActionPress(dir);
        for (int f = 0; f < 40 && P.X == x && P.Y == y && !_main.IsBusy; f++) await Wait(1);
        Input.ActionRelease(dir);
        for (int f = 0; f < 40 && P.IsMoving; f++) await Wait(1);
        await Wait(2);
    }

    async Task Wait(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }
    async Task Press(string action) { Input.ActionPress(action); await Wait(2); Input.ActionRelease(action); await Wait(3); }
    async Task Shot()
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng($"user://bedroom_{_shot++:00}.png");
    }
}
