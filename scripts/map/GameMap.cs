using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;

namespace JRPGTour;

/// <summary>
/// Root of every converted map scene (scenes/maps/MapNNN.tscn). The tile layers are edited in the Godot
/// editor; map settings and events come from data/maps/MapNNN.json.
/// Passability follows RPG Maker rules using each tile's "rm_flags" custom data.
/// </summary>
public partial class GameMap : Node2D
{
    [Export] public int MapId;

    public Main Main = null!;
    public JsonNode Data = null!;
    public int Width, Height;
    public Player Player = null!;
    public readonly List<MapEvent> Events = new();
    public Node2D Characters = null!;
    /// <summary>The rest of the party, nearest to the leader first. Empty on maps without "party_follows".</summary>
    public readonly List<PartyFollower> Followers = new();
    Vector2I _leaderWas;

    TileMapLayer[] _layers = null!; // top to bottom: Upper, Ground2, Ground
    int[] _regions = System.Array.Empty<int>();

    public bool DisableDashing => Data.Bool("disable_dashing");
    public bool PartyFollows => Data.Bool("party_follows");
    public string DisplayName => Data.Str("display_name");

    public void Setup(Main main, Player player)
    {
        Main = main;
        Data = Database.LoadMap(MapId);
        Width = Data.Int("width");
        Height = Data.Int("height");
        _layers = new[] { GetNode<TileMapLayer>("Upper"), GetNode<TileMapLayer>("Ground2"), GetNode<TileMapLayer>("Ground") };
        _regions = Data["regions"].Items().Select(n => n.Int()).ToArray();
        Characters = GetNode<Node2D>("Characters");
        MapShadows.Cast(this, Width, Height);

        Player = player;
        player.Map = this;
        Characters.AddChild(player);
        player.RefreshGraphic(); // this map may show characters in a style of its own

        foreach (var ev in Data["events"].Items())
        {
            var e = new MapEvent();
            e.Init(this, ev);
            Events.Add(e);
            Characters.AddChild(e);
        }
        foreach (var e in Events)
            if (GameState.I.IsModerated(MapId, e.Id)) e.Erased = true; // timed out or banned by Axelrod
        Refresh();
        // "first_look": the map loads already dressed as somewhere else until a flag is on, so the fade in doesn't give it away.
        if (Data["first_look"] is JsonObject look && !GameApi.I.Flag(look.Str("until")))
            ShowScenery(look.Str("scenery"), look.Str("keep"));
    }

    Node2D? _scenery;
    string _sceneryName = "";

    /// <summary>True while the map is dressed as somewhere else.</summary>
    public bool SceneryShown => _scenery is { Visible: true };

    /// <summary>Dresses the map as somewhere else: scenes/scenery/name.tscn takes the place of its tiles, and its events
    /// are hidden but for the ones named in keep (comma-separated). Only the looks change, not where one can walk.</summary>
    public void ShowScenery(string name, string keep = "")
    {
        if (_sceneryName != name)
        {
            _scenery?.QueueFree();
            _scenery = GD.Load<PackedScene>($"res://scenes/scenery/{name}.tscn").Instantiate<Node2D>();
            _sceneryName = name;
            MapShadows.Cast(_scenery, Width, Height);
            AddChild(_scenery);
            MoveChild(_scenery, Characters.GetIndex());
        }
        var kept = keep.Split(',').Select(Keys.Normalize).ToHashSet();
        SetScenery(true, e => kept.Contains(Keys.Normalize(e.EventName)));
    }

    /// <summary>Puts the map's own tiles and events back.</summary>
    public void HideScenery() => SetScenery(false, _ => true);

    void SetScenery(bool on, System.Func<MapEvent, bool> shown)
    {
        if (_scenery == null) return;
        _scenery.Visible = on;
        foreach (var layer in GetChildren().OfType<TileMapLayer>()) layer.Visible = !on;
        foreach (var e in Events) e.Visible = shown(e);
    }

    readonly Dictionary<Vector2I, (int source, Vector2I tile)> _sludge = new();

    public void Refresh()
    {
        if (Data["channels"] != null) SewerPump.Show(this, _layers[1], _sludge);
        if (Cult.InCity(MapId)) CleanCity.Show(_layers[0].TileSet, GameApi.I.Flag("Dungeon2Cleared"));
        foreach (var e in Events) e.Refresh();
    }

    public void UpdateFrame()
    {
        Player.UpdateFrame();
        UpdateFollowers();
        foreach (var e in Events) e.UpdateFrame();
    }

    void UpdateFollowers()
    {
        if (!PartyFollows) return;
        RefreshFollowers();
        var now = new Vector2I(Player.X, Player.Y);
        if (now != _leaderWas)
        {
            var step = (now - _leaderWas).Abs();
            if (Mathf.Max(step.X, step.Y) > 1) GatherFollowers();
            else
            {
                var to = _leaderWas;
                foreach (var f in Followers)
                {
                    var from = new Vector2I(f.X, f.Y);
                    f.StepTo(to.X, to.Y);
                    to = from;
                }
            }
            _leaderWas = now;
        }
        foreach (var f in Followers) f.UpdateFrame();
    }

    /// <summary>One follower for each party member after the leader, looking like them.</summary>
    void RefreshFollowers()
    {
        var members = GameState.I.Members.Skip(1).ToList();
        while (Followers.Count > members.Count)
        {
            Followers[^1].QueueFree();
            Followers.RemoveAt(Followers.Count - 1);
        }
        while (Followers.Count < members.Count)
        {
            Character ahead = Followers.Count > 0 ? Followers[^1] : Player;
            var f = new PartyFollower { Map = this, Ahead = ahead, Through = true };
            Followers.Add(f);
            Characters.AddChild(f);
            Characters.MoveChild(f, 0); // behind the ones ahead when they share a row
            f.Gather();
            f.MoveTo(ahead.X, ahead.Y);
        }
        for (int i = 0; i < members.Count; i++)
            if (Followers[i].CharacterName != members[i].CharacterName || Followers[i].CharacterIndex != members[i].CharacterIndex)
                Followers[i].SetGraphic(members[i].CharacterName, members[i].CharacterIndex);
    }

    /// <summary>Everyone back onto the leader's tile, after a teleport, a transfer or a load.</summary>
    public void GatherFollowers()
    {
        _leaderWas = new Vector2I(Player.X, Player.Y);
        foreach (var f in Followers) f.Gather();
    }

    public MapEvent? Event(int id) => Events.FirstOrDefault(e => e.Id == id);

    public IEnumerable<MapEvent> EventsAt(int x, int y) => Events.Where(e => e.X == x && e.Y == y);

    public bool IsValid(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height;

    /// <summary>True if any of a tile is in view (17 x 13 tiles around the player, stopping at the map's edges).</summary>
    public bool IsOnScreen(int x, int y)
    {
        int left = Mathf.Clamp(Player.X * 32 + 16 - 272, 0, Mathf.Max(0, Width * 32 - 544));
        int top = Mathf.Clamp(Player.Y * 32 + 16 - 208, 0, Mathf.Max(0, Height * 32 - 416));
        return x * 32 + 32 > left && x * 32 < left + 544 && y * 32 + 32 > top && y * 32 < top + 416;
    }

    /// <summary>The shortest walk for a character from a tile to the nearest one that fits, both included. If none
    /// does, the walk to the farthest tile that can be reached.</summary>
    public List<Vector2I> FindPath(Character walker, int startX, int startY, System.Func<int, int, bool> isGoal)
    {
        var start = new Vector2I(startX, startY);
        var cameFrom = new Dictionary<Vector2I, Vector2I> { [start] = start };
        var queue = new Queue<Vector2I>();
        queue.Enqueue(start);
        var end = start;
        while (queue.Count > 0)
        {
            end = queue.Dequeue();
            if (isGoal(end.X, end.Y)) break;
            foreach (int d in new[] { 2, 4, 6, 8 })
            {
                var next = new Vector2I(Character.XWith(end.X, d), Character.YWith(end.Y, d));
                if (cameFrom.ContainsKey(next) || !walker.CanPass(end.X, end.Y, d)) continue;
                cameFrom[next] = end;
                queue.Enqueue(next);
            }
        }
        var path = new List<Vector2I> { end };
        while (end != start) path.Add(end = cameFrom[end]);
        path.Reverse();
        return path;
    }

    /// <summary>How many pixels lower someone stands on stairs that go down to the side: "stairs": [[x, y, pixels], ...].</summary>
    public float StairDrop(float x, float y)
    {
        if (Data?["stairs"] is not JsonArray stairs) return 0;
        float At(int tx) { foreach (var s in stairs) if (s![0].Int() == tx && s[1].Int() == Mathf.RoundToInt(y)) return s[2].Int(); return 0; }
        int left = Mathf.FloorToInt(x);
        return Mathf.Lerp(At(left), At(left + 1), x - left);
    }

    public int RegionId(int x, int y) => IsValid(x, y) ? _regions[y * Width + x] : 0;

    static int LayerFlag(TileMapLayer layer, int x, int y)
    {
        var td = layer.GetCellTileData(new Vector2I(x, y));
        return td == null ? 0x10 : td.GetCustomData("rm_flags").AsInt32();
    }

    int TileIdFlag(int tileId)
    {
        var (src, ax, ay) = TileLocation(tileId);
        if (_layers[0].TileSet.GetSource(src) is TileSetAtlasSource atlas && atlas.HasTile(new Vector2I(ax, ay)))
            return atlas.GetTileData(new Vector2I(ax, ay), 0).GetCustomData("rm_flags").AsInt32();
        return 0x10;
    }

    IEnumerable<int> AllFlags(int x, int y)
    {
        foreach (var e in EventsAt(x, y))
            if (e.HasPage && e.TileId > 0 && e.PriorityType == 0)
                yield return TileIdFlag(e.TileId);
        foreach (var l in _layers)
            yield return LayerFlag(l, x, y);
    }

    /// <summary>RPG Maker passability: d is 2/4/6/8.</summary>
    public bool IsPassable(int x, int y, int d)
    {
        int bit = (1 << (d / 2 - 1)) & 0x0f;
        foreach (int flag in AllFlags(x, y))
        {
            if ((flag & 0x10) != 0) continue;       // star: no effect on passage
            if ((flag & bit) == 0) return true;     // passable
            if ((flag & bit) == bit) return false;  // blocked
        }
        return false;
    }

    bool AnyLayerFlag(int x, int y, int bit) => IsValid(x, y) && _layers.Any(l => (LayerFlag(l, x, y) & bit) != 0 && LayerFlag(l, x, y) != 0x10);
    public bool IsCounter(int x, int y) => AnyLayerFlag(x, y, 0x80);
    public bool IsBush(int x, int y) => AnyLayerFlag(x, y, 0x40);
    public bool IsLadder(int x, int y) => AnyLayerFlag(x, y, 0x20);

    /// <summary>Converted TileSet layout: see tools/convert_rmvxa.py tile_location().</summary>
    public static (int source, int x, int y) TileLocation(int tileId)
    {
        if (tileId >= 2048)
        {
            int kind = (tileId - 2048) / 48, shape = (tileId - 2048) % 48;
            if (kind < 16) return (0, shape, kind);
            if (kind < 48) return (1, shape, kind - 16);
            if (kind < 80) return (2, shape, kind - 48);
            return (3, shape, kind - 80);
        }
        if (tileId >= 1536)
        {
            int t = tileId - 1536;
            return (4, t % 8, t / 8);
        }
        int sheet = 5 + tileId / 256, n = tileId % 256;
        return (sheet, n / 128 * 8 + n % 8, n % 128 / 8);
    }

    public bool TileTexture(int tileId, out Texture2D? texture, out Rect2 region)
    {
        texture = null;
        region = default;
        var (src, ax, ay) = TileLocation(tileId);
        if (_layers[0].TileSet.GetSource(src) is not TileSetAtlasSource atlas || !atlas.HasTile(new Vector2I(ax, ay)))
            return false;
        texture = atlas.Texture;
        region = atlas.GetTileTextureRegion(new Vector2I(ax, ay));
        return true;
    }
}
