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
    public int Level;
    /// <summary>EXP earned towards the next level.</summary>
    public int Exp;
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
        Name = a.Name;
        Level = a.InitialLevel;
        CharacterName = a.CharacterName;
        CharacterIndex = a.CharacterIndex;
        FaceName = a.FaceName;
        FaceIndex = a.FaceIndex;
        RecoverAll();
    }

    /// <summary>Item key worn in each slot (see EquipSlot), by slot name.</summary>
    public Dictionary<string, string> Equips = new();

    /// <summary>A stat at the current level, from the actor's growth plus what they're wearing
    /// (and, for Cracen, his Love of JRPGs).</summary>
    public int Param(Stat stat) => (Database.I.Actor(Id)?.StatAt(stat, Level) ?? 1)
        + Equips.Values.Sum(k => Database.I.Item(k)?.Bonus(stat) ?? 0)
        + (Id == CracenId ? LoveBonus(stat, GameState.I.LoveOfJrpgs) : 0);

    public const int CracenId = 1;

    /// <summary>Every 10 Love of JRPGs gives Cracen +2 ATK, +2 DEF and +10 HP (doc: Battle system).</summary>
    public static int LoveBonus(Stat stat, int love) => stat switch
    {
        Stat.MaxHp => love / 10 * 10,
        Stat.Atk or Stat.Def => love / 10 * 2,
        _ => 0,
    };

    public string? Equipped(EquipSlot slot) => Equips.GetValueOrDefault(slot.ToString());

    /// <summary>The actor's own skills, then any that what they're wearing gives them.</summary>
    [JsonIgnore]
    public List<SkillData> Skills => (Database.I.Actor(Id)?.Skills ?? new())
        .Concat(Equips.Values.Select(k => Database.I.Item(k)?.GrantsSkill).OfType<SkillData>())
        .Concat(Id == BattleRules.CronoId && GameApi.I.Flag("CronoStrength") ? new[] { Database.I.Strength } : Array.Empty<SkillData>()).ToList();

    /// <summary>Wears an item from the bag in its slot (null = take the slot off), putting what was there back in the bag.</summary>
    public void Equip(EquipSlot slot, string? key)
    {
        if (Equipped(slot) is { } old) GameState.I.GainItem(old, 1);
        Equips.Remove(slot.ToString());
        if (key != null)
        {
            GameState.I.GainItem(key, -1);
            Equips[slot.ToString()] = key;
        }
        Hp = Math.Min(Hp, Mhp);
        Mp = Math.Min(Mp, Mmp);
    }

    [JsonIgnore] public int Mhp => Math.Max(1, Param(Stat.MaxHp));
    [JsonIgnore] public int Mmp => Math.Max(0, Param(Stat.MaxMp));
    public void RecoverAll() { Hp = Mhp; Mp = Mmp; }

    /// <summary>Earns EXP and grows as many levels as it pays for, gaining the new HP and MP. True on a level up.</summary>
    public bool GainExp(int amount)
    {
        int before = Level, max = Database.I.Actor(Id)?.MaxLevel ?? 1;
        Exp += amount;
        while (Level < max && Exp >= BattleRules.ExpToNext(Level))
        {
            int hp = Mhp, mp = Mmp;
            Exp -= BattleRules.ExpToNext(Level);
            Level++;
            Hp += Mhp - hp;
            Mp += Mmp - mp;
        }
        if (Level >= max) Exp = 0;
        return Level > before;
    }
}

/// <summary>What Axelrod has done to one NPC: how many times they've backseated, and until when they're gone.</summary>
public record ModRecord
{
    public int Offences { get; set; }
    public bool Banned { get; set; }
    /// <summary>A timed-out NPC is back on the first map load after this much playtime (60 frames a second).</summary>
    public long BackAtFrames { get; set; }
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
    /// <summary>Items carried, by item key (the file name in data/database/items).</summary>
    public Dictionary<string, int> Items { get; } = new();
    public int Gold { get; set; }
    /// <summary>Cracen's follower count: viewers he has found, plus 1 per battle (doc: Battle system).</summary>
    public int Followers { get; set; }
    /// <summary>Cracen's Love of JRPGs: +1 per themed monster, +5 per List Dex game beaten.</summary>
    public int LoveOfJrpgs { get; set; }
    /// <summary>Tour game numbers beaten in battle: the JRPGRPG List Dex.</summary>
    public HashSet<int> Dex { get; } = new();
    /// <summary>Gag items already shown on a shop's gag shelf, by item file name.</summary>
    public HashSet<string> GagsSeen { get; } = new();
    /// <summary>Stat buffs waiting for the next battle (from Fidel's Mystery Stew and Spicy Wings); battles use them up.</summary>
    public List<Stat> NextBattleBuffs { get; } = new();
    /// <summary>NPCs Axelrod has timed out or banned for backseating, by event key (see EventKey).</summary>
    public Dictionary<string, ModRecord> Moderated { get; } = new();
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
        Gold = 0;
        Followers = 0;
        LoveOfJrpgs = 0;
        Dex.Clear();
        GagsSeen.Clear();
        NextBattleBuffs.Clear();
        Moderated.Clear();
        Steps = 0;
        SaveCount = 0;
        SaveDisabled = false;
        MenuDisabled = false;
        PlaytimeFrames = 0;
        foreach (var id in Database.I.System.StartingParty)
            AddActor(id);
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

    public static string EventKey(int mapId, int eventId) => $"{mapId}:{eventId}";

    /// <summary>True while an NPC is timed out or banned. Maps leave them out when they load.</summary>
    public bool IsModerated(int mapId, int eventId) => Moderated.TryGetValue(EventKey(mapId, eventId), out var r)
        && (r.Banned || PlaytimeFrames < r.BackAtFrames);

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

    public int ItemCount(string key) => Items.TryGetValue(key, out var n) ? n : 0;

    public void GainItem(string key, int amount)
    {
        Items[key] = Math.Clamp(ItemCount(key) + amount, 0, 99);
        if (Items[key] == 0) Items.Remove(key);
        NeedRefresh = true;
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
        d.Gold = Gold;
        d.Followers = Followers;
        d.LoveOfJrpgs = LoveOfJrpgs;
        d.Dex = Dex.Order().ToList();
        d.GagsSeen = GagsSeen.Order().ToList();
        d.NextBattleBuffs = NextBattleBuffs.ToList();
        d.Moderated = Moderated.ToDictionary(kv => kv.Key, kv => kv.Value with { });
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
        Gold = d.Gold;
        Followers = d.Followers;
        LoveOfJrpgs = d.LoveOfJrpgs;
        Dex.UnionWith(d.Dex);
        GagsSeen.UnionWith(d.GagsSeen);
        NextBattleBuffs.AddRange(d.NextBattleBuffs);
        foreach (var (k, v) in d.Moderated) Moderated[k] = v;
        Steps = d.Steps;
        SaveCount = d.SaveCount;
        SaveDisabled = d.SaveDisabled;
        MenuDisabled = d.MenuDisabled;
        PlaytimeFrames = d.PlaytimeFrames;
        // Saves from before the boulder: whoever has been to the big city got past it already, and what the rocks that
        // used to be there looked like is forgotten.
        bool past = GameApi.I.Flag("CityArrivalSeen") && !GameApi.I.Flag("BoulderMoved");
        if (past) GameApi.I.SetFlag("BoulderMoved");
        if (d.MapId == 1) d.Events.RemoveAll(e => e.Id == 10 && (past || e.TileId > 0));
        NeedRefresh = true;
    }

    public void GainGold(int amount) => Gold = Math.Clamp(Gold + amount, 0, 99_999_999);
}
