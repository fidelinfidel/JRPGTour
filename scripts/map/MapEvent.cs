using System;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;

namespace JRPGTour;

/// <summary>A map event with pages, conditions and triggers (RPG Maker's Game_Event).</summary>
public partial class MapEvent : Character
{
    public int Id;
    public string EventName = "";
    public JsonNode Data = null!;
    JsonNode? _page;
    public int Trigger = -1;
    public JsonArray List = new();
    public bool Starting, Erased;
    /// <summary>The scene this page runs ("scene: file ~ title"), or null for a page with nothing to run.</summary>
    public (string file, string title)? Scene { get; private set; }
    int _moveType;
    bool _cultist, _robed; // one of the big city's townspeople, and whether they have the robe on now
    int _originalDirection = 2;

    public bool HasPage => _page != null && !Erased;

    public void Init(GameMap map, JsonNode data)
    {
        Map = map;
        Data = data;
        Id = data.Int("id");
        EventName = data.Str("name");
        Name = $"Event{Id:000}_{EventName}";
        _cultist = Cult.IsMember(map, data);
        MoveTo(data.Int("x"), data.Int("y"));
    }

    public void Refresh()
    {
        var newPage = Erased ? null : FindProperPage();
        if (_cultist && Cult.AllInTemple) newPage = null;
        bool robed = _cultist && Cult.Robed;
        if (newPage == null || !ReferenceEquals(newPage, _page) || robed != _robed)
        {
            _robed = robed;
            SetupPage(newPage);
        }
    }

    JsonNode? FindProperPage() =>
        Data["pages"].Items().Reverse().FirstOrDefault(ConditionsMet);

    bool ConditionsMet(JsonNode page)
    {
        var c = page["condition"]!;
        var s = GameState.I;
        if (c.Bool("switch1_valid") && !s.GetSwitch(c.Int("switch1_id"))) return false;
        if (c.Bool("switch2_valid") && !s.GetSwitch(c.Int("switch2_id"))) return false;
        if (c.Bool("variable_valid") && s.GetVariable(c.Int("variable_id")) < c.Int("variable_value")) return false;
        if (c.Bool("self_switch_valid") && !s.GetSelfSwitch(Map.MapId, Id, c.Str("self_switch_ch"))) return false;
        if (c.Bool("item_valid")) return false; // RPG Maker item numbers are gone; no page uses this condition
        if (c.Bool("actor_valid") && !s.Party.Contains(c.Int("actor_id"))) return false;
        return true;
    }

    void SetupPage(JsonNode? page)
    {
        _page = page;
        Scene = null;
        OwnRoute = null;
        if (page == null)
        {
            TileId = 0;
            CharacterName = "";
            CharacterIndex = 0;
            _moveType = 0;
            Through = true;
            Trigger = -1;
            List = new JsonArray();
            RefreshGraphic();
            return;
        }
        var g = page["graphic"]!;
        TileId = g.Int("tile_id");
        CharacterName = g.Str("character_name");
        CharacterIndex = g.Int("character_index");
        if (_robed && CharacterName != "") (CharacterName, CharacterIndex) = (Cult.Robe, 0);
        if (_originalDirection != g.Int("direction"))
        {
            Direction = g.Int("direction");
            _originalDirection = Direction;
        }
        if (OriginalPattern != g.Int("pattern"))
        {
            Pattern = g.Int("pattern");
            OriginalPattern = Pattern;
        }
        _moveType = page.Int("move_type");
        MoveSpeed = page.Int("move_speed");
        MoveFrequency = page.Int("move_frequency");
        OwnRoute = new MoveRouteRunner(this, page["move_route"]!);
        WalkAnime = page.Bool("walk_anime");
        StepAnime = page.Bool("step_anime");
        DirectionFix = page.Bool("direction_fix");
        Through = page.Bool("through");
        PriorityType = page.Int("priority_type");
        Trigger = page.Int("trigger");
        List = page["list"]!.AsArray();
        Scene = Main.SceneReference(List);
        if (_robed && Scene != null && !EventName.StartsWith("Viewer ")) Scene = ("cult", "Cultist");
        if (Scene == null && List.Count > 1)
            GD.PushWarning($"Map {Map.MapId} event {Id} ({Name}) has RPG Maker commands but no scene; it won't run.");
        RefreshGraphic();
        if (Trigger == 3) Start(); // before the player gets a frame to walk off in
    }

    /// <summary>Marks the event to run. Returns true if it has commands to run.</summary>
    public bool Start()
    {
        if (Scene == null) return false;
        Starting = true;
        if (Trigger is 0 or 1 or 2) Lock();
        return true;
    }

    public override CharacterSave Capture()
    {
        var s = base.Capture();
        s.Id = Id;
        s.Erased = Erased;
        return s;
    }

    /// <summary>Restores position/graphic changes made by move routes. Call after the page has been chosen.</summary>
    public override void Restore(CharacterSave s)
    {
        if (s.Erased) { Erase(); return; }
        if (!HasPage) { MoveTo(s.X, s.Y); return; }
        base.Restore(s);
    }

    public void Erase()
    {
        Erased = true;
        Refresh();
    }

    public override bool CollidesWithCharacters(int x, int y) =>
        base.CollidesWithCharacters(x, y) || IsNormalPriority && !Map.Player.Through && Map.Player.X == x && Map.Player.Y == y;

    protected override void CheckEventTriggerTouchFront(int d)
    {
        int x = XWith(X, d), y = YWith(Y, d);
        if (Map.Main.IsBusy) return;
        if (Trigger == 2 && Map.Player.X == x && Map.Player.Y == y && IsNormalPriority && !IsJumping)
            Start();
    }

    public override void UpdateFrame()
    {
        base.UpdateFrame();
        if (Trigger == 3 && HasPage) Start();
        if (Trigger == 4 && Scene is { } scene && !_parallelSceneRunning)
            RunParallelScene(scene.file, scene.title);
    }

    bool _parallelSceneRunning;

    /// <summary>A parallel-process page that runs a scene: it restarts each time it ends, while the page
    /// is active, and doesn't stop the player.</summary>
    async void RunParallelScene(string file, string title)
    {
        _parallelSceneRunning = true;
        await GameApi.Run(file, title, Id, parallel: true);
        if (IsInstanceValid(this)) _parallelSceneRunning = false;
    }

    int StopCountThreshold => 30 * (5 - MoveFrequency);

    protected override void UpdateSelfMovement()
    {
        if (StopCount <= StopCountThreshold || !HasPage) return;
        switch (_moveType)
        {
            case 1:
                switch (GD.Randi() % 6)
                {
                    case 0 or 1: MoveRandom(); break;
                    case 2 or 3 or 4: MoveStraight(Direction, false); break;
                    default: StopCount = 0; break;
                }
                break;
            case 2:
                var p = Map.Player;
                if (Math.Abs(X - p.X) + Math.Abs(Y - p.Y) >= 20) MoveRandom();
                else switch (GD.Randi() % 6)
                {
                    case < 4: MoveToward(p); break;
                    case 4: MoveRandom(); break;
                    default: MoveStraight(Direction, false); break;
                }
                break;
            case 3:
                OwnRoute?.Step();
                break;
        }
    }
}
