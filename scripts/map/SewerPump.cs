using System.Collections.Generic;
using System.Linq;
using Godot;

namespace JRPGTour;

/// <summary>
/// Miza_Waltz's puzzle in the sewers' Pump Room (map 49): three levers, three channels of sludge between them and his
/// feather. Each lever fills or drains the channels in Levers; all three must be dry at once to walk through. The channels
/// are on the map in "channels", painted full on Ground2 with a dry floor under them; a drained one is taken off.
/// </summary>
public static class SewerPump
{
    static readonly string[] Flags = { "SewerLeverA", "SewerLeverB", "SewerLeverC" };
    /// <summary>The channels (0 is the farthest) each lever turns over.</summary>
    static readonly int[][] Levers = { new[] { 0, 1 }, new[] { 1, 2 }, new[] { 0, 1, 2 } };
    /// <summary>Only the middle one is full at first, so the first pull always makes it look worse. The answer is all three.</summary>
    static readonly bool[] FullAtFirst = { false, true, false };

    public static bool Full(int channel)
    {
        bool full = FullAtFirst[channel];
        for (int i = 0; i < Levers.Length; i++)
            if (GameApi.I.Flag(Flags[i]) && Levers[i].Contains(channel)) full = !full;
        return full;
    }

    public static bool AllDrained => !Enumerable.Range(0, FullAtFirst.Length).Any(Full);

    /// <summary>Puts the sludge where the levers say. painted keeps what the map had there, between calls.</summary>
    public static void Show(GameMap map, TileMapLayer layer, Dictionary<Vector2I, (int source, Vector2I tile)> painted)
    {
        int i = 0;
        foreach (var c in map.Data["channels"].Items())
        {
            var n = c!.AsArray().Select(v => v!.GetValue<int>()).ToArray();
            bool full = Full(i++);
            for (int y = n[1]; y < n[1] + n[3]; y++)
            for (int x = n[0]; x < n[0] + n[2]; x++)
            {
                var at = new Vector2I(x, y);
                if (!painted.ContainsKey(at)) painted[at] = (layer.GetCellSourceId(at), layer.GetCellAtlasCoords(at));
                if (full) layer.SetCell(at, painted[at].source, painted[at].tile);
                else layer.EraseCell(at);
            }
        }
    }
}
