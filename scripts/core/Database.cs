using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;

namespace JRPGTour;

/// <summary>
/// Autoload "Db": the game's database, loaded from the resources in data/database (edit them in the Inspector).
///   tour_list.tres every game on the tour (the JRPGRPG List Dex)
///   system.tres   title screen, new game start, money, system sounds, story flag names, map names
///   actors/       party members (ActorData); skills/ their skills (SkillData); items/ everything carried (ItemData)
///   shops/        what each shop sells (ShopData), by file name
///   inn.tres      Fidel's inn: the price of a night and the dinner roll
/// Items are known by their file name ("hi_potion"), which saves use; scenes can also use the item's name.
/// </summary>
public partial class Database : Node
{
    public const string Folder = "res://data/database";
    public static Database I { get; private set; } = null!;

    public SystemData System { get; private set; } = null!;
    public IReadOnlyDictionary<int, ActorData> Actors { get; private set; } = null!;
    public IReadOnlyDictionary<string, ItemData> Items { get; private set; } = null!;
    public IReadOnlyDictionary<string, ShopData> Shops { get; private set; } = null!;
    public TourList Tour { get; private set; } = null!;
    public InnData Inn { get; private set; } = null!;
    /// <summary>What HM04 teaches Crono (GameActor.Skills). Kept here because no actor or item holds it.</summary>
    public SkillData Strength { get; private set; } = null!;

    public override void _EnterTree()
    {
        I = this;
        Controls.Register();
        System = GD.Load<SystemData>($"{Folder}/system.tres");
        Actors = LoadAll<ActorData>("actors").Values.ToDictionary(a => a.Id);
        Items = LoadAll<ItemData>("items");
        Shops = LoadAll<ShopData>("shops");
        Tour = GD.Load<TourList>($"{Folder}/tour_list.tres");
        Inn = GD.Load<InnData>($"{Folder}/inn.tres");
        Strength = GD.Load<SkillData>($"{Folder}/skills/strength.tres");
    }

    /// <summary>Every resource in a folder, by file name without extension.</summary>
    static Dictionary<string, T> LoadAll<T>(string folder) where T : Resource
    {
        var all = new Dictionary<string, T>();
        foreach (var file in DirAccess.GetFilesAt($"{Folder}/{folder}"))
        {
            var name = file.TrimSuffix(".remap"); // exported games list converted resources as .remap
            if (!name.EndsWith(".tres")) continue;
            all[name.TrimSuffix(".tres")] = GD.Load<T>($"{Folder}/{folder}/{name}");
        }
        return all;
    }

    public static JsonNode LoadMap(int id) => J.Load($"res://data/maps/Map{id:000}.json");

    /// <summary>The player-facing name of where a map is: its own display name, or the nearest parent
    /// map's (a shop inside JRPG Town is "JRPG Town"); empty if no map above it has one.</summary>
    public static string AreaName(int mapId)
    {
        for (int id = mapId, guard = 0; id > 0 && guard < 100; guard++)
        {
            if (!FileAccess.FileExists($"res://data/maps/Map{id:000}.json")) break;
            var map = LoadMap(id);
            if (map.Str("display_name") is { Length: > 0 } name) return name;
            id = map.Int("parent_id");
        }
        return "";
    }

    public ActorData? Actor(int id) => Actors.GetValueOrDefault(id);
    public ItemData? Item(string key) => Items.GetValueOrDefault(key);
    public string Currency => System.Currency;

    /// <summary>An actor's id from its name or id; 0 if none.</summary>
    public int FindActor(string nameOrId)
    {
        if (int.TryParse(nameOrId, out int id)) return Actors.ContainsKey(id) ? id : 0;
        string k = Keys.Normalize(nameOrId);
        return Actors.Values.FirstOrDefault(a => Keys.Normalize(a.Name) == k)?.Id ?? 0;
    }

    /// <summary>An item's key from its key or name; null if none.</summary>
    public string? FindItem(string nameOrKey)
    {
        if (Items.ContainsKey(nameOrKey)) return nameOrKey;
        string k = Keys.Normalize(nameOrKey);
        return Items.FirstOrDefault(kv => Keys.Normalize(kv.Value.Name) == k).Key;
    }

    /// <summary>A map's id from its name or id; 0 if none.</summary>
    public int FindMap(string nameOrId)
    {
        if (int.TryParse(nameOrId, out int id)) return id;
        string k = Keys.Normalize(nameOrId);
        return System.Maps.FirstOrDefault(kv => Keys.Normalize(kv.Value) == k).Key;
    }
}
