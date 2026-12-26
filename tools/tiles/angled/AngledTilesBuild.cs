using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace JRPGTour.AngledTiles;

/// <summary>
/// Draws the objects of an area tileset from a raised angle and puts them in its sheet, each in the place it always had, so
/// maps stay as they are. The flat pictures they replace are kept in art/tiles/flat, and lend signs, dials and the like.
///   Godot --headless --path . res://tools/tiles/angled/build.tscn -- city [camp heist suburb island lair] [--out=DIR] [--only=name,name]
/// With --out the sheets go there instead of into the project. Needs an --import afterwards to show in the game.
/// </summary>
public partial class AngledTilesBuild : Node
{
    const int T = 32, Step = 512;

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        string dir = args.FirstOrDefault(a => a.StartsWith("--out="))?[6..] ?? "";
        var only = args.FirstOrDefault(a => a.StartsWith("--only="))?[7..].Split(',');
        int bad = 0;
        foreach (var area in args.Where(a => !a.StartsWith("--"))) bad += area == "lair" ? Lair.Build() : Build(area, dir, only);
        GetTree().Quit(bad == 0 ? 0 : 1);
    }

    static int Build(string area, string dir, string[]? only)
    {
        string At(string res) => ProjectSettings.GlobalizePath(res);
        var flat = Image.LoadFromFile(At($"res://art/tiles/flat/{area}_objects.png"));
        flat.Convert(Image.Format.Rgba8);
        string target = $"assets/tilesets/areas/{area}_objects.png";
        var sheet = (Image)flat.Duplicate();
        var layout = Json.ParseString(FileAccess.GetFileAsString($"res://tools/tiles/layout/{area}.json")).AsGodotDictionary();
        var tiles = GD.Load<TileSet>($"res://resources/tilesets/area_{area}.tres");
        var atlas = Enumerable.Range(0, tiles.GetSourceCount()).Select(i => tiles.GetSource(tiles.GetSourceId(i))).OfType<TileSetAtlasSource>().First(s => s.Texture.ResourcePath.EndsWith(target));
        bool moves = flat.GetWidth() > Step;

        Rect2I Place(string name) { var l = layout[name].AsGodotArray(); return new((int)l[0] * T, (int)l[1] * T, (int)l[2] * T, (int)l[3] * T); }
        Old Flat(string name) { var r = Place(name); return new(flat, r.Position.X, r.Position.Y, r.Size.X, r.Size.Y, moves ? Step : 0); }

        var objects = new Dictionary<string, Action<Pic, Func<string, Old>>>();
        switch (area)
        {
            case "heist": Heist.All(objects); break;
            case "island": Outdoors.All(area, objects); Island.All(objects); break;
            case "city": Buildings.All(objects); CityProps.All(objects); break;
            default: Outdoors.All(area, objects); break;
        }
        var pics = new Dictionary<string, Color[][]>();
        var toAnimate = new List<(Vector2I Cell, float Time)>();
        int bad = 0;
        foreach (var (name, draw) in objects)
        {
            if (only != null && !only.Contains(name)) continue;
            var r = Place(name);
            var frames = new Color[4][];
            for (Pic.Frame = 0; Pic.Frame < (moves ? 4 : 1); Pic.Frame++)
            {
                var p = new Pic(r.Size.X, r.Size.Y);
                draw(p, Flat);
                frames[Pic.Frame] = p.Render().Px;
            }
            Pic.Frame = 0;
            pics[name] = frames;
            var beat = Cells(r).Where(c => atlas.HasTile(c) && atlas.GetTileAnimationFramesCount(c) > 1).Select(c => (float)atlas.GetTileAnimationFrameDuration(c, 0)).Append(.18f).First();
            for (int cy = 0; cy < r.Size.Y / T; cy++)
            for (int cx = 0; cx < r.Size.X / T; cx++)
            {
                var cell = new Vector2I(r.Position.X / T + cx, r.Position.Y / T + cy);
                bool has = atlas.HasTile(cell), anim = has && atlas.GetTileAnimationFramesCount(cell) > 1, solid = false, differs = false;
                for (int f = 0; f < (moves ? 4 : 1); f++)
                for (int y = cy * T; y < cy * T + T; y++)
                for (int x = cx * T; x < cx * T + T; x++)
                {
                    var c = frames[f][y * r.Size.X + x];
                    if (c.A > 0) solid = true;
                    if (c != frames[0][y * r.Size.X + x]) differs = true;
                    if (f == 0 || anim || differs) sheet.SetPixel(r.Position.X + f * Step + x, r.Position.Y + y, c);
                }
                if (solid && !has) { GD.Print($"NOTILE {area} {name}: cell {cx},{cy} has a picture but no tile"); bad++; }
                if (differs && has && !anim) toAnimate.Add((cell, beat));
            }
        }
        if (toAnimate.Count > 0) Animate($"resources/tilesets/area_{area}.tres", toAnimate, dir);
        if (area == "city" && only == null) Sprites(pics, Place, flat, dir);
        string path = dir != "" ? $"{dir}/{area}_objects.png" : At("res://" + target);
        sheet.SavePng(path);
        GD.Print($"{area}: {objects.Count} objects -> {path}");
        return bad;
    }

    static IEnumerable<Vector2I> Cells(Rect2I r)
    {
        for (int y = 0; y < r.Size.Y / T; y++) for (int x = 0; x < r.Size.X / T; x++) yield return new(r.Position.X / T + x, r.Position.Y / T + y);
    }

    /// <summary>Has the tileset play four frames on more tiles, written the way its other moving tiles are.</summary>
    static void Animate(string tres, List<(Vector2I Cell, float Time)> cells, string dir)
    {
        string path = ProjectSettings.GlobalizePath("res://" + tres), text = System.IO.File.ReadAllText(path);
        int objects = text.IndexOf("[sub_resource type=\"TileSetAtlasSource\"", StringComparison.Ordinal), done = 0;
        foreach (var (c, time) in cells)
        {
            string line = $"\n{c.X}:{c.Y}/0 = 0\n", id = $"{c.X}:{c.Y}";
            // every source numbers its tiles from 0:0; ours is the only one with a texture ending _objects.png
            int at = -1;
            for (int s = objects; s >= 0; s = text.IndexOf("[sub_resource type=\"TileSetAtlasSource\"", s + 1, StringComparison.Ordinal))
            {
                int end = text.IndexOf("\n[", s + 1, StringComparison.Ordinal), tex = text.IndexOf("texture = ExtResource(\"", s, StringComparison.Ordinal);
                string res = text.Substring(tex + 23, text.IndexOf('"', tex + 23) - tex - 23);
                int ext = text.IndexOf($"id=\"{res}\"", StringComparison.Ordinal);
                if (!text[text.LastIndexOf('[', ext)..ext].Contains("_objects.png")) continue;
                at = text.IndexOf(line, s, end - s, StringComparison.Ordinal);
            }
            if (at < 0) { GD.Print($"no line for tile {id} in {tres}"); continue; }
            string t = time.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            string add = $"\n{id}/animation_separation = Vector2i(15, 0)\n{id}/animation_frames_count = 4" + string.Concat(Enumerable.Range(0, 4).Select(f => $"\n{id}/animation_frame_{f}/duration = {t}"));
            text = text.Insert(at, add);
            done++;
        }
        System.IO.File.WriteAllText(dir != "" ? $"{dir}/{System.IO.Path.GetFileName(tres)}" : path, text);
        GD.Print($"{tres}: {done} more tiles animated ({string.Join(' ', cells.Select(c => $"{c.Cell.X}:{c.Cell.Y}"))})");
    }

    /// <summary>The props that events move, clear away or swap are sprites: laid out as tools/maps/build_city.py does.</summary>
    static void Sprites(Dictionary<string, Color[][]> pics, Func<string, Rect2I> place, Image flat, string dir)
    {
        void Save(string name, Image im) => im.SavePng(dir != "" ? $"{dir}/{name}.png" : ProjectSettings.GlobalizePath($"res://assets/graphics/Characters/{name}.png"));
        void Lay(Image im, string name, int frame, int x, int bottom)
        {
            var (w, h) = (place(name).Size.X, place(name).Size.Y);
            for (int b = 0; b < h; b++) for (int a = 0; a < w; a++) im.SetPixel(x + a, bottom - h + b, pics[name][frame][b * w + a]);
        }
        var poop = Image.CreateEmpty(288, 256, false, Image.Format.Rgba8);
        var barrier = Image.CreateEmpty(288, 256, false, Image.Format.Rgba8);
        var fountain = Image.CreateEmpty(480, 512, false, Image.Format.Rgba8);
        var splats = place("poop splats");
        for (int k = 0; k < 3; k++)
        {
            string[] kinds = { "poop small", "poop", "poop heap" };
            for (int j = 0; j < 3; j++) Lay(poop, kinds[j], k, 96 * k + 32, 64 * j + 64);
            poop.BlitRect(flat, splats, new(96 * k + 32, 224));
            for (int j = 0; j < 4; j++) { Lay(barrier, "barricade", 0, 96 * k + 32, 64 * j + 64); Lay(fountain, "clean fountain", k == 1 ? 2 : 0, 160 * k + 32, 128 * j + 128); }
        }
        Save("$!City_Poop", poop); Save("$!City_Barrier", barrier); Save("$!City_Fountain", fountain);
    }
}
