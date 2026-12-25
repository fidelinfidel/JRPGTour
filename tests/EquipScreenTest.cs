using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// Drives the Equip menu with key presses and saves screenshots to user://equip_screen_N.png.
/// Run with a window (not headless): Godot --path . res://tests/equip_screen_test.tscn
/// Exit code 0 = Cracen wore the Promise Ring, Crono wore "Meow", and taking the ring off put it back in the bag.
/// </summary>
public partial class EquipScreenTest : Node
{
    Main _main = null!;
    int _shot;

    public override async void _Ready()
    {
        _main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(_main);
        for (int i = 0; i < 10; i++) await Wait(1);
        await _main.DebugLeaveTitle();
        await DebugMenu.Teleport(_main, 5); // JRPG Town: Cracen and Crono
        DebugMenu.GiveEveryItem();
        var s = GameState.I;
        const string ring = "barrelchan_promise_ring";

        var screen = new EquipScreen(_main);
        _main.AddChild(screen);
        var run = screen.Run();
        await Wait(10); await Shot();                                  // Cracen's slots
        for (int i = 0; i < 4; i++) await Press(Controls.Down);         // Special
        await Press(Controls.Confirm); await Press(Controls.Down); await Shot(); // choices: Barrel Hoop, ring, New PC, Old PC, take off
        await Press(Controls.Confirm); await Shot();                   // ring worn
        bool cracenRing = s.Actor(1).Equipped(EquipSlot.Special) == ring && s.ItemCount(ring) == 2;

        await Press(Controls.Right);                                   // Crono
        await Press(Controls.Confirm); await Shot();                   // choices: "Meow", ring, take off
        await Press(Controls.Confirm); await Shot();
        bool cronoMeow = s.Actor(2).Equipped(EquipSlot.Special) == "meow";

        await Press(Controls.Left);                                    // back to Cracen
        await Press(Controls.Confirm);
        await Press(Controls.Up); await Press(Controls.Up);            // the cursor is still on the second; (Take off) is last
        await Press(Controls.Confirm); await Shot();
        bool tookOff = s.Actor(1).Equipped(EquipSlot.Special) == null && s.ItemCount(ring) == 3;
        await Press(Controls.Cancel);
        await Wait(5);

        GD.Print($"RESULT cracenRing={cracenRing} cronoMeow={cronoMeow} tookOff={tookOff} closed={run.IsCompleted}");
        GetTree().Quit(cracenRing && cronoMeow && tookOff && run.IsCompleted ? 0 : 1);
    }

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
        GetViewport().GetTexture().GetImage().SavePng($"user://equip_screen_{_shot++}.png");
    }
}
