using System;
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
    TitleScreen? _title;
    MapNameBox _mapName = null!;
    bool _transferring;
    bool _menuOpen;
    bool _inBattle;
    int _stepsToBattle;
    ulong _menuClosedFrame;

    float _shake;
    int _shakePower, _shakeSpeed, _shakeDuration, _shakeDirection = 1;
    Vector2? _view; // where a scene has the camera looking, in pixels; null follows the player

    /// <summary>True while the player must not act: event running, message open, transfer, menu or title.</summary>
    public bool IsBusy => GameApi.SceneRunning || Message.IsOpen || _transferring || _menuOpen || _inBattle || _title != null;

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
        GameApi.Attach(this);

        ShowTitle();
    }

    static ColorRect MakeOverlay(Node parent, Color color)
    {
        var r = new ColorRect { Color = color, Size = new Vector2(544, 416), MouseFilter = Control.MouseFilterEnum.Ignore };
        parent.AddChild(r);
        return r;
    }

    async void ShowTitle()
    {
        _title = new TitleScreen();
        AddChild(_title);
        _transferFade.Color = new Color(0, 0, 0, 1);
        await FadeRect(_transferFade, 0f, 24);
        while (true)
        {
            switch (await _title.Commands.Select(this, cancellable: false))
            {
                case TitleScreen.NewGame:
                    await StartNewGame();
                    return;
                case TitleScreen.Continue:
                    var screen = new SaveFileScreen(saveMode: false);
                    AddChild(screen);
                    int slot = await screen.Choose(this);
                    screen.QueueFree();
                    if (slot >= 0 && SaveSystem.Read(slot) is { } data)
                    {
                        AudioManager.I.PlaySystemSe(6);
                        await LoadGame(data);
                        return;
                    }
                    break;
                case TitleScreen.ControlsCommand:
                    await ControlsScreen.Open(this);
                    break;
                default: // Shutdown: Miza_Waltz's request, then back to the title commands
                    await QuitPrompt.Ask(this);
                    break;
            }
        }
    }

    async Task StartNewGame()
    {
        GameState.I.NewGame();
        _player.RefreshFromParty();
        var sys = Database.I.System;
        await LeaveTitle();
        LoadMap(sys.StartMapId, sys.StartPosition.X, sys.StartPosition.Y, 2);
        await FadeRect(_transferFade, 0f, 24);
    }

    /// <summary>DEBUG: remove with scripts/debug. Lets the debug teleport test start without the title.</summary>
    internal Task DebugLeaveTitle() => _title != null ? LeaveTitle() : Task.CompletedTask;

    async Task LeaveTitle()
    {
        _transferFade.Color = new Color(0, 0, 0, 0);
        AudioManager.I.FadeBgm(0.4f);
        await FadeRect(_transferFade, 1f, 24);
        AudioManager.I.StopAll();
        _title?.QueueFree();
        _title = null;
    }

    // ------------------------------------------------------------------ frame update

    public override void _PhysicsProcess(double delta)
    {
        if (Map == null) return;
        GameState.I.PlaytimeFrames++;
        if (_transferring || _menuOpen || _inBattle) return;
        if (GameState.I.NeedRefresh)
        {
            GameState.I.NeedRefresh = false;
            Map.Refresh();
        }
        if (!GameApi.SceneRunning && !Message.IsOpen) SetupStartingEvent();
        Map.UpdateFrame();
        UpdateShake();
        UpdateCamera();
        if (TryRandomBattle()) return;
        if (!IsBusy && !_player.IsMoving && !GameState.I.MenuDisabled && Input.IsActionJustPressed(Controls.Cancel)
            && Engine.GetPhysicsFrames() != _menuClosedFrame) // the press that closed the menu must not reopen it
            OpenMenu();
    }

    void SetupStartingEvent()
    {
        var e = Map!.Events.FirstOrDefault(ev => ev.Starting);
        if (e == null) return;
        e.Starting = false;
        if (e.Scene is { } scene) RunEventScene(e, scene.file, scene.title);
    }

    /// <summary>
    /// An event page runs a Dialogue Manager scene (res://dialogue/file.dialogue) named by its first
    /// command, a comment "scene: file ~ title". Pages are nothing else now: the RPG Maker event command
    /// runner is gone.
    /// </summary>
    internal static (string file, string title)? SceneReference(System.Text.Json.Nodes.JsonArray list)
    {
        if (list.Count == 0 || list[0].Int("code") != 108) return null;
        string comment = list[0]!["parameters"]![0].Str().Trim();
        if (!comment.StartsWith("scene:", StringComparison.OrdinalIgnoreCase)) return null;
        var parts = comment[6..].Split('~', 2, StringSplitOptions.TrimEntries);
        return (parts[0], parts.Length > 1 && parts[1] != "" ? parts[1] : "start");
    }

    async void RunEventScene(MapEvent e, string file, string title)
    {
        int mapId = Map!.MapId;
        await GameApi.Run(file, title, e.Id);
        if (Map != null && Map.MapId == mapId) Map.Event(e.Id)?.Unlock();
    }

    void UpdateCamera()
    {
        if (Map == null) return;
        _camera.Position = _view ?? PlayerView;
        _camera.Offset = new Vector2(_shake, 0);
    }

    Vector2 PlayerView => new(_player.RealX * 32 + 16, _player.RealY * 32 + 16);

    /// <summary>The nearest point the camera can centre on without showing past the map's edges.</summary>
    Vector2 ClampView(Vector2 at)
    {
        var half = new Vector2(272, 208) / _camera.Zoom;
        return new Vector2(Mathf.Clamp(at.X, half.X, Mathf.Max(half.X, _camera.LimitRight - half.X)),
            Mathf.Clamp(at.Y, half.Y, Mathf.Max(half.Y, _camera.LimitBottom - half.Y)));
    }

    /// <summary>Glides the camera to a point on the map (in pixels) and keeps it there, or back to the player if null.</summary>
    public async Task PanCamera(Vector2? to, int frames)
    {
        var map = Map;
        var start = ClampView(_view ?? PlayerView);
        for (int i = 1; i <= frames && Map == map; i++)
        {
            _view = start.Lerp(ClampView(to ?? PlayerView), Mathf.SmoothStep(0f, 1f, i / (float)frames));
            await NextFrame();
        }
        if (Map == map) _view = to;
    }

    /// <summary>Zooms the map in or out (1 is normal size). 0 frames is a cut. Leaving the map puts it back.</summary>
    public async Task ZoomCamera(float zoom, int frames)
    {
        var map = Map;
        float start = _camera.Zoom.X;
        for (int i = 1; i <= frames && Map == map; i++)
        {
            _camera.Zoom = Vector2.One * Mathf.Lerp(start, zoom, Mathf.SmoothStep(0f, 1f, i / (float)frames));
            await NextFrame();
        }
        if (Map == map) _camera.Zoom = Vector2.One * zoom;
        if (frames > 0 || Map != map) return;
        UpdateCamera(); // and any cut to somewhere else, all in the same picture
        _camera.ForceUpdateScroll();
        _camera.ResetPhysicsInterpolation();
        _camera.ForceUpdateScroll();
    }

    /// <summary>For tests: whether a scene still has hold of the camera.</summary>
    internal bool CameraIsFree => _view == null && _camera.Zoom == Vector2.One;
    internal float CameraZoom => _camera.Zoom.X;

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

    void UnloadMap()
    {
        if (Map == null) return;
        Map.Characters.RemoveChild(_player);
        _world.RemoveChild(Map);
        Map.QueueFree();
        Map = null;
    }

    void LoadMap(int mapId, int x, int y, int direction)
    {
        UnloadMap();
        var scene = GD.Load<PackedScene>($"res://scenes/maps/Map{mapId:000}.tscn");
        Map = scene.Instantiate<GameMap>();
        _world.AddChild(Map);
        _world.MoveChild(_camera, -1);
        Map.Setup(this, _player);
        _player.MoveTo(x, y);
        if (direction > 0) _player.SetDirection(direction);
        _player.Locked = false;

        _view = null;
        _camera.Zoom = Vector2.One;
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
        WorldMapScreen.Arrived(mapId);
        // The Strength gag: the gym turns up while the world map isn't looking, the way an old game loads its maps.
        if (mapId != 1 && GameApi.I.Flag("StrengthNeedsBadge")) GameApi.I.SetFlag("GymOpen");
        GameState.I.NeedRefresh = true;
        ResetEncounter();
    }

    // ------------------------------------------------------------------ battles

    /// <summary>DEBUG: tests turn random battles off to walk around in peace.</summary>
    internal bool DebugNoEncounters;
    /// <summary>DEBUG: the next step on region 1 starts a random battle.</summary>
    internal void DebugBattleSoon() => _stepsToBattle = 1;
    internal BattleScreen? Battle { get; private set; }
    internal GymBattle? Gym { get; private set; }

    /// <summary>The tour games this room can still throw at the party (dex_games in its map file).</summary>
    List<TourGame> EncounterPool(out int total)
    {
        // A map can wait for a story flag before anything turns up on it (battles_flag).
        string flag = Map!.Data.Str("battles_flag");
        if (flag != "" && !GameApi.I.Flag(flag)) { total = 0; return new(); }
        var numbers = Map!.Data["dex_games"].Items().Select(n => n.Int()).ToList();
        total = numbers.Count;
        return BattleRules.Pool(numbers);
    }

    void ResetEncounter()
    {
        int left = EncounterPool(out int total).Count;
        _stepsToBattle = BattleRules.StepsToBattle(Map!.Data.Int("encounter_step"), left, total);
    }

    /// <summary>Random battles happen on region 1, or everywhere on a map with battles_everywhere.</summary>
    bool BattleTile => Map!.Data.Bool("battles_everywhere") || Map.RegionId(_player.X, _player.Y) == 1;

    /// <summary>Counts the player's steps on the tiles where random battles happen.</summary>
    internal void EncounterStep()
    {
        if (Map != null && !GameApi.SceneRunning && BattleTile) _stepsToBattle--;
    }

    /// <summary>Starts a random battle once the steps have run out and nothing else is going on.</summary>
    bool TryRandomBattle()
    {
        if (_stepsToBattle > 0 || DebugNoEncounters || IsBusy || _player.IsMoving || Map!.Events.Any(e => e.Starting)
            || !BattleTile) return false;
        var pool = EncounterPool(out int total);
        // This room is done, or (none at all) has nothing yet: that is worth asking again.
        if (pool.Count == 0) { _stepsToBattle = total > 0 ? int.MaxValue : 30; return false; }
        // Once a room's games are all beaten it goes quiet, monsters and all.
        var monsters = Map!.Data["monsters"].Items().Select(n => n!.GetValue<string>()).ToList();
        if (monsters.Count > 0 && BattleRules.Rng.Next(100) < Map.Data.Int("monster_chance"))
        {
            var fight = monsters[BattleRules.Rng.Next(monsters.Count)].Split(';').Select(Monster.Find).OfType<Monster>().ToList();
            _ = RunBattle(Array.Empty<TourGame>(), canEscape: true, canLose: false, fight);
            return true;
        }
        _ = RunBattle(new[] { pool[BattleRules.Rng.Next(pool.Count)] }, canEscape: true, canLose: false);
        return true;
    }

    /// <summary>Fights over the map. Losing goes to the game over screen unless canLose is on. With a rescuer the fight
    /// can't be won or lost: they end it after a couple of rounds.</summary>
    public async Task<BattleResult> RunBattle(IReadOnlyList<TourGame> games, bool canEscape, bool canLose, IReadOnlyList<Monster>? monsters = null, string rescuer = "")
    {
        _inBattle = true;
        var music = AudioManager.I.CurrentBgm?.DeepClone();
        // A picture of the map for the backdrop, once the scene's message window is off the screen.
        Image? shot = null;
        if (DisplayServer.GetName() != "headless")
        {
            await NextFrame();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            shot = GetViewport().GetTexture()?.GetImage();
        }
        AudioManager.I.StopBgm();
        AudioManager.I.PlaySystemSe(7);
        for (int i = 0; i < 2; i++)
        {
            FlashScreen(new Color(1, 1, 1, 0.8f), 10);
            for (int f = 0; f < 10; f++) await NextFrame();
        }
        _transferFade.Color = new Color(0, 0, 0, 0);
        await FadeRect(_transferFade, 1f, 16);

        var theme = Database.I.System.BattleMusic?.ToJson();
        if (theme != null && games.Any(BattleRules.IsBoss)) theme["name"] = "Battle3"; // until bosses have their own themes
        if (BattleMusic.For(games) is { } own) AudioManager.I.PlayBattleTrack(own.track, own.stream);
        else AudioManager.I.PlayBgm(theme);
        Battle = new BattleScreen(this, games, monsters ?? Array.Empty<Monster>(), canEscape, shot != null ? ImageTexture.CreateFromImage(shot) : null, rescuer);
        AddChild(Battle);
        var result = await Battle.Run();
        Battle.QueueFree();
        Battle = null;

        if (result == BattleResult.Lost && !canLose)
        {
            _ = GameOver(); // takes the screen over at once
            _inBattle = false;
            return result;
        }
        if (result == BattleResult.Lost) foreach (var a in GameState.I.Members) a.Hp = Math.Max(1, a.Hp);
        AudioManager.I.PlayBgm(music);
        GameState.I.NeedRefresh = true;
        ResetEncounter();
        await FadeRect(_transferFade, 0f, 16);
        _inBattle = false;
        _menuClosedFrame = Engine.GetPhysicsFrames();
        return result;
    }

    /// <summary>The gym leader's battle in the Strength gag (GymBattle), which is always won.</summary>
    public async Task RunGymBattle()
    {
        _inBattle = true;
        var music = AudioManager.I.CurrentBgm?.DeepClone();
        AudioManager.I.StopBgm();
        AudioManager.I.PlaySystemSe(7);
        for (int i = 0; i < 3; i++)
        {
            FlashScreen(new Color(0, 0, 0, 0.8f), 10);
            for (int f = 0; f < 10; f++) await NextFrame();
        }
        AudioManager.I.PlayBgm(new System.Text.Json.Nodes.JsonObject { ["name"] = "Battle1", ["volume"] = 90, ["pitch"] = 115 });
        Gym = new GymBattle(this);
        AddChild(Gym);
        await Gym.Run();
        _transferFade.Color = Colors.Black;
        Gym.QueueFree();
        Gym = null;
        AudioManager.I.PlayBgm(music);
        GameState.I.NeedRefresh = true;
        await FadeRect(_transferFade, 0f, 16);
        _inBattle = false;
        _menuClosedFrame = Engine.GetPhysicsFrames();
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

    // ------------------------------------------------------------------ menu / save / load

    async void OpenMenu()
    {
        _menuOpen = true;
        AudioManager.I.PlaySystemSe(1);
        var layer = new CanvasLayer { Layer = 35, Name = "Menu" };
        AddChild(layer);
        var names = new List<string> { "Items", "Skills", "Equip", "Status", "Save", "Options", "Game End" };
        // The professor hands the Dex over in his lab; saves from before he did may already have games in it.
        if (GameApi.I.Flag("GotListDex") || GameState.I.Dex.Count > 0) names.Insert(names.IndexOf("Save"), "JRPGRPG List Dex");
        if (WorldMapScreen.Available) names.Insert(names.IndexOf("Save"), "World Map");
        if (Camp.Available(Map!)) names.Insert(names.IndexOf("Save"), "Camp");
        if (DebugMenu.Enabled) names.Add("Debug"); // DEBUG: remove with scripts/debug
        var commands = new CommandWindow(names.ToArray(), 160, names.Select(n => n != "Save" || !GameState.I.SaveDisabled).ToArray());
        layer.AddChild(commands);
        var gold = new RmWindow { Size = new Vector2(160, 48), Position = new Vector2(0, 416 - 48) };
        var goldLabel = RmWindow.MakeLabel($"{GameState.I.Gold} {Database.I.Currency}");
        goldLabel.HorizontalAlignment = HorizontalAlignment.Right;
        goldLabel.Position = new Vector2(RmWindow.Padding, RmWindow.Padding - 2);
        goldLabel.Size = new Vector2(160 - RmWindow.Padding * 2 - 4, 24);
        gold.AddChild(goldLabel);
        layer.AddChild(gold);

        try
        {
            while (true)
            {
                int choice = await commands.Select(this);
                if (choice < 0) return;
                string command = names[choice];
                if (command == "Items")
                {
                    var items = new ItemScreen(this);
                    AddChild(items);
                    layer.Visible = false;
                    await items.Run();
                    layer.Visible = true;
                    items.QueueFree();
                    continue;
                }
                if (command == "Skills")
                {
                    var skills = new SkillScreen(this);
                    AddChild(skills);
                    layer.Visible = false;
                    await skills.Run();
                    layer.Visible = true;
                    skills.QueueFree();
                    continue;
                }
                if (command == "Equip")
                {
                    var equip = new EquipScreen(this);
                    AddChild(equip);
                    layer.Visible = false;
                    await equip.Run();
                    layer.Visible = true;
                    equip.QueueFree();
                    continue;
                }
                if (command == "Status")
                {
                    var status = new StatusScreen(this);
                    AddChild(status);
                    layer.Visible = false;
                    await status.Run();
                    layer.Visible = true;
                    status.QueueFree();
                    continue;
                }
                if (command == "JRPGRPG List Dex")
                {
                    var dex = new DexScreen(this);
                    AddChild(dex);
                    layer.Visible = false;
                    await dex.Run();
                    layer.Visible = true;
                    dex.QueueFree();
                    continue;
                }
                if (command == "World Map")
                {
                    var world = new WorldMapScreen(this);
                    AddChild(world);
                    layer.Visible = false;
                    var town = await world.Run();
                    world.QueueFree();
                    if (town != null)
                    {
                        AudioManager.I.PlaySe(new AudioCue { Name = "Move", Volume = 80 }.ToJson());
                        await Transfer(town.MapId, town.X, town.Y, town.Direction, 0);
                        return;
                    }
                    layer.Visible = true;
                    continue;
                }
                if (command == "Camp")
                {
                    AudioManager.I.PlaySe(new AudioCue { Name = "Move", Volume = 80 }.ToJson());
                    Camp.SetUp(_player.X, _player.Y, _player.Direction);
                    await Transfer(Camp.MapId, Camp.EntryX, Camp.EntryY, 8, 0);
                    return;
                }
                if (command == "Save")
                {
                    layer.Visible = false;
                    await OpenSaveScreen();
                    layer.Visible = true;
                    continue;
                }
                if (command == "Options")
                {
                    layer.Visible = false;
                    await ControlsScreen.Open(this);
                    layer.Visible = true;
                    continue;
                }
                if (command == "Debug") // DEBUG: remove with scripts/debug
                {
                    var tools = new CommandWindow(new[] { "Teleport", "Give every item", "Fill half the Dex", "Nakuri's shop", "Give 100,000 Bits", "Clear dungeon 1", "Random battle", "Chrono Trigger battle", "Heal everyone", "Everyone joins", "Persona 5 battle", "Battle music" }, 220);
                    tools.Position = new Vector2(160, 0);
                    layer.AddChild(tools);
                    int t = await tools.Select(this);
                    tools.QueueFree();
                    if (t == 1) { DebugMenu.GiveEveryItem(); AudioManager.I.PlaySystemSe(22); continue; }
                    if (t == 2) { DebugMenu.FillDex(); AudioManager.I.PlaySystemSe(22); continue; }
                    if (t == 3)
                    {
                        layer.Visible = false;
                        await OpenShop("nakuri");
                        layer.Visible = true;
                        goldLabel.Text = $"{GameState.I.Gold} {Database.I.Currency}";
                        continue;
                    }
                    if (t == 4) { GameState.I.GainGold(100_000); goldLabel.Text = $"{GameState.I.Gold} {Database.I.Currency}"; AudioManager.I.PlaySystemSe(21); continue; }
                    if (t == 5) { GameApi.I.SetFlag("Dungeon1Cleared"); AudioManager.I.PlaySystemSe(22); continue; } // Coffee goes on sale
                    if (t == 6 || t == 7 || t == 10)
                    {
                        var games = Database.I.Tour.Games;
                        var foe = t == 6 ? games[BattleRules.Rng.Next(games.Count)] : games.First(g => g.Name == (t == 7 ? "Chrono Trigger" : "Persona 5"));
                        layer.Visible = false;
                        await RunBattle(new[] { foe }, canEscape: true, canLose: false);
                        return;
                    }
                    if (t == 8) { foreach (var m in GameState.I.Members) m.RecoverAll(); AudioManager.I.PlaySystemSe(16); continue; }
                    if (t == 9) { foreach (var n in new[] { "Crono", "Deformed", "MisterJRPG", "ManaDryad" }) GameApi.I.JoinParty(n); AudioManager.I.PlaySystemSe(16); continue; } // to try every skill
                    if (t == 11) // every track in the list and whether it would play: pick one to hear it in a battle
                    {
                        var tracks = BattleMusic.List();
                        var rows = tracks.Select(x => x.Game.Name + (BattleMusic.Find(x) == null ? " (no file)" : BattleMusic.Allowed(x) ? "" : " (stream-safe is on)")).ToList();
                        if (rows.Count == 0) { AudioManager.I.PlaySystemSe(3); continue; }
                        var list = new CommandWindow(rows.ToArray(), 384);
                        list.Position = new Vector2(160, 0);
                        layer.AddChild(list);
                        int m = await list.Select(this);
                        list.QueueFree();
                        if (m < 0) continue;
                        layer.Visible = false;
                        await RunBattle(new[] { tracks[m].Game }, canEscape: true, canLose: false);
                        return;
                    }
                    if (t < 0) continue;
                    var areas = new CommandWindow(DebugMenu.Names, 384);
                    areas.Position = new Vector2(160, 0);
                    layer.AddChild(areas);
                    int a = await areas.Select(this);
                    areas.QueueFree();
                    if (a < 0) continue;
                    layer.Visible = false;
                    await DebugMenu.Teleport(this, a);
                    return;
                }
                var end = new CommandWindow(new[] { "To Title", "Shutdown", "Cancel" }, 200);
                end.Position = new Vector2((544 - end.Size.X) / 2f, (416 - end.Size.Y) / 2f);
                layer.AddChild(end);
                int e = await end.Select(this);
                end.QueueFree();
                // To Title and Shutdown both get Miza_Waltz's request instead, then it's back to the menu.
                if (e == 0 || e == 1) await QuitPrompt.Ask(this);
            }
        }
        finally
        {
            layer.QueueFree();
            _menuOpen = false;
            _menuClosedFrame = Engine.GetPhysicsFrames();
        }
    }

    /// <summary>Shows the save screen and saves to the chosen slot. Returns true if saved.</summary>
    public async Task<bool> OpenSaveScreen()
    {
        bool wasOpen = _menuOpen;
        _menuOpen = true;
        var screen = new SaveFileScreen(saveMode: true);
        AddChild(screen);
        int slot = await screen.Choose(this);
        bool ok = false;
        if (slot >= 0)
        {
            var data = BuildSaveData();
            ok = SaveSystem.Write(slot, data);
            AudioManager.I.PlaySystemSe(ok ? 5 : 3);
            await screen.ShowSaved(this, slot, ok ? data : null);
        }
        screen.QueueFree();
        _menuOpen = wasOpen;
        _menuClosedFrame = Engine.GetPhysicsFrames(); // the Cancel that closed it must not open the menu
        return ok;
    }

    /// <summary>The dinner served at the last inn stay.</summary>
    public string LastMeal { get; private set; } = "";
    static readonly Random InnRng = new();

    /// <summary>A night at Fidel's inn (doc: Items and economy): pay, fade out to the inn music, a random dinner
    /// (a full or half heal, maybe a buff for the next battle), fade back in. False if the party can't pay.</summary>
    public async Task<bool> StayAtInn()
    {
        var inn = Database.I.Inn;
        var s = GameState.I;
        if (s.Gold < inn.Price || inn.Meals.Count == 0) return false;
        s.GainGold(-inn.Price);
        await FadeTo(1f, 30);
        AudioManager.I.PlayMe(inn.Music?.ToJson()); // pauses the town music, which picks up again after
        for (int i = 0; i < 180; i++) await NextFrame();
        var meal = inn.Meals[InnRng.Next(inn.Meals.Count)];
        LastMeal = meal.Name;
        foreach (var a in s.Members)
        {
            if (meal.Heal == InnMeal.Heals.Full) a.RecoverAll();
            else { a.Hp = Math.Min(a.Mhp, a.Hp + a.Mhp / 2); a.Mp = Math.Min(a.Mmp, a.Mp + a.Mmp / 2); }
        }
        if (meal.Buff == InnMeal.Buffs.Atk) s.NextBattleBuffs.Add(Stat.Atk);
        else if (meal.Buff == InnMeal.Buffs.RandomStat) s.NextBattleBuffs.Add((Stat)InnRng.Next((int)Stat.Atk, (int)Stat.Luk + 1));
        await FadeTo(0f, 30);
        return true;
    }

    /// <summary>Opens a shop (data/database/shops/name.tres) over the map until the player leaves it.</summary>
    public async Task OpenShop(string name)
    {
        if (!Database.I.Shops.TryGetValue(name, out var shop))
        {
            GD.PushError($"No shop called '{name}' in data/database/shops");
            return;
        }
        bool wasOpen = _menuOpen;
        _menuOpen = true;
        var screen = new ShopScreen(this, shop);
        AddChild(screen);
        await screen.Run();
        screen.QueueFree();
        _menuOpen = wasOpen;
        _menuClosedFrame = Engine.GetPhysicsFrames();
    }

    /// <summary>One try at a picture-dial safe (see GameApi.OpenSafe).</summary>
    public async Task<int> OpenSafe(string answer)
    {
        bool wasOpen = _menuOpen;
        _menuOpen = true;
        var screen = new SafeScreen(this, answer);
        AddChild(screen);
        int result = await screen.Run();
        screen.QueueFree();
        _menuOpen = wasOpen;
        _menuClosedFrame = Engine.GetPhysicsFrames();
        return result;
    }

    /// <summary>ManaDryad's button-timing exercise. Returns how many of the lifts were on time.</summary>
    public async Task<int> OpenWorkout()
    {
        bool wasOpen = _menuOpen;
        _menuOpen = true;
        var screen = new WorkoutScreen(this);
        AddChild(screen);
        int hits = await screen.Run();
        screen.QueueFree();
        _menuOpen = wasOpen;
        _menuClosedFrame = Engine.GetPhysicsFrames();
        return hits;
    }

    /// <summary>The guitar minigame, with the map's music out of the way. The score, or -1 if it was put down.</summary>
    public async Task<int> OpenGuitar(string song)
    {
        bool wasOpen = _menuOpen;
        _menuOpen = true;
        var music = AudioManager.I.CurrentBgm;
        AudioManager.I.StopBgm();
        var screen = new GuitarScreen(this, song);
        AddChild(screen);
        int score = await screen.Run();
        screen.QueueFree();
        AudioManager.I.PlayBgm(music);
        _menuOpen = wasOpen;
        _menuClosedFrame = Engine.GetPhysicsFrames();
        return score;
    }

    SaveData BuildSaveData()
    {
        var s = GameState.I;
        s.SaveCount++;
        var d = new SaveData
        {
            SavedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            MapName = Database.AreaName(Map!.MapId),
            PartyGraphics = s.Members.Select(a => new CharacterGraphic { Name = a.CharacterName, Index = a.CharacterIndex }).ToList(),
            MapId = Map.MapId,
            Player = _player.Capture(),
            Events = Map.Events.Select(e => e.Capture()).ToList(),
            Bgm = AudioSave.From(AudioManager.I.CurrentBgm),
            Bgs = AudioSave.From(AudioManager.I.CurrentBgs),
            Brightness = _brightness.Color.A,
            Tint = new[] { _tint.Color.R, _tint.Color.G, _tint.Color.B },
            Pictures = Pictures.Capture(),
        };
        s.Capture(d);
        return d;
    }

    async Task LoadGame(SaveData d)
    {
        await LeaveTitle();
        ResetScreen();
        GameState.I.Restore(d);
        _player.RefreshFromParty();
        LoadMap(d.MapId, d.Player.X, d.Player.Y, d.Player.Direction);
        _player.Restore(d.Player);
        _player.RefreshFromParty();
        foreach (var es in d.Events)
            Map!.Event(es.Id)?.Restore(es);
        WorldMapScreen.FindTheWay(Map!);
        AudioManager.I.StopAll();
        AudioManager.I.PlayBgm(d.Bgm?.ToJson());
        AudioManager.I.PlayBgs(d.Bgs?.ToJson());
        _brightness.Color = new Color(0, 0, 0, d.Brightness);
        if (d.Tint.Length == 3) _tint.Color = new Color(d.Tint[0], d.Tint[1], d.Tint[2]);
        Pictures.Restore(d.Pictures);
        UpdateCamera();
        _camera.ResetPhysicsInterpolation();
        await FadeRect(_transferFade, 0f, 24);
    }

    void ResetScreen()
    {
        _brightness.Color = new Color(0, 0, 0, 0);
        _flash.Color = new Color(1, 1, 1, 0);
        _tint.Color = Colors.White;
        _shake = 0;
        _shakeDuration = 0;
        Pictures.Clear();
    }

    /// <summary>Game End > To Title, or the "Return to Title Screen" event command.</summary>
    public async Task ReturnToTitle()
    {
        _transferring = true;
        _transferFade.Color = new Color(0, 0, 0, 0);
        AudioManager.I.FadeBgm(0.4f);
        await FadeRect(_transferFade, 1f, 24);
        Message.Close();
        _mapName.ShowName("");
        UnloadMap();
        ResetScreen();
        AudioManager.I.StopAll();
        _transferring = false;
        ShowTitle();
    }

    /// <summary>The "Game Over" event command: show Graphics/System/GameOver, then return to title.</summary>
    public async Task GameOver()
    {
        _transferring = true;
        AudioManager.I.StopAll();
        var layer = new CanvasLayer { Layer = 25 };
        var pic = new TextureRect { Texture = Assets.Graphic("System", "GameOver"), Size = new Vector2(544, 416), Modulate = new Color(1, 1, 1, 0) };
        layer.AddChild(new ColorRect { Color = Colors.Black, Size = new Vector2(544, 416) });
        layer.AddChild(pic);
        AddChild(layer);
        AudioManager.I.PlayMe(Database.I.System.GameOverMe?.ToJson());
        for (int i = 1; i <= 60; i++) { await NextFrame(); pic.Modulate = new Color(1, 1, 1, i / 60f); }
        while (!Input.IsActionJustPressed(Controls.Confirm)) await NextFrame();
        _transferring = false;
        await ReturnToTitle();
        layer.QueueFree();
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
