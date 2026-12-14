using System.Collections.Generic;
using Godot;

namespace JRPGTour;

/// <summary>Loads graphics by their RPG Maker folder + name (e.g. "Characters", "Actor4").</summary>
public static class Assets
{
    static readonly Dictionary<string, Texture2D?> Cache = new();

    public static Texture2D? Graphic(string folder, string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        string key = folder + "/" + name;
        if (Cache.TryGetValue(key, out var tex)) return tex;
        foreach (var ext in new[] { ".png", ".jpg" })
        {
            var path = $"res://assets/graphics/{folder}/{name}{ext}";
            if (ResourceLoader.Exists(path))
            {
                tex = GD.Load<Texture2D>(path);
                break;
            }
        }
        if (tex == null) GD.PushWarning($"Missing graphic {key}");
        Cache[key] = tex;
        return tex;
    }
}
