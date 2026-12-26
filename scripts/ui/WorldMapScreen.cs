using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The World Map screen: the whole world at once (a dragon, the Twitch emote it's shaped like), where Cracen is, and
/// fast travel to towns he has been to. It's in the menu once the party has the airship, the Redemption.
/// Travel works from the world map and out in the open; indoors and in dungeons the screen only shows the way.
/// The picture is made by tools/maps/edit_world.gd.
/// </summary>
public partial class WorldMapScreen : CanvasLayer
{
    /// <summary>A place on the world map. TileX/TileY: where it stands there. MapId, X, Y, Direction: where fast
    /// travel puts the party, or MapId 0 for places that aren't towns. Maps: every map that belongs to it.</summary>
    public record Place(string Name, float TileX, float TileY, int MapId, int X, int Y, int Direction, int[] Maps);

    static readonly Place[] Places =
    {
        new("JRPG Town", 65, 82.5f, 2, 10, 18, 8, new[] { 2, 3, 4, 5, 6, 12, 13 }),
        new("Lost Woods", 62, 78.5f, 0, 0, 0, 0, new[] { 11 }),
        new("JRPGTown#2", 36, 58.5f, 14, 31, 1, 2, new[] { 14, 15, 16 }),
        new("Persona 5 cave", 27.5f, 81.5f, 0, 0, 0, 0, new[] { 17, 18, 19, 20 }),
        new("Big City", 15, 65, 21, 16, 24, 8, Enumerable.Range(21, 13).ToArray()), // the city's real name isn't decided yet
    };

    /// <summary>Maps under the open sky, where fast travel works.</summary>
    static readonly int[] Outdoors = { 1, 2, 14, 21, 22, 25, 27, 28, 32 };

    const int W = 544, H = 416, P = RmWindow.Padding, WorldId = 1;
    const int TileSize = 4, PicW = 93 * TileSize, PicH = 97 * TileSize; // the picture, 4 pixels a tile
    static readonly Vector2 PicAt = new((W - ListW - PicW) / 2f, (H - PicH) / 2f);
    const int ListW = 160;

    readonly Main _main;
    readonly List<Place> _towns;
    Node2D _here = null!;
    TextureRect _target = null!;

    /// <summary>Set by the scene that gives the party the Redemption (doc: Script, K8; not built yet).</summary>
    public const string AirshipFlag = "HasAirship";

    /// <summary>In the menu from the moment the party has the airship.</summary>
    public static bool Available => GameApi.I.Flag(AirshipFlag);

    static string Visited(Place p) => $"Visited {p.Name}";

    /// <summary>Called on every arrival at a map: remembers which places the party has been to.</summary>
    public static void Arrived(int mapId)
    {
        if (Places.FirstOrDefault(p => p.Maps.Contains(mapId)) is { } place && !GameState.I.GetFlag(Visited(place)))
            GameState.I.SetFlag(Visited(place), true);
    }

    /// <summary>For saves made where one could walk before the woods, the hills and the eyes were solid: puts the player on
    /// the nearest ground that joins up with the towns. Once there is an airship, being somewhere else is no mistake.</summary>
    public static void FindTheWay(GameMap map)
    {
        if (map.MapId != WorldId || Available) return;
        var onett = new Vector2I(35, 59);
        var seen = new HashSet<Vector2I> { onett };
        var todo = new Queue<Vector2I>(seen);
        while (todo.Count > 0)
        {
            var c = todo.Dequeue();
            foreach (var (d, step) in new[] { (2, Vector2I.Down), (4, Vector2I.Left), (6, Vector2I.Right), (8, Vector2I.Up) })
                if (map.IsPassable(c.X, c.Y, d) && map.IsPassable(c.X + step.X, c.Y + step.Y, 10 - d) && seen.Add(c + step)) todo.Enqueue(c + step);
        }
        var at = new Vector2I(map.Player.X, map.Player.Y);
        if (seen.Contains(at)) return;
        var near = seen.MinBy(c => (c - at).LengthSquared());
        map.Player.MoveTo(near.X, near.Y);
    }

    public WorldMapScreen(Main main)
    {
        _main = main;
        // Through the Lost Woods means both of the first two towns have been seen, also in saves from before this screen.
        _towns = Places.Where(p => p.MapId > 0 && (GameState.I.GetFlag(Visited(p)) || p.MapId is 2 or 14)).ToList();
        Layer = 40;
    }

    public override void _Ready()
    {
        AddChild(new ColorRect { Color = new Color(0.075f, 0.32f, 0.56f), Size = new Vector2(W, H) }); // the picture's deep sea
        AddChild(new TextureRect { Texture = Assets.Graphic("Pictures", "WorldMap"), Position = PicAt });
        _target = new TextureRect { Texture = Ring(), Visible = false };
        AddChild(_target);
        _here = new Node2D();
        AddChild(_here);
        _here.AddChild(new Polygon2D { Color = Colors.Black, Polygon = Pin(9, 17) });
        _here.AddChild(new Polygon2D { Color = new Color(1, 0.85f, 0.2f), Polygon = Pin(6, 12), Position = new Vector2(0, -2.5f) });
        var map = _main.Map!;
        if (map.MapId == WorldId) _here.Position = At(map.Player.X + 0.5f, map.Player.Y + 0.5f);
        else if (map.MapId == Camp.MapId) _here.Position = At(Camp.ReturnX + 0.5f, Camp.ReturnY + 0.5f);
        else if (Places.FirstOrDefault(p => p.Maps.Contains(map.MapId)) is { } place) _here.Position = At(place.TileX, place.TileY - 1);
        else _here.Visible = false;
    }

    static Vector2 At(float tileX, float tileY) => PicAt + new Vector2(tileX, tileY) * TileSize;

    /// <summary>An arrowhead pointing down at 0, 0.</summary>
    static Vector2[] Pin(float half, float height) => new[] { new Vector2(-half, -height), new Vector2(half, -height), new Vector2(0, 0) };

    static ImageTexture Ring()
    {
        var img = Image.CreateEmpty(28, 28, false, Image.Format.Rgba8);
        for (int y = 0; y < 28; y++)
            for (int x = 0; x < 28; x++)
            {
                float d = new Vector2(x - 13.5f, y - 13.5f).Length();
                if (d is > 8.5f and < 13.5f) img.SetPixel(x, y, d is > 10 and < 12 ? Colors.White : Colors.Black);
            }
        return ImageTexture.CreateFromImage(img);
    }

    void Point(int index) => _target.Position = At(_towns[index].TileX, _towns[index].TileY) - new Vector2(14, 14);

    public override void _Process(double delta) => _here.Modulate = new Color(1, 1, 1, Time.GetTicksMsec() % 800 < 550 ? 1 : 0.25f);

    /// <summary>Runs the screen until the player picks a town to travel to, or backs out (null).</summary>
    public async Task<Place?> Run()
    {
        bool canTravel = Outdoors.Contains(_main.Map!.MapId) && !GameState.I.SaveDisabled;
        var list = new CommandWindow(_towns.Select(t => t.Name).ToArray(), ListW, _towns.Select(_ => canTravel).ToArray());
        list.Position = new Vector2(W - ListW, 0);
        AddChild(list);
        _target.Visible = true;
        list.Index = System.Math.Max(0, _towns.FindIndex(t => t.Maps.Contains(_main.Map.MapId)));
        Point(list.Index);
        var choice = list.Select(_main);
        while (!choice.IsCompleted)
        {
            Point(list.Index);
            await _main.NextFrame();
        }
        int i = await choice;
        return i < 0 ? null : _towns[i];
    }
}
