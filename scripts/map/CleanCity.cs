using System.Collections.Generic;
using Godot;

namespace JRPGTour;

/// <summary>
/// The big city's tiles once dungeon 2 is beaten: the sludge, the well and the sewer mouth run with clear water, and the
/// dung carts stand empty. Only the pictures change, so the maps, and where one can walk, stay as they are.
/// Piles of poop and the fountain are map events with a page of their own for this (see tools/maps/build_city.py).
/// </summary>
public static class CleanCity
{
    const int T = 32;
    // Where things are in the pictures, in tiles: see tools/tiles/layout/city.json.
    static readonly Rect2I Cart = new(8, 5, 3, 2), Well = new(14, 29, 2, 2), Fountain = new(0, 46, 4, 4), SewerMouth = new(12, 48, 3, 4);
    const int SludgeRow = 5; // in the terrain picture, all its frames

    /// <summary>The foul fountain's greens, dark to light, and the clean fountain's blues in the same places.</summary>
    static readonly (Color Foul, Color Clean)[] Water =
    {
        (new("10140e"), new("101e38")), (new("1e2511"), new("1a3149")), (new("384424"), new("305a97")), (new("435127"), new("396ca3")),
        (new("5a6c2c"), new("4888c0")), (new("7d8c3f"), new("73abd3")), (new("a1ac51"), new("9dcde5")), (new("c4cc64"), new("c8f0f8")),
    };

    static readonly Dictionary<string, (Texture2D Foul, Texture2D Clean)> Pictures = new();

    /// <summary>Puts the clean or the foul pictures on the city's tiles.</summary>
    public static void Show(TileSet tiles, bool clean)
    {
        for (int i = 0; i < tiles.GetSourceCount(); i++)
        {
            if (tiles.GetSource(tiles.GetSourceId(i)) is not TileSetAtlasSource { Texture: { } now } source) continue;
            string name = now.ResourcePath.GetFile();
            if (name is not ("city_objects.png" or "city_terrain.png")) continue;
            if (!Pictures.TryGetValue(name, out var both))
            {
                if (!clean) continue;
                if (Cleaned(now, name) is not { } washed) continue; // no pictures when running headless
                Pictures[name] = both = (now, washed);
            }
            var wanted = clean ? both.Clean : both.Foul;
            if (now != wanted) source.Texture = wanted;
        }
    }

    static Texture2D? Cleaned(Texture2D foul, string name)
    {
        var image = foul.GetImage();
        if (image == null || image.IsEmpty()) return null;
        if (image.IsCompressed()) image.Decompress();
        image.Convert(Image.Format.Rgba8);
        if (name == "city_terrain.png") Wash(image, new Rect2I(0, SludgeRow, image.GetWidth() / T, 1));
        else
        {
            foreach (var thing in new[] { Well, Fountain, SewerMouth })
                for (int frame = 0; frame < 4; frame++) // moving water: each frame is 16 tiles to the right of the last
                    Wash(image, new Rect2I(thing.Position + new Vector2I(16 * frame, 0), thing.Size));
            EmptyCart(image);
        }
        // A path of its own ending in the same file name, as MapShadows goes by it.
        var washed = ImageTexture.CreateFromImage(image);
        washed.TakeOverPath($"res://clean/{name}");
        return washed;
    }

    /// <summary>Turns the sludge greens in some tiles into water blues.</summary>
    static void Wash(Image image, Rect2I tiles)
    {
        var known = new Dictionary<Color, Color>();
        for (int y = tiles.Position.Y * T; y < tiles.End.Y * T; y++)
        for (int x = tiles.Position.X * T; x < tiles.End.X * T; x++)
        {
            var c = image.GetPixel(x, y);
            if (c.A8 == 0 || c.G8 < c.R8 + 4 || c.R8 < c.B8 + 2) continue; // stone, wood, or the dark of the tunnel
            if (!known.TryGetValue(c, out var blue)) known[c] = blue = ToWater(c);
            image.SetPixel(x, y, blue);
        }
    }

    static Color ToWater(Color c)
    {
        int k = 1;
        while (k < Water.Length - 1 && Water[k].Foul.Luminance < c.Luminance) k++;
        var (from, to) = (Water[k - 1], Water[k]);
        float t = Mathf.Clamp((c.Luminance - from.Foul.Luminance) / (to.Foul.Luminance - from.Foul.Luminance), 0, 1);
        return new Color(from.Clean.Lerp(to.Clean, t), c.A);
    }

    /// <summary>Takes the load out of the dung cart: the bare planks at its left end are drawn on across it.</summary>
    static void EmptyCart(Image image)
    {
        var at = Cart.Position * T;
        for (int y = 0; y < 37; y++)
            for (int x = 15; x <= 77; x++) image.SetPixelv(at + new Vector2I(x, y), image.GetPixelv(at + new Vector2I(14, y)));
        for (int y = 37; y < 42; y++) // and what hung over the front
            for (int x = 38; x <= 53; x++) image.SetPixelv(at + new Vector2I(x, y), image.GetPixelv(at + new Vector2I(36, y)));
    }
}
