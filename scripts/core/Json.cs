using System.Collections.Generic;
using System.Text.Json.Nodes;
using Godot;

namespace JRPGTour;

/// <summary>Small helpers for reading the converted RPG Maker JSON data.</summary>
public static class J
{
    public static JsonNode Load(string path)
    {
        using var f = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        if (f == null)
        {
            GD.PushError($"Cannot open {path}");
            return new JsonObject();
        }
        return JsonNode.Parse(f.GetAsText())!;
    }

    /// <summary>Number from a parsed value or one created in code (e.g. new JsonObject { ["x"] = 1 }).</summary>
    public static double Num(this JsonNode? n)
    {
        if (n is not JsonValue v) return 0;
        if (v.TryGetValue(out double d)) return d;
        if (v.TryGetValue(out int i)) return i;
        if (v.TryGetValue(out long l)) return l;
        if (v.TryGetValue(out float f)) return f;
        return 0;
    }

    public static int Int(this JsonNode? n) => (int)n.Num();

    public static bool Bool(this JsonNode? n) => n is JsonValue v && v.TryGetValue(out bool b) && b;

    public static string Str(this JsonNode? n) =>
        n is JsonValue v && v.TryGetValue(out string? str) ? str ?? "" : "";

    public static int Int(this JsonNode n, string key) => n[key].Int();
    public static bool Bool(this JsonNode n, string key) => n[key].Bool();
    public static string Str(this JsonNode n, string key) => n[key].Str();

    public static IEnumerable<JsonNode> Items(this JsonNode? n)
    {
        if (n is JsonArray a)
            foreach (var x in a)
                if (x != null)
                    yield return x;
    }

    /// <summary>Value from a converted RPG Maker Table (2D: x + y * xsize).</summary>
    public static int TableAt(this JsonNode table, int x, int y)
    {
        int xs = table.Int("xsize");
        var data = table["data"]!.AsArray();
        int i = x + y * xs;
        return i < data.Count ? data[i].Int() : 0;
    }
}
