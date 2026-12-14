using System.Text.Json.Nodes;
using Godot;

namespace JRPGTour;

/// <summary>Autoload "Db": the RPG Maker database converted to JSON (data/db/*.json).</summary>
public partial class Database : Node
{
    public static Database I { get; private set; } = null!;

    public JsonNode System { get; private set; } = null!;
    public JsonNode Actors { get; private set; } = null!;
    public JsonNode Classes { get; private set; } = null!;
    public JsonNode Items { get; private set; } = null!;
    public JsonNode Weapons { get; private set; } = null!;
    public JsonNode Armors { get; private set; } = null!;
    public JsonNode Skills { get; private set; } = null!;
    public JsonNode States { get; private set; } = null!;
    public JsonNode Enemies { get; private set; } = null!;
    public JsonNode Troops { get; private set; } = null!;
    public JsonNode CommonEvents { get; private set; } = null!;
    public JsonNode MapInfos { get; private set; } = null!;

    public override void _EnterTree()
    {
        I = this;
        Controls.Register();
        System = Load("System");
        Actors = Load("Actors");
        Classes = Load("Classes");
        Items = Load("Items");
        Weapons = Load("Weapons");
        Armors = Load("Armors");
        Skills = Load("Skills");
        States = Load("States");
        Enemies = Load("Enemies");
        Troops = Load("Troops");
        CommonEvents = Load("CommonEvents");
        MapInfos = Load("MapInfos");
    }

    static JsonNode Load(string name) => J.Load($"res://data/db/{name}.json");

    public static JsonNode LoadMap(int id) => J.Load($"res://data/maps/Map{id:000}.json");

    public JsonNode? Actor(int id) => Actors[id];
    public JsonNode? Item(int id) => Items[id];
    public string CurrencyUnit => System.Str("currency_unit");
}
