using System.Collections.Generic;
using System.Text.Json.Nodes;
using DialogueManagerRuntime;
using Godot;

namespace JRPGTour;

/// <summary>
/// Picks the face for a scene line. Two ways, in this order:
///   [#face=Crono:2]       an exact face file and index (0-7), as RPG Maker stores them
///   Crono: ... [#happy]   the character's entry in res://data/portraits.json, by tag; "default" otherwise
/// portraits.json looks like: { "Crono": { "face": "Crono", "default": 0, "happy": 1 } }
/// A line with [#face=none], or a character with no entry, shows no face.
/// </summary>
public static class Portraits
{
    public readonly record struct Portrait(string Face, int Index);

    static JsonNode? _table;
    static JsonNode Table => _table ??= FileAccess.FileExists(Path) ? J.Load(Path) : new JsonObject();
    const string Path = "res://data/portraits.json";

    public static Portrait For(DialogueLine line)
    {
        string exact = line.GetTagValue("face");
        if (exact != "")
        {
            if (exact == "none") return new("", 0);
            var parts = exact.Split(':');
            return new(parts[0], parts.Length > 1 && int.TryParse(parts[1], out int i) ? i : 0);
        }
        if (line.Character == "" || Table[line.Character] is not JsonObject entry) return new("", 0);
        string face = entry.Str("face");
        foreach (string tag in line.Tags)
            if (entry[tag] is JsonValue v && v.TryGetValue(out int index))
                return new(face, index);
        return new(face, entry["default"].Int());
    }
}
