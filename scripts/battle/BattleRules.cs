using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace JRPGTour;

public enum BattleResult { Won, Lost, Escaped }

/// <summary>
/// Every number battles use (doc: Battle system, Enemies and bosses, Items and economy). Balance the game here.
/// </summary>
public static class BattleRules
{
    /// <summary>Swapped for a seeded one by tests.</summary>
    public static Random Rng = new();

    // -- damage --
    /// <summary>A normal hit: attacker ATK x 4 - defender DEF x 2, give or take 10%.</summary>
    public static int Damage(int atk, int def, float multiplier = 1)
    {
        float spread = 0.9f + (float)Rng.NextDouble() * 0.2f;
        return Math.Max(1, (int)MathF.Round(Math.Max(1, atk * 4 - def * 2) * multiplier * spread));
    }

    public const float DefendMultiplier = 0.5f;
    /// <summary>What each waiting buff (from a dinner at Fidel's inn) multiplies its stat by, for one battle.</summary>
    public const float BuffMultiplier = 1.25f;

    // -- Rate --
    /// <summary>Cracen's rating as the whole number Rate is checked against (8.5 counts as 9); 0 = not rated yet.</summary>
    public static int RoundedRating(TourGame g) => (int)MathF.Round(g.Rating, MidpointRounding.AwayFromZero);

    /// <summary>x3 for his real score, x1.5 within 1 of it, otherwise a normal hit.</summary>
    public static float RateMultiplier(TourGame g, int score)
    {
        int real = RoundedRating(g);
        return real == 0 ? 1 : Math.Abs(real - score) switch { 0 => 3, 1 => 1.5f, _ => 1 };
    }

    // -- skills (MP costs are in data/database/skills) --
    public static bool Chance(float chance) => Rng.NextDouble() < chance;
    /// <summary>ATK x 4 x (1 + followers / 250), whatever the enemy's DEF, give or take 10%.</summary>
    public static int FollowerStrike(int atk, int followers) =>
        Math.Max(1, (int)MathF.Round(atk * 4 * (1 + followers / 250f) * (0.9f + (float)Rng.NextDouble() * 0.2f)));

    /// <summary>Rounds a buff, debuff or ailment lasts after the one it starts in.</summary>
    public const int EffectRounds = 3;
    public const float LeifAlone = 2.5f, Punishment = 1.25f;
    // Crono's Meow. It never does damage, but it helps in every other way.
    /// <summary>Chance to stop a boss's big attack while it is being prepared, before anything else is rolled.</summary>
    public const float MeowInterrupt = 0.5f;
    /// <summary>Chance that something good happens; better with the "Meow" item on.</summary>
    public const float MeowGood = 0.8f, MeowGoodWithItem = 0.95f;
    /// <summary>How likely each good thing is next to the others. Resetting a boss's calendar stays rare (Crono meows
    /// every turn), and it and reviving only count when there is something to reset or someone to revive.</summary>
    public const float MeowBuffs = 0.3f, MeowResets = 0.05f, MeowDebuffs = 0.25f, MeowHeals = 0.2f, MeowConfuses = 0.1f, MeowRevives = 0.15f;
    public const float MeowBuff = 1.25f, MeowDebuff = 0.75f, MeowHeal = 0.15f;
    public const float ConfuseChance = 0.75f, ConfuseBossChance = 0.4f;
    /// <summary>How often a confused enemy hits its own side, and how often blind or tipsy attacks miss.</summary>
    public const float ConfusedHitsOwn = 0.5f, BlindMiss = 0.5f, TipsyMiss = 0.25f, TipsyChance = 0.25f;
    /// <summary>Heals, as a part of max HP.</summary>
    public const float CoffeeHeal = 0.5f, BeersHeal = 0.25f, CoffeeBreakHeal = 0.25f;
    public const float WorkoutMultiplier = 1.25f;
    public const int HypeFollowers = 50;
    public const int CronoId = 2, DeformedId = 3, ManaDryadId = 5;
    public const float CoffeeBreakChance = 0.1f;
    public const int CoffeeBreakMaxRounds = 3;

    // -- enemies from the tour list --
    /// <summary>The headline games: fixed fights, never random ones. They hit harder.</summary>
    public static bool IsBoss(TourGame g) => BossFight.Of(g) != null;
    /// <summary>Quest 64, the joke boss: any hit finishes it.</summary>
    public static bool FallsInOneHit(TourGame g) => Keys.Normalize(g.Name) == Keys.Normalize("Quest 64");

    /// <summary>How far below 10 it was rated: worse games are stronger. Unrated games count as a 5.</summary>
    static float Badness(TourGame g) => 10 - (g.Rating > 0 ? g.Rating : 5);

    public static int EnemyHp(TourGame g) => (int)MathF.Round((g.Hours > 0 ? g.Hours : 20) * 20);
    public static int EnemyAtk(TourGame g) => (int)MathF.Round(14 + Badness(g) * 3) + (IsBoss(g) ? 8 : 0);
    public static int EnemyDef(TourGame g) => (int)MathF.Round(4 + Badness(g) * 2);
    public static int EnemyAgi(TourGame g) => (int)MathF.Round(12 + g.Rating);

    // -- rewards --
    public static int Bits(TourGame g) => (int)MathF.Round((11 - (g.Rating > 0 ? g.Rating : 5)) * 10);
    public static int Exp(TourGame g) => EnemyHp(g) / 4;
    public const int LovePerGame = 5, LovePerMonster = 1, FollowersPerBattle = 1;
    /// <summary>What a viewer brings for each game they picked, once it is in the Dex and Cracen has talked to them.</summary>
    public const int FollowersPerPick = 5;
    /// <summary>EXP needed to go from this level to the next.</summary>
    public static int ExpToNext(int level) => 60 * level;

    // -- monsters --
    /// <summary>Rounds the party holds out in a fight that somebody rescues them from.</summary>
    public const int RescueRounds = 2;
    /// <summary>The Patamon Hat's Boom Bubble.</summary>
    public const float BoomBubble = 1.5f;

    // -- random battles --
    /// <summary>The games a room can still throw at you: its list, minus the ones already in the Dex.</summary>
    public static List<TourGame> Pool(IEnumerable<int> games) =>
        Database.I.Tour.Games.Where(g => games.Contains(g.Number) && !GameState.I.Dex.Contains(g.Number)).ToList();

    /// <summary>Steps until the next random battle: around the map's encounter_step, stretching to twice that as
    /// the room's games run out. Never right on top of the last one.</summary>
    public static int StepsToBattle(int encounterStep, int left, int total)
    {
        float n = encounterStep * (2 - left / (float)Math.Max(1, total));
        return 5 + (int)(Rng.NextDouble() * n / 2 + Rng.NextDouble() * n / 2);
    }
}

/// <summary>Confused enemies may hit their own side; blind and tipsy ones may miss.</summary>
public enum Ail { Confused, Blind, Tipsy }

/// <summary>Someone in a battle: a party member, a tour game or a monster.</summary>
public class Battler
{
    public string Name = "";
    public GameActor? Actor;
    public TourGame? Game;
    public Monster? Monster;
    public bool IsEnemy => Actor == null;
    /// <summary>Bits a thief has on it, and whether it got away.</summary>
    public int Stolen;
    public bool Fled { get; private set; }
    public bool Defending;
    int _hp;
    int _mhp;
    readonly Dictionary<Stat, float> _buffs = new();
    readonly Dictionary<Stat, (float by, int rounds)> _changes = new();
    readonly Dictionary<Ail, int> _ails = new();
    /// <summary>Rounds left until they are back (Deformed's coffee breaks).</summary>
    public int Away;
    /// <summary>A boss building up its big attack, which Crono's Meow can stop.</summary>
    public bool Charging;
    public readonly BossFight? Boss;
    /// <summary>Which form a boss is in, counting from 0; the one after its last listed form is the box art.</summary>
    public int Form { get; private set; }
    public bool FinalForm => Boss == null || Form >= Boss.Forms.Length;
    /// <summary>Normal attacks since this form began or last let its big attack go.</summary>
    public int TurnsSinceBig;

    public Battler(GameActor actor, IEnumerable<Stat> buffs)
    {
        Actor = actor;
        Name = actor.Name;
        foreach (var b in buffs) _buffs[b] = _buffs.GetValueOrDefault(b, 1) * BattleRules.BuffMultiplier;
    }

    public Battler(TourGame game)
    {
        Game = game;
        Name = game.Name;
        Boss = BossFight.Of(game);
        StartForm();
    }

    public Battler(Monster monster)
    {
        Monster = monster;
        Name = monster.Name;
        _hp = _mhp = monster.Hp;
    }

    /// <summary>Runs from the battle.</summary>
    public void Flee() { Fled = true; _hp = 0; }
    /// <summary>Another just like it takes its place.</summary>
    public void Refill() => _hp = _mhp;

    void StartForm()
    {
        // A form with a name of its own fights under it; the game's name waits for the box art.
        Name = !FinalForm && Boss!.Forms[Form].Name is { Length: > 0 } own ? own : Game!.Name;
        float part = Boss == null ? 1 : FinalForm ? 1 - Boss.Forms.Sum(f => f.Hp) : Boss.Forms[Form].Hp;
        _hp = _mhp = Math.Max(1, (int)MathF.Round(BattleRules.EnemyHp(Game!) * part));
        TurnsSinceBig = 0;
    }

    /// <summary>A beaten boss form gives way to the next, with fresh HP.</summary>
    public void NextForm()
    {
        Form++;
        StartForm();
    }

    /// <summary>A party member's HP is their real one, so it carries over between battles.</summary>
    public int Hp { get => Actor?.Hp ?? _hp; private set { if (Actor != null) Actor.Hp = value; else _hp = value; } }
    public int Mhp => Actor?.Mhp ?? _mhp;
    public bool Alive => Hp > 0;
    public int Atk => Get(Stat.Atk);
    public int Def => Get(Stat.Def);
    public int Agi => Get(Stat.Agi);
    public int Mp => Actor?.Mp ?? 0;
    /// <summary>Standing and not off getting coffee.</summary>
    public bool Present => Alive && Away == 0;
    public bool Wears(string item) => Actor?.Equipped(EquipSlot.Special) == item;

    public bool Has(Ail a) => _ails.ContainsKey(a);
    public void Afflict(Ail a) => _ails[a] = BattleRules.EffectRounds + 1;
    /// <summary>Multiplies a stat for a few rounds. A new change replaces the last one to that stat.</summary>
    public void Change(Stat s, float by) => _changes[s] = (by, BattleRules.EffectRounds + 1);

    public void EndRound()
    {
        Defending = false;
        foreach (var (s, (by, n)) in _changes.ToList()) if (n > 1) _changes[s] = (by, n - 1); else _changes.Remove(s);
        foreach (var (a, n) in _ails.ToList()) if (n > 1) _ails[a] = n - 1; else _ails.Remove(a);
    }

    /// <summary>Icons (IconSet numbers) for everything currently affecting them.</summary>
    public IEnumerable<int> Marks()
    {
        foreach (var (s, (by, _)) in _changes.OrderBy(c => c.Key)) yield return (by > 1 ? 64 : 80) + (int)s;
        foreach (var a in _ails.Keys.Order()) yield return a switch { Ail.Blind => 19, Ail.Confused => 21, _ => 5 };
    }

    int Get(Stat s) => (int)MathF.Round(Base(s) * (_changes.TryGetValue(s, out var c) ? c.by : 1));

    float Base(Stat s)
    {
        if (Actor != null) return Actor.Param(s) * _buffs.GetValueOrDefault(s, 1);
        if (Monster != null) return s switch { Stat.Atk => Monster.Atk, Stat.Def => Monster.Def, _ => Monster.Agi };
        return s switch
        {
            Stat.Atk => BattleRules.EnemyAtk(Game!),
            Stat.Def => BattleRules.EnemyDef(Game!),
            _ => BattleRules.EnemyAgi(Game!),
        };
    }

    /// <summary>Takes a hit from someone and returns the damage done.</summary>
    public int TakeHit(Battler from, float multiplier = 1) => Take(BattleRules.Damage(from.Atk, Def, multiplier));

    /// <summary>Takes this much damage (less when defending) and returns what it came to.</summary>
    public int Take(int damage)
    {
        if (Defending) damage = Math.Max(1, (int)MathF.Round(damage * BattleRules.DefendMultiplier));
        if (Game != null && BattleRules.FallsInOneHit(Game)) damage = Math.Max(damage, Hp);
        Hp = Math.Max(Monster is { LastStanding: true } ? 1 : 0, Hp - damage);
        if (Hp == 0) { _changes.Clear(); _ails.Clear(); Charging = false; }
        return damage;
    }

    /// <summary>Gives back a part of max HP and returns how much that came to.</summary>
    public int Heal(float part)
    {
        int before = Hp;
        Hp = Math.Min(Mhp, Hp + (int)MathF.Round(Mhp * part));
        return Hp - before;
    }
}
