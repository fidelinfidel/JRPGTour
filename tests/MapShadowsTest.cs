using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// Checks the cast shadows (MapShadows) on every map: ones on the area tilesets get them, ones on the stock tilesets
/// don't, and the scenery that maps can be dressed as does. Needs a real renderer, so not --headless. Run: Godot --path . res://tests/map_shadows_test.tscn
/// Add  -- --pictures=DIR  for a PNG of each map with shadows. Exit code 0 = all as expected.
/// </summary>
public partial class MapShadowsTest : Node
{
    public override async void _Ready()
    {
        string pictures = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--pictures="))?["--pictures=".Length..] ?? "";
        int bad = 0;
        foreach (var file in DirAccess.GetFilesAt("res://scenes/maps").Where(f => f.EndsWith(".tscn")).Order())
        {
            var map = GD.Load<PackedScene>("res://scenes/maps/" + file).Instantiate();
            var info = Json.ParseString(FileAccess.GetFileAsString("res://data/maps/" + file.Replace(".tscn", ".json"))).AsGodotDictionary();
            int width = (int)info["width"], height = (int)info["height"];
            bool area = map.GetNode<TileMapLayer>("Ground").TileSet.ResourcePath.Contains("/area_") && !map.GetNode<TileMapLayer>("Ground").TileSet.ResourcePath.Contains("area_world");
            var clock = Stopwatch.StartNew();
            MapShadows.Cast(map, width, height);
            bool cast = map.HasNode("Shadows/Cast");
            if (cast != area) bad++;
            if (cast || area) GD.Print($"{(cast == area ? "ok  " : "BAD ")} {file} {width}x{height}: {clock.ElapsedMilliseconds} ms");
            if (cast && pictures != "") await Picture(map, new Vector2I(width, height) * 32, $"{pictures}/{file.Replace(".tscn", ".png")}");
            map.Free();
        }
        foreach (var file in DirAccess.GetFilesAt("res://scenes/scenery").Where(f => f.EndsWith(".tscn")).Order())
        {
            var scenery = GD.Load<PackedScene>("res://scenes/scenery/" + file).Instantiate();
            var size = scenery.GetNode<TileMapLayer>("Ground").GetUsedRect().End - Vector2I.One;
            MapShadows.Cast(scenery, size.X, size.Y);
            bool cast = scenery.HasNode("Shadows/Cast") && scenery.GetNode("Shadows").GetIndex() < scenery.GetNode("Upper").GetIndex();
            if (!cast) bad++;
            GD.Print($"{(cast ? "ok  " : "BAD ")} scenery {file} {size.X}x{size.Y}");
            if (cast && pictures != "") await Picture(scenery, size * 32, $"{pictures}/{file.Replace(".tscn", ".png")}");
            scenery.Free();
        }
        GD.Print(bad == 0 ? "PASS" : $"FAIL: {bad} maps");
        GetTree().Quit(bad == 0 ? 0 : 1);
    }

    async Task Picture(Node map, Vector2I size, string path)
    {
        var view = new SubViewport { Size = size, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
        AddChild(view);
        foreach (var layer in map.GetChildren().OfType<TileMapLayer>())
        {
            map.RemoveChild(layer);
            layer.Owner = null;
            view.AddChild(layer);
        }
        for (int i = 0; i < 3; i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        view.GetTexture().GetImage().SavePng(path);
        view.QueueFree();
    }
}
