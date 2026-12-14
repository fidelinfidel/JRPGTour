using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// Game root (Scene_Map + Game_Map#update + Game_Screen). Owns the current map, the player,
/// the main event interpreter, fades, screen effects and UI layers.
/// Game logic advances in fixed 60 Hz physics frames, matching RPG Maker's frame-based timings.
/// </summary>
public partial class Main : Node
{
    public GameMap? Map { get; private set; }
    public MessageBox Message { get; private set; } = null!;
    public PictureLayer Pictures { get; private set; } = null!;

    Node2D _world = null!;
    Camera2D _camera = null!;
    CanvasModulate _tint = null!;
    ColorRect _brightness = null!, _transferFade = null!, _flash = null!;
    Player _player = null!;
    Interpreter _interpreter = null!;
    readonly Dictionary<int, Interpreter> _commonParallel = new();
    TitleScreen? _title;
    MapNameBox _mapName = null!;
    bool _transferring;

    float _shake;
    int _shakePower, _shakeSpeed, _shakeDuration, _shakeDirection = 1;

    /// <summary>True while the player must not act: event running, message open, transfer or title.</summary>
    public bool IsBusy => _interpreter.Running || Message.IsOpen || _transferring || _title != null;

    public SignalAwaiter NextFrame() => ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);

    public override void _Ready()
    {
        _world = new Node2D { Name = "World" };
        AddChild(_world);
        _tint = new CanvasModulate { Color = Colors.White };
        AddChild(_tint);
        _camera = new Camera2D { ProcessCallback = Camera2D.Camera2DProcessCallback.Physics };
        _world.AddChild(_camera);

        Pictures = new PictureLayer { Name = "Pictures" };
        AddChild(Pictures);

        var effects = new CanvasLayer { Layer = 8, Name = "ScreenEffects" };
        AddChild(effects);
        _flash = MakeOverlay(effects, new Color(1, 1, 1, 0));
        _brightness = MakeOverlay(effects, new Color(0, 0, 0, 0));

        _mapName = new MapNameBox();
        AddChild(_mapName);

        Message = new MessageBox { Name = "Message" };
        Message.Init(this);
        AddChild(Message);

        var fadeLayer = new CanvasLayer { Layer = 20, Name = "TransferFade" };
        AddChild(fadeLayer);
        _transferFade = MakeOverlay(fadeLayer, new Color(0, 0, 0, 0));

        _player = new Player { Name = "Player", Main = this };
        _interpreter = new Interpreter(this);

        ShowTitle();
    }

    static ColorRect MakeOverlay(Node parent, Color color)
    {
        var r = new ColorRect { Color = color, Size = new Vector2(544, 416), MouseFilter = Control.MouseFilterEnum.Ignore };
        parent.AddChild(r);
        return r;
    }

    void ShowTitle()
    {
        _title = new TitleScreen();
        _title.NewGame += StartNewGame;
        AddChild(_title);
    }

    async void StartNewGame()
    {
        if (_title == null) return;
        GameState.I.NewGame();
        _player.RefreshFromParty();
        var sys = Database.I.System;
        _transferFade.Color = new Color(0, 0, 0, 0);
        AudioManager.I.FadeBgm(0.5f);
        await FadeRect(_transferFade, 1f, 24);
        _title.QueueFree();
        _title = null;
        LoadMap(sys.Int("start_map_id"), sys.Int("start_x"), sys.Int("start_y"), 2);
        await FadeRect(_transferFade, 0f, 24);
    }

    // ------------------------------------------------------------------ frame update

    public override void _PhysicsProcess(double delta)
    {
        if (Map == null || _transferring) return;
        if (GameState.I.NeedRefresh)
        {
            GameState.I.NeedRefresh = false;
            Map.Refresh();
            RefreshCommonParallel();
        }
        if (!_interpreter.Running && !Message.IsOpen) SetupStartingEvent();
        Map.UpdateFrame();
        UpdateShake();
        UpdateCamera();
    }

    void SetupStartingEvent()
    {
        var e = Map!.Events.FirstOrDefault(ev => ev.Starting);
        if (e != null)
        {
            e.Starting = false;
            _interpreter.Start(e.List, e.Id);
            return;
        }
        foreach (var ce in Database.I.CommonEvents.Items())
        {
            if (ce.Int("trigger") == 1 && GameState.I.GetSwitch(ce.Int("switch_id")))
            {
                _interpreter.Start(ce["list"]!.AsArray(), 0);
                return;
            }
        }
    }

    void RefreshCommonParallel()
    {
        foreach (var ce in Database.I.CommonEvents.Items())
        {
            int id = ce.Int("id");
            bool active = ce.Int("trigger") == 2 && GameState.I.GetSwitch(ce.Int("switch_id"));
            if (active && !_commonParallel.ContainsKey(id))
            {
                var interp = new Interpreter(this, isParallel: true);
                _commonParallel[id] = interp;
                RunCommonParallel(id, interp, ce["list"]!.AsArray());
            }
            else if (!active && _commonParallel.Remove(id, out var old))
                old.Stop();
        }
    }

    async void RunCommonParallel(int id, Interpreter interp, System.Text.Json.Nodes.JsonArray list)
    {
        while (_commonParallel.TryGetValue(id, out var current) && current == interp)
            await interp.RunAsync(list, 0);
    }

    void UpdateCamera()
    {
        if (Map == null) return;
        _camera.Position = new Vector2(_player.RealX * 32 + 16, _player.RealY * 32 + 16);
        _camera.Offset = new Vector2(_shake, 0);
    }

    void UpdateShake()
    {
        if (_shakeDuration <= 0 && _shake == 0) return;
        float delta = _shakePower * _shakeSpeed * _shakeDirection / 10f;
        if (_shakeDuration <= 1 && _shake * (_shake + delta) < 0) _shake = 0;
        else _shake += delta;
        if (_shake > _shakePower * 2) _shakeDirection = -1;
        if (_shake < -_shakePower * 2) _shakeDirection = 1;
        if (_shakeDuration > 0) _shakeDuration--;
    }

    // ------------------------------------------------------------------ maps

    void LoadMap(int mapId, int x, int y, int direction)
    {
        if (Map != null)
        {
            foreach (var e in Map.Events) e.ParallelInterpreter?.Stop();
            Map.Characters.RemoveChild(_player);
            _world.RemoveChild(Map);
            Map.QueueFree();
        }
        var scene = GD.Load<PackedScene>($"res://scenes/maps/Map{mapId:000}.tscn");
        Map = scene.Instantiate<GameMap>();
        _world.AddChild(Map);
        _world.MoveChild(_camera, -1);
        Map.Setup(this, _player);
        _player.MoveTo(x, y);
        if (direction > 0) _player.SetDirection(direction);
        _player.Locked = false;

        _camera.LimitLeft = 0;
        _camera.LimitTop = 0;
        _camera.LimitRight = Mathf.Max(Map.Width * 32, 544);
        _camera.LimitBottom = Mathf.Max(Map.Height * 32, 416);
        UpdateCamera();
        _camera.ResetSmoothing();
        _camera.ResetPhysicsInterpolation();

        if (Map.Data.Bool("autoplay_bgm")) AudioManager.I.PlayBgm(Map.Data["bgm"]);
        if (Map.Data.Bool("autoplay_bgs")) AudioManager.I.PlayBgs(Map.Data["bgs"]);
        _mapName.ShowName(Map.DisplayName);
        GameState.I.NeedRefresh = true;
    }

    /// <summary>Transfer Player. fadeType: 0 black, 1 white, 2 none.</summary>
    public async Task Transfer(int mapId, int x, int y, int direction, int fadeType)
    {
        _transferring = true;
        if (fadeType != 2)
        {
            _transferFade.Color = fadeType == 1 ? new Color(1, 1, 1, 0) : new Color(0, 0, 0, 0);
            await FadeRect(_transferFade, 1f, 24);
        }
        if (Map != null && Map.MapId == mapId)
        {
            _player.MoveTo(x, y);
            if (direction > 0) _player.SetDirection(direction);
            UpdateCamera();
            _camera.ResetPhysicsInterpolation();
        }
        else LoadMap(mapId, x, y, direction);
        if (fadeType != 2) await FadeRect(_transferFade, 0f, 24);
        _transferring = false;
    }

    async Task FadeRect(ColorRect rect, float targetAlpha, int frames)
    {
        float start = rect.Color.A;
        for (int i = 1; i <= frames; i++)
        {
            await NextFrame();
            var c = rect.Color;
            c.A = Mathf.Lerp(start, targetAlpha, i / (float)frames);
            rect.Color = c;
        }
    }

    // ------------------------------------------------------------------ screen commands

    /// <summary>Fadeout (1) / Fadein (0) Screen.</summary>
    public Task FadeTo(float darkness, int frames) => FadeRect(_brightness, darkness, frames);

    public void TintScreen(Color tone, int frames)
    {
        // Approximation of RPG Maker tone: negative channels darken; gray is ignored.
        var target = new Color(Mathf.Clamp(1 + tone.R, 0, 1), Mathf.Clamp(1 + tone.G, 0, 1), Mathf.Clamp(1 + tone.B, 0, 1));
        CreateTween().TweenProperty(_tint, "color", target, Mathf.Max(frames, 1) / 60f);
    }

    public void FlashScreen(Color color, int frames)
    {
        _flash.Color = color;
        CreateTween().TweenProperty(_flash, "color:a", 0f, Mathf.Max(frames, 1) / 60f);
    }

    public void Shake(int power, int speed, int duration)
    {
        _shakePower = power;
        _shakeSpeed = speed;
        _shakeDuration = duration;
    }

    /// <summary>Show Balloon Icon above a character (Graphics/System/Balloon.png).</summary>
    public Node ShowBalloon(Character c, int balloonId)
    {
        var sprite = new Sprite2D
        {
            Texture = Assets.Graphic("System", "Balloon"),
            RegionEnabled = true,
            Position = new Vector2(0, -48),
            ZIndex = 10,
        };
        c.AddChild(sprite);
        var tw = sprite.CreateTween();
        for (int frame = 0; frame < 8; frame++)
        {
            int f = frame;
            tw.TweenCallback(Callable.From(() => sprite.RegionRect = new Rect2(f * 32, (balloonId - 1) * 32, 32, 32)));
            tw.TweenInterval(8 / 60f);
        }
        tw.TweenInterval(12 / 60f);
        tw.TweenCallback(Callable.From(sprite.QueueFree));
        return sprite;
    }
}
