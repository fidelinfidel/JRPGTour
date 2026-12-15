using System.Linq;
using System.Text.Json.Nodes;

namespace JRPGTour;

/// <summary>
/// Name-based lookups so scene files can say "Coffee" or "crono" instead of database ids.
/// Matching ignores case, spaces and punctuation: "did_pet_chrono" finds the switch "DidPetChrono".
/// </summary>
public static class Keys
{
    public static string Normalize(string s) => new(s.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

    /// <summary>Index of the first entry whose "name" (or, for plain string arrays, value) matches the key; 0 if none.</summary>
    public static int Find(JsonNode? table, string key)
    {
        if (int.TryParse(key, out int id)) return id;
        string k = Normalize(key);
        if (table is JsonObject byId) // e.g. MapInfos: { "1": { "name": ... } }
        {
            foreach (var (idText, n) in byId)
                if (Normalize(n?["name"].Str() ?? "") == k && int.TryParse(idText, out int found)) return found;
            return 0;
        }
        if (table is not JsonArray a) return 0;
        for (int i = 1; i < a.Count; i++)
        {
            var n = a[i];
            string name = n is JsonObject ? n.Str("name") : n.Str();
            if (name != "" && Normalize(name) == k) return i;
        }
        return 0;
    }

    /// <summary>RPG Maker direction (2 down, 4 left, 6 right, 8 up) from a word; 0 if blank or unknown.</summary>
    public static int Direction(string word) => Normalize(word) switch
    {
        "down" or "south" => 2,
        "left" or "west" => 4,
        "right" or "east" => 6,
        "up" or "north" => 8,
        _ => 0,
    };
}
