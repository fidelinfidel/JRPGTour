using Godot;

namespace JRPGTour;

/// <summary>
/// Areas can show their characters in the style of the game they borrow from. A map with "style": "Chrono" in its data looks
/// for each character in assets/graphics/Characters/Styles/Chrono first, and uses the usual sheet for anyone not drawn there:
///   $Cracen                  Styles/Chrono/$Cracen.png
///   Cracen's Mom, number 0   Styles/Chrono/$Cracen's Mom 0.png     (one character a sheet, 3 steps by 4 directions)
/// </summary>
public static class AreaStyle
{
    public static (string Name, int Index) Sheet(GameMap? map, string name, int index)
    {
        string style = map?.Data?.Str("style") ?? "";
        if (style == "" || name == "") return (name, index);
        string own = $"Styles/{style}/{(name.Contains('$') ? name : $"${name} {index}")}";
        return ResourceLoader.Exists($"res://assets/graphics/Characters/{own}.png") ? (own, 0) : (name, index);
    }
}
