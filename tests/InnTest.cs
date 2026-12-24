using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// Fidel's inn in Onett, played: in through the burger shop's door, over to Fidel at the kitchen counter, a stay he
/// can't be paid for, a paid stay (Bits taken, party healed, a dinner rolled), more stays to see every dinner, and back out.
/// Screenshots go to user://inn_N.png. Run with a window: Godot --path . res://tests/inn_test.tscn
/// </summary>
public partial class InnTest : Node
{
    Main _main = null!;
    int _shot;
    Player P => _main.Map!.Player;
    GameState S => GameState.I;

    public override async void _Ready()
    {
        _main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(_main);
        await Wait(10);
        await _main.DebugLeaveTitle();
        await DebugMenu.Teleport(_main, 9); // Onett
        await Wait(30);

        // From just below the burger shop's door, walk up into it.
        P.MoveTo(26, 10); P.Direction = 8;
        await Wait(5);
        await Walk(Controls.Up, 1);
        for (int i = 0; i < 300 && _main.Map!.MapId != 16; i++) await Wait(1); // the door swings open first
        for (int i = 0; i < 100 && !Crono.IsMoving && !Crono.IsJumping; i++) await Wait(1);
        bool entered = _main.Map!.MapId == 16 && P.X == 10 && P.Y == 13;
        await Shot();                                                     // 0: just inside, Crono out of the party's pocket
        bool checkedBowl = await BowlScene(shots: true);                  // 1-2: at the bowl, on his way back

        // Up to row 8, along to the counter in front of Fidel.
        await Walk(Controls.Up, 5); await Walk(Controls.Right, 4); await Face(Controls.Up);
        bool atCounter = P.X == 14 && P.Y == 8;

        // Too poor: nothing is taken and nobody heals.
        S.GainGold(-S.Gold + 5);
        foreach (var a in S.Members) { a.Hp = 1; a.Mp = 0; }
        await Talk(yes: true);
        bool tooPoor = S.Gold == 5 && S.Members.All(a => a.Hp == 1);

        // Paid: 20 Bits, everybody healed at least half, a dinner named.
        S.GainGold(100);
        await Talk(yes: true, shots: true);
        bool paid = S.Gold == 105 - Database.I.Inn.Price;
        bool healed = S.Members.All(a => a.Hp >= a.Mhp / 2);
        string meal = _main.LastMeal;

        // Saying no costs nothing.
        int before = S.Gold;
        await Talk(yes: false);
        bool declined = S.Gold == before;

        // More stays straight through the API until every dinner has come up.
        var seen = new HashSet<string> { meal };
        S.GainGold(10000);
        for (int i = 0; i < 40 && seen.Count < Database.I.Inn.Meals.Count; i++)
        {
            foreach (var a in S.Members) { a.Hp = 1; a.Mp = 0; }
            int buffs = S.NextBattleBuffs.Count;
            await _main.StayAtInn();
            seen.Add(_main.LastMeal);
            var m = Database.I.Inn.Meals.First(x => x.Name == _main.LastMeal);
            bool full = S.Members.All(a => a.Hp == a.Mhp);
            bool buffed = S.NextBattleBuffs.Count == buffs + 1;
            if (full != (m.Heal == InnMeal.Heals.Full) || buffed != (m.Buff != InnMeal.Buffs.None))
                { GD.Print($"BAD meal {m.Name}: full={full} buffed={buffed}"); seen.Add("BAD"); }
        }
        bool everyMeal = seen.Count == Database.I.Inn.Meals.Count && !seen.Contains("BAD");

        // Back down to the door and out.
        await Walk(Controls.Left, 4); await Walk(Controls.Down, 8);
        await Wait(60);
        bool left = _main.Map!.MapId == 14 && P.X == 26 && P.Y == 10;
        await Shot();                                                     // 5: back in Onett

        // In again, still holding up: Crono checks the bowl again and Cracen stays put until he's done.
        P.Direction = 8;
        Input.ActionPress(Controls.Up);
        for (int i = 0; i < 200 && _main.Map!.MapId != 16; i++) await Wait(1);
        if (_main.Map!.MapId != 16) // say where he got stuck: the checks below need the inn's Crono
        {
            GD.Print($"RESULT FAIL: never got back into the inn. at={_main.Map.MapId}:{P.X},{P.Y} facing={P.Direction} left={left} holdingUp={Input.IsActionPressed(Controls.Up)} busy={_main.IsBusy} scene={GameApi.SceneRunning} message={_main.Message.IsOpen} focused={GetWindow().HasFocus()}");
            Input.ActionRelease(Controls.Up);
            GetTree().Quit(1);
            return;
        }
        for (int i = 0; i < 100 && !Crono.IsMoving && !Crono.IsJumping; i++) await Wait(1);
        bool held = P.X == 10 && P.Y == 13;
        Input.ActionRelease(Controls.Up);
        bool again = held && await BowlScene();

        // Without Crono in the party nothing plays.
        S.RemoveActor(2);
        await _main.Transfer(14, 26, 10, 8, 2);
        await _main.Transfer(16, 10, 13, 8, 2);
        await Wait(10);
        bool alone = !_main.IsBusy && !Crono.HasPage;

        GD.Print($"RESULT entered={entered} checkedBowl={checkedBowl} again={again} alone={alone} atCounter={atCounter} tooPoor={tooPoor} paid={paid} healed={healed} meal={meal} declined={declined} everyMeal={everyMeal} ({string.Join(", ", seen)}) left={left} at={_main.Map!.MapId}:{P.X},{P.Y}");
        GetTree().Quit(entered && checkedBowl && again && alone && atCounter && tooPoor && paid && healed && declined && everyMeal && left ? 0 : 1);
    }

    MapEvent Crono => _main.Map!.Events.First(e => e.EventName == "Crono");

    /// Watches Crono's trip to Filly's bowl. True if he got to it, came back and was put away.
    async Task<bool> BowlScene(bool shots = false)
    {
        bool reached = false, back = false;
        for (int i = 0; i < 900 && _main.IsBusy; i++)
        {
            await Wait(1);
            if (!reached && Crono.X == 6 && Crono.Y == 12 && !Crono.IsMoving)
            {
                reached = true;
                if (shots) { await Wait(50); await Shot(); }
            }
            if (reached && !back && Crono.X == 8 && Crono.Direction == 6) { back = true; if (shots) await Shot(); }
        }
        await Wait(5);
        return reached && back && !_main.IsBusy && Crono.Erased && P.X == 10 && P.Y == 13;
    }

    /// Talks to Fidel, picks Yes or No, and clicks through to the end.
    async Task Talk(bool yes, bool shots = false)
    {
        await Press(Controls.Confirm); await Wait(30);
        await Wait(90); // the offer types out and its Yes/No comes up
        if (shots) await Shot();                                          // 3: the offer
        if (!yes) await Press(Controls.Down);
        await Press(Controls.Confirm);
        for (int i = 0; i < 400 && _main.IsBusy; i++)
        {
            if (_main.Message.IsOpen) { if (shots) { await Wait(10); await Shot(); shots = false; } await Press(Controls.Confirm); } // 4: after dinner
            await Wait(2);
        }
        await Wait(10);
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
        GetViewport().GetTexture().GetImage().SavePng($"user://inn_{_shot++}.png");
    }
}
