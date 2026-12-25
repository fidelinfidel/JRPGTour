using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The Skills and Items commands: picking one, and what each does (doc: Battle system). Numbers are in BattleRules;
/// MP costs are in each skill's file in data/database/skills.
/// </summary>
public partial class BattleScreen
{
    /// <summary>Which skill a resource is: its file name.</summary>
    static string Key(SkillData s) => s.ResourcePath.GetFile().GetBaseName();
    /// <summary>These two are commands of their own.</summary>
    static readonly string[] CommandSkills = { "rate", "skip_grinding" };

    static List<SkillData> SkillsOf(Battler who) =>
        who.Actor!.Skills.Where(s => !CommandSkills.Contains(Key(s))).ToList();

    bool CanUse(Battler who, SkillData s) => who.Mp >= s.MpCost && Key(s) switch
    {
        "you_ll_be_fiiine" => _party.Any(m => !m.Alive),
        _ => true,
    };

    // ------------------------------------------------------------------ choosing

    async Task<Choice?> ChooseSkill(Battler who)
    {
        var skills = SkillsOf(who);
        int index = 0;
        while (true)
        {
            index = await PickFrom(skills.Select(s => new BattleList.Row(s.Name, s.MpCost > 0 ? $"{s.MpCost} MP" : "", s.Icon, CanUse(who, s), s.Description != "" ? s.Description : s.Name)).ToList(), index);
            if (index < 0) return null;
            var skill = skills[index];
            Battler? target = null;
            if (skill.Target == SkillData.Targets.OneEnemy) target = await ChooseTarget();
            else if (skill.Target == SkillData.Targets.OneAlly) target = await ChooseMember(who, fallen: Key(skill) == "you_ll_be_fiiine");
            else return new Choice(who, Act.Skills, Skill: skill);
            if (target != null) return new Choice(who, Act.Skills, target, Skill: skill);
        }
    }

    /// <summary>How many of an item are left once everyone who has already picked one this round gets theirs.</summary>
    static int Left(string key, List<Choice> chosen) => GameState.I.ItemCount(key) - chosen.Count(c => c.Item == key);

    static List<string> BattleItems(List<Choice> chosen) => GameState.I.Items.Keys
        .Where(k => Database.I.Item(k)?.Kind == ItemData.Kinds.Consumable && Left(k, chosen) > 0)
        .OrderBy(k => Database.I.Item(k)!.Name, StringComparer.OrdinalIgnoreCase).ToList();

    async Task<Choice?> ChooseItem(Battler who, List<Choice> chosen)
    {
        var keys = BattleItems(chosen);
        int index = 0;
        while (true)
        {
            index = await PickFrom(keys.Select(k =>
            {
                var item = Database.I.Item(k)!;
                return new BattleList.Row(item.Name, Left(k, chosen).ToString(), item.Icon, item.HasMenuEffect, item.Description != "" ? item.Description : item.Name);
            }).ToList(), index);
            if (index < 0) return null;
            var target = await ChooseMember(who, fallen: Database.I.Item(keys[index])!.Revives);
            if (target != null) return new Choice(who, Act.Items, target, Item: keys[index]);
        }
    }

    async Task<int> PickFrom(List<BattleList.Row> rows, int index)
    {
        var list = new BattleList(rows, index);
        list.Position = new Vector2(0, H - StatusHeight - list.Size.Y);
        AddChild(list);
        int picked = await list.Select(_main, help => _log.Text = help);
        list.QueueFree();
        return picked;
    }

    /// <summary>Left/Right along the party. Only the fallen when reviving, only the standing otherwise.</summary>
    async Task<Battler?> ChooseMember(Battler who, bool fallen)
    {
        var members = _party.Where(m => fallen ? !m.Alive : m.Present).ToList();
        if (members.Count == 0) return null;
        int i = Math.Max(0, members.IndexOf(who));
        try
        {
            await _main.NextFrame(); // ignore the key press that opened this
            while (true)
            {
                PointAt(members[i]);
                _log.Text = members[i].Name;
                await _main.NextFrame();
                int step = Step();
                if (step != 0) { i = (i + step + members.Count) % members.Count; AudioManager.I.PlaySystemSe(0); }
                else if (Input.IsActionJustPressed(Controls.Confirm)) { AudioManager.I.PlaySystemSe(1); return members[i]; }
                else if (Input.IsActionJustPressed(Controls.Cancel)) { AudioManager.I.PlaySystemSe(2); return null; }
            }
        }
        finally { PointAt(who); }
    }

    // ------------------------------------------------------------------ using

    async Task UseItem(Choice c)
    {
        var item = Database.I.Item(c.Item!)!;
        var target = c.Target!;
        await Say($"{c.Who.Name} uses {item.Name}.", 30);
        int before = target.Hp;
        if (target.Away > 0 || !ItemScreen.Use(item, target.Actor!))
        {
            await Say("Nothing happens.", 40); // it stays in the bag
            return;
        }
        GameState.I.GainItem(c.Item!, -1);
        await ShowHeal(target, target.Hp - before);
    }

    async Task UseSkill(Choice c)
    {
        var who = c.Who;
        var skill = c.Skill!;
        who.Actor!.Mp = Math.Max(0, who.Actor.Mp - skill.MpCost);
        RefreshHp();
        if (Key(skill) == "splash") // the Magikarp hat's: it does nothing, in its own words
        {
            await Say($"{who.Name} used splash", 45);
            await Say("but nothing happened", 45);
            return;
        }
        await Say($"{who.Name} uses {skill.Name}!", 30);
        switch (Key(skill))
        {
            case "follower_strike":
            {
                var target = StillStanding(c.Target!);
                await Land(target, target.Take(BattleRules.FollowerStrike(who.Atk, GameState.I.Followers + _hype)), big: true);
                break;
            }
            case "leif_alone":
                if (!await Misses(who)) await Hit(who, StillStanding(c.Target!), BattleRules.LeifAlone);
                break;
            case "boom_bubble": // the Patamon hat's
                if (!await Misses(who)) await Hit(who, StillStanding(c.Target!), BattleRules.BoomBubble);
                break;
            case "pun_ishment":
                if (await Misses(who)) break;
                foreach (var e in _enemies.Where(e => e.Alive).ToList()) await Hit(who, e, BattleRules.Punishment);
                break;

            case "meow": await Meow(who); break;
            case "dragon_quest_ion":
            {
                var target = StillStanding(c.Target!);
                if (BattleRules.Chance(target.Boss != null ? BattleRules.ConfuseBossChance : BattleRules.ConfuseChance))
                    await Afflict(new[] { target }, Ail.Confused);
                else await Say("Nothing happens.", 40);
                break;
            }
            case "fuzzy_pickles":
                FlashScreen();
                await Afflict(_enemies, Ail.Blind);
                break;

            case "coffee": await Heal(new[] { c.Target! }, BattleRules.CoffeeHeal); break;
            case "round_of_beers":
                await Heal(_party, BattleRules.BeersHeal * (who.Wears("beer") ? 2 : 1));
                foreach (var m in _party.Where(m => m.Present).ToList())
                    if (BattleRules.Chance(BattleRules.TipsyChance)) await Afflict(new[] { m }, Ail.Tipsy);
                break;
            case "you_ll_be_fiiine":
            {
                var target = !c.Target!.Alive ? c.Target : _party.FirstOrDefault(m => !m.Alive);
                if (target == null) { await Say("Nothing happens.", 40); break; }
                await Revive(target);
                break;
            }

            case "ring_fit_workout":
                Sound("Up1");
                foreach (var m in _party.Where(m => m.Present))
                {
                    m.Change(Stat.Atk, BattleRules.WorkoutMultiplier);
                    m.Change(Stat.Def, BattleRules.WorkoutMultiplier);
                }
                RefreshHp();
                await Say("The party's ATK and DEF rise!", 45);
                break;
            case "hype":
                Sound("Up1");
                _hype += BattleRules.HypeFollowers;
                RefreshFollowers();
                await Say($"{BattleRules.HypeFollowers} more followers for this battle!", 45);
                break;

            default:
                GD.PushWarning($"Battle: the skill \"{skill.Name}\" does nothing yet.");
                await Say("Nothing happens.", 40);
                break;
        }
    }

    /// <summary>Someone else may have finished a target first: go for the next one.</summary>
    Battler StillStanding(Battler target) => target.Alive ? target : _enemies.First(e => e.Alive);

    /// <summary>
    /// The gag: a cat's meow never does any damage, but it can stop a boss's big attack in its tracks, and most of the
    /// time something good happens. The odds are in BattleRules.
    /// </summary>
    async Task Meow(Battler who)
    {
        Sound("Cat");
        if (_enemies.FirstOrDefault(e => e.Alive && e.Charging) is { } charging && BattleRules.Chance(BattleRules.MeowInterrupt))
        {
            charging.Charging = false;
            charging.TurnsSinceBig = 0; // back to normal attacks for a while
            await Say($"{charging.Name} is interrupted!", 45);
            return;
        }
        if (!BattleRules.Chance(who.Wears("meow") ? BattleRules.MeowGoodWithItem : BattleRules.MeowGood)) { await Say("Nothing happens.", 40); return; }

        // What could happen right now, and how likely each is next to the others.
        int full = _enemies.Where(e => e.Alive).Select(e => e.Boss?.Days ?? 0).DefaultIfEmpty(0).Max();
        var miracles = new List<(float weight, Func<Task> happen)>
        {
            (BattleRules.MeowBuffs, () => MeowChange(_party.Where(m => m.Present).ToList(), BattleRules.MeowBuff)),
            (_days >= 0 && _days < full ? BattleRules.MeowResets : 0, () => ResetCalendar(full)),
            (BattleRules.MeowDebuffs, () => MeowChange(_enemies.Where(e => e.Alive).ToList(), BattleRules.MeowDebuff)),
            (BattleRules.MeowHeals, () => Heal(_party, BattleRules.MeowHeal)),
            (BattleRules.MeowConfuses, () => Afflict(_enemies, Ail.Confused)),
            (_party.Any(m => !m.Alive) ? BattleRules.MeowRevives : 0, () => Revive(_party.First(m => !m.Alive))),
        };
        double roll = BattleRules.Rng.NextDouble() * miracles.Sum(m => m.weight);
        foreach (var (weight, happen) in miracles)
        {
            if (roll < weight) { await happen(); return; }
            roll -= weight;
        }
        await miracles[0].happen(); // only a rounding error gets here
    }

    async Task MeowChange(List<Battler> pool, float by)
    {
        var stat = BattleRules.Chance(0.5f) ? Stat.Atk : Stat.Def;
        var target = pool[BattleRules.Rng.Next(pool.Count)];
        target.Change(stat, by);
        Sound(by > 1 ? "Up1" : "Down1");
        RefreshHp();
        await Say($"{target.Name}'s {StatNames.Short[(int)stat]} {(by > 1 ? "rises" : "falls")}!", 45);
    }

    async Task ResetCalendar(int days)
    {
        _days = days;
        RefreshDays();
        Sound("Up1");
        await Say("The calendar goes back to the start!", 60);
    }

    async Task Revive(Battler fallen)
    {
        fallen.Actor!.Hp = 1;
        Sound("Heal4");
        RefreshHp();
        await Say($"{fallen.Name} gets back up!", 45);
    }

    /// <summary>Blind enemies and tipsy members sometimes miss.</summary>
    async Task<bool> Misses(Battler who)
    {
        if (!(who.Has(Ail.Blind) && BattleRules.Chance(BattleRules.BlindMiss)) && !(who.Has(Ail.Tipsy) && BattleRules.Chance(BattleRules.TipsyMiss))) return false;
        AudioManager.I.PlaySystemSe(17);
        await Say($"{who.Name} misses!", 40);
        return true;
    }

    async Task Afflict(IEnumerable<Battler> targets, Ail ail)
    {
        foreach (var t in targets.Where(t => t.Present).ToList())
        {
            t.Afflict(ail);
            Sound(ail == Ail.Blind ? "Blind" : "Confuse");
            RefreshHp();
            await Say($"{t.Name} is {ail.ToString().ToLowerInvariant()}!", 35);
        }
    }

    /// <summary>Heals a part of each one's max HP. The fallen and the absent get nothing.</summary>
    async Task Heal(IEnumerable<Battler> targets, float part)
    {
        var healed = targets.Where(t => t.Present).ToList();
        if (healed.Count == 0) { await Say("Nothing happens.", 40); return; }
        if (healed.Count == 1) { await ShowHeal(healed[0], healed[0].Heal(part)); return; }
        foreach (var t in healed) Popup(_views[t], t.Heal(part).ToString(), false, HealColor);
        Sound("Heal2");
        RefreshHp();
        await Say("The party recovers HP.", 45);
    }

    static readonly Color HealColor = new("8dff9a");

    async Task ShowHeal(Battler target, int amount)
    {
        Sound("Heal1");
        RefreshHp();
        Popup(_views[target], amount.ToString(), false, HealColor);
        await Say($"{target.Name} recovers {amount} HP.", 40);
    }

    /// <summary>Each round Deformed may leave for coffee for a few rounds, and heals the party when he is back.</summary>
    async Task CoffeeBreaks()
    {
        foreach (var m in _party.Where(m => m.Alive && m.Actor!.Id == BattleRules.DeformedId).ToList())
        {
            if (m.Away > 0)
            {
                if (--m.Away > 0) continue;
                RefreshHp();
                await Say($"{m.Name} is back with coffee.", 45);
                await Heal(_party, BattleRules.CoffeeBreakHeal);
            }
            else if (BattleRules.Chance(BattleRules.CoffeeBreakChance))
            {
                m.Away = 1 + BattleRules.Rng.Next(BattleRules.CoffeeBreakMaxRounds);
                RefreshHp();
                await Say($"{m.Name} leaves to get coffee.", 60);
            }
        }
    }

    static void Sound(string name) => AudioManager.I.PlaySe(new System.Text.Json.Nodes.JsonObject { ["name"] = name, ["volume"] = 80, ["pitch"] = 100 });

    void FlashScreen()
    {
        var r = Rect(_stage, new Color(1, 1, 1, 0.95f), Vector2.Zero, new Vector2(W, H));
        var tw = r.CreateTween();
        tw.TweenProperty(r, "color:a", 0f, 0.5f);
        tw.TweenCallback(Callable.From(r.QueueFree));
    }
}

/// <summary>A scrolling list of skills or items with a number on the right and its description in the message window.</summary>
public partial class BattleList : RmWindow
{
    public record Row(string Name, string Right, int Icon, bool Enabled, string Help);
    const int LineHeight = 24, Shown = 7, ListWidth = 250;

    readonly List<Row> _rows;
    readonly Control _labels = new() { MouseFilter = MouseFilterEnum.Ignore };
    readonly NinePatchRect _cursor;
    int _index, _top;

    public BattleList(List<Row> rows, int index)
    {
        _rows = rows;
        _index = Math.Clamp(index, 0, Math.Max(0, rows.Count - 1));
        Size = new Vector2(ListWidth, Math.Min(Shown, rows.Count) * LineHeight + Padding * 2);
        _cursor = MakeCursor();
        _cursor.Size = new Vector2(ListWidth - Padding * 2, LineHeight);
        AddChild(_cursor);
        AddChild(_labels);
        _top = Math.Max(0, _index - Shown + 1);
        Draw();
    }

    new void Draw()
    {
        foreach (var c in _labels.GetChildren()) { _labels.RemoveChild(c); c.QueueFree(); }
        bool icons = _rows.Any(r => r.Icon > 0);
        for (int i = _top; i < Math.Min(_rows.Count, _top + Shown); i++)
        {
            var r = _rows[i];
            float y = Padding + (i - _top) * LineHeight, x = Padding + (icons ? 28 : 4), rightWidth = 48;
            var shade = new Color(1, 1, 1, r.Enabled ? 1 : 0.5f);
            if (r.Icon > 0)
                _labels.AddChild(new TextureRect { Texture = GD.Load<Texture2D>(MessageBox.IconPath(r.Icon)), Position = new Vector2(Padding + 2, y), Modulate = shade, MouseFilter = MouseFilterEnum.Ignore });
            var name = MakeLabel(r.Name);
            name.Position = new Vector2(x, y - 2);
            name.Modulate = shade;
            float room = ListWidth - Padding - 4 - rightWidth - x, w = Font.GetStringSize(r.Name, HorizontalAlignment.Left, -1, FontSize).X;
            if (w > room) name.Scale = new Vector2(room / w, 1);
            _labels.AddChild(name);
            var right = MakeLabel(r.Right);
            right.Position = new Vector2(ListWidth - Padding - 4 - rightWidth, y - 2);
            right.Size = new Vector2(rightWidth, LineHeight);
            right.HorizontalAlignment = HorizontalAlignment.Right;
            right.Modulate = shade;
            _labels.AddChild(right);
        }
        _cursor.Position = new Vector2(Padding, Padding + (_index - _top) * LineHeight);
    }

    /// <summary>Waits for a choice; -1 if cancelled.</summary>
    public async Task<int> Select(Main main, Action<string> help)
    {
        help(_rows[_index].Help);
        await main.NextFrame(); // ignore the key press that opened this window
        while (true)
        {
            await main.NextFrame();
            int step = Input.IsActionJustPressed(Controls.Down) ? 1 : Input.IsActionJustPressed(Controls.Up) ? -1 : 0;
            if (step != 0)
            {
                _index = (_index + step + _rows.Count) % _rows.Count;
                _top = Math.Clamp(_top, _index - Shown + 1, _index);
                AudioManager.I.PlaySystemSe(0);
                Draw();
                help(_rows[_index].Help);
            }
            else if (Input.IsActionJustPressed(Controls.Confirm))
            {
                if (!_rows[_index].Enabled) { AudioManager.I.PlaySystemSe(3); continue; }
                AudioManager.I.PlaySystemSe(1);
                return _index;
            }
            else if (Input.IsActionJustPressed(Controls.Cancel)) { AudioManager.I.PlaySystemSe(2); return -1; }
        }
    }
}
