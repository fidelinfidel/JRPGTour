using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// Nakuri's shop: buys, a sold-out Coffee, an unaffordable gag item, selling at half price, the Buster Sword
/// always on show in the big city's branch and never in Onett's, and every gag item turning up once before any repeats. Screenshots go to
/// user://shop_screen_N.png. Run with a window: Godot --path . res://tests/shop_screen_test.tscn
/// </summary>
public partial class ShopScreenTest : Node
{
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    Main _main = null!;
    int _shot;

    public override async void _Ready()
    {
        _main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(_main);
        await Wait(10);
        await _main.DebugLeaveTitle();
        await DebugMenu.Teleport(_main, 5);
        await Wait(30);
        var s = GameState.I;
        s.GainGold(1000);
        var nakuri = Database.I.Shops["nakuri"];
        var city = Database.I.Shops["nakuri_city"];

        // The city branch: the six goods (shuffled), the Buster Sword on show, then a gag item.
        var shop = new ShopScreen(_main, city);
        _main.AddChild(shop);
        var run = shop.Run();
        var goods = (List<string>)typeof(ShopScreen).GetField("_goods", Private)!.GetValue(shop)!;
        bool stock = goods.Count == 8 && goods[6] == "buster_sword" && goods[7] != "buster_sword" && goods.Take(6).Order().SequenceEqual(city.Goods.Order());
        await Wait(10); await Shot();                                           // 0: Buy / Sell / Cancel
        await Press(Controls.Confirm); await Shot();                            // 1: the goods
        await MoveTo(goods.IndexOf("potion"));
        await Press(Controls.Confirm); await Press(Controls.Right); await Press(Controls.Right); await Shot();   // 2: 3 potions
        await Press(Controls.Confirm);
        bool bought = s.ItemCount("potion") == 3 && s.Gold == 850;
        await MoveTo(goods.IndexOf("coffee"));
        await Press(Controls.Confirm); await Shot();                            // 3: Coffee sold out
        bool soldOut = s.ItemCount("coffee") == 0;
        await MoveTo(goods.IndexOf("buster_sword"));
        await Press(Controls.Confirm); await Shot();                            // 4: Buster Sword, too dear
        bool tooDear = s.ItemCount("buster_sword") == 0 && s.Gold == 850;
        await Press(Controls.Cancel);

        // Selling a potion back pays 25.
        await Press(Controls.Right); await Press(Controls.Confirm); await Shot();   // 5: the sell list
        var sellKeys = (List<string>)typeof(ShopScreen).GetField("_sellKeys", Private)!.GetValue(shop)!;
        for (int i = 0; i < sellKeys.IndexOf("potion"); i++) await Press(Controls.Right);
        await Press(Controls.Confirm); await Shot();                            // 6: sell how many
        await Press(Controls.Confirm);
        bool sold = s.ItemCount("potion") == 2 && s.Gold == 875;
        await Press(Controls.Cancel); await Press(Controls.Cancel); await Wait(5);
        bool closed = run.IsCompleted;
        shop.QueueFree();

        // Onett's gag shelf: every other gag item shows once before any comes back, and never the Buster Sword; Coffee goes on sale after dungeon 1.
        int gags = Database.I.Items.Values.Count(i => i.Kind == ItemData.Kinds.Gag);
        var shelf = new List<string> { goods[7] };
        for (int v = 0; v < gags - 2; v++)
        {
            var visit = new ShopScreen(_main, nakuri);
            shelf.Add(((List<string>)typeof(ShopScreen).GetField("_goods", Private)!.GetValue(visit)!).Last());
            visit.Free();
        }
        bool everyGag = shelf.Distinct().Count() == gags - 1 && !shelf.Contains("buster_sword") && s.GagsSeen.Count == gags - 1;
        GameApi.I.SetFlag("Dungeon1Cleared");
        shop = new ShopScreen(_main, nakuri);
        _main.AddChild(shop);
        run = shop.Run();
        await Wait(10);
        await Press(Controls.Confirm); await Shot();                            // 7: Coffee on sale, a new order
        goods = (List<string>)typeof(ShopScreen).GetField("_goods", Private)!.GetValue(shop)!;
        _at = 0;
        await MoveTo(goods.IndexOf("coffee"));
        await Press(Controls.Confirm); await Press(Controls.Confirm);
        bool coffee = s.ItemCount("coffee") == 1;
        await Press(Controls.Cancel); await Press(Controls.Cancel); await Wait(5);

        GD.Print($"RESULT stock={stock} bought={bought} soldOut={soldOut} tooDear={tooDear} sold={sold} closed={closed} everyGag={everyGag} coffee={coffee} gags={gags}");
        GetTree().Quit(stock && bought && soldOut && tooDear && sold && closed && everyGag && coffee && run.IsCompleted ? 0 : 1);
    }

    int _at;
    async Task MoveTo(int index)
    {
        // The buy cursor remembers where it was; move down from there.
        while (_at != index) { await Press(index > _at ? Controls.Down : Controls.Up); _at += index > _at ? 1 : -1; }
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
        GetViewport().GetTexture().GetImage().SavePng($"user://shop_screen_{_shot++}.png");
    }
}
