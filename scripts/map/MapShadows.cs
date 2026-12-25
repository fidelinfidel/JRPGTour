using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace JRPGTour;

/// <summary>
/// The shadows that buildings, props and furniture cast on the ground, worked out from the shapes of their tiles
/// when a map loads, so nothing has to be painted. Light comes from the upper left. Only the area tilesets' objects
/// (assets/tilesets/areas/*_objects.png) cast them; maps on the stock tilesets have shadow tiles of their own.
/// </summary>
public static class MapShadows
{
    const int T = 32;
    static readonly Color Shade = new(0.04f, 0.03f, 0.08f, 0.45f);
    /// <summary>Ground with nothing there for a shadow to fall on.</summary>
    static readonly HashSet<string> Holes = new() { "Open air", "Shaft", "Chasm" };
    /// <summary>For each object sheet, which pixels are solid (not see-through, not a glow).</summary>
    static readonly Dictionary<string, (bool[] Solid, int Width)?> Sheets = new();

    /// <summary>Adds the shadows to the map, as a child of its Shadows layer so they show and hide with it. Scenery (see
    /// GameMap.ShowScenery) has no such layer, so it is given one.</summary>
    public static void Cast(Node map, int width, int height)
    {
        var ground = map.GetNode<TileMapLayer>("Ground");
        var layers = new[] { ground, map.GetNode<TileMapLayer>("Ground2"), map.GetNode<TileMapLayer>("Upper") };
        int w = width * T, h = height * T;
        var shade = new bool[w * h];
        var standing = new bool[w * h];
        bool any = false;
        foreach (var o in Objects(layers))
            any |= CastOne(o, shade, standing, w, h);
        if (!any) return;

        var pixels = new byte[w * h * 4];
        for (int cy = 0; cy < height; cy++)
        for (int cx = 0; cx < width; cx++)
        {
            if (IsHole(layers, new Vector2I(cx, cy))) continue;
            for (int y = cy * T; y < cy * T + T; y++)
            for (int x = cx * T; x < cx * T + T; x++)
                if (shade[y * w + x] && !standing[y * w + x])
                {
                    int i = (y * w + x) * 4;
                    pixels[i] = (byte)Shade.R8; pixels[i + 1] = (byte)Shade.G8; pixels[i + 2] = (byte)Shade.B8; pixels[i + 3] = (byte)Shade.A8;
                }
        }
        var image = Image.CreateFromData(w, h, false, Image.Format.Rgba8, pixels);
        if (!map.HasNode("Shadows"))
        {
            var layer = new TileMapLayer { Name = "Shadows" };
            map.AddChild(layer);
            map.MoveChild(layer, layers[2].GetIndex());
        }
        map.GetNode("Shadows").AddChild(new Sprite2D { Name = "Cast", Centered = false, Texture = ImageTexture.CreateFromImage(image) });
    }

    /// <summary>One thing standing on the map: its cells, and where each one's picture is.</summary>
    record Thing((bool[] Solid, int Width) Sheet, List<(Vector2I Cell, Vector2I Atlas)> Cells);

    /// <summary>Cells next to each other on the map and in the sheet alike belong to the same object.</summary>
    static IEnumerable<Thing> Objects(TileMapLayer[] layers)
    {
        var groups = new Dictionary<(int Source, Vector2I Offset), Dictionary<Vector2I, bool>>(); // cell -> blocks the way
        foreach (var layer in layers)
            foreach (var c in layer.GetUsedCells())
            {
                int src = layer.GetCellSourceId(c);
                if (layer.TileSet.GetSource(src) is not TileSetAtlasSource atlas || !atlas.Texture.ResourcePath.EndsWith("_objects.png")) continue;
                int flags = layer.GetCellTileData(c).GetCustomData("rm_flags").AsInt32();
                if ((flags & 0x1f) == 0) continue; // floor: rugs, cracks, manholes
                var key = (src, c - layer.GetCellAtlasCoords(c));
                if (!groups.TryGetValue(key, out var cells)) groups[key] = cells = new();
                cells[c] = (flags & 0x0f) != 0;
            }
        foreach (var ((src, offset), cells) in groups)
        {
            if (Solid(((TileSetAtlasSource)layers[0].TileSet.GetSource(src)).Texture) is not { } sheet) continue;
            while (cells.Count > 0)
            {
                var thing = new Thing(sheet, new());
                bool blocks = false;
                var next = new Stack<Vector2I>();
                next.Push(cells.Keys.First());
                while (next.Count > 0)
                {
                    var c = next.Pop();
                    if (!cells.Remove(c, out bool b)) continue;
                    blocks |= b;
                    thing.Cells.Add((c, c - offset));
                    foreach (var d in new[] { Vector2I.Up, Vector2I.Down, Vector2I.Left, Vector2I.Right }) next.Push(c + d);
                }
                if (blocks) yield return thing; // hanging lamps don't stand on the ground
            }
        }
    }

    static bool CastOne(Thing o, bool[] shade, bool[] standing, int w, int h)
    {
        var points = new List<Vector2I>();
        foreach (var (cell, atlas) in o.Cells)
            for (int y = 0; y < T; y++)
            for (int x = 0; x < T; x++)
                if (o.Sheet.Solid[(atlas.Y * T + y) * o.Sheet.Width + atlas.X * T + x]) points.Add(cell * T + new Vector2I(x, y));
        if (points.Count == 0) return false;
        int bottom = points.Max(p => p.Y), top = points.Min(p => p.Y);
        var foot = points.Where(p => p.Y > bottom - 8).Select(p => p.X).ToList();
        // Something tall and wide at the foot is a building: its shadow is a band down its right side. Anything else
        // throws its outline along the ground.
        bool building = bottom - top >= 80 && foot.Max() - foot.Min() >= 44;

        void Dark(int x, int y) { if (x >= 0 && y >= 0 && x < w && y < h) shade[y * w + x] = true; }
        foreach (var p in points)
        {
            if (p.X >= 0 && p.Y >= 0 && p.X < w && p.Y < h) standing[p.Y * w + p.X] = true;
            if (building)
                for (int k = 1; k <= 18; k++) Dark(p.X + k, p.Y + k * 2 / 5);
            else
            {
                int up = Math.Min(bottom - p.Y, 80);
                Dark(p.X + up / 2 + 2, bottom - up * 28 / 100 + 1);
            }
        }
        return true;
    }

    static bool IsHole(TileMapLayer[] layers, Vector2I c)
    {
        bool hole = true; // nothing painted at all
        foreach (var layer in layers.Take(2))
            if (layer.GetCellTileData(c) is { } data && layer.GetCellSourceId(c) == 0)
                hole = data.TerrainSet >= 0 && Holes.Contains(layer.TileSet.GetTerrainName(data.TerrainSet, data.Terrain));
        return hole;
    }

    static (bool[] Solid, int Width)? Solid(Texture2D texture)
    {
        if (Sheets.TryGetValue(texture.ResourcePath, out var known)) return known;
        var image = texture.GetImage(); // nothing when running headless
        if (image == null || image.IsEmpty()) return Sheets[texture.ResourcePath] = null;
        if (image.IsCompressed()) image.Decompress();
        image.Convert(Image.Format.Rgba8);
        var data = image.GetData();
        var solid = new bool[image.GetWidth() * image.GetHeight()];
        for (int i = 0; i < solid.Length; i++) solid[i] = data[i * 4 + 3] >= 200;
        return Sheets[texture.ResourcePath] = (solid, image.GetWidth());
    }
}
