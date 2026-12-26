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
/// The game API that .dialogue scene files call into. Every public method here can be used from a scene
/// with "do", or inside conditions and {{ }}:
///
///   do GiveItem("Coffee")
///   if Flag("did_pet_crono")
///   do Move("player", "up 2, face left")
///
/// Names are looked up in the database (case, spaces and underscores don't matter), so scenes never
/// carry raw ids. This class holds no dialogue: every line comes from the .dialogue files.
///
/// The autoload ("Game") starts scenes. Each running scene gets its own GameApi object, which knows the
/// map event that started it ("this") and whether it runs in parallel with the player.
/// </summary>
public partial class GameApi : Node
{
    public static GameApi I { get; private set; } = null!;

    static Main? _main;
    static Main M => _main ?? throw new InvalidOperationException("GameApi used before the game started");
    static int _blockingScenes;

    /// <summary>True while a (non-parallel) scene is running; the player can't act.</summary>
    public static bool SceneRunning => _blockingScenes > 0;

    int _eventId;
    bool _parallel;
    bool _showedMessage;   // this scene's text is in the message window

    public override void _EnterTree()
    {
        if (I == null || !IsInstanceValid(I)) I = this;
    }

    internal static void Attach(Main main) => _main = main;

    /// <summary>
    /// Every command closes an open message window first, the way RPG Maker closes it when the next
    /// event command isn't more text. A parallel scene only closes its own text, never a window another
    /// scene has open.
    /// </summary>
    void Cmd()
    {
        if (!_parallel || _showedMessage) _main?.Message.Close();
        _showedMessage = false;
    }

    // ================================================================== flags and counters

    /// <summary>A story flag. Names that match an existing switch (e.g. "DidPetCrono") use that switch,
    /// so map event pages keyed on it keep working; any other name is a new flag.</summary>
    public bool Flag(string name)
    {
        Cmd();
        int id = Keys.Find(Database.I.System.Flags, name);
        return id > 0 ? GameState.I.GetSwitch(id) : GameState.I.GetFlag(name);
    }

    public void SetFlag(string name, bool value = true)
    {
        Cmd();
        int id = Keys.Find(Database.I.System.Flags, name);
        if (id > 0) GameState.I.SetSwitch(id, value);
        else GameState.I.SetFlag(name, value);
    }

    public void ClearFlag(string name) => SetFlag(name, false);

    /// <summary>A story number. Names that match an existing variable use it; others are new counters.</summary>
    public int Counter(string name)
    {
        Cmd();
        int id = Keys.Find(Database.I.System.Counters, name);
        return id > 0 ? GameState.I.GetVariable(id) : GameState.I.GetCounter(name);
    }

    public void SetCounter(string name, int value)
    {
        Cmd();
        int id = Keys.Find(Database.I.System.Counters, name);
        if (id > 0) GameState.I.SetVariable(id, Math.Clamp(value, -99_999_999, 99_999_999));
        else GameState.I.SetCounter(name, value);
    }

    public void AddCounter(string name, int amount = 1) => SetCounter(name, Counter(name) + amount);

    /// <summary>A flag that belongs to the event running this scene (RPG Maker's self switch A-D).</summary>
    public bool SelfFlag(string letter = "A")
    {
        Cmd();
        return _eventId > 0 && _main?.Map != null && GameState.I.GetSelfSwitch(M.Map!.MapId, _eventId, letter.ToUpperInvariant());
    }

    public void SetSelfFlag(string letter = "A", bool value = true)
    {
        Cmd();
        if (_eventId > 0 && _main?.Map != null)
            GameState.I.SetSelfSwitch(M.Map!.MapId, _eventId, letter.ToUpperInvariant(), value);
    }

    // ================================================================== items and Bits

    public void GiveItem(string name, int amount = 1)
    {
        Cmd();
        var key = FindItem(name);
        if (key != null) GameState.I.GainItem(key, amount);
    }

    public void TakeItem(string name, int amount = 1) => GiveItem(name, -amount);

    public bool HasItem(string name) => ItemCount(name) > 0;

    public int ItemCount(string name)
    {
        Cmd();
        var key = FindItem(name);
        return key != null ? GameState.I.ItemCount(key) : 0;
    }

    static string? FindItem(string name)
    {
        var key = Database.I.FindItem(name);
        if (key == null) GD.PushError($"Scene: no item called \"{name}\"");
        return key;
    }

    public int Bits() { Cmd(); return GameState.I.Gold; }
    public void GiveBits(int amount) { Cmd(); GameState.I.GainGold(amount); }
    public void TakeBits(int amount) => GiveBits(-amount);

    /// <summary>Cracen's follower count (see Battle system in the doc).</summary>
    public int Followers() { Cmd(); return GameState.I.Followers; }
    public void GiveFollowers(int amount) { Cmd(); GameState.I.Followers = Math.Max(0, GameState.I.Followers + amount); }

    // The viewers who picked the tour's games (dialogue/viewers.dialogue), by their name on the tour sheet.
    /// <summary>How many of a viewer's picks are in the Dex that they haven't followed Cracen for yet.</summary>
    public int NewPicks(string viewer) { Cmd(); return Viewers.New(viewer).Count; }
    /// <summary>The name of the latest of those games, for lines like {{NewPick("Psychorider")}}.</summary>
    public string NewPick(string viewer) { Cmd(); return Viewers.New(viewer).LastOrDefault()?.Name ?? ""; }
    public bool Following(string viewer) { Cmd(); return Viewers.Following(viewer); }
    /// <summary>The viewer follows Cracen for each new pick. FollowersGained() then says how many followers that was.</summary>
    public void Follow(string viewer) { Cmd(); _gained = Viewers.Follow(viewer); }
    public int FollowersGained() { Cmd(); return _gained; }
    int _gained;

    /// <summary>Marks a tour game (by number or name) beaten in the JRPGRPG List Dex.</summary>
    public void AddToDex(string game)
    {
        Cmd();
        var g = FindGame(game);
        if (g != null) GameState.I.Dex.Add(g.Number);
    }

    public bool InDex(string game) { Cmd(); return FindGame(game) is { } g && GameState.I.Dex.Contains(g.Number); }

    public int DexCount() { Cmd(); return GameState.I.Dex.Count; }

    static TourGame? FindGame(string game)
    {
        var tour = Database.I.Tour.Games;
        var g = int.TryParse(game, out int n) ? tour.FirstOrDefault(t => t.Number == n)
            : tour.FirstOrDefault(t => Keys.Normalize(t.Name) == Keys.Normalize(game));
        if (g == null) GD.PushError($"Scene: no tour game \"{game}\"");
        return g;
    }

    /// <summary>Cracen's Love of JRPGs; every 10 raises his ATK, DEF and HP.</summary>
    public int Love() { Cmd(); return GameState.I.LoveOfJrpgs; }
    public void GiveLove(int amount) { Cmd(); GameState.I.LoveOfJrpgs = Math.Max(0, GameState.I.LoveOfJrpgs + amount); }

    // ================================================================== party

    public void JoinParty(string actor, bool fullHeal = true)
    {
        Cmd();
        int id = ActorId(actor);
        if (id == 0) return;
        if (fullHeal) GameState.I.Actor(id).RecoverAll();
        GameState.I.AddActor(id);
        _main?.Map?.Player.RefreshFromParty();
    }

    /// <summary>Raises a new member to the level of the party's highest (Cracen doesn't count: he has no levels), healed.</summary>
    public void CatchUp(string actor)
    {
        Cmd();
        int id = ActorId(actor);
        if (id == 0) return;
        var a = GameState.I.Actor(id);
        a.Level = Math.Max(a.Level, GameState.I.Members.Where(m => m.Id != GameActor.CracenId).Select(m => m.Level).DefaultIfEmpty(1).Max());
        a.RecoverAll();
    }

    /// <summary>Whether Miza_Waltz's three channels in the sewers are all dry.</summary>
    public bool SewerDrained() { Cmd(); return SewerPump.AllDrained; }

    public void LeaveParty(string actor)
    {
        Cmd();
        int id = ActorId(actor);
        if (id == 0) return;
        GameState.I.RemoveActor(id);
        _main?.Map?.Player.RefreshFromParty();
    }

    public bool InParty(string actor)
    {
        Cmd();
        int id = ActorId(actor);
        return id > 0 && GameState.I.Party.Contains(id);
    }

    /// <summary>Restores HP and MP for the whole party.</summary>
    public void HealParty()
    {
        Cmd();
        foreach (var a in GameState.I.Members.ToList()) a.RecoverAll();
    }

    /// <summary>Takes HP from everyone in the party. Nobody drops below 1 HP unless canKill.</summary>
    public void HurtParty(int amount, bool canKill = false)
    {
        Cmd();
        foreach (var a in GameState.I.Members.ToList())
            a.Hp = Math.Clamp(a.Hp - amount, canKill ? 0 : 1, a.Mhp);
    }

    static int ActorId(string actor)
    {
        int id = Database.I.FindActor(actor);
        if (id == 0) GD.PushError($"Scene: no actor called \"{actor}\"");
        return id;
    }

    // ================================================================== characters on the map

    /// <summary>
    /// Runs a move route on "player", "this" (the event running the scene) or an event by name.
    /// Steps are comma-separated: "up", "down 3", "forward", "back", "face left", "face toward player",
    /// "face away from player", "toward player", "away from player", "jump 1 0", "wait 0.5", "speed 3",
    /// "through on", "through off", "hide", "show", "graphic Actor1 2", "graphic none".
    /// skippable: skip a step that's blocked instead of waiting for the way to clear.
    /// </summary>
    public async Task Move(string who, string route, bool wait = true, bool skippable = false)
    {
        Cmd();
        var c = Who(who);
        if (c == null) return;
        c.ForceMoveRoute(ParseRoute(route, skippable));
        if (wait)
            while (IsInstanceValid(c) && c.IsRouteForced)
                await M.NextFrame();
    }

    public void Face(string who, string direction)
    {
        Cmd();
        int d = Keys.Direction(direction);
        if (d > 0) Who(who)?.SetDirection(d);
    }

    /// <summary>Instantly places a character on a tile, optionally facing a direction.</summary>
    public void Place(string who, int x, int y, string facing = "")
    {
        Cmd();
        var c = Who(who);
        if (c == null) return;
        c.MoveTo(x, y);
        int d = Keys.Direction(facing);
        if (d > 0) c.SetDirection(d);
    }

    /// <summary>Removes the event running this scene (or a named one) until the map reloads.</summary>
    public void Remove(string who = "this")
    {
        Cmd();
        if (Who(who) is MapEvent e) e.Erase();
    }

    public void HidePlayer() { Cmd(); if (_main?.Map != null) M.Map!.Player.Transparent = true; }
    public void ShowPlayer() { Cmd(); if (_main?.Map != null) M.Map!.Player.Transparent = false; }

    static readonly string[] BalloonNames =
        { "", "exclamation", "question", "music", "heart", "anger", "sweat", "cobweb", "silence", "idea", "zzz", "sad" };

    /// <summary>Balloon icon over a character: exclamation, question, music, heart, anger, sweat, cobweb,
    /// silence, idea, zzz, sad.</summary>
    public async Task Balloon(string who, string kind, bool wait = true)
    {
        Cmd();
        var c = Who(who);
        int id = Array.IndexOf(BalloonNames, Keys.Normalize(kind));
        if (id <= 0) GD.PushError($"Scene: unknown balloon \"{kind}\"");
        if (c == null || id <= 0) return;
        var balloon = M.ShowBalloon(c, id);
        if (wait)
            while (IsInstanceValid(balloon))
                await M.NextFrame();
    }

    // ================================================================== crowds: events whose names start the same

    static System.Collections.Generic.List<MapEvent> CrowdOf(string crowd) =>
        M.Map!.Events.Where(e => e.HasPage && Keys.Normalize(e.EventName).StartsWith(Keys.Normalize(crowd))).ToList();

    Character? _hadFloor;

    /// <summary>Someone in a crowd speaks up: the camera goes to them, they hop and face whoever spoke before, the rest
    /// of the crowd turns to look, and that many of the others, picked at random, show whether they agree.
    /// TakeFloor("Cult7", "Cult") for the events called Cult1, Cult2 and so on.</summary>
    public async Task TakeFloor(string speaker, string crowd, int reactions = 6)
    {
        Cmd();
        if (Who(speaker) is not { } c) return;
        var others = CrowdOf(crowd).Where(e => e != c).ToList();
        foreach (var e in others) e.TurnToward(c);
        if (_hadFloor != null && _hadFloor != c && IsInstanceValid(_hadFloor)) c.TurnToward(_hadFloor);
        _hadFloor = c;
        var pan = M.PanCamera(new Vector2(c.X * 32 + 16, (c.Y + 1) * 32 + 16), Frames(0.45f));
        c.Jump(0, 0);
        foreach (var e in others.OrderBy(_ => GD.Randi()).Take(reactions)) React(e);
        await pan;
    }

    static readonly string[] Opinions = { "heart", "music", "exclamation", "idea", "anger", "sweat", "cobweb", "silence", "anger", "heart" };

    static async void React(MapEvent e)
    {
        for (int wait = (int)(GD.Randi() % 50); wait > 0; wait--) await M.NextFrame();
        if (IsInstanceValid(e)) M.ShowBalloon(e, Array.IndexOf(BalloonNames, Opinions[GD.Randi() % Opinions.Length]));
    }

    /// <summary>Move for a whole crowd at once.</summary>
    public async Task CrowdMove(string crowd, string route, bool wait = true)
    {
        Cmd();
        var all = CrowdOf(crowd);
        foreach (var e in all) e.ForceMoveRoute(ParseRoute(route, false));
        if (wait) while (all.Any(e => IsInstanceValid(e) && e.IsRouteForced)) await M.NextFrame();
    }

    /// <summary>Balloon for a whole crowd at once.</summary>
    public async Task CrowdBalloon(string crowd, string kind, bool wait = true)
    {
        Cmd();
        int id = Array.IndexOf(BalloonNames, Keys.Normalize(kind));
        if (id <= 0) { GD.PushError($"Scene: unknown balloon \"{kind}\""); return; }
        var balloons = CrowdOf(crowd).Select(e => M.ShowBalloon(e, id)).ToList();
        if (wait) while (balloons.Any(IsInstanceValid)) await M.NextFrame();
    }

    /// <summary>A crowd files out by a door below them, the nearest first: along to its column, down to it, and gone.
    /// They walk through anyone in the way.</summary>
    public async Task CrowdLeaves(string crowd, int x, int y)
    {
        Cmd();
        var all = CrowdOf(crowd).OrderByDescending(e => e.Y).ThenBy(e => Math.Abs(e.X - x)).ToList();
        for (int i = 0; i < all.Count; i++)
        {
            var e = all[i];
            string along = e.X == x ? "" : $"{(e.X < x ? "right" : "left")} {Math.Abs(e.X - x)}, ";
            e.ForceMoveRoute(ParseRoute(FormattableString.Invariant($"through on, speed 5, wait {0.05f + i * 0.14f:0.00}, {along}down {Math.Max(1, y - e.Y)}, hide"), false));
        }
        while (all.Any(e => IsInstanceValid(e) && e.IsRouteForced)) await M.NextFrame();
    }

    /// <summary>The number from 1 to 16 a member of the Cult of the Circle swears by. The same one every time.</summary>
    public int FavoriteNumber(string who = "this") { Cmd(); return Who(who) is MapEvent e ? Cult.Favorite(e) : 0; }

    Character? Who(string who)
    {
        var map = _main?.Map;
        if (map == null) return null;
        string k = Keys.Normalize(who);
        if (k is "player" or "cracen" or "") return map.Player;
        if (k == "this") return map.Event(_eventId);
        var e = map.Events.FirstOrDefault(ev => Keys.Normalize(ev.EventName) == k);
        if (e == null) GD.PushError($"Scene: no character called \"{who}\" on map {map.MapId}");
        return e;
    }

    static JsonObject ParseRoute(string route, bool skippable)
    {
        var list = new JsonArray();
        void Add(int code, params JsonNode?[] p) => list.Add(new JsonObject { ["code"] = code, ["parameters"] = new JsonArray(p) });

        foreach (var raw in route.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var w = raw.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            string first = w[0].ToLowerInvariant();
            int Num(int i, int fallback) => w.Length > i && int.TryParse(w[i], out int n) ? n : fallback;
            int dir = Keys.Direction(first);
            if (dir > 0)
            {
                for (int i = 0; i < Num(1, 1); i++) Add(dir / 2); // 2→1 down, 4→2 left, 6→3 right, 8→4 up
                continue;
            }
            string lower = raw.ToLowerInvariant();
            switch (first)
            {
                case "face" or "turn":
                    if (lower.Contains("toward")) Add(25);
                    else if (lower.Contains("away")) Add(26);
                    else if (Keys.Direction(w[^1]) is var d && d > 0) Add(15 + d / 2); // 16 down, 17 left, 18 right, 19 up
                    else GD.PushError($"Scene: unknown move step \"{raw}\"");
                    break;
                case "toward": Add(10); break;
                case "away": Add(11); break;
                case "forward": for (int i = 0; i < Num(1, 1); i++) Add(12); break;
                case "back": for (int i = 0; i < Num(1, 1); i++) Add(13); break;
                case "jump": Add(14, Num(1, 0), Num(2, 0)); break;
                case "wait":
                    float secs = w.Length > 1 && float.TryParse(w[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var s) ? s : 0.25f;
                    Add(15, Frames(secs));
                    break;
                case "speed": Add(29, Num(1, 4)); break;
                case "through": Add(w.Length > 1 && w[1].ToLowerInvariant() == "off" ? 38 : 37); break;
                case "hide": Add(39); break;
                case "show": Add(40); break;
                case "graphic":
                    if (w.Length < 2 || w[1].ToLowerInvariant() == "none") Add(41, "", 0);
                    else Add(41, w[1], Num(2, 0));
                    break;
                default: GD.PushError($"Scene: unknown move step \"{raw}\""); break;
            }
        }
        Add(0);
        return new JsonObject { ["list"] = list, ["repeat"] = false, ["skippable"] = skippable, ["wait"] = true };
    }

    // ================================================================== Axelrod: useless stats and backseating

    string _pickedStat = "";

    /// <summary>A number from this playthrough or a pointless fact, ready to show in a line: {{Stat("steps")}}.
    /// The names are listed in PlaythroughStats.</summary>
    public string Stat(string name) { Cmd(); return PlaythroughStats.Get(name, _main?.Map); }

    /// <summary>Picks one of a comma-separated list of stats at random, without repeats until all of them have come
    /// up (saved per who). PickedStat() is then its name.</summary>
    public void PickStat(string who, string names)
    {
        Cmd();
        _pickedStat = PlaythroughStats.Pick(who, names.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }

    public string PickedStat() { Cmd(); return _pickedStat; }

    /// <summary>How many times an NPC has been timed out or banned so far (0 = never).</summary>
    public int Offences(string who = "this")
    {
        Cmd();
        return Who(who) is MapEvent e && GameState.I.Moderated.TryGetValue(GameState.EventKey(e.Map.MapId, e.Id), out var r) ? r.Offences : 0;
    }

    /// <summary>Times an NPC out, or bans them for good on their second offence, and makes them vanish. A timed-out
    /// NPC is back once that many minutes of playtime have passed and the player enters the map again. Returns true
    /// for a ban. Only use it on NPCs whose tip the player can also get somewhere else.</summary>
    public async Task<bool> Moderate(string who = "this", float minutes = 10)
    {
        Cmd();
        if (Who(who) is not MapEvent e) return false;
        var s = GameState.I;
        string key = GameState.EventKey(e.Map.MapId, e.Id);
        if (!s.Moderated.TryGetValue(key, out var r)) s.Moderated[key] = r = new ModRecord();
        r.Offences++;
        r.Banned = r.Offences >= 2;
        r.BackAtFrames = s.PlaytimeFrames + (long)(minutes * 3600);
        PlaythroughStats.Add(r.Banned ? PlaythroughStats.Bans : PlaythroughStats.Timeouts);
        for (int i = 20; i >= 0; i--)
        {
            e.Opacity = 255 * i / 20;
            await M.NextFrame();
        }
        e.Erase();
        return r.Banned;
    }

    readonly Dictionary<string, (int x, int y, int direction, int speed)> _arrivedFrom = new();

    /// <summary>A character hurries over to stand next to another one: from where they are if that's on screen,
    /// otherwise from just off screen. They must be an event on this map. Leave sends them back.</summary>
    public async Task Arrive(string who, string to = "this")
    {
        Cmd();
        if (Who(who) is not { } c || Who(to) is not { } target) return;
        var map = M.Map!;
        _arrivedFrom[Keys.Normalize(who)] = (c.X, c.Y, c.Direction, c.MoveSpeed);
        // Searched outwards from the target, so the walk is the path found, backwards.
        var path = PathInView(map, c, target.X, target.Y, c.X, c.Y);
        if (path.Count > 1)
        {
            path.Reverse();
            path.RemoveAt(path.Count - 1); // the last tile is the target's own
            c.MoveTo(path[0].X, path[0].Y);
            await Walk(who, path, 5);
        }
        c.TurnToward(target);
    }

    /// <summary>Sends a character who came with Arrive back to where they were, walking off screen if that's where it is.</summary>
    public async Task Leave(string who)
    {
        Cmd();
        if (Who(who) is not { } c || !_arrivedFrom.Remove(Keys.Normalize(who), out var home)) return;
        var map = M.Map!;
        await Walk(who, PathInView(map, c, c.X, c.Y, home.x, home.y), 4);
        c.MoveTo(home.x, home.y);
        c.SetDirection(home.direction);
        c.MoveSpeed = home.speed;
    }

    /// <summary>The way from one tile towards another, as far as the first tile off screen. If there's no way there,
    /// the way to the nearest tile off screen.</summary>
    static List<Vector2I> PathInView(GameMap map, Character c, int x, int y, int toX, int toY)
    {
        var path = map.FindPath(c, x, y, (px, py) => px == toX && py == toY);
        if (path[^1] != new Vector2I(toX, toY)) path = map.FindPath(c, x, y, (px, py) => !map.IsOnScreen(px, py));
        int edge = path.FindIndex(t => !map.IsOnScreen(t.X, t.Y));
        return edge < 0 ? path : path.Take(edge + 1).ToList();
    }

    async Task Walk(string who, List<Vector2I> path, int speed)
    {
        if (path.Count < 2) return;
        var steps = path.Zip(path.Skip(1), (a, b) => b.X > a.X ? "right" : b.X < a.X ? "left" : b.Y > a.Y ? "down" : "up");
        // Through, so nobody wandering into the way can hold the scene up.
        await Move(who, $"through on, speed {speed}, {string.Join(", ", steps)}, through off");
    }

    // ================================================================== timing and screen

    public async Task Wait(float seconds)
    {
        Cmd();
        int frames = Frames(seconds);
        for (int i = 0; i < frames; i++) await M.NextFrame();
    }

    public Task FadeOut(float seconds = 0.5f) { Cmd(); return M.FadeTo(1f, Frames(seconds)); }
    public Task FadeIn(float seconds = 0.5f) { Cmd(); return M.FadeTo(0f, Frames(seconds)); }

    public void Flash(string color = "white", float seconds = 0.5f)
    {
        Cmd();
        var c = Color.FromString(color, Colors.White);
        c.A = 0.67f;
        M.FlashScreen(c, Frames(seconds));
    }

    /// <summary>Shakes the screen. With wait, the scene carries on once the shake is over.</summary>
    public async Task Shake(int power = 5, int speed = 5, float seconds = 0.5f, bool wait = false)
    {
        Cmd();
        M.Shake(power, speed, Frames(seconds));
        if (wait) await Wait(seconds);
    }

    static int Frames(float seconds) => Mathf.Max(1, Mathf.RoundToInt(seconds * 60));

    // ================================================================== camera and scenery

    /// <summary>Glides the camera to a tile (halves are fine) and leaves it there until PanBack.
    /// Write every number with a decimal point, PanTo(12.0, 6.5, 2.0): Dialogue Manager won't take 12 for one.</summary>
    public async Task PanTo(float x, float y, float seconds = 1f, bool wait = true)
    {
        Cmd();
        var pan = M.PanCamera(new Vector2(x * 32 + 16, y * 32 + 16), Frames(seconds));
        if (wait) await pan;
    }

    /// <summary>Glides the camera back to the player, who it then follows again.</summary>
    public async Task PanBack(float seconds = 1f, bool wait = true)
    {
        Cmd();
        var pan = M.PanCamera(null, Frames(seconds));
        if (wait) await pan;
    }

    /// <summary>Zooms the map to a percentage of its normal size. Zoom(100) puts it back.</summary>
    public async Task Zoom(int percent, float seconds = 1f, bool wait = true)
    {
        Cmd();
        var zoom = M.ZoomCamera(percent / 100f, Frames(seconds));
        if (wait) await zoom;
    }

    /// <summary>Cuts straight to a close-up of a tile, at a percentage of normal size, until CutBack.</summary>
    public void CutTo(float x, float y, int percent)
    {
        Cmd();
        _ = M.PanCamera(new Vector2(x * 32 + 16, y * 32 + 16), 0);
        _ = M.ZoomCamera(percent / 100f, 0);
    }

    /// <summary>Cuts back to the player at normal size.</summary>
    public void CutBack()
    {
        Cmd();
        _ = M.PanCamera(null, 0);
        _ = M.ZoomCamera(1, 0);
    }

    /// <summary>Dresses the map as somewhere else, at once: scenes/scenery/name.tscn covers its tiles and its events are
    /// hidden, but for the ones named in keep ("Crono, Deformed"). HideScenery() puts the map back.</summary>
    public void ShowScenery(string name, string keep = "") { Cmd(); M.Map?.ShowScenery(name, keep); }
    public void HideScenery() { Cmd(); M.Map?.HideScenery(); }

    // ================================================================== pictures

    /// <summary>Shows Graphics/Pictures/&lt;name&gt; in slot 1-100 at (x, y): its top-left corner, or its centre
    /// if centered. zoom is a percentage.</summary>
    public void ShowPicture(int slot, string name, float x = 0, float y = 0, int opacity = 255, int zoom = 100, bool centered = false)
    {
        Cmd();
        M.Pictures.Show(slot, name, centered ? 1 : 0, x, y, zoom, zoom, opacity);
    }

    public void ErasePicture(int slot) { Cmd(); M.Pictures.Erase(slot); }

    // ================================================================== audio

    public void PlayMusic(string name, int volume = 100, int pitch = 100) { Cmd(); AudioManager.I.PlayBgm(Audio(name, volume, pitch)); }
    public void FadeOutMusic(float seconds = 1f) { Cmd(); AudioManager.I.FadeBgm(seconds); }
    public void StopMusic() { Cmd(); AudioManager.I.StopBgm(); }
    public void PlayAmbience(string name, int volume = 100, int pitch = 100) { Cmd(); AudioManager.I.PlayBgs(Audio(name, volume, pitch)); }
    public void PlayFanfare(string name, int volume = 100, int pitch = 100) { Cmd(); AudioManager.I.PlayMe(Audio(name, volume, pitch)); }
    public void PlaySound(string name, int volume = 100, int pitch = 100) { Cmd(); AudioManager.I.PlaySe(Audio(name, volume, pitch)); }

    static JsonObject Audio(string name, int volume, int pitch) => new() { ["name"] = name, ["volume"] = volume, ["pitch"] = pitch };

    // ================================================================== maps, battles and system

    /// <summary>Moves the player to a map (by id or name) and tile. fade: black, white or none.</summary>
    public Task GoTo(string map, int x, int y, string facing = "", string fade = "black")
    {
        Cmd();
        int id = Database.I.FindMap(map);
        if (id == 0)
        {
            GD.PushError($"Scene: no map called \"{map}\"");
            return Task.CompletedTask;
        }
        int fadeType = Keys.Normalize(fade) switch { "white" => 1, "none" => 2, _ => 0 };
        return M.Transfer(id, x, y, Keys.Direction(facing), fadeType);
    }

    /// <summary>A fight that can't be won or lost: after two rounds the rescuer drops in and finishes it.</summary>
    public async Task RescueBattle(string enemies, string rescuer)
    {
        Cmd();
        await M.RunBattle(Array.Empty<TourGame>(), canEscape: false, canLose: true, enemies.Split(';').Select(Monster.Find).OfType<Monster>().ToList(), rescuer);
    }

    /// <summary>Fights tour games or monsters by name ("Quest 64", or several with ; between them). True on a win, false if the
    /// party escapes. Losing is a game over, unless canLose is on: then the scene carries on with false.</summary>
    public async Task<bool> StartBattle(string enemies, bool canEscape = true, bool canLose = false)
    {
        Cmd();
        var games = new List<TourGame>();
        var monsters = new List<Monster>();
        foreach (var name in enemies.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var game = Database.I.Tour.Games.FirstOrDefault(g => Keys.Normalize(g.Name) == Keys.Normalize(name));
            if (game != null) games.Add(game);
            else if (Monster.Find(name) is { } monster) monsters.Add(monster);
            else GD.PushWarning($"Scene: no tour game or monster called \"{name}\" to fight.");
        }
        if (games.Count + monsters.Count == 0) return true; // nobody to fight counts as a win
        return await M.RunBattle(games, canEscape, canLose, monsters) == BattleResult.Won;
    }

    public Task<bool> OpenSave() { Cmd(); return M.OpenSaveScreen(); }
    /// <summary>Opens a shop by its file name in data/database/shops ("nakuri") and waits until the player leaves.</summary>
    public Task Shop(string shop) { Cmd(); return M.OpenShop(shop); }
    /// <summary>Opens a picture-dial safe and waits. answer: the right pictures from left to right, out of ship, king
    /// and mask ("ship, king, mask"). 1 if it opened, 0 for a wrong try, -1 if the player walked away.</summary>
    public Task<int> OpenSafe(string answer) { Cmd(); return M.OpenSafe(answer); }
    /// <summary>What a night at Fidel's inn costs.</summary>
    public int InnPrice() { Cmd(); return Database.I.Inn.Price; }
    /// <summary>A night at Fidel's inn: pays, fades out to the inn music, serves a random dinner and fades back in.
    /// Returns false (and does nothing) if the party can't pay. LastMeal() then names the dinner.</summary>
    public async Task<bool> Inn()
    {
        Cmd();
        if (!await M.StayAtInn()) return false;
        PlaythroughStats.Add(PlaythroughStats.InnNights);
        return true;
    }
    /// <summary>The dinner served at the last inn stay ("Pizza", "Mystery Stew", ...), for lines like {{LastMeal()}}.</summary>
    public string LastMeal() { Cmd(); return M.LastMeal; }
    public Task GameOver() { Cmd(); return M.GameOver(); }
    public Task ReturnToTitle() { Cmd(); return M.ReturnToTitle(); }
    public void SetMenuEnabled(bool enabled) { Cmd(); GameState.I.MenuDisabled = !enabled; }
    public void SetSaveEnabled(bool enabled) { Cmd(); GameState.I.SaveDisabled = !enabled; }

    // ================================================================== running scenes

    /// <summary>Runs another scene from inside a scene: res://dialogue/&lt;file&gt;.dialogue from "~ title".
    /// It keeps this scene's event ("this").</summary>
    public Task RunScene(string file, string title = "start")
    {
        Cmd();
        return Run(file, title, _eventId, _parallel);
    }

    /// <summary>
    /// Runs a scene. eventId is the map event it belongs to ("this"); a parallel scene doesn't stop the
    /// player, like an RPG Maker parallel-process page.
    /// </summary>
    public static async Task Run(string file, string title = "start", int eventId = 0, bool parallel = false)
    {
        var resource = GD.Load<Resource>($"res://dialogue/{file}.dialogue");
        if (resource == null)
        {
            GD.PushError($"Scene file not found: res://dialogue/{file}.dialogue");
            return;
        }
        var api = new GameApi { _eventId = eventId, _parallel = parallel };
        if (!parallel) _blockingScenes++;
        var states = new Godot.Collections.Array<Variant> { api };
        try
        {
            var line = await DialogueManager.GetNextDialogueLine(resource, title, states);
            while (line != null)
            {
                string next = line.NextId;
                var view = SceneLine.From(line);
                if (view.Choices.Length > 0)
                {
                    int choice = await M.Message.Show(view.Text, view.Face, view.FaceIndex, view.Background, view.Position,
                        view.Choices, view.CancelType);
                    // RPG Maker's "cancel" branch (cancel type 5) is the response after the listed choices.
                    var allowed = line.Responses.Where(r => r.IsAllowed).ToList();
                    next = allowed[Math.Clamp(choice, 0, allowed.Count - 1)].NextId;
                    M.Message.Close();
                }
                else
                {
                    await M.Message.Show(view.Text, view.Face, view.FaceIndex, view.Background, view.Position);
                    api._showedMessage = true;
                }
                line = await DialogueManager.GetNextDialogueLine(resource, next, states);
            }
        }
        catch (Exception e)
        {
            GD.PushError($"Scene {file} ~ {title} failed: {e}");
        }
        finally
        {
            // A parallel scene that ends on text closes it, as RPG Maker does when its event finishes.
            if (parallel && api._showedMessage) _main?.Message.Close();
            if (!parallel)
            {
                _blockingScenes--;
                if (_blockingScenes == 0) _main?.Message.Close();
            }
            api.Free();
        }
    }
}

/// <summary>How one Dialogue Manager line is shown in the message window.</summary>
public readonly record struct SceneLine(string Text, string Face, int FaceIndex, int Background, int Position,
    string[] Choices, int CancelType)
{
    /// <summary>
    /// The character becomes the RPG Maker name box (\n&lt;Name&gt;). Tags: [#face=File:N] or a portrait tag,
    /// [#pos=top|middle] (default bottom), [#bg=dim|none] (default window), [#cancel=N] for choices
    /// (RPG Maker's cancel type: 0 cancel disabled, 1-4 picks that choice, 5 the extra cancel branch).
    /// </summary>
    public static SceneLine From(DialogueLine line)
    {
        var portrait = Portraits.For(line);
        string text = line.Character != "" ? $"\\n<{line.Character}>{line.Text}" : line.Text;
        int position = line.GetTagValue("pos") switch { "top" => 0, "middle" => 1, _ => 2 };
        int background = line.GetTagValue("bg") switch { "dim" => 1, "none" => 2, _ => 0 };
        int cancel = int.TryParse(line.GetTagValue("cancel"), out int c) ? c : 0;
        var choices = line.Responses.Where(r => r.IsAllowed).Select(r => r.Text).ToArray();
        // With cancel type 5 the last response is the cancel branch, which isn't shown as a choice.
        if (cancel == 5 && choices.Length > 0) choices = choices[..^1];
        return new SceneLine(text, portrait.Face, portrait.Index, background, position, choices, cancel);
    }
}
