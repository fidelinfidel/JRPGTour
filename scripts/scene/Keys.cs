using System.Collections.Generic;
using System.Linq;

namespace JRPGTour;

/// <summary>
/// Name-based lookups so scene files can say "Coffee" or "crono" instead of database ids.
/// Matching ignores case, spaces and punctuation: "did_pet_chrono" finds the switch "DidPetChrono".
/// </summary>
public static class Keys
{
    public static string Normalize(string s) => new(s.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

    /// <summary>Index of the first name that matches the key (index 0 is never used); 0 if none.</summary>
    public static int Find(IReadOnlyList<string> names, string key)
    {
        if (int.TryParse(key, out int id)) return id;
        string k = Normalize(key);
        for (int i = 1; i < names.Count; i++)
            if (names[i] != "" && Normalize(names[i]) == k) return i;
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
