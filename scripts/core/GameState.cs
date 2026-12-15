using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using Godot;

namespace JRPGTour;

/// <summary>An actor's runtime state (RPG Maker's Game_Actor, trimmed to what the map needs so far).</summary>
public class GameActor
{
    public int Id;
    public string Name = "";
    public int ClassId;
    public int Level;
    public int Hp, Mp;
    public string CharacterName = "";
    public int CharacterIndex;
    public string FaceName = "";
    public int FaceIndex;

    [JsonConstructor]
    public GameActor() { }

    public GameActor(int id)
    {
        var a = Database.I.Actor(id)!;
        Id = id;
        Name = a.Str("name");
        ClassId = a.Int("class_id");
        Level = a.Int("initial_level");
        CharacterName = a.Str("character_name");
        CharacterIndex = a.Int("character_index");
        FaceName = a.Str("face_name");
        FaceIndex = a.Int("face_index");
        RecoverAll();
    }

    /// <summary>Base parameter from the class curve: 0 MHP, 1 MMP, 2 ATK, 3 DEF, 4 MAT, 5 MDF, 6 AGI, 7 LUK.</summary>
    public int Param(int id)
    {
        var cls = Database.I.Classes[ClassId];
        return cls?["params"] is { } table ? table.TableAt(id, Level) : 1;
    }

    [JsonIgnore] public int Mhp => Math.Max(1, Param(0));
    [JsonIgnore] public int Mmp => Math.Max(0, Param(1));
    public void RecoverAll() { Hp = Mhp; Mp = Mmp; }
}

/// <summary>
/// Autoload "State": switches, variables, self switches, party and inventory
/// (RPG Maker's $game_switches, $game_variables, $game_party...).
/// </summary>
public partial class GameState : Node
{
    public static GameState I { get; private set; } = null!;

    readonly Dictionary<int, bool> _switches = new();
    readonly Dictionary<int, int> _variables = new();
    readonly Dictionary<string, bool> _flags = new();
    readonly Dictionary<string, int> _counters = new();
    readonly HashSet<string> _selfSwitches = new();
    readonly Dictionary<int, GameActor> _actors = new();

    public List<int> Party { get; } = new();
    public Dictionary<int, int> Items { get; } = new();
    public Dictionary<int, int> Weapons { get; } = new();
    public Dictionary<int, int> Armors { get; } = new();
    public int Gold { get; set; }
    public int Steps { get; set; }
    public int SaveCount { get; set; }
    public bool SaveDisabled { get; set; }
    public bool MenuDisabled { get; set; }
    /// <summary>Frames spent in-game (60 per second), for the save file playtime.</summary>
    public long PlaytimeFrames { get; set; }

    /// <summary>Set when anything that affects event page conditions changed (RPG Maker's need_refresh).</summary>
    public bool NeedRefresh { get; set; }

    public override void _EnterTree() => I = this;

    public void NewGame()
    {
        _switches.Clear();
        _variables.Clear();
        _flags.Clear();
        _counters.Clear();
        _selfSwitches.Clear();
        _actors.Clear();
        Party.Clear();
        Items.Clear();
        Weapons.Clear();
        Armors.Clear();
        Gold = 0;
        Steps = 0;
        SaveCount = 0;
        SaveDisabled = false;
        MenuDisabled = false;
        PlaytimeFrames = 0;
        foreach (var id in Database.I.System["party_members"].Items())
            AddActor(id.Int());
        NeedRefresh = true;
    }

    public bool GetSwitch(int id) => _switches.TryGetValue(id, out var v) && v;
    public void SetSwitch(int id, bool value) { _switches[id] = value; NeedRefresh = true; }

    /// <summary>Named story flags and counters set by scene files (see GameApi.Flag / Counter).</summary>
    public bool GetFlag(string name) => _flags.TryGetValue(Keys.Normalize(name), out var v) && v;
    public void SetFlag(string name, bool value) { _flags[Keys.Normalize(name)] = value; NeedRefresh = true; }
    public int GetCounter(string name) => _counters.TryGetValue(Keys.Normalize(name), out var v) ? v : 0;
    public void SetCounter(string name, int value) { _counters[Keys.Normalize(name)] = value; NeedRefresh = true; }

    public int GetVariable(int id) => _variables.TryGetValue(id, out var v) ? v : 0;
    public void SetVariable(int id, int value) { _variables[id] = value; NeedRefresh = true; }

    static string SelfKey(int mapId, int eventId, string ch) => $"{mapId}:{eventId}:{ch}";
    public bool GetSelfSwitch(int mapId, int eventId, string ch) => _selfSwitches.Contains(SelfKey(mapId, eventId, ch));

    public void SetSelfSwitch(int mapId, int eventId, string ch, bool value)
    {
        if (value) _selfSwitches.Add(SelfKey(mapId, eventId, ch));
        else _selfSwitches.Remove(SelfKey(mapId, eventId, ch));
        NeedRefresh = true;
    }

    public GameActor Actor(int id)
    {
        if (!_actors.TryGetValue(id, out var a))
            _actors[id] = a = new GameActor(id);
        return a;
    }

    public IEnumerable<GameActor> Members => Party.Select(Actor);
    public GameActor? Leader => Party.Count > 0 ? Actor(Party[0]) : null;

    public void AddActor(int id)
    {
        if (!Party.Contains(id)) Party.Add(id);
        NeedRefresh = true;
    }

    public void RemoveActor(int id)
    {
        Party.Remove(id);
        NeedRefresh = true;
    }

    public static int ItemCount(Dictionary<int, int> bag, int id) => bag.TryGetValue(id, out var n) ? n : 0;

    public static void GainItem(Dictionary<int, int> bag, int id, int amount)
    {
        bag[id] = Math.Clamp(ItemCount(bag, id) + amount, 0, 99);
        if (bag[id] == 0) bag.Remove(id);
        I.NeedRefresh = true;
    }

    public void Capture(SaveData d)
    {
        d.Switches = new(_switches);
        d.Variables = new(_variables);
        d.Flags = new(_flags);
        d.Counters = new(_counters);
        d.SelfSwitches = _selfSwitches.ToList();
        d.Actors = _actors.Values.ToList();
        d.Party = Party.ToList();
        d.Items = new(Items);
        d.Weapons = new(Weapons);
        d.Armors = new(Armors);
        d.Gold = Gold;
        d.Steps = Steps;
        d.SaveCount = SaveCount;
        d.SaveDisabled = SaveDisabled;
        d.MenuDisabled = MenuDisabled;
        d.PlaytimeFrames = PlaytimeFrames;
    }

    public void Restore(SaveData d)
    {
        NewGame();
        Party.Clear();
        foreach (var (k, v) in d.Switches) _switches[k] = v;
        foreach (var (k, v) in d.Variables) _variables[k] = v;
        foreach (var (k, v) in d.Flags) _flags[k] = v;
        foreach (var (k, v) in d.Counters) _counters[k] = v;
        foreach (var k in d.SelfSwitches) _selfSwitches.Add(k);
        foreach (var a in d.Actors) _actors[a.Id] = a;
        Party.AddRange(d.Party);
        foreach (var (k, v) in d.Items) Items[k] = v;
        foreach (var (k, v) in d.Weapons) Weapons[k] = v;
        foreach (var (k, v) in d.Armors) Armors[k] = v;
        Gold = d.Gold;
        Steps = d.Steps;
        SaveCount = d.SaveCount;
        SaveDisabled = d.SaveDisabled;
        MenuDisabled = d.MenuDisabled;
        PlaytimeFrames = d.PlaytimeFrames;
        NeedRefresh = true;
    }

    public void GainGold(int amount) => Gold = Math.Clamp(Gold + amount, 0, 99_999_999);
}
