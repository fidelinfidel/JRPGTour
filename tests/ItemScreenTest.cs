using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// Drives the Items menu with key presses and saves screenshots to user://item_screen_N.png.
/// Run with a window (not headless): Godot --path . res://tests/item_screen_test.tscn
/// Exit code 0 = a Potion was used on Chrono and healed him.
/// </summary>
public partial class ItemScreenTest : Node
{
    Main _main = null!;
    int _shot;

    public override async void _Ready()
    {
        _main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(_main);
        for (int i = 0; i < 10; i++) await Frame();
        await _main.DebugLeaveTitle();
        await DebugMenu.Teleport(_main, 5); // JRPG Town: Cracen and Chrono
        DebugMenu.GiveEveryItem();
        var chrono = GameState.I.Actor(2);
        int hpBefore = chrono.Hp, potions = GameState.I.ItemCount("potion");

        var screen = new ItemScreen(_main);
        _main.AddChild(screen);
        var run = screen.Run();
        await Wait(10); await Shot();                 // categories
        await Press(Controls.Confirm); await Shot();  // Items list
        // Potion is the 5th consumable by name (Antidote, Coffee, Hi-Potion, Phoenix Down, Pizza, Potion, Tent)
        for (int i = 0; i < 5; i++) await Press(Controls.Right);
        await Shot();
        await Press(Controls.Confirm); await Shot();  // party list
        await Press(Controls.Down);                   // Chrono
        await Press(Controls.Confirm); await Shot();  // used
        await Press(Controls.Cancel);
        await Press(Controls.Cancel);
        await Press(Controls.Right);                  // Equip
        await Press(Controls.Right); await Shot();    // Key Items (gag items too)
        await Press(Controls.Confirm);
        for (int i = 0; i < 24; i++) await Press(Controls.Down);
        await Shot();                                 // scrolled key item list
        await Press(Controls.Cancel);
        await Press(Controls.Cancel);
        await Wait(5);

        bool healed = chrono.Hp > hpBefore && GameState.I.ItemCount("potion") == potions - 1;
        GD.Print($"RESULT chrono {hpBefore} -> {chrono.Hp}/{chrono.Mhp}, potions {potions} -> {GameState.I.ItemCount("potion")}, closed={run.IsCompleted}");
        GetTree().Quit(healed && run.IsCompleted ? 0 : 1);
    }

    Task Frame() => ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame).AsTask();
    async Task Wait(int n) { for (int i = 0; i < n; i++) await Frame(); }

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
        GetViewport().GetTexture().GetImage().SavePng($"user://item_screen_{_shot++}.png");
    }
}

static class SignalTaskExtensions
{
    public static async Task AsTask(this SignalAwaiter s) => await s;
}
