using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using DialogueManagerRuntime;
using Godot;

namespace JRPGTour;

/// <summary>
/// The game API that .dialogue scene files call into (autoload "Game"). Every public method here can be
/// used from a scene with "do", or inside conditions and {{ }}:
///
///   do GiveItem("Coffee")
///   if Flag("did_pet_chrono")
///   do Move("player", "up 2, face left")
///
/// Names are looked up in the database (case, spaces and underscores don't matter), so scenes never
/// carry raw ids. This class holds no dialogue: every line comes from the .dialogue files.
/// </summary>
public partial class GameApi : Node
{
    public static GameApi I { get; private set; } = null!;

    Main? _main;
    Main M => _main ?? throw new InvalidOperationException("GameApi used before the game started");

    /// <summary>True while a scene is running; the player can't act.</summary>
    public bool SceneRunning { get; private set; }

    /// <summary>The map event that started the current scene (for "this"); 0 if none.</summary>
    int _sceneEventId;

    public override void _EnterTree() => I = this;

    internal void Attach(Main main)
    {
        _main = main;
        DialogueManager.Mutated += _ => { if (SceneRunning) M.Message.Close(); };
    }

    // ================================================================== flags and counters

    /// <summary>A story flag. Names that match an existing switch (e.g. "DidPetChrono") use that switch,
    /// so map event pages keyed on it keep working; any other name is a new flag.</summary>
    public bool Flag(string name)
    {
        int id = Keys.Find(Database.I.System["switches"], name);
        return id > 0 ? GameState.I.GetSwitch(id) : GameState.I.GetFlag(name);
    }

    public void SetFlag(string name, bool value = true)
    {
        int id = Keys.Find(Database.I.System["switches"], name);
        if (id > 0) GameState.I.SetSwitch(id, value);
        else GameState.I.SetFlag(name, value);
    }

    public void ClearFlag(string name) => SetFlag(name, false);

    /// <summary>A story number. Names that match an existing variable use it; others are new counters.</summary>
    public int Counter(string name)
    {
        int id = Keys.Find(Database.I.System["variables"], name);
        return id > 0 ? GameState.I.GetVariable(id) : GameState.I.GetCounter(name);
    }

    public void SetCounter(string name, int value)
    {
        int id = Keys.Find(Database.I.System["variables"], name);
        if (id > 0) GameState.I.SetVariable(id, value);
        else GameState.I.SetCounter(name, value);
    }

    public void AddCounter(string name, int amount = 1) => SetCounter(name, Counter(name) + amount);

    /// <summary>A flag that belongs to the event running this scene (RPG Maker's self switch A-D).</summary>
    public bool SelfFlag(string letter = "A") =>
        _sceneEventId > 0 && M.Map != null && GameState.I.GetSelfSwitch(M.Map.MapId, _sceneEventId, letter.ToUpperInvariant());

    public void SetSelfFlag(string letter = "A", bool value = true)
    {
        if (_sceneEventId > 0 && M.Map != null)
            GameState.I.SetSelfSwitch(M.Map.MapId, _sceneEventId, letter.ToUpperInvariant(), value);
    }

    // ================================================================== items and Bits

    public void GiveItem(string name, int amount = 1)
    {
        var (bag, id) = FindItem(name);
        if (id > 0) GameState.GainItem(bag, id, amount);
    }

    public void TakeItem(string name, int amount = 1) => GiveItem(name, -amount);

    public bool HasItem(string name) => ItemCount(name) > 0;

    public int ItemCount(string name)
    {
        var (bag, id) = FindItem(name);
        return id > 0 ? GameState.ItemCount(bag, id) : 0;
    }

    /// <summary>Items, then weapons, then armour, by name.</summary>
    (Dictionary<int, int> bag, int id) FindItem(string name)
    {
        var s = GameState.I;
        int id = Keys.Find(Database.I.Items, name);
        if (id > 0) return (s.Items, id);
        id = Keys.Find(Database.I.Weapons, name);
        if (id > 0) return (s.Weapons, id);
        id = Keys.Find(Database.I.Armors, name);
        if (id > 0) return (s.Armors, id);
        GD.PushError($"Scene: no item, weapon or armour called \"{name}\"");
        return (s.Items, 0);
    }

    public int Bits() => GameState.I.Gold;
    public void GiveBits(int amount) => GameState.I.GainGold(amount);
    public void TakeBits(int amount) => GameState.I.GainGold(-amount);

    // ================================================================== party

    public void JoinParty(string actor, bool fullHeal = true)
    {
        int id = ActorId(actor);
        if (id == 0) return;
        if (fullHeal) GameState.I.Actor(id).RecoverAll();
        GameState.I.AddActor(id);
        _main?.Map?.Player.RefreshFromParty();
    }

    public void LeaveParty(string actor)
    {
        int id = ActorId(actor);
        if (id == 0) return;
        GameState.I.RemoveActor(id);
        _main?.Map?.Player.RefreshFromParty();
    }

    public bool InParty(string actor)
    {
        int id = ActorId(actor);
        return id > 0 && GameState.I.Party.Contains(id);
    }

    static int ActorId(string actor)
    {
        int id = Keys.Find(Database.I.Actors, actor);
        if (id == 0) GD.PushError($"Scene: no actor called \"{actor}\"");
        return id;
    }

    // ================================================================== characters on the map

    /// <summary>
    /// Runs a move route on "player", "this" (the event running the scene) or an event by name.
    /// Steps are comma-separated: "up", "down 3", "face left", "turn toward player", "toward player",
    /// "away from player", "jump 1 0", "wait 0.5", "speed 3", "through on", "hide", "show".
    /// </summary>
    public async Task Move(string who, string route, bool wait = true)
    {
        var c = Who(who);
        if (c == null) return;
        c.ForceMoveRoute(ParseRoute(route));
        if (wait)
            while (GodotObject.IsInstanceValid(c) && c.IsRouteForced)
                await M.NextFrame();
    }

    public void Face(string who, string direction)
    {
        int d = Keys.Direction(direction);
        if (d > 0) Who(who)?.SetDirection(d);
    }

    /// <summary>Instantly places a character on a tile, optionally facing a direction.</summary>
    public void Place(string who, int x, int y, string facing = "")
    {
        var c = Who(who);
        if (c == null) return;
        c.MoveTo(x, y);
        int d = Keys.Direction(facing);
        if (d > 0) c.SetDirection(d);
    }

    /// <summary>Removes the event running this scene (or a named one) until the map reloads.</summary>
    public void Remove(string who = "this")
    {
        if (Who(who) is MapEvent e) e.Erase();
    }

    static readonly string[] BalloonNames =
        { "", "exclamation", "question", "music", "heart", "anger", "sweat", "cobweb", "silence", "idea", "zzz" };

    /// <summary>Balloon icon over a character: exclamation, question, music, heart, anger, sweat, cobweb,
    /// silence, idea, zzz.</summary>
    public async Task Balloon(string who, string kind, bool wait = true)
    {
        var c = Who(who);
        int id = Array.FindIndex(BalloonNames, n => n == Keys.Normalize(kind));
        if (c == null || id <= 0)
        {
            if (id <= 0) GD.PushError($"Scene: unknown balloon \"{kind}\"");
            return;
        }
        var balloon = M.ShowBalloon(c, id);
        if (wait)
            while (GodotObject.IsInstanceValid(balloon))
                await M.NextFrame();
    }

    Character? Who(string who)
    {
        var map = M.Map;
        if (map == null) return null;
        string k = Keys.Normalize(who);
        if (k is "player" or "cracen" or "") return map.Player;
        if (k == "this") return map.Event(_sceneEventId);
        var e = map.Events.FirstOrDefault(ev => Keys.Normalize(ev.EventName) == k);
        if (e == null) GD.PushError($"Scene: no character called \"{who}\" on map {map.MapId}");
        return e;
    }

    static JsonObject ParseRoute(string route)
    {
        var list = new JsonArray();
        void Add(int code, params JsonNode?[] p) => list.Add(new JsonObject { ["code"] = code, ["parameters"] = new JsonArray(p) });

        foreach (var raw in route.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var w = raw.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            int Num(int i, int fallback) => w.Length > i && int.TryParse(w[i], out int n) ? n : fallback;
            int dir = Keys.Direction(w[0]);
            if (dir > 0)
            {
                for (int i = 0; i < Num(1, 1); i++) Add(dir / 2); // 2→1 down, 4→2 left, 6→3 right, 8→4 up
                continue;
            }
            switch (w[0])
            {
                case "face" or "turn":
                    if (raw.Contains("toward")) Add(25);
                    else if (raw.Contains("away")) Add(26);
                    else if (Keys.Direction(w[^1]) is var d && d > 0) Add(15 + d / 2); // 16 down, 17 left, 18 right, 19 up
                    else GD.PushError($"Scene: unknown move step \"{raw}\"");
                    break;
                case "toward": Add(10); break;
                case "away": Add(11); break;
                case "forward": for (int i = 0; i < Num(1, 1); i++) Add(12); break;
                case "jump": Add(14, Num(1, 0), Num(2, 0)); break;
                case "wait":
                    float secs = w.Length > 1 && float.TryParse(w[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var s) ? s : 0.25f;
                    Add(15, Mathf.Max(1, Mathf.RoundToInt(secs * 60)));
                    break;
                case "speed": Add(29, Num(1, 4)); break;
                case "through": Add(w.Length > 1 && w[1] == "off" ? 38 : 37); break;
                case "hide": Add(39); break;
                case "show": Add(40); break;
                default: GD.PushError($"Scene: unknown move step \"{raw}\""); break;
            }
        }
        Add(0);
        return new JsonObject { ["list"] = list, ["repeat"] = false, ["skippable"] = true, ["wait"] = true };
    }

    // ================================================================== timing and screen

    public async Task Wait(float seconds)
    {
        int frames = Mathf.Max(1, Mathf.RoundToInt(seconds * 60));
        for (int i = 0; i < frames; i++) await M.NextFrame();
    }

    public Task FadeOut(float seconds = 0.5f) => M.FadeTo(1f, Frames(seconds));
    public Task FadeIn(float seconds = 0.5f) => M.FadeTo(0f, Frames(seconds));

    public void Flash(string color = "white", float seconds = 0.5f)
    {
        var c = Color.FromString(color, Colors.White);
        c.A = 0.67f;
        M.FlashScreen(c, Frames(seconds));
    }

    public void Shake(int power = 5, int speed = 5, float seconds = 0.5f) => M.Shake(power, speed, Frames(seconds));

    static int Frames(float seconds) => Mathf.Max(1, Mathf.RoundToInt(seconds * 60));

    // ================================================================== pictures

    /// <summary>Shows Graphics/Pictures/&lt;name&gt; in slot 1-100, top-left at (x, y).</summary>
    public void ShowPicture(int slot, string name, float x = 0, float y = 0, int opacity = 255) =>
        M.Pictures.Show(slot, name, 0, x, y, 100, 100, opacity);

    public void ErasePicture(int slot) => M.Pictures.Erase(slot);

    // ================================================================== audio

    public void PlayMusic(string name, int volume = 100, int pitch = 100) => AudioManager.I.PlayBgm(Audio(name, volume, pitch));
    public void FadeOutMusic(float seconds = 1f) => AudioManager.I.FadeBgm(seconds);
    public void StopMusic() => AudioManager.I.StopBgm();
    public void PlayAmbience(string name, int volume = 100, int pitch = 100) => AudioManager.I.PlayBgs(Audio(name, volume, pitch));
    public void PlayFanfare(string name, int volume = 100, int pitch = 100) => AudioManager.I.PlayMe(Audio(name, volume, pitch));
    public void PlaySound(string name, int volume = 100, int pitch = 100) => AudioManager.I.PlaySe(Audio(name, volume, pitch));

    static JsonObject Audio(string name, int volume, int pitch) => new() { ["name"] = name, ["volume"] = volume, ["pitch"] = pitch };

    // ================================================================== maps, battles and system

    /// <summary>Moves the player to a map (by id or name) and tile. fade: black, white or none.</summary>
    public Task GoTo(string map, int x, int y, string facing = "", string fade = "black")
    {
        int id = Keys.Find(Database.I.MapInfos, map);
        if (id == 0)
        {
            GD.PushError($"Scene: no map called \"{map}\"");
            return Task.CompletedTask;
        }
        int fadeType = Keys.Normalize(fade) switch { "white" => 1, "none" => 2, _ => 0 };
        return M.Transfer(id, x, y, Keys.Direction(facing), fadeType);
    }

    /// <summary>Starts a battle and returns true on a win. Battles arrive in phase 2: until then every
    /// battle counts as a win, as the old event interpreter does.</summary>
    public Task<bool> StartBattle(string enemies, bool canEscape = true, bool canLose = false)
    {
        GD.PushWarning($"Scene: battle \"{enemies}\" skipped (battles are not built yet) - counted as a win.");
        return Task.FromResult(true);
    }

    public Task<bool> OpenSave() => M.OpenSaveScreen();
    public Task GameOver() => M.GameOver();
    public Task ReturnToTitle() => M.ReturnToTitle();
    public void SetMenuEnabled(bool enabled) => GameState.I.MenuDisabled = !enabled;
    public void SetSaveEnabled(bool enabled) => GameState.I.SaveDisabled = !enabled;

    // ================================================================== running scenes

    /// <summary>Runs a scene: res://dialogue/&lt;file&gt;.dialogue from "~ title".
    /// Scenes can also chain into another file with "do RunScene(...)".</summary>
    public async Task RunScene(string file, string title = "start", int eventId = 0)
    {
        var resource = GD.Load<Resource>($"res://dialogue/{file}.dialogue");
        if (resource == null)
        {
            GD.PushError($"Scene file not found: res://dialogue/{file}.dialogue");
            return;
        }
        bool nested = SceneRunning;
        int outerEvent = _sceneEventId;
        SceneRunning = true;
        if (eventId > 0 || !nested) _sceneEventId = eventId;
        var states = new Godot.Collections.Array<Variant> { this };
        try
        {
            var line = await DialogueManager.GetNextDialogueLine(resource, title, states);
            while (line != null)
            {
                string next = line.NextId;
                var portrait = Portraits.For(line);
                string text = line.Character != "" ? $"\\n<{line.Character}>{line.Text}" : line.Text;
                int position = line.GetTagValue("pos") switch { "top" => 0, "middle" => 1, _ => 2 };
                int background = line.GetTagValue("bg") switch { "dim" => 1, "none" => 2, _ => 0 };
                var allowed = line.Responses.Where(r => r.IsAllowed).ToList();
                if (allowed.Count > 0)
                {
                    int choice = await M.Message.Show(text, portrait.Face, portrait.Index, background, position,
                        allowed.Select(r => r.Text).ToArray(), cancelType: 0);
                    next = allowed[Math.Clamp(choice, 0, allowed.Count - 1)].NextId;
                    M.Message.Close();
                }
                else await M.Message.Show(text, portrait.Face, portrait.Index, background, position);
                line = await DialogueManager.GetNextDialogueLine(resource, next, states);
            }
        }
        catch (Exception e)
        {
            GD.PushError($"Scene {file} ~ {title} failed: {e}");
        }
        finally
        {
            if (!nested) _main?.Message.Close();
            _sceneEventId = outerEvent;
            SceneRunning = nested;
        }
    }
}
