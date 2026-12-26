using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// A battle (doc: Battle system): front view, tour games as box-art cards (and monsters) along the top, the party's faces, HP and MP
/// along the bottom, followers top right. Everyone picks a command, then the round plays out in AGI order.
/// Hold Confirm to hurry the messages along. Skills and Items are in BattleSkills.cs.
/// </summary>
public partial class BattleScreen : CanvasLayer
{
    const int W = 544, H = 416, Line = 24, P = RmWindow.Padding;
    const int StatusHeight = 104, LogHeight = 72, FollowersWidth = 150, CommandWidth = 150;
    static readonly string[] CommandNames = { "Attack", "Rate", "Skills", "Items", "Defend", "Skip grinding" };

    enum Act { Attack, Rate, Skills, Items, Defend, Skip }
    record Choice(Battler Who, Act Act, Battler? Target = null, int Score = 0, SkillData? Skill = null, string? Item = null);

    readonly Main _main;
    readonly bool _canEscape;
    readonly List<Battler> _party, _enemies;
    readonly Dictionary<Battler, Control> _views = new();
    readonly Dictionary<Battler, (ColorRect bar, float width, Label? number)> _hpBars = new();
    readonly Dictionary<Battler, (Control at, int size)> _marks = new();
    readonly Dictionary<Battler, Label> _mp = new();
    readonly Texture2D? _backdrop;
    /// <summary>Followers from ManaDryad's Hype, for this battle only.</summary>
    int _hype;
    Label _followers = null!;
    /// <summary>Where each enemy's picture goes: its middle and the room it has.</summary>
    readonly Dictionary<Battler, (float centre, float width)> _places = new();
    /// <summary>Days left on a boss's calendar, or -1 when there is none.</summary>
    int _days = -1;
    RmWindow? _calendar;
    Label _daysLabel = null!;
    internal int Days => _days;
    Control _stage = null!;
    TextBox _log = null!;
    ColorRect _fade = null!;
    NinePatchRect _actorCursor = null!;

    string _message = "";
    /// <summary>The whole message being shown, even when it takes more than one page.</summary>
    internal string LogText => _message != "" ? _message : _log.Text;
    /// <summary>For tests.</summary>
    internal IEnumerable<Battler> Enemies => _enemies;
    internal IEnumerable<Battler> Party => _party;

    /// <summary>Who saves the party after a couple of rounds of a fight that can't be won, or "" for a normal fight.</summary>
    readonly string _rescuer;

    public BattleScreen(Main main, IEnumerable<TourGame> games, IEnumerable<Monster> monsters, bool canEscape, Texture2D? backdrop, string rescuer = "")
    {
        _rescuer = rescuer;
        _main = main;
        _canEscape = canEscape;
        _backdrop = backdrop;
        var s = GameState.I;
        _party = s.Members.Select(a => new Battler(a, s.NextBattleBuffs)).ToList();
        s.NextBattleBuffs.Clear();
        _enemies = games.Select(g => new Battler(g)).Concat(monsters.Select(m => new Battler(m))).ToList();
        Layer = 30;
    }

    // ------------------------------------------------------------------ building the screen

    public override void _Ready()
    {
        AddChild(new ColorRect { Color = Colors.Black, Size = new Vector2(W, H) });
        _stage = new Control { Size = new Vector2(W, H), MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(_stage);
        AddBackdrop();
        // One or two cards stand clear of the command list on the left; more need the whole width.
        float from = _enemies.Count <= 2 ? CommandWidth : 0;
        for (int i = 0; i < _enemies.Count; i++)
        {
            _places[_enemies[i]] = (from + (W - from) * (i + 0.5f) / _enemies.Count, (W - from) / _enemies.Count);
            AddEnemy(_enemies[i]);
        }

        var log = new RmWindow { Size = new Vector2(W - FollowersWidth, LogHeight) };
        AddChild(log);
        _log = new TextBox(new Vector2(W - FollowersWidth - P * 2, Line * 2)) { Position = new Vector2(P, P - 2) };
        log.AddChild(_log);

        var followers = new RmWindow { Position = new Vector2(W - FollowersWidth, 0), Size = new Vector2(FollowersWidth, LogHeight) };
        AddChild(followers);
        var caption = RmWindow.MakeLabel("Followers");
        caption.Position = new Vector2(P, P - 2);
        caption.Modulate = RmWindow.TextColor(16);
        followers.AddChild(caption);
        var count = _followers = RmWindow.MakeLabel();
        RefreshFollowers();
        count.Position = new Vector2(P, P + Line - 2);
        count.Size = new Vector2(FollowersWidth - P * 2, Line);
        count.HorizontalAlignment = HorizontalAlignment.Right;
        followers.AddChild(count);

        if (_enemies.FirstOrDefault(e => e.Boss?.Days > 0) is { } keeper) AddCalendar(keeper.Boss!.Days);

        var status = new RmWindow { Position = new Vector2(0, H - StatusHeight), Size = new Vector2(W, StatusHeight) };
        AddChild(status);
        _actorCursor = RmWindow.MakeCursor();
        _actorCursor.Visible = false;
        status.AddChild(_actorCursor);
        float slot = (W - P * 2) / (float)Math.Max(4, _party.Count);
        for (int i = 0; i < _party.Count; i++) AddMember(status, _party[i], P + i * slot, slot);

        _fade = new ColorRect { Color = Colors.Black, Size = new Vector2(W, H), MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(_fade);
        RefreshHp();
    }

    /// <summary>The map's battle background, or (as VX Ace does without one) the map itself, darkened.</summary>
    void AddBackdrop()
    {
        var map = _main.Map?.Data;
        var layers = new List<Texture2D?>();
        if (map != null && map.Bool("specify_battleback"))
        {
            layers.Add(Assets.Graphic("Battlebacks1", map.Str("battleback1_name")));
            layers.Add(Assets.Graphic("Battlebacks2", map.Str("battleback2_name")));
        }
        bool own = layers.Any(t => t != null);
        if (!own) layers.Add(_backdrop);
        foreach (var t in layers)
        {
            if (t == null) continue;
            _stage.AddChild(new TextureRect
            {
                Texture = t,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
                Size = new Vector2(W, H),
                Modulate = own ? Colors.White : new Color(0.35f, 0.32f, 0.42f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
        }
    }

    void AddCalendar(int days)
    {
        _days = days;
        const float width = 112;
        _calendar = new RmWindow { Position = new Vector2(W - width, LogHeight), Size = new Vector2(width, Line + P * 2) };
        AddChild(_calendar);
        var caption = RmWindow.MakeLabel("Days left", 14);
        caption.Position = new Vector2(P, P + 2);
        caption.Modulate = RmWindow.TextColor(16);
        _calendar.AddChild(caption);
        _daysLabel = RmWindow.MakeLabel();
        _daysLabel.Position = new Vector2(P, P - 2);
        _daysLabel.Size = new Vector2(width - P * 2, Line);
        _daysLabel.HorizontalAlignment = HorizontalAlignment.Right;
        _calendar.AddChild(_daysLabel);
        RefreshDays();
    }

    void RefreshDays()
    {
        if (_calendar == null) return;
        _calendar.Visible = _days >= 0;
        _daysLabel.Text = _days.ToString();
        _daysLabel.Modulate = _days <= 3 ? new Color("ff7070") : Colors.White;
    }

    /// <summary>An enemy's picture, name and HP bar. A tour game is its cover in a card (with no rating on it: that's
    /// what Rate asks for); a boss is a monster until its final form.</summary>
    void AddEnemy(Battler b)
    {
        const float cw = 126, ch = 168;
        var (centre, width) = _places[b];
        float room = width - 16;
        var view = new Control { Position = new Vector2(centre - cw / 2, 84), Size = new Vector2(cw, ch), MouseFilter = Control.MouseFilterEnum.Ignore };
        view.PivotOffset = view.Size / 2;
        _stage.AddChild(view);
        var monster = b.Monster != null ? MonsterPicture(b.Monster) : b.FinalForm ? null : Assets.Graphic("Battlers", b.Boss!.Forms[b.Form].Battler);
        if (monster != null)
        {
            // Standing on the same line as the cards, as big as its room allows.
            float scale = Math.Min(Math.Min(room, 200) / monster.GetWidth(), ch / monster.GetHeight());
            var size = monster.GetSize() * (b.Monster?.Sprite is { Length: > 0 } ? Math.Clamp((int)scale, 1, 4) : Math.Min(1, scale));
            view.AddChild(new TextureRect
            {
                Texture = monster,
                TextureFilter = b.Monster?.Sprite is { Length: > 0 } ? CanvasItem.TextureFilterEnum.Nearest : CanvasItem.TextureFilterEnum.ParentNode,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                Position = new Vector2((cw - size.X) / 2, ch - size.Y),
                Size = size,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
        }
        else
        {
            Rect(view, new Color(0, 0, 0, 0.45f), new Vector2(0, 2), new Vector2(cw + 8, ch + 8));
            Rect(view, new Color("f2ead6"), new Vector2(-5, -5), new Vector2(cw + 10, ch + 10));
            Rect(view, new Color("2a2036"), new Vector2(-2, -2), new Vector2(cw + 4, ch + 4));
        }
        if (monster == null && b.Game?.BoxArt != null)
            view.AddChild(new TextureRect
            {
                Texture = b.Game.BoxArt,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                Size = view.Size,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
        var name = RmWindow.MakeLabel(b.Name);
        float w = RmWindow.Font.GetStringSize(b.Name, HorizontalAlignment.Left, -1, RmWindow.FontSize).X;
        float squeeze = Math.Min(1, room / w);
        name.Scale = new Vector2(squeeze, 1);
        name.Position = new Vector2(cw / 2 - w * squeeze / 2, ch + 6);
        view.AddChild(name);
        AddBar(b, view, new Vector2(0, ch + 32), cw, null);
        _marks[b] = (Marks(view, new Vector2(2, 2)), 24);
        _views[b] = view;
    }

    /// <summary>A monster's own picture, or its walking sprite, standing still and facing the party.</summary>
    static Texture2D? MonsterPicture(Monster m)
    {
        if (m.Sprite == "") return Assets.Graphic("Battlers", m.Picture);
        if (Assets.Graphic("Characters", m.Sprite) is not { } sheet) return null;
        bool single = m.Sprite.StartsWith('$');
        float w = sheet.GetWidth() / (single ? 3f : 12f), h = sheet.GetHeight() / (single ? 4f : 8f);
        return new AtlasTexture { Atlas = sheet, Region = new Rect2((m.SpriteIndex % 4 * 3 + 1) * w, m.SpriteIndex / 4 * 4 * h, w, h) };
    }

    static Control Marks(Control view, Vector2 at)
    {
        var c = new Control { Position = at, MouseFilter = Control.MouseFilterEnum.Ignore };
        view.AddChild(c);
        return c;
    }

    void RefreshFollowers() => _followers.Text = (GameState.I.Followers + _hype).ToString();

    /// <summary>A party member's place along the bottom: name, face, HP and MP.</summary>
    void AddMember(Control window, Battler b, float x, float width)
    {
        var a = b.Actor!;
        bool tight = _party.Count > 4; // the full party of five: smaller faces, captions and numbers
        float face = tight ? 45 : 50;
        var view = new Control { Position = new Vector2(x, P), Size = new Vector2(width - 4, StatusHeight - P * 2), MouseFilter = Control.MouseFilterEnum.Ignore };
        window.AddChild(view);
        var name = RmWindow.MakeLabel(a.Name);
        name.Position = new Vector2(4, -2);
        view.AddChild(name);
        if (Assets.Graphic("Faces", a.FaceName) is { } faces)
            view.AddChild(new TextureRect
            {
                Texture = new AtlasTexture { Atlas = faces, Region = new Rect2(a.FaceIndex % 4 * 96, a.FaceIndex / 4 * 96, 96, 96) },
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                Position = new Vector2(4, Line + 2),
                Size = new Vector2(face, face),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
        float left = face + (tight ? 7 : 8), room = view.Size.X - left - (tight ? 2 : 4);
        var hp = Pair(view, "HP", new Vector2(left, Line - 1), room, tight);
        AddBar(b, view, new Vector2(left, Line * 2), room, hp);
        var mp = Pair(view, "MP", new Vector2(left, Line * 2 + 3), room, tight);
        _mp[b] = mp;
        _marks[b] = (Marks(view, new Vector2(4, Line + 2 + face - (tight ? 15 : 18))), tight ? 15 : 18); // along the bottom of the face
        _views[b] = view;
    }

    static Label Pair(Control parent, string caption, Vector2 at, float width, bool tight)
    {
        var c = RmWindow.MakeLabel(caption, tight ? 10 : 14);
        c.Position = at + new Vector2(0, tight ? 8 : 4);
        c.Modulate = RmWindow.TextColor(16);
        parent.AddChild(c);
        var n = tight ? RmWindow.MakeLabel("", 16) : RmWindow.MakeLabel();
        n.Position = at + new Vector2(0, tight ? 3 : 0);
        n.Size = new Vector2(width, Line);
        n.HorizontalAlignment = HorizontalAlignment.Right;
        parent.AddChild(n);
        return n;
    }

    static ColorRect Rect(Control parent, Color color, Vector2 at, Vector2 size)
    {
        var r = new ColorRect { Color = color, Position = at, Size = size, MouseFilter = Control.MouseFilterEnum.Ignore };
        parent.AddChild(r);
        return r;
    }

    void AddBar(Battler b, Control parent, Vector2 at, float width, Label? number)
    {
        Rect(parent, new Color(0, 0, 0, 0.7f), at, new Vector2(width, 5));
        _hpBars[b] = (Rect(parent, new Color("4fd06a"), at + new Vector2(1, 1), new Vector2(width - 2, 3)), width - 2, number);
    }

    /// <summary>Brings HP, MP and status icons up to date.</summary>
    void RefreshHp()
    {
        foreach (var (b, label) in _mp) label.Text = b.Mp.ToString();
        RefreshMarks();
        foreach (var (b, (bar, width, number)) in _hpBars)
        {
            float part = b.Hp / (float)b.Mhp;
            bar.Size = new Vector2(width * part, 3);
            bar.Color = part > 0.5f ? new Color("4fd06a") : part > 0.25f ? new Color("f0c040") : new Color("f05050");
            if (number != null) number.Text = b.Hp.ToString();
            if (b.Actor != null) _views[b].Modulate = MemberShade(b);
        }
    }

    static Color MemberShade(Battler b) => !b.Alive ? new Color(1, 0.55f, 0.55f, 0.6f) : b.Away > 0 ? new Color(1, 1, 1, 0.35f) : Colors.White;

    void RefreshMarks()
    {
        foreach (var (b, (at, size)) in _marks)
        {
            foreach (var c in at.GetChildren()) { at.RemoveChild(c); c.QueueFree(); }
            int i = 0;
            foreach (int icon in b.Marks())
                at.AddChild(new TextureRect
                {
                    Texture = GD.Load<Texture2D>(MessageBox.IconPath(icon)),
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    Position = new Vector2(i++ * size, 0),
                    Size = new Vector2(size, size),
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                });
        }
    }

    // ------------------------------------------------------------------ the battle

    /// <summary>Plays the battle to its end and hands out what a win earns.</summary>
    public async Task<BattleResult> Run()
    {
        await Fade(0, 20);
        foreach (var e in _enemies)
        {
            await Say($"{e.Name} appears!", 45);
            if (e.Game != null) await Say($"Chosen by {e.Game.PickedBy}.", 45);
        }
        for (int round = 1; ; round++)
        {
            await CoffeeBreaks();
            var choices = await ChooseCommands();
            if (choices.Any(c => c.Act == Act.Skip)) { await SkipGrinding(); return BattleResult.Escaped; }
            foreach (var c in RoundOrder(choices))
            {
                if (!c.Who.Present) continue;
                await Play(c);
                if (_rescuer != "")
                {
                    if (_party.All(m => !m.Alive)) break;
                    await Refill();
                }
                if (Beaten) { await Win(); return BattleResult.Won; }
                if (_party.All(m => !m.Alive))
                {
                    await Say("The party has fallen.", 90);
                    await Fade(1, 40);
                    return BattleResult.Lost;
                }
            }
            foreach (var b in _party.Concat(_enemies)) b.EndRound();
            RefreshMarks();
            if (_rescuer != "" && (round >= BattleRules.RescueRounds || _party.All(m => !m.Alive)))
            {
                await Rescue();
                await Win();
                return BattleResult.Won;
            }
            if (await DayPasses()) return BattleResult.Lost;
        }
    }

    bool Beaten => _enemies.All(e => !e.Alive || e.Monster is { LastStanding: true });

    /// <summary>In a fight that can't be won, there is always another one.</summary>
    async Task Refill()
    {
        foreach (var e in _enemies.Where(e => !e.Alive).ToList())
        {
            e.Refill();
            _views[e].Modulate = Colors.White;
            RefreshHp();
            Sound("Water1");
            await Say($"Another {e.Name} crawls out!", 40);
        }
    }

    /// <summary>Somebody drops in and clears the screen.</summary>
    async Task Rescue()
    {
        AudioManager.I.StopBgm();
        await Say("There are too many of them...", 70);
        Sound("Sword4");
        FlashScreen();
        await Say($"{_rescuer} drops in!", 70);
        foreach (var e in _enemies.Where(e => e.Alive).ToList()) await Land(e, e.Take(9999), big: true);
    }

    async Task<List<Choice>> ChooseCommands()
    {
        var members = _party.Where(m => m.Present).ToList();
        var choices = new List<Choice>();
        while (choices.Count < members.Count)
        {
            var who = members[choices.Count];
            PointAt(who);
            _actorCursor.Visible = true;
            var choice = await ChooseFor(who, choices);
            _actorCursor.Visible = false;
            if (choice == null) { choices.RemoveAt(choices.Count - 1); continue; } // back to the one before
            choices.Add(choice);
            if (choice.Act == Act.Skip) break; // everyone leaves at once
        }
        return choices;
    }

    void PointAt(Battler member)
    {
        var view = _views[member];
        _actorCursor.Position = view.Position - new Vector2(0, 3);
        _actorCursor.Size = view.Size + new Vector2(0, 6);
    }

    /// <summary>All Crono ever does is meow: no attacking, no items, no defending.</summary>
    async Task<Choice?> ChooseMeow(Battler who, bool canGoBack)
    {
        var meow = GD.Load<SkillData>("res://data/database/skills/meow.tres");
        _log.Text = $"What will {who.Name} do?";
        var window = new CommandWindow(new[] { meow.Name }, CommandWidth);
        window.Position = new Vector2(0, H - StatusHeight - window.Size.Y);
        AddChild(window);
        int index = await window.Select(_main, canGoBack);
        window.QueueFree();
        return index < 0 ? null : new Choice(who, Act.Skills, Skill: meow);
    }

    /// <summary>One member's command. Null goes back to the member before; chosen is what those before picked.</summary>
    async Task<Choice?> ChooseFor(Battler who, List<Choice> chosen)
    {
        if (who.Actor!.Id == BattleRules.CronoId) return await ChooseMeow(who, chosen.Count > 0);
        bool cracen = who.Actor.Id == GameActor.CracenId;
        // Rate and Skip grinding are Cracen's.
        var acts = Enum.GetValues<Act>().Where(a => cracen || a is not (Act.Rate or Act.Skip)).ToArray();
        var enabled = acts.Select(a => a switch
        {
            Act.Skills => SkillsOf(who).Count > 0,
            Act.Items => BattleItems(chosen).Count > 0,
            Act.Skip => _canEscape,
            Act.Rate => _enemies.Any(e => e.Alive && e.Game != null), // monsters have no score to guess
            _ => true,
        }).ToArray();
        int index = 0;
        while (true)
        {
            _log.Text = $"What will {who.Name} do?";
            var window = new CommandWindow(acts.Select(a => CommandNames[(int)a]).ToArray(), CommandWidth, enabled) { Index = index };
            window.Position = new Vector2(0, H - StatusHeight - window.Size.Y);
            AddChild(window);
            index = await window.Select(_main, chosen.Count > 0);
            window.QueueFree();
            if (index < 0) return null;
            var act = acts[index];
            if (act is Act.Defend or Act.Skip) return new Choice(who, act);
            if (act is Act.Skills or Act.Items)
            {
                var pick = act == Act.Skills ? await ChooseSkill(who) : await ChooseItem(who, chosen);
                if (pick != null) return pick;
                continue;
            }
            var target = await ChooseTarget(rate: act == Act.Rate);
            if (target == null) continue;
            if (act == Act.Attack) return new Choice(who, act, target);
            int score = await ChooseScore();
            if (score > 0) return new Choice(who, act, target, score);
        }
    }

    /// <summary>Left/Right between the enemies still standing; with one left there is nothing to pick.</summary>
    async Task<Battler?> ChooseTarget(bool rate = false)
    {
        var alive = _enemies.Where(e => e.Alive && (!rate || e.Game != null)).ToList();
        if (alive.Count == 1) return alive[0];
        int i = 0;
        try
        {
            while (true)
            {
                for (int k = 0; k < alive.Count; k++) _views[alive[k]].Modulate = k == i ? Colors.White : new Color(0.45f, 0.45f, 0.45f);
                _log.Text = alive[i].Name;
                await _main.NextFrame();
                int step = Step();
                if (step != 0) { i = (i + step + alive.Count) % alive.Count; AudioManager.I.PlaySystemSe(0); }
                else if (Input.IsActionJustPressed(Controls.Confirm)) { AudioManager.I.PlaySystemSe(1); return alive[i]; }
                else if (Input.IsActionJustPressed(Controls.Cancel)) { AudioManager.I.PlaySystemSe(2); return null; }
            }
        }
        finally { foreach (var e in alive) _views[e].Modulate = Colors.White; }
    }

    static int Step() => Input.IsActionJustPressed(Controls.Right) ? 1 : Input.IsActionJustPressed(Controls.Left) ? -1 : 0;

    /// <summary>Rate: a row of scores from 1 to 10. 0 if cancelled.</summary>
    async Task<int> ChooseScore()
    {
        const int cell = 36;
        var row = new Control { Position = new Vector2(P, P + Line), MouseFilter = Control.MouseFilterEnum.Ignore }; // under the prompt
        var cursor = RmWindow.MakeCursor();
        cursor.Size = new Vector2(cell, Line);
        row.AddChild(cursor);
        for (int n = 1; n <= 10; n++)
        {
            var l = RmWindow.MakeLabel(n.ToString());
            l.Position = new Vector2((n - 1) * cell, -2);
            l.Size = new Vector2(cell, Line);
            l.HorizontalAlignment = HorizontalAlignment.Center;
            row.AddChild(l);
        }
        _log.GetParent().AddChild(row);
        _log.Text = "Rate it from 1 to 10.";
        int score = 5;
        try
        {
            while (true)
            {
                cursor.Position = new Vector2((score - 1) * cell, 0);
                await _main.NextFrame();
                int step = Step();
                if (step != 0) { score = (score - 1 + step + 10) % 10 + 1; AudioManager.I.PlaySystemSe(0); }
                else if (Input.IsActionJustPressed(Controls.Confirm)) { AudioManager.I.PlaySystemSe(1); return score; }
                else if (Input.IsActionJustPressed(Controls.Cancel)) { AudioManager.I.PlaySystemSe(2); return 0; }
            }
        }
        finally { row.QueueFree(); }
    }

    /// <summary>The party's choices and the enemies' attacks: Defend counts from the start, then ManaDryad (never misses
    /// a turn), and the rest goes fastest first.</summary>
    IEnumerable<Choice> RoundOrder(List<Choice> choices)
    {
        foreach (var c in choices) c.Who.Defending = c.Act == Act.Defend;
        return choices.Concat(_enemies.Where(e => e.Alive).Select(e => new Choice(e, Act.Attack)))
            .OrderByDescending(c => c.Act == Act.Defend)
            .ThenByDescending(c => c.Who.Actor?.Id == BattleRules.ManaDryadId)
            .ThenByDescending(c => c.Who.Agi * (0.9 + BattleRules.Rng.NextDouble() * 0.2))
            .ToList();
    }

    async Task Play(Choice c)
    {
        if (c.Act == Act.Defend) { await Say($"{c.Who.Name} defends.", 30); return; }
        if (c.Who.IsEnemy)
        {
            var standing = _party.Where(m => m.Present).ToList();
            if (c.Who.Has(Ail.Confused) && BattleRules.Chance(BattleRules.ConfusedHitsOwn))
            {
                standing = _enemies.Where(e => e.Alive && e != c.Who).ToList();
                if (standing.Count == 0) standing.Add(c.Who); // alone, it hits itself
            }
            if (standing.Count == 0) return; // everyone left is out getting coffee
            var victim = standing[BattleRules.Rng.Next(standing.Count)];
            if (c.Who.Boss is { BigAttack: not "" } boss && c.Who.Form >= boss.BigAttackFrom)
            {
                if (c.Who.Charging) { await BigAttack(c.Who, boss); return; }
                if (++c.Who.TurnsSinceBig > boss.BigAttackEvery)
                {
                    c.Who.Charging = true;
                    Sound("Darkness3");
                    Bump(_views[c.Who]);
                    await Say($"{c.Who.Name} {(boss.Warning != "" ? boss.Warning : $"is preparing its {boss.BigAttack}!")}", 70);
                    return;
                }
            }
            if (c.Who.Monster is { Steals: > 0 } thief && victim.Actor != null) { await Steal(c.Who, thief); return; }
            AudioManager.I.PlaySystemSe(9);
            Bump(_views[c.Who]);
            await Say($"{c.Who.Name} {c.Who.Monster?.Attack ?? "attacks"}!", 24);
            if (await Misses(c.Who)) return;
            await Hit(c.Who, victim, 1);
            if (c.Who.Monster is { Blinds: > 0 } m && victim.Alive && BattleRules.Chance(m.Blinds)) await Afflict(new[] { victim }, Ail.Blind);
            return;
        }
        if (c.Act == Act.Skills) { await UseSkill(c); return; }
        if (c.Act == Act.Items) { await UseItem(c); return; }

        var target = StillStanding(c.Target!);
        if (c.Act == Act.Attack)
        {
            await Say($"{c.Who.Name} attacks!", 24);
            if (!await Misses(c.Who)) await Hit(c.Who, target, 1);
            return;
        }
        if (target.Game == null) { await Hit(c.Who, target, 1); return; }
        float multiplier = BattleRules.RateMultiplier(target.Game, c.Score);
        await Say($"{c.Who.Name} rates {target.Name} {c.Score} out of 10.", 45);
        if (multiplier >= 3)
        {
            await Say("Critical hit!", 30);
            if (target.Game.Verdict != "") await Say(Verdict(target.Game), 60);
        }
        else if (multiplier > 1) await Say("Close! A strong hit.", 40);
        else await Say("(Placeholder) Someone in chat argues about the rating.", 50); // Placeholder: these lines are the user's to write
        await Hit(c.Who, target, multiplier);
    }

    /// <summary>Cracen's own verdict, word for word from the tour sheet.</summary>
    internal static string Verdict(TourGame g) => $"\"{g.Verdict}\"";
    internal const float LogTextWidth = W - FollowersWidth - P * 2;

    Task Hit(Battler from, Battler target, float multiplier) => Land(target, target.TakeHit(from, multiplier), multiplier >= 3);

    /// <summary>Shows damage someone has just taken, and their fall if that finished them.</summary>
    async Task Land(Battler target, int damage, bool big)
    {
        var view = _views[target];
        bool enemy = target.IsEnemy;
        if (enemy) AudioManager.I.PlaySe(new System.Text.Json.Nodes.JsonObject { ["name"] = big ? "Slash10" : "Slash1", ["volume"] = 80, ["pitch"] = 100 });
        AudioManager.I.PlaySystemSe(enemy ? 10 : 14);
        RefreshHp();
        Popup(view, damage.ToString(), big);
        if (enemy) Flash(view); else ShakeStage();
        await Say($"{target.Name} takes {damage} damage.", 40);
        if (target.Alive) return;
        if (!target.FinalForm) { await ChangeForm(target); return; }
        AudioManager.I.PlaySystemSe(enemy ? (target.Boss != null ? 12 : 11) : 15);
        if (enemy) view.CreateTween().TweenProperty(view, "modulate", new Color(1, 0.3f, 0.6f, 0), 0.5f);
        await Say(enemy ? $"{target.Name} is beaten!" : $"{target.Name} falls!", 50);
    }

    /// <summary>A thief takes some Bits, and is off with them on its next turn.</summary>
    async Task Steal(Battler who, Monster thief)
    {
        Bump(_views[who]);
        if (who.Stolen == 0 && GameState.I.Gold > 0)
        {
            who.Stolen = Math.Min(thief.Steals, GameState.I.Gold);
            GameState.I.GainGold(-who.Stolen);
            Sound("Shop");
            await Say($"{who.Name} steals {who.Stolen} {Database.I.Currency}!", 50);
            return;
        }
        who.Flee();
        AudioManager.I.PlaySystemSe(8);
        _views[who].CreateTween().TweenProperty(_views[who], "modulate:a", 0f, 0.4f);
        await Say($"{who.Name} runs away!", 50);
    }

    /// <summary>A boss's attack on everyone, announced the turn before.</summary>
    async Task BigAttack(Battler who, BossFight boss)
    {
        who.Charging = false;
        who.TurnsSinceBig = 0;
        Bump(_views[who]);
        await Say($"{who.Name} uses {boss.BigAttack}!", 40);
        if (await Misses(who)) return;
        FlashScreen();
        Sound("Explosion3");
        foreach (var m in _party.Where(m => m.Present).ToList()) 
        {
            if (!boss.Wipes || m.Defending) { await Hit(who, m, boss.BigAttackPower); continue; }
            if (m.Actor!.Id == BattleRules.CronoId && _party.FirstOrDefault(p => p.Present && p.Defending) is { } cover)
                await Say($"{m.Name} hides behind {cover.Name}.", 45);
            else await Land(m, m.Take(m.Hp), big: true);
        }
    }

    /// <summary>A boss's form is beaten: the next takes its place. The last is always the box art.</summary>
    async Task ChangeForm(Battler boss)
    {
        var old = _views[boss];
        if (boss.Boss!.Digivolves) { await Digivolve(boss, old); return; }
        Sound("Monster2");
        old.CreateTween().TweenProperty(old, "modulate:a", 0f, 0.5f);
        FlashScreen();
        for (int i = 0; i < 40; i++) await _main.NextFrame();
        old.QueueFree();
        boss.NextForm();
        AddEnemy(boss);
        var view = _views[boss];
        view.Scale = new Vector2(0.2f, 0.2f);
        view.CreateTween().TweenProperty(view, "scale", Vector2.One, 0.4f).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Back);
        if (boss.FinalForm && boss.Boss!.Days > 0) { _days = -1; RefreshDays(); } // made it in time
        RefreshHp();
        Sound(boss.FinalForm ? "Thunder9" : "Darkness5");
        await Say(boss.FinalForm ? $"{boss.Name} {boss.Boss!.LastForm}" : $"{boss.Name} {boss.Boss!.NextForm}", 70);
    }

    /// <summary>The next form, by way of the full cutscene.</summary>
    async Task Digivolve(Battler boss, Control old)
    {
        var fight = boss.Boss!;
        var scene = new DigivolveScene(fight.Shown(boss.Form, boss.Game!), fight.Shown(boss.Form + 1, boss.Game!), BossFight.Tints[Math.Min(boss.Form, BossFight.Tints.Length - 1)], boss.Game!.BoxArt);
        AddChild(scene);
        old.QueueFree();
        string was = boss.Name;
        boss.NextForm();
        AddEnemy(boss);
        RefreshHp();
        await scene.Play(_main, Sound);
        scene.QueueFree();
        FlashScreen();
        Bump(_views[boss]);
        await Say($"{was} {string.Format(fight.NextForm, boss.Name)}", 50);
    }

    /// <summary>The boss's calendar moves on a day each round until its final form. True when time is up.</summary>
    async Task<bool> DayPasses()
    {
        if (_days < 0) return false;
        _days--;
        RefreshDays();
        if (_days == 1) await Say("The deadline is tomorrow!", 60);
        if (_days > 0) return false;
        AudioManager.I.PlaySystemSe(15);
        foreach (var m in _party) m.Actor!.Hp = 0;
        RefreshHp();
        ShakeStage();
        await Say("You ran out of time.", 100);
        await Fade(1, 40);
        return true;
    }

    /// <summary>Always works, but a random beaten game gets out of the JRPGRPG List Dex.</summary>
    async Task SkipGrinding()
    {
        AudioManager.I.PlaySystemSe(8);
        await Say("Cracen skips the grinding.", 50);
        var dex = GameState.I.Dex;
        if (dex.Count > 0)
        {
            int number = dex.Order().ElementAt(BattleRules.Rng.Next(dex.Count));
            dex.Remove(number);
            var name = Database.I.Tour.Games.FirstOrDefault(g => g.Number == number)?.Name ?? $"Game {number}";
            await Say($"{name} escaped from the JRPGRPG List Dex!", 30, wait: true);
        }
        await Fade(1, 20);
    }

    async Task Win()
    {
        var s = GameState.I;
        var games = _enemies.Select(e => e.Game).OfType<TourGame>().ToList();
        var monsters = _enemies.Where(e => e.Monster != null && !e.Fled).ToList();
        AudioManager.I.StopBgm();
        AudioManager.I.PlayMe(Database.I.System.VictoryMe?.ToJson());

        foreach (var g in games) s.Dex.Add(g.Number);
        int love = BattleRules.LovePerGame * games.Count + BattleRules.LovePerMonster * monsters.Count(m => !m.Alive);
        s.LoveOfJrpgs += love;
        int followers = s.Followers > 0 ? BattleRules.FollowersPerBattle : 0; // the first one ever has to come in person
        s.Followers += followers;
        int bits = games.Sum(BattleRules.Bits) + monsters.Sum(m => m.Monster!.Bits + m.Stolen), exp = games.Sum(BattleRules.Exp) + monsters.Sum(m => m.Monster!.Exp);
        s.GainGold(bits);
        foreach (var m in _party.Where(m => !m.Alive)) m.Actor!.Hp = 1; // the fallen get back up after a win
        var ups = _party.Where(m => m.Actor!.Id != GameActor.CracenId && m.Actor.GainExp(exp)).Select(m => m.Actor!).ToList();
        RefreshHp();

        foreach (var g in games)
        {
            await Say($"{g.Name} joins the JRPGRPG List Dex.", 30, wait: true);
            if (g.Verdict != "") await Say(Verdict(g), 30, wait: true);
        }
        await Say($"{bits} {Database.I.Currency} and {exp} EXP.\nLove of JRPGs +{love}.{(followers > 0 ? $" Followers +{followers}." : "")}", 30, wait: true);
        foreach (var a in ups)
        {
            AudioManager.I.PlaySystemSe(16);
            await Say($"{a.Name} is now level {a.Level}!", 30, wait: true);
        }
        await Fade(1, 20);
    }

    // ------------------------------------------------------------------ messages and effects

    /// <summary>Shows a line for so many frames (a third of that while Confirm is held), or until Confirm.
    /// Long game names and verdicts that need more than two lines carry on on a second page.</summary>
    async Task Say(string text, int frames, bool wait = false)
    {
        _message = text;
        foreach (var page in Pages(text)) { _log.Text = page; await Page(frames, wait); }
        _message = "";
    }

    internal static List<string> Pages(string text) =>
        TextBox.Wrap(text, LogTextWidth).Chunk(2).Select(lines => string.Join("\n", lines)).ToList();

    async Task Page(int frames, bool wait)
    {
        for (float t = 0; t < frames; t += Input.IsActionPressed(Controls.Confirm) ? 3 : 1) await _main.NextFrame();
        if (!wait) return;
        do await _main.NextFrame(); while (!Input.IsActionJustPressed(Controls.Confirm));
        AudioManager.I.PlaySystemSe(1);
    }

    async Task Fade(float to, int frames)
    {
        float from = _fade.Color.A;
        for (int i = 1; i <= frames; i++)
        {
            await _main.NextFrame();
            _fade.Color = new Color(0, 0, 0, Mathf.Lerp(from, to, i / (float)frames));
        }
    }

    void Popup(Control view, string text, bool big, Color? color = null)
    {
        var l = RmWindow.MakeLabel(text, big ? 40 : 28);
        l.AddThemeConstantOverride("outline_size", 6);
        l.AddThemeColorOverride("font_outline_color", Colors.Black);
        l.Modulate = color ?? (big ? new Color("ffd84a") : Colors.White);
        l.Size = new Vector2(120, 40);
        l.HorizontalAlignment = HorizontalAlignment.Center;
        l.Position = view.GetGlobalRect().GetCenter() - new Vector2(60, 24);
        AddChild(l);
        var tw = l.CreateTween();
        tw.TweenProperty(l, "position:y", l.Position.Y - 28, 0.35f).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Back);
        tw.TweenInterval(0.25f);
        tw.TweenProperty(l, "modulate:a", 0f, 0.2f);
        tw.TweenCallback(Callable.From(l.QueueFree));
    }

    static void Flash(Control view)
    {
        var tw = view.CreateTween();
        view.Modulate = new Color(2.5f, 2.5f, 2.5f);
        tw.TweenProperty(view, "modulate", Colors.White, 0.25f);
    }

    static void Bump(Control view)
    {
        var tw = view.CreateTween();
        tw.TweenProperty(view, "scale", new Vector2(1.12f, 1.12f), 0.1f);
        tw.TweenProperty(view, "scale", Vector2.One, 0.15f);
    }

    void ShakeStage()
    {
        var tw = _stage.CreateTween();
        foreach (float x in new[] { 8f, -7f, 5f, -3f, 0f }) tw.TweenProperty(_stage, "position:x", x, 0.04f);
    }
}
