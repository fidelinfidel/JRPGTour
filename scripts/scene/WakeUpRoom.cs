using Godot;

namespace JRPGTour;

/// <summary>
/// Cracen's bedroom as he wakes up (map 12): dim, with Cracen asleep in bed. When OpenWindows is set the curtains part,
/// daylight fills the room and he opens his eyes. Map 13 is the same room by day.
/// </summary>
public partial class WakeUpRoom : Node2D
{
    const int Steps = 5, FramesPerStep = 9;
    static readonly Vector2 Size = new(544, 416);
    static readonly Rect2 Rail = new(190, 283, 70, 14); // the stairs' front rail, which people pass behind
    static readonly Color Dim = new(.62f, .56f, .60f);

    GameMap _map = null!;
    Sprite2D _room = null!, _rail = null!, _cracen = null!;
    int _frame;

    // Asked every frame, so not through GameApi: its commands close whatever message is open.
    static bool Opened => GameState.I.GetSwitch(Keys.Find(Database.I.System.Flags, "OpenWindows"));

    public override void _Ready()
    {
        _map = GetParent<GameMap>();
        var curtains = GD.Load<Texture2D>("res://assets/tilesets/areas/bedroom_curtains.png");
        _room = Picture(curtains, Vector2.Zero);
        _cracen = Picture(Assets.Graphic("Characters", "Styles/Chrono/CracenInBed")!, new Vector2(328, 91));
        _rail = Picture(curtains, Rail.Position);
        _rail.ZIndex = 2;
        if (Opened) _frame = Steps * FramesPerStep;
        Show(_frame / FramesPerStep);
    }

    Sprite2D Picture(Texture2D texture, Vector2 at)
    {
        var s = new Sprite2D { Texture = texture, Centered = false, Position = at, RegionEnabled = true };
        AddChild(s);
        return s;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_map.Player != null) _map.Player.Visible = false; // he's the one in bed
        if (Opened && _frame < Steps * FramesPerStep) Show(++_frame / FramesPerStep);
    }

    public override void _ExitTree() { if (_map.Player != null) _map.Player.Visible = true; }

    void Show(int step)
    {
        step = Mathf.Min(step, Steps - 1);
        _room.RegionRect = new Rect2(new Vector2(step * Size.X, 0), Size);
        _rail.RegionRect = new Rect2(Rail.Position + new Vector2(step * Size.X, 0), Rail.Size);
        _cracen.RegionRect = new Rect2(step == Steps - 1 ? 48 : 0, 0, 48, 22);
        var light = Dim.Lerp(Colors.White, step / (Steps - 1f));
        _cracen.Modulate = light;
        _map.GetNode<Node2D>("Characters").Modulate = light;
    }
}
