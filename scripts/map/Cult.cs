using System.Linq;
using System.Text.Json.Nodes;

namespace JRPGTour;

/// <summary>
/// The Cult of the Circle: everyone in the big city. Until the argument in the temple they are all in there, so the
/// streets and homes are empty (flag TempleArgumentSeen). After it they are back in their places, in identical robes.
/// Beating dungeon 2 (flag Dungeon2Cleared) lifts the curse: they get back the looks and lines they have in the map files.
/// Townspeople are the ones drawn with a stock sprite. The named cast (Nakuri, Fidel, Kolthor, the Mayor) aren't touched.
/// Viewers are robed like the rest and go only by a number. Their names and scenes, and so following Cracen, come back with
/// everyone's looks once the curse lifts.
/// </summary>
public static class Cult
{
    /// <summary>The robe everyone wears: BGG's, before his reveal. That they match is the point.</summary>
    public const string Robe = "$BGG_Hooded";
    public const int Numbers = 16;

    public static bool InCity(int map) => map is >= 21 and <= 33 or >= 40 and <= 45;

    /// <summary>Whether someone on the map is one of them. So is the counter a stallholder is spoken to across, which is
    /// an event of its own with no sprite, named after them: StallRed1.</summary>
    public static bool IsMember(GameMap map, JsonNode data)
    {
        if (!InCity(map.MapId)) return false;
        if (IsPerson(data)) return true;
        string name = data.Str("name"), owner = Owner(name);
        return owner != name && SpriteOf(data) == "" && map.Data["events"].Items().Any(e => e != null && e.Str("name") == owner && IsPerson(e));
    }

    static string SpriteOf(JsonNode data) => data["pages"].Items().First()!["graphic"]!.Str("character_name");
    static bool IsPerson(JsonNode data) => SpriteOf(data) is var s && (s.StartsWith("Actor") || s.StartsWith("People"));
    static string Owner(string name) => name.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');

    static bool CurseLifted => GameApi.I.Flag("Dungeon2Cleared");
    public static bool AllInTemple => !GameApi.I.Flag("TempleArgumentSeen") && !CurseLifted;
    public static bool Robed => !CurseLifted;

    /// <summary>The number, 1 to 16, that somebody thinks is the greatest. It is worked out from who they are, so it never
    /// changes; "favorite": 7 on an event in the map file overrules it.</summary>
    public static int Favorite(MapEvent e)
    {
        if (e.Data["favorite"] != null) return e.Data.Int("favorite");
        string name = e.Data["pages"].Items().First()!["graphic"]!.Str("character_name") == "" ? Owner(e.EventName) : e.EventName;
        uint hash = 2166136261;
        foreach (char c in $"{e.Map.MapId} {name}") hash = (hash ^ c) * 16777619;
        return (int)((hash ^ hash >> 15) % Numbers) + 1;
    }
}
