using System.Collections.Generic;
using System.Linq;
using Godot;

namespace JRPGTour;

/// <summary>
/// Checks the autotile terrains added by tools/add_terrains.py: every autotile cell on every map is repainted
/// with Godot's terrain painting (one terrain at a time, on an empty layer) and must come out as the same
/// shape RPG Maker drew. Run: Godot --headless --path . res://tests/terrain_test.tscn
/// Exit code 0 = no autotile missing a terrain, and the repaint matches at least 96% of cells.
/// The cells that don't match (259 when written) are exactly the ones RPG Maker drew joined to a different
/// tile, e.g. floor running on under furniture; `python tools/add_terrains.py --check` lists the same counts.
/// </summary>
public partial class TerrainTest : Node
{
    public override void _Ready()
    {
        int cells = 0, same = 0, missing = 0;
        var report = new List<string>();
        foreach (var file in DirAccess.GetFilesAt("res://scenes/maps").Where(f => f.EndsWith(".tscn")).Order())
        {
            var map = GD.Load<PackedScene>("res://scenes/maps/" + file).Instantiate();
            var info = Json.ParseString(FileAccess.GetFileAsString("res://data/maps/" + file.Replace(".tscn", ".json"))).AsGodotDictionary();
            var size = new Vector2I((int)info["width"], (int)info["height"]);
            foreach (var name in new[] { "Ground", "Ground2", "Upper" })
            {
                var layer = map.GetNode<TileMapLayer>(name);
                var groups = new Dictionary<(int set, int terrain), List<Vector2I>>();
                foreach (var c in layer.GetUsedCells())
                {
                    if (layer.GetCellSourceId(c) > 3) continue;
                    var data = layer.GetCellTileData(c);
                    if (data.TerrainSet < 0)
                    {
                        if (layer.GetCellAtlasCoords(c).X != 47) { missing++; report.Add($"  {file} {name} {c}: no terrain"); }
                        continue;
                    }
                    var key = (data.TerrainSet, data.Terrain);
                    if (!groups.TryGetValue(key, out var list)) groups[key] = list = new();
                    list.Add(c);
                }
                int bad = 0;
                foreach (var ((set, terrain), list) in groups)
                {
                    // RPG Maker counts the map's edge as joined, so carry the terrain on past it.
                    var paint = new HashSet<Vector2I>(list);
                    foreach (var c in list)
                        for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            var n = c + new Vector2I(dx, dy);
                            if (n.X < 0 || n.Y < 0 || n.X >= size.X || n.Y >= size.Y) paint.Add(n);
                        }
                    var fresh = new TileMapLayer { TileSet = layer.TileSet };
                    fresh.SetCellsTerrainConnect(new Godot.Collections.Array<Vector2I>(paint), set, terrain, false);
                    foreach (var c in list)
                    {
                        cells++;
                        if (fresh.GetCellSourceId(c) == layer.GetCellSourceId(c) && fresh.GetCellAtlasCoords(c) == layer.GetCellAtlasCoords(c)) same++;
                        else bad++;
                    }
                    fresh.Free();
                }
                if (bad > 0) report.Add($"  {file} {name}: {bad} cells differ");
            }
            map.Free();
        }
        double pct = cells == 0 ? 0 : 100.0 * same / cells;
        foreach (var line in report) GD.Print(line);
        GD.Print($"RESULT {same}/{cells} autotile cells repaint the same ({pct:F1}%), {missing} without a terrain");
        GetTree().Quit(missing == 0 && pct >= 96 ? 0 : 1);
    }
}
