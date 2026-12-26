using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// Battles, played with real key presses. --part=1: the damage and rating sums, a random battle found by walking the
/// Persona 5 cave and won with a perfect Rate, what it pays, a wrong rating, and a room that has run out of games.
/// --part=2: Skip grinding (a game escapes the Dex), Quest 64 in one hit, Persona 5 refusing to be escaped from, and
/// losing (game over, back to the title). Screenshots go to user://battle_PART_N.png.
/// --part=3: every skill and item, with the whole party and fixed dice.
/// --part=4: the Persona 5 boss: its forms, calendar, All-Out Attack, box-art finish, and running out of time.
/// Run with a window: Godot --path . res://tests/battle_test.tscn -- --part=1 (the parts can run at the same time)
/// </summary>
public partial class BattleTest : Node
{
    Main _main = null!;
    int _shot, _part;
    readonly List<string> _bad = new();
    Player P => _main.Map!.Player;
    static GameState S => GameState.I;

    public override async void _Ready()
    {
        _part = OS.GetCmdlineUserArgs().Contains("--part=4") ? 4 : OS.GetCmdlineUserArgs().Contains("--part=3") ? 3 : OS.GetCmdlineUserArgs().Contains("--part=2") ? 2 : 1;
        _main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(_main);
        Engine.PhysicsTicksPerSecond = 180; Engine.TimeScale = 3; // game logic counts frames: this plays it three times as fast
        BattleRules.Rng = new Random(7);
        await Wait(10);
        await _main.DebugLeaveTitle();
        if (_part == 1) { Sums(); await RandomBattles(); } else if (_part == 3) await SkillsAndItems(); else if (_part == 4) await PersonaFight(); else await EscapesBossesAndLosing();
        GD.Print($"RESULT part {_part} " + (_bad.Count == 0 ? "PASS" : "FAIL " + string.Join("; ", _bad)));
        GetTree().Quit(_bad.Count);
    }

    void Check(bool ok, string what) { if (!ok) _bad.Add(what); }

    static TourGame Game(string name) => Database.I.Tour.Games.First(g => g.Name == name);

    void Sums()
    {
        var hits = Enumerable.Range(0, 2000).Select(_ => BattleRules.Damage(20, 12)).ToList();
        Check(hits.Min() >= 50 && hits.Max() <= 62 && Math.Abs(hits.Average() - 56) < 1, $"damage {hits.Min()}-{hits.Max()}, average {hits.Average()}");
        Check(BattleRules.Damage(1, 99) == 1, "a hopeless hit still does 1");
        var g = Game("Suikoden"); // rated 6, 20.4 hours
        Check(BattleRules.EnemyHp(g) == 408 && BattleRules.Bits(g) == 50, "Suikoden's HP and Bits");
        Check(BattleRules.RateMultiplier(g, 6) == 3 && BattleRules.RateMultiplier(g, 7) == 1.5f && BattleRules.RateMultiplier(g, 8) == 1, "rate multipliers");
        Check(BattleRules.EnemyAtk(Game("Yggdra Union: We'll Never Fight Alone")) > BattleRules.EnemyAtk(g), "worse games hit harder");
        // Every game can be fought: real numbers, and the party's hits do something.
        foreach (var x in Database.I.Tour.Games)
            Check(BattleRules.EnemyHp(x) > 0 && 20 * 4 - BattleRules.EnemyDef(x) * 2 > 20 && BattleRules.Bits(x) > 0, $"numbers for {x.Name}");
        // Every name and verdict fits the message box, on two pages at most.
        foreach (var x in Database.I.Tour.Games)
            foreach (var line in new[] { $"{x.Name} joins the JRPGRPG List Dex.", $"{x.Name} escaped from the JRPGRPG List Dex!", $"Cracen rates {x.Name} 10 out of 10.", $"{x.Name} takes 1000 damage.", $"Chosen by {x.PickedBy}.", BattleScreen.Verdict(x) })
            {
                var pages = BattleScreen.Pages(line);
                Check(pages.Count <= 2 && string.Join(" ", pages).Replace("\n", " ") == line.Replace("\n", " ") && pages.SelectMany(x => x.Split((char)10)).All(l => RmWindow.Font.GetStringSize(l, HorizontalAlignment.Left, -1, RmWindow.FontSize).X <= BattleScreen.LogTextWidth), $"too long: {line}");
            }
        // About how the first fights go for a new party, attacking only.
        foreach (int n in new[] { 1, 2, 5, 8, 27, 25 })
        {
            var e = Database.I.Tour.Games.First(x => x.Number == n);
            float perRound = 20 * 4 - BattleRules.EnemyDef(e) * 2 + 22 * 4 - BattleRules.EnemyDef(e) * 2;
            float rounds = MathF.Ceiling(BattleRules.EnemyHp(e) / perRound);
            GD.Print($"BALANCE {e.Name}: HP {BattleRules.EnemyHp(e)} ATK {BattleRules.EnemyAtk(e)} DEF {BattleRules.EnemyDef(e)}, {rounds} rounds, costs the party about {rounds * (BattleRules.EnemyAtk(e) * 4 - 30):0} of 1244 HP");
        }
    }

    async Task RandomBattles()
    {
        await Teleport("Persona 5 cave"); GameApi.I.LeaveParty("MisterJRPG");
        await Walk(Controls.Up, 2);
        Check(_main.Battle == null, "no battle at the entrance");
        P.MoveTo(13, 19);
        _main.DebugBattleSoon();
        await Walk(Controls.Left, 1);
        await UntilTurn();
        await Shot(); // 0: the battle's first turn
        var foe = _main.Battle!.Enemies.First();
        Check(foe.Game!.Number <= 10, $"{foe.Name} doesn't belong in this room");
        Check(!S.Dex.Contains(foe.Game.Number), "already in the Dex");

        // A perfect Rate from Cracen, and Crono meows, until it is beaten.
        int hp = foe.Hp;
        await Press(Controls.Down); await Press(Controls.Confirm); // Rate
        await Wait(4); await Shot(); // 1: picking a score
        await PickScore(BattleRules.RoundedRating(foe.Game));
        await Until(() => Log("Crono")); await Press(Controls.Confirm); // Crono: Meow, all he can do
        await Until(() => Log(foe.Game.Verdict == "" ? "Critical" : BattleScreen.Verdict(foe.Game))); await Wait(3); await Shot(); // 2: the verdict
        await Until(() => foe.Hp < hp && Log("takes"));
        await Wait(6); await Shot(); // 3: the hit
        int turns = 1;
        while (_main.Battle != null && foe.Alive && turns < 20)
        {
            if (!await UntilTurn()) break;
            await Press(Controls.Down); await Press(Controls.Confirm); await Wait(4);
            await PickScore(turns == 1 ? BattleRules.RoundedRating(foe.Game) % 10 + 3 > 10 ? 1 : BattleRules.RoundedRating(foe.Game) - 3 : BattleRules.RoundedRating(foe.Game));
            await Until(() => Log("Crono") || Log("rates")); if (Log("What will Crono")) await Press(Controls.Confirm);
            if (turns == 1) { await Until(() => Log("argues") || !foe.Alive); Check(Log("argues"), "a wrong rating starts an argument"); }
            turns++;
            await Until(() => !foe.Alive || Log("What will"));
        }
        await Until(() => Log("joins")); await Wait(3); await Shot(); // 4: the win
        if (foe.Game!.Verdict != "") { await Until(() => Log(BattleScreen.Verdict(foe.Game)) || _main.Battle == null, press: true); Check(_main.Battle != null, "the verdict after a win"); }
        await Until(() => _main.Battle == null, press: true); await Wait(40);
        var g = foe.Game;
        GD.Print($"FOUGHT {g.Name}: {turns} rounds, party HP {string.Join(", ", S.Members.Select(a => $"{a.Name} {a.Hp}/{a.Mhp} lv{a.Level}"))}");
        Check(!_main.IsBusy, "back in control after the win");
        Check(S.Dex.SetEquals(new[] { g.Number }), "the Dex entry");
        Check(S.Gold == BattleRules.Bits(g) && S.LoveOfJrpgs == 5 && S.Followers == 0, $"rewards: {S.Gold} Bits, {S.LoveOfJrpgs} Love, {S.Followers} followers");
        var crono = S.Members.First(a => a.Name == "Crono");
        Check(S.Members.First().Level == 1 && S.Members.First().Exp == 0, "Cracen stays level 1");
        Check(crono.Level > 1 || crono.Exp == BattleRules.Exp(g), "Crono's EXP");
        await Shot(); // 5: back on the map

        // EXP is saved.
        crono.Exp = 17;
        var copy = System.Text.Json.JsonSerializer.Deserialize<GameActor>(System.Text.Json.JsonSerializer.Serialize(crono, new System.Text.Json.JsonSerializerOptions { IncludeFields = true }), new System.Text.Json.JsonSerializerOptions { IncludeFields = true })!;
        Check(copy.Exp == 17 && copy.Level == crono.Level, "EXP in saves");

        // With the room's ten games beaten it goes quiet.
        for (int n = 1; n <= 10; n++) S.Dex.Add(n);
        P.MoveTo(13, 19); _main.DebugBattleSoon();
        await Walk(Controls.Left, 3); await Wait(40);
        Check(_main.Battle == null && !_main.IsBusy, "a finished room is quiet");
    }

    async Task EscapesBossesAndLosing()
    {
        // Skip grinding: out at once, and the one beaten game gets away.
        await Teleport("Persona 5 cave"); GameApi.I.LeaveParty("MisterJRPG");
        S.Dex.Add(Game("Atelier Firis: The Alchemist and the Mysterious Journey").Number); // the longest name: two pages
        P.MoveTo(13, 19); _main.DebugBattleSoon();
        await Walk(Controls.Left, 1);
        await UntilTurn();
        await Press(Controls.Up); await Press(Controls.Confirm); // up from Attack wraps to Skip grinding
        await Until(() => Log("escaped")); await Wait(3); await Shot(); // 0
        await Until(() => _main.Battle == null, press: true); await Wait(40);
        Check(S.Dex.Count == 0 && S.Gold == 0 && !_main.IsBusy, "skip grinding");

        // Two enemies at once: pick the second one with Right, and Cancel goes back to Cracen's turn.
        BattleRules.Rng = new FixedDice { Value = 0.5 }; // no lucky meows here
        var fight = _main.RunBattle(new[] { Game("Suikoden"), Game("Golden Sun") }, true, true);
        await UntilTurn();
        await Press(Controls.Confirm); await Wait(4); await Press(Controls.Right); await Wait(3);
        Check(Log("Golden Sun"), "picking a target"); await Shot(); // 1
        await Press(Controls.Confirm); await Until(() => Log("What will Crono"));
        await Press(Controls.Cancel); await Wait(4); Check(Log("What will Cracen"), "going back a turn");
        await Press(Controls.Confirm); await Wait(4); await Press(Controls.Right); await Press(Controls.Confirm);
        await Until(() => Log("What will Crono")); await Press(Controls.Down); await Press(Controls.Confirm);
        await Until(() => Log("Crono uses Meow"));
        await UntilTurn();
        var foes = _main.Battle!.Enemies.ToList();
        Check(foes[0].Hp == foes[0].Mhp && foes[1].Hp < foes[1].Mhp, "the hit landed on the picked target");
        // Lose with canLose on: no game over, everyone gets back up with 1 HP.
        foreach (var a in S.Members) a.Hp = 1;
        while (!fight.IsCompleted) await Press(Controls.Confirm);
        Check(fight.Result == BattleResult.Lost && S.Members.All(a => a.Hp >= 1) && _main.Map != null, "losing a fight you may lose");
        foreach (var a in S.Members) a.RecoverAll();

        BattleRules.Rng = new Random(7);

        // Quest 64 goes down in one hit.
        fight = _main.RunBattle(new[] { Game("Quest 64") }, true, false);
        await UntilTurn();
        var quest = _main.Battle!.Enemies.First();
        await Press(Controls.Confirm); await Until(() => Log("What will Crono")); await Press(Controls.Confirm);
        await Until(() => Log("takes") && Log("Quest"));
        Check(!quest.Alive, "Quest 64 in one hit");
        while (!fight.IsCompleted) await Press(Controls.Confirm);
        Check(fight.Result == BattleResult.Won && S.Dex.Contains(34), "beating Quest 64");

        // Persona 5 in its own room: no skipping, and with 1 HP each the party loses.
        await Teleport("Persona 5 cave: throne room"); GameApi.I.LeaveParty("MisterJRPG");
        P.MoveTo(10, 8); await Face(Controls.Up);
        await Press(Controls.Confirm);
        await Until(() => _main.Battle != null, press: true); await UntilTurn(); await Shot(); // 2
        await Press(Controls.Up); await Press(Controls.Confirm); await Wait(5);
        Check(_main.Battle != null && Log("What will Cracen"), "Persona 5 can't be skipped");
        await Press(Controls.Down); // off the greyed-out command, back to Attack
        foreach (var a in S.Members) a.Hp = 1;
        await Until(() => _main.Battle == null, press: true);
        await Wait(90); await Shot(); // 3: game over
        await Press(Controls.Confirm); await Wait(120); await Shot(); // 4: the title
        Check(_main.Map == null && !GameApi.SceneRunning, "back at the title after a loss");
    }

    /// Dice that always land on the same number, so every outcome is known.
    class FixedDice : Random
    {
        public double Value;
        public override double NextDouble() => Value;
        public override int Next(int n) => (int)(Value * n);
    }

    async Task SkillsAndItems()
    {
        await Teleport("Persona 5 cave"); GameApi.I.LeaveParty("MisterJRPG");
        foreach (var n in new[] { "Crono", "Deformed", "MisterJRPG", "ManaDryad" }) GameApi.I.JoinParty(n);
        foreach (var k in S.Items.Keys.ToList()) S.GainItem(k, -99);
        S.GainItem("potion", 1);
        S.Followers = 250;
        var dice = new FixedDice { Value = 0.2 }; // good enough for every skill to work, and for blind or tipsy attacks to miss
        BattleRules.Rng = dice;
        _ = _main.RunBattle(new[] { Game("Clair Obscur: Expedition 33"), Game("Yakuza: Like a Dragon") }, true, true);
        await UntilTurn();
        var foes = _main.Battle!.Enemies.ToList();
        var party = _main.Battle.Party.ToList();
        Battler cracen = party[0], crono = party[1], deformed = party[2], mister = party[3], mana = party[4];
        void Full() { foreach (var m in party) m.Actor!.RecoverAll(); }

        // Round 1: Cancel leaves the skill list; Follower Strike, Meow, Coffee, Pun-ishment, Ring Fit Workout.
        await Command("Skills"); await Shot(); // 0: Cracen's skills
        await Press(Controls.Cancel); await Wait(4);
        Check(Log("What will Cracen"), "cancelling the skill list");
        cracen.Actor!.Hp = 100;
        await Press(Controls.Confirm); await Pick(cracen, "follower_strike"); await Press(Controls.Confirm);
        await Until(() => Log("What will Crono")); await Wait(3); await Press(Controls.Down); await Shot(); // Crono's one command
        await Press(Controls.Confirm);
        await Skill(deformed, "coffee"); await Shot(); // 1: who gets it (Deformed first)
        await Press(Controls.Left); await Press(Controls.Left); await Press(Controls.Confirm);
        await Skill(mister, "pun_ishment");
        int hp0 = foes[0].Hp, hp1 = foes[1].Hp;
        await Skill(mana, "ring_fit_workout");
        await Until(() => Log("ATK and DEF rise"));
        Check(!Log("Crono") && hp0 == foes[0].Hp, "ManaDryad acts first");
        await Until(() => Log("Meow")); await Until(() => Log("'s ATK rises"));
        await Until(() => Log("Cracen recovers")); int healed = cracen.Hp; await Wait(3); await Shot(); // 2: a heal, and status icons
        await Until(() => Log("Follower Strike")); int before = foes[0].Hp; await Until(() => Log("takes")); 
        Check(before - foes[0].Hp == (int)MathF.Round(25 * 4 * 2 * 0.94f), $"Follower Strike did {before - foes[0].Hp}");
        await UntilTurn();
        Check(foes[1].Hp < hp1 && before < hp0, "Pun-ishment hits everyone");
        Check(healed >= 100 + 281 - 60, $"Coffee left Cracen on {healed}");
        Check(party.All(m => m.Def > m.Actor!.Param(Stat.Def)) && mister.Atk == (int)MathF.Round(mister.Actor!.Param(Stat.Atk) * 1.25f), "the workout");
        Check(cracen.Mp == 41 - 8 && mana.Mp == mana.Actor!.Mmp - 12 && crono.Mp == crono.Actor!.Mmp, "MP spent");

        // Round 2: the only Potion can't be picked twice; a confused enemy hits the other; beers, tipsy; Hype.
        Full(); cracen.Actor.Hp = 200;
        await Command("Items"); await Wait(3); await Shot(); // 3: the bag
        await Press(Controls.Confirm); await Wait(4); await Press(Controls.Confirm); await Until(() => Log("What will Crono")); await Wait(3); await Press(Controls.Confirm);
        await Until(() => Log("What will Deformed")); await Command("Items");
        Check(_main.Battle!.LogText == "What will Deformed do?", "the same Potion twice");
        await Press(Controls.Up); await Press(Controls.Confirm); await Pick(deformed, "round_of_beers");
        await Skill(mister, "dragon_quest_ion"); await Press(Controls.Confirm);
        hp1 = foes[1].Hp; hp0 = foes[0].Hp;
        await Skill(mana, "hype");
        await Until(() => Log(foes[0].Name + " is confused")); await Until(() => Log("recovers 50")); await Wait(3); await Shot(); // 4: confused
        Check(S.ItemCount("potion") == 0, "the Potion is used up");
        await UntilTurn();
        Check(foes[0].Has(Ail.Confused) && foes[1].Hp < hp1 && !foes[1].Has(Ail.Confused), "a confused enemy hits the other one");
        Check(party.All(m => m.Has(Ail.Tipsy)), "tipsy");

        // Round 3: Hype's followers count, reviving, Fuzzy Pickles, tipsy misses.
        Full(); mister.Actor!.Hp = 0; dice.Value = 0.2;
        await Skill(cracen, "follower_strike"); await Press(Controls.Confirm);
        await Until(() => Log("What will Crono")); await Wait(3); await Press(Controls.Confirm);
        await Skill(deformed, "you_ll_be_fiiine"); await Press(Controls.Confirm);
        await Until(() => Log("What will MisterJRPG")); await Command("Defend"); // he was still up when the round began
        await Skill(mana, "fuzzy_pickles");
        await Until(() => Log(foes[0].Name + " is blind"));
        await Until(() => Log("MisterJRPG gets back up")); Check(mister.Hp == 1, "revived at 1 HP");
        await Until(() => Log("Follower Strike")); before = foes[0].Hp; await Until(() => Log("takes"));
        Check(before - foes[0].Hp == (int)MathF.Round(cracen.Atk * 4 * (1 + 300 / 250f) * 0.94f), "Hype adds followers");
        await UntilTurn(); await Shot(); // 5: blind and confused

        // Round 4: a tipsy attack misses, and at worst luck Leif Alone lands while everything else fizzles.
        Full(); hp0 = foes[0].Hp;
        await Command("Defend");
        await Until(() => Log("What will Crono")); await Wait(3); await Press(Controls.Confirm);
        await Until(() => Log("What will Deformed")); await Command("Attack"); await Press(Controls.Confirm);
        await Skill(mister, "leif_alone"); await Press(Controls.Confirm);
        await Until(() => Log("What will ManaDryad")); await Command("Defend");
        dice.Value = 0.99;
        await Until(() => Log("Leif Alone")); before = foes[0].Hp; await Until(() => Log("takes"));
        Check(before - foes[0].Hp > mister.Atk * 4, "Leif Alone");
        dice.Value = 0.2; before = foes[0].Hp;
        await Until(() => Log("Deformed misses")); Check(foes[0].Hp == before, "a tipsy miss");
        dice.Value = 0.99;
        await UntilTurn();

        // Deformed goes for coffee: no command for him, nobody hits him, and he is back a round later with a heal.
        Full();
        await AllDefend();
        await Until(() => Log("attacks")); dice.Value = 0.05;
        await Until(() => Log("leaves to get coffee")); await UntilTurn(); await Shot(); // 6: out getting coffee
        Check(deformed.Away == 1 && !deformed.Present, "Deformed is away");
        dice.Value = 0.99; int his = deformed.Hp;
        cracen.Actor.Hp = 300; crono.Actor!.Hp = 300;
        await AllDefend("Deformed");
        await Until(() => Log("back with coffee")); Check(deformed.Hp == his, "nobody hits someone who is away");
        int low = crono.Hp; await UntilTurn(); Check(crono.Hp > low && deformed.Present, "his coffee run heals the party");

        // More of Meow's miracles, with the "Meow" item on: confusing everyone, getting the fallen up, healing.
        S.GainItem("meow", 1); crono.Actor!.Equip(EquipSlot.Special, "meow"); Full(); dice.Value = 0.9;
        await AllDefend(); await Until(() => Log(foes[1].Name + " is confused")); await UntilTurn(); Full();
        await AllDefend(); mana.Actor!.Hp = 0; await Until(() => Log("ManaDryad gets back up")); Check(mana.Hp == 1, "Meow revives at 1 HP"); Full(); await UntilTurn();
        foreach (var m in party) m.Actor!.Hp = 250;
        dice.Value = 0.7;
        await AllDefend(); await Until(() => Log("The party recovers HP")); Check(crono.Hp > 250, "Meow heals"); await UntilTurn();
        dice.Value = 0.99;

        // Not enough MP: the skill is greyed out.
        cracen.Actor.Mp = 3;
        await Command("Skills"); await Press(Controls.Confirm); await Wait(4);
        Check(_main.Battle!.LogText == "Follower Strike", "no MP, no Follower Strike");
        await Press(Controls.Cancel); await Wait(4); await Press(Controls.Down); await Press(Controls.Down); await Press(Controls.Down); await Press(Controls.Confirm);
        await Until(() => _main.Battle == null, press: true); await Wait(40);
        Check(!_main.IsBusy, "back on the map");

        // Everyone at level 30: four-digit HP still fits five across.
        foreach (var m in S.Members) { m.Level = Math.Max(m.Level, m.Id == GameActor.CracenId ? 1 : 30); m.RecoverAll(); }
        S.Members.Last().Hp = 0;
        _ = _main.RunBattle(new[] { Game("Quest 64") }, true, true);
        await UntilTurn(); await Shot(); // 7
        await Press(Controls.Up); await Press(Controls.Confirm);
        await Until(() => _main.Battle == null, press: true);

        // Outside dice: the effects wear off after their rounds.
        var b = new Battler(Game("Suikoden"));
        b.Afflict(Ail.Blind); b.Change(Stat.Atk, 0.75f);
        for (int i = 0; i < BattleRules.EffectRounds; i++) b.EndRound();
        Check(b.Has(Ail.Blind) && b.Marks().Count() == 2, "effects last"); b.EndRound(); Check(!b.Marks().Any(), "effects end");
    }

    async Task PersonaFight()
    {
        await Teleport("Persona 5 cave: throne room");
        GameApi.I.JoinParty("MisterJRPG");
        void Full() { foreach (var a in S.Members) a.RecoverAll(); }
        var dice = new FixedDice { Value = 0.5 };
        BattleRules.Rng = dice;
        foreach (var n in new[] { "Persona 5", "Digimon World 2", "Ephemeral Fantasia", "Chrono Trigger" })
        {
            var x = new Battler(Game(n)); int hp = 0, forms = 0;
            for (; ; forms++) { hp += x.Mhp; if (x.FinalForm) break; x.NextForm(); }
            Check(forms > 0 && Math.Abs(hp - BattleRules.EnemyHp(Game(n))) <= 2 && Assets.Graphic("Battlers", x.Boss!.Forms[0].Battler) != null, $"{n}'s forms");
        }

        // Talk to it on the throne, as a player does.
        P.MoveTo(10, 8); await Face(Controls.Up); await Press(Controls.Confirm);
        await Until(() => _main.Battle != null, press: true); await UntilTurn();
        var boss = _main.Battle!.Enemies.Single();
        var crono = _main.Battle.Party.ElementAt(1);
        Check(boss.Form == 0 && _main.Battle.Days == 10, "it starts in its first form with 10 days");
        await Shot(); // 0
        await AllDefend(); await UntilTurn();
        Check(_main.Battle.Days == 9, "a day passes");
        dice.Value = 0.36; // the rare slice that resets the calendar
        await Command("Defend"); await Until(() => Log("What will Crono")); await Wait(3); await Press(Controls.Confirm); await Until(() => Log("What will MisterJRPG")); await Command("Defend");
        await Until(() => Log("goes back to the start")); Check(_main.Battle.Days == 10, "Meow resets the calendar");
        await UntilTurn(); dice.Value = 0.5;

        // First form down, then the second starts its All-Out Attack.
        await RateRound(boss, 1);
        Check(boss.Form == 1 && !S.Dex.Contains(25), "the second form"); Full();
        await Shot(); // 1
        await DefendUntilPreparing(); await Wait(3); await Shot(); // 2
        await UntilTurn(); Check(boss.Charging, "charging");
        Full();
        // Crono's Meow stops the first one.
        dice.Value = 0.2; int unhurt = boss.Hp; Full();
        await AllDefend(); await Until(() => Log("is interrupted")); await UntilTurn();
        Check(!boss.Charging && boss.Hp == unhurt, "Meow stops the All-Out Attack and does no damage");
        dice.Value = 0.36; await AllDefend(); await Until(() => Log("goes back to the start")); await UntilTurn(); // buy more days
        dice.Value = 0.5; await DefendUntilPreparing(); await UntilTurn(); Full();
        // This one lands: defending takes half of what the others take.
        await Command("Defend"); await Until(() => Log("What will Crono")); await Press(Controls.Confirm); await Until(() => Log("What will MisterJRPG")); await Command("Defend");
        await Until(() => Log("uses All-Out Attack")); await Until(() => Log("MisterJRPG takes")); await Wait(3); await Shot(); // 3
        int lostCrono = crono.Mhp - crono.Hp, lostCracen = S.Members.First().Mhp - S.Members.First().Hp;
        Check(lostCrono > lostCracen * 1.6f && S.Members.All(a => a.Hp > 0), $"All-Out Attack: Crono {lostCrono}, Cracen (defending) {lostCracen}");
        await UntilTurn(); Full();

        // The final form is the box art; only beating that adds it to the Dex.
        await RateRound(boss, 2); await Wait(20);
        Check(boss.FinalForm && _main.Battle != null && _main.Battle.Days < 0 && S.Dex.Count == 0, "the final form"); Full();
        await Shot(); // 4
        for (int i = 0; i < 12 && _main.Battle != null && boss.Alive; i++) { Full(); await RateRound(boss, 9); }
        await Until(() => Log("joins the JRPGRPG List Dex")); await Wait(3); await Shot(); // 5
        await Until(() => _main.Battle == null, press: true);
        Check(S.Dex.SetEquals(new[] { 25 }), "beating the box art adds it to the Dex");
        for (int i = 0; i < 60 && _main.IsBusy; i++) await Press(Controls.Confirm);
        Check(!_main.IsBusy && S.GetSelfSwitch(20, _main.Map!.Events.First(e => e.X == 10 && e.Y == 7).Id, "A"), "the boss is gone for good");

        // Dawdling: ten rounds without a scratch on it, and time runs out.
        dice.Value = 0.9; // Meow does nothing
        Full();
        var fight = _main.RunBattle(new[] { Game("Persona 5") }, false, true);
        await UntilTurn();
        for (int d = 10; d > 1; d--) { Full(); await AllDefend(); await Until(() => Log("What will Cracen") && _main.Battle!.Days == d - 1); }
        await Shot(); // 6
        Full(); await AllDefend(); await Until(() => Log("ran out of time")); await Wait(3); await Shot(); // 7
        await Until(() => fight.IsCompleted);
        Check(fight.Result == BattleResult.Lost, "out of time is a loss");
    }

    async Task DefendUntilPreparing()
    {
        for (int i = 0; i < 4 && !_main.Battle!.Enemies.First().Charging; i++)
        {
            await UntilTurn(); foreach (var a in S.Members) a.RecoverAll();
            await AllDefend(); await Until(() => Log("is preparing") || Log("What will Cracen"));
        }
        Check(Log("is preparing"), "the All-Out Attack is announced");
    }

    /// Cracen's perfect Rate, a meow, and MisterJRPG attacking, until the boss leaves this form or has been hit for a round too many.
    async Task RateRound(Battler boss, int untilForm)
    {
        for (int i = 0; i < 8 && boss.Alive && boss.Form < untilForm; i++)
        {
            if (!await UntilTurn()) return;
            foreach (var a in S.Members) a.RecoverAll();
            await Press(Controls.Down); await Press(Controls.Confirm); await Wait(4);
            await PickScore(BattleRules.RoundedRating(boss.Game!));
            await Until(() => Log("What will Crono")); await Press(Controls.Confirm);
            await Until(() => Log("What will MisterJRPG")); await Press(Controls.Confirm);
            await Until(() => !boss.Alive && boss.FinalForm || Log("What will Cracen"));
        }
    }

    /// Picks a command by name for whoever is choosing.
    async Task Command(string name)
    {
        await Wait(3);
        var names = Log("What will Cracen") ? new[] { "Attack", "Rate", "Skills", "Items", "Defend" } : new[] { "Attack", "Skills", "Items", "Defend" };
        for (int i = 0; i < Array.IndexOf(names, name); i++) await Press(Controls.Down);
        await Press(Controls.Confirm); await Wait(4);
    }

    async Task Pick(Battler who, string key)
    {
        await Wait(4);
        var keys = Database.I.Actor(who.Actor!.Id)!.Skills.Select(s => s.ResourcePath.GetFile().GetBaseName()).Where(k => k is not ("rate" or "skip_grinding")).ToList();
        for (int i = 0; i < keys.IndexOf(key); i++) await Press(Controls.Down);
        await Press(Controls.Confirm); await Wait(4);
    }

    async Task Skill(Battler who, string key)
    {
        await Until(() => Log($"What will {who.Name}"));
        await Command("Skills"); await Pick(who, key);
    }

    async Task AllDefend(string except = "")
    {
        foreach (var m in _main.Battle!.Party.Where(m => m.Name != except)) { await Until(() => Log($"What will {m.Name}")); if (m.Name == "Crono") { await Wait(3); await Press(Controls.Confirm); } else await Command("Defend"); }
    }

    bool Log(string text) => _main.Battle?.LogText.Contains(text) == true;

    /// Waits until Cracen (or whoever is first) is choosing. False if the battle ended instead.
    async Task<bool> UntilTurn()
    {
        await Until(() => Log("What will") || Log("joins"));
        await Wait(3);
        return Log("What will");
    }

    async Task Until(Func<bool> done, bool press = false, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
    {
        for (int i = 0; i < (press ? 500 : 4000) && !done(); i++) { if (press) await Press(Controls.Confirm); else await Wait(1); }
        if (!done()) { _bad.Add($"stuck waiting, log says: {_main.Battle?.LogText}"); GD.Print($"STUCK on \"{_main.Battle?.LogText}\" " + $" line {line}"); GD.Print($"RESULT part {_part} FAIL " + string.Join("; ", _bad)); GetTree().Quit(1); await Task.Delay(-1); }
    }

    async Task PickScore(int score)
    {
        for (int i = 5; i < score; i++) await Press(Controls.Right);
        for (int i = 5; i > score; i--) await Press(Controls.Left);
        await Press(Controls.Confirm);
    }

    async Task Teleport(string area)
    {
        await DebugMenu.Teleport(_main, Array.IndexOf(DebugMenu.Names, area));
        S.Dex.Clear(); S.LoveOfJrpgs = 0; S.Followers = 0; // as if nothing had been beaten yet
        await Wait(30);
    }

    async Task Walk(string dir, int tiles)
    {
        for (int i = 0; i < tiles; i++)
        {
            int x = P.X, y = P.Y;
            Input.ActionPress(dir);
            for (int f = 0; f < 40 && P.X == x && P.Y == y && !_main.IsBusy; f++) await Wait(1);
            Input.ActionRelease(dir);
            for (int f = 0; f < 40 && P.IsMoving; f++) await Wait(1);
            await Wait(2);
        }
    }

    async Task Face(string dir) { Input.ActionPress(dir); await Wait(1); Input.ActionRelease(dir); await Wait(4); }

    async Task Wait(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }

    async Task Press(string action)
    {
        Input.ActionPress(action);
        await Wait(2);
        Input.ActionRelease(action);
        await Wait(3);
    }

    async Task Shot()
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng($"user://battle_{_part}_{_shot++}.png");
    }
}
