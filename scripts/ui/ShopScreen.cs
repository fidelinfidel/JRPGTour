using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// A shop (VX Ace's Scene_Shop): a description box on top, Buy / Sell / Cancel beside the Bits, then the goods
/// with their prices and how many you already have. Nakuri's shop shuffles its goods every visit, adds one gag
/// item to the shelf, and lists Coffee as sold out until dungeon 1 is cleared (doc: Items and economy).
/// Selling pays half price; only consumables can be sold (gag, key and equipment items can't).
/// </summary>
public partial class ShopScreen : CanvasLayer
{
    const int W = 544, H = 416, Line = 24, P = RmWindow.Padding;
    const int HelpH = 72, CmdH = 48, CmdW = W - 160, BodyY = HelpH + CmdH, BodyH = H - BodyY;
    const int BuyW = 304, Rows = (BodyH - P * 2) / Line, SellCols = 2, SellColW = (W - P * 2) / SellCols;
    static readonly string[] Commands = { "Buy", "Sell", "Cancel" };
    static readonly Random Rng = new();

    readonly Main _main;
    readonly ShopData _shop;
    readonly List<string> _goods;
    TextBox _help = null!;
    RmWindow _cmd = null!, _buy = null!, _status = null!, _sell = null!;
    Label _gold = null!;
    Control _buyRows = null!, _statusRows = null!, _sellRows = null!;
    NinePatchRect _cmdCursor = null!, _buyCursor = null!, _sellCursor = null!;
    int _command, _index, _top;
    List<string> _sellKeys = new();

    public ShopScreen(Main main, ShopData shop)
    {
        _main = main;
        _shop = shop;
        Layer = 40;
        _goods = StockForThisVisit(shop);
    }

    /// <summary>This visit's goods: the shop's list (shuffled if it rearranges), then what is always on show, then the gag shelf.</summary>
    static List<string> StockForThisVisit(ShopData shop)
    {
        var goods = shop.Goods.Where(k => Database.I.Item(k) != null).ToList();
        if (shop.ShuffleEachVisit)
            for (int i = goods.Count - 1; i > 0; i--)
            {
                int j = Rng.Next(i + 1);
                (goods[i], goods[j]) = (goods[j], goods[i]);
            }
        goods.AddRange(shop.Display.Where(k => Database.I.Item(k) != null));
        if (shop.GagShelf && PickGag() is { } gag) goods.Add(gag);
        return goods;
    }

    /// <summary>The gag item for this visit: one not seen yet, then (once all have been seen) any. Gags on
    /// permanent show in some shop are left out. Marks it seen.</summary>
    static string? PickGag()
    {
        var onShow = Database.I.Shops.Values.SelectMany(s => s.Display).ToHashSet();
        var all = Database.I.Items.Where(kv => kv.Value.Kind == ItemData.Kinds.Gag && !onShow.Contains(kv.Key)).Select(kv => kv.Key).Order().ToList();
        if (all.Count == 0) return null;
        var seen = GameState.I.GagsSeen;
        var unseen = all.Where(k => !seen.Contains(k)).ToList();
        var pool = unseen.Count > 0 ? unseen : all;
        string pick = pool[Rng.Next(pool.Count)];
        seen.Add(pick);
        return pick;
    }

    public override void _Ready()
    {
        AddChild(new ColorRect { Color = new Color(0, 0, 0, 0.6f), Size = new Vector2(W, H) });
        var help = new RmWindow { Size = new Vector2(W, HelpH) };
        AddChild(help);
        _help = new TextBox(new Vector2(W - P * 2 - 8, Line * 2)) { Position = new Vector2(P + 4, P - 2) };
        help.AddChild(_help);

        _cmd = new RmWindow { Size = new Vector2(CmdW, CmdH), Position = new Vector2(0, HelpH) };
        AddChild(_cmd);
        _cmdCursor = RmWindow.MakeCursor();
        _cmd.AddChild(_cmdCursor);
        float cw = (CmdW - P * 2) / (float)Commands.Length;
        for (int i = 0; i < Commands.Length; i++)
        {
            var l = RmWindow.MakeLabel(Commands[i]);
            l.HorizontalAlignment = HorizontalAlignment.Center;
            l.Position = new Vector2(P + i * cw, P - 2);
            l.Size = new Vector2(cw, Line);
            _cmd.AddChild(l);
        }
        var goldBox = new RmWindow { Size = new Vector2(160, CmdH), Position = new Vector2(CmdW, HelpH) };
        AddChild(goldBox);
        _gold = RmWindow.MakeLabel();
        _gold.HorizontalAlignment = HorizontalAlignment.Right;
        _gold.Position = new Vector2(P, P - 2);
        _gold.Size = new Vector2(160 - P * 2 - 4, Line);
        goldBox.AddChild(_gold);

        _buy = MakeBody(new Vector2(0, BodyY), new Vector2(BuyW, BodyH), out _buyRows, out _buyCursor);
        _status = MakeBody(new Vector2(BuyW, BodyY), new Vector2(W - BuyW, BodyH), out _statusRows, out _);
        _sell = MakeBody(new Vector2(0, BodyY), new Vector2(W, BodyH), out _sellRows, out _sellCursor);
        _sell.Visible = false;
        RefreshBuy();
        RefreshCommands();
    }

    RmWindow MakeBody(Vector2 at, Vector2 size, out Control rows, out NinePatchRect cursor)
    {
        var w = new RmWindow { Position = at, Size = size };
        AddChild(w);
        cursor = RmWindow.MakeCursor();
        cursor.Visible = false;
        w.AddChild(cursor);
        rows = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        w.AddChild(rows);
        return w;
    }

    /// <summary>Runs the shop until the player picks Cancel or backs out.</summary>
    public async Task Run()
    {
        await _main.NextFrame(); // ignore the key press that opened the shop
        while (true)
        {
            await _main.NextFrame();
            int old = _command;
            if (Input.IsActionJustPressed(Controls.Right)) _command = (_command + 1) % Commands.Length;
            else if (Input.IsActionJustPressed(Controls.Left)) _command = (_command + Commands.Length - 1) % Commands.Length;
            else if (Input.IsActionJustPressed(Controls.Cancel) || (Input.IsActionJustPressed(Controls.Confirm) && _command == 2))
            {
                AudioManager.I.PlaySystemSe(2);
                return;
            }
            else if (Input.IsActionJustPressed(Controls.Confirm))
            {
                AudioManager.I.PlaySystemSe(1);
                if (_command == 0) await BuyLoop();
                else await SellLoop();
                RefreshCommands();
                continue;
            }
            if (_command != old)
            {
                AudioManager.I.PlaySystemSe(0);
                RefreshCommands();
            }
        }
    }

    void RefreshCommands()
    {
        float cw = (CmdW - P * 2) / (float)Commands.Length;
        _cmdCursor.Position = new Vector2(P + _command * cw, P);
        _cmdCursor.Size = new Vector2(cw, Line);
        _cmdCursor.Modulate = Colors.White;
        _gold.Text = $"{GameState.I.Gold} {Database.I.Currency}";
        _help.Text = "";
        _buy.Visible = _status.Visible = true;
        _sell.Visible = false;
        _buyCursor.Visible = _sellCursor.Visible = false;
        RefreshBuy();
        RefreshStatus(null);
    }

    // ------------------------------------------------------------------ buying

    bool SoldOut(string key) =>
        _shop.SoldOutUntil.TryGetValue(key, out var flag) && !FlagSet(flag);

    static bool FlagSet(string name)
    {
        int id = Keys.Find(Database.I.System.Flags, name);
        return id > 0 ? GameState.I.GetSwitch(id) : GameState.I.GetFlag(name);
    }

    int MaxBuy(string key)
    {
        var item = Database.I.Item(key)!;
        if (SoldOut(key)) return 0;
        int room = 99 - GameState.I.ItemCount(key);
        return item.Price <= 0 ? room : Math.Min(room, GameState.I.Gold / item.Price);
    }

    async Task BuyLoop()
    {
        if (_goods.Count == 0) return;
        _cmdCursor.Modulate = new Color(1, 1, 1, 0.5f);
        _index = Math.Clamp(_index, 0, _goods.Count - 1);
        _buyCursor.Visible = true;
        RefreshBuy();
        while (true)
        {
            await _main.NextFrame();
            int old = _index;
            if (Input.IsActionJustPressed(Controls.Down)) _index = (_index + 1) % _goods.Count;
            else if (Input.IsActionJustPressed(Controls.Up)) _index = (_index + _goods.Count - 1) % _goods.Count;
            else if (Input.IsActionJustPressed(Controls.Cancel)) { AudioManager.I.PlaySystemSe(2); return; }
            else if (Input.IsActionJustPressed(Controls.Confirm))
            {
                string key = _goods[_index];
                int max = MaxBuy(key);
                if (max < 1) { AudioManager.I.PlaySystemSe(3); continue; }
                AudioManager.I.PlaySystemSe(1);
                var item = Database.I.Item(key)!;
                int n = await AskQuantity(item, max, item.Price, new Vector2(0, BodyY), BuyW);
                if (n > 0)
                {
                    AudioManager.I.PlaySystemSe(21);
                    GameState.I.GainGold(-n * item.Price);
                    GameState.I.GainItem(key, n);
                    _gold.Text = $"{GameState.I.Gold} {Database.I.Currency}";
                }
                RefreshBuy();
                continue;
            }
            if (_index != old)
            {
                AudioManager.I.PlaySystemSe(0);
                RefreshBuy();
            }
        }
    }

    void RefreshBuy()
    {
        Clear(_buyRows);
        if (_index < _top) _top = _index;
        if (_index >= _top + Rows) _top = _index - Rows + 1;
        for (int r = 0; r < Rows && _top + r < _goods.Count; r++)
        {
            string key = _goods[_top + r];
            var item = Database.I.Item(key)!;
            var at = new Vector2(P, P + r * Line);
            int first = _buyRows.GetChildCount();
            bool soldOut = SoldOut(key);
            var price = Text(_buyRows, soldOut ? "Sold out" : item.Price.ToString("N0"), at + new Vector2(0, -2));
            price.Size = new Vector2(BuyW - P * 2 - 4, Line);
            price.HorizontalAlignment = HorizontalAlignment.Right;
            float priceW = RmWindow.Font.GetStringSize(price.Text, HorizontalAlignment.Left, -1, RmWindow.FontSize).X;
            ItemName(_buyRows, item, at, BuyW - P * 2 - priceW - 16);
            if (MaxBuy(key) < 1) Dim(_buyRows, first);
        }
        if (!_buyCursor.Visible) return;
        _buyCursor.Position = new Vector2(P, P + (_index - _top) * Line);
        _buyCursor.Size = new Vector2(BuyW - P * 2, Line);
        var current = Database.I.Item(_goods[_index]);
        _help.Text = current?.Description ?? "";
        RefreshStatus(current == null ? null : _goods[_index]);
    }

    /// <summary>The right-hand box: how many of the highlighted item you have, and where a gag item is from.</summary>
    void RefreshStatus(string? key)
    {
        Clear(_statusRows);
        if (key == null || Database.I.Item(key) is not { } item) return;
        float w = W - BuyW - P * 2 - 4, x = P + 4;
        Pair(_statusRows, "Owned", GameState.I.ItemCount(key).ToString(), new Vector2(x, P), w);
        if (item.Kind == ItemData.Kinds.Gag && item.FromGame != "")
        {
            Text(_statusRows, "From", new Vector2(x, P + Line * 2 - 2)).Modulate = RmWindow.TextColor(16);
            var from = new TextBox(new Vector2(w, Line * 3)) { MaxLines = 3, Position = new Vector2(x, P + Line * 3 - 2) };
            _statusRows.AddChild(from);
            from.Text = item.FromGame;
        }
    }

    // ------------------------------------------------------------------ selling

    static bool Sellable(ItemData item) => item.Kind == ItemData.Kinds.Consumable && item.Price > 0;

    async Task SellLoop()
    {
        _cmdCursor.Modulate = new Color(1, 1, 1, 0.5f);
        _buy.Visible = _status.Visible = false;
        _sell.Visible = true;
        _index = _top = 0;
        RefreshSell();
        if (_sellKeys.Count == 0)
        {
            // Nothing carried: wait for the player to back out.
            while (true)
            {
                await _main.NextFrame();
                if (Input.IsActionJustPressed(Controls.Cancel)) { AudioManager.I.PlaySystemSe(2); _top = 0; return; }
                if (Input.IsActionJustPressed(Controls.Confirm)) AudioManager.I.PlaySystemSe(3);
            }
        }
        _sellCursor.Visible = true;
        RefreshSell();
        while (true)
        {
            await _main.NextFrame();
            int old = _index, count = _sellKeys.Count;
            if (Input.IsActionJustPressed(Controls.Right)) _index = Math.Min(_index + 1, count - 1);
            else if (Input.IsActionJustPressed(Controls.Left)) _index = Math.Max(_index - 1, 0);
            else if (Input.IsActionJustPressed(Controls.Down)) _index = Math.Min(_index + SellCols, count - 1);
            else if (Input.IsActionJustPressed(Controls.Up)) _index = Math.Max(_index - SellCols, 0);
            else if (Input.IsActionJustPressed(Controls.Cancel)) { AudioManager.I.PlaySystemSe(2); _index = _top = 0; return; }
            else if (Input.IsActionJustPressed(Controls.Confirm))
            {
                string key = _sellKeys[_index];
                var item = Database.I.Item(key)!;
                if (!Sellable(item)) { AudioManager.I.PlaySystemSe(3); continue; }
                AudioManager.I.PlaySystemSe(1);
                int price = item.Price / 2;
                int n = await AskQuantity(item, GameState.I.ItemCount(key), price, new Vector2((W - BuyW) / 2f, BodyY), BuyW);
                if (n > 0)
                {
                    AudioManager.I.PlaySystemSe(21);
                    GameState.I.GainGold(n * price);
                    GameState.I.GainItem(key, -n);
                    _gold.Text = $"{GameState.I.Gold} {Database.I.Currency}";
                }
                RefreshSell();
                if (_sellKeys.Count == 0) { _index = _top = 0; return; }
                _index = Math.Min(_index, _sellKeys.Count - 1);
                RefreshSell();
                continue;
            }
            if (_index != old)
            {
                AudioManager.I.PlaySystemSe(0);
                RefreshSell();
            }
        }
    }

    void RefreshSell()
    {
        // Everything carried, in database order; things that can't be sold are greyed out.
        _sellKeys = Database.I.Items.Keys.Where(k => GameState.I.ItemCount(k) > 0)
            .OrderBy(k => Database.I.Item(k)!.Kind).ThenBy(k => k).ToList();
        Clear(_sellRows);
        int row = _index / SellCols;
        if (row < _top) _top = row;
        if (row >= _top + Rows) _top = row - Rows + 1;
        for (int i = _top * SellCols; i < _sellKeys.Count && i < (_top + Rows) * SellCols; i++)
        {
            var item = Database.I.Item(_sellKeys[i])!;
            int slot = i - _top * SellCols;
            var at = new Vector2(P + slot % SellCols * SellColW, P + slot / SellCols * Line);
            int first = _sellRows.GetChildCount();
            var count = Text(_sellRows, $":{GameState.I.ItemCount(_sellKeys[i]),2}", at + new Vector2(0, -2));
            count.Size = new Vector2(SellColW - 12, Line);
            count.HorizontalAlignment = HorizontalAlignment.Right;
            ItemName(_sellRows, item, at, SellColW - 12 - 44);
            if (!Sellable(item)) Dim(_sellRows, first);
        }
        _sellCursor.Visible = _sellKeys.Count > 0 && _sellCursor.Visible;
        _sellCursor.Position = new Vector2(P + (_index - _top * SellCols) % SellCols * SellColW, P + (_index - _top * SellCols) / SellCols * Line);
        _sellCursor.Size = new Vector2(SellColW - 8, Line);
        _help.Text = _sellKeys.Count > 0 && _sellCursor.Visible ? Database.I.Item(_sellKeys[_index])!.Description : "";
    }

    // ------------------------------------------------------------------ quantity

    /// <summary>Picks how many: Left/Right change it by 1, Up/Down by 10. Returns 0 if cancelled.</summary>
    async Task<int> AskQuantity(ItemData item, int max, int unitPrice, Vector2 at, float width)
    {
        // The list underneath shows through the window, so it's hidden while the quantity is picked.
        var (rows, cursor) = _sell.Visible ? (_sellRows, _sellCursor) : (_buyRows, _buyCursor);
        rows.Visible = cursor.Visible = false;
        try { return await PickQuantity(item, max, unitPrice, at, width); }
        finally { rows.Visible = cursor.Visible = true; }
    }

    async Task<int> PickQuantity(ItemData item, int max, int unitPrice, Vector2 at, float width)
    {
        const float h = Line * 4 + P * 2;
        var box = new RmWindow { Size = new Vector2(width, h), Position = at + new Vector2(0, (BodyH - h) / 2) };
        AddChild(box);
        var rows = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddChild(rows);
        var cursor = RmWindow.MakeCursor();
        box.AddChild(cursor);
        int n = 1;
        void Draw()
        {
            Clear(rows);
            float inner = width - P * 2 - 4;
            ItemName(rows, item, new Vector2(P, P), inner - 64);
            var qty = Text(rows, $"× {n,2}", new Vector2(P, P - 2));
            qty.Size = new Vector2(inner, Line);
            qty.HorizontalAlignment = HorizontalAlignment.Right;
            cursor.Position = new Vector2(P + inner - 60, P);
            cursor.Size = new Vector2(64, Line);
            rows.AddChild(new ColorRect { Color = new Color(1, 1, 1, 0.5f), Position = new Vector2(P, P + Line * 2 - 1), Size = new Vector2(inner + 4, 2) });
            var total = Text(rows, $"{n * unitPrice:N0} {Database.I.Currency}", new Vector2(P, P + Line * 2 + 10));
            total.Size = new Vector2(inner, Line);
            total.HorizontalAlignment = HorizontalAlignment.Right;
        }
        Draw();
        await _main.NextFrame();
        while (true)
        {
            await _main.NextFrame();
            int old = n;
            if (Input.IsActionJustPressed(Controls.Right)) n = Math.Min(n + 1, max);
            else if (Input.IsActionJustPressed(Controls.Left)) n = Math.Max(n - 1, 1);
            else if (Input.IsActionJustPressed(Controls.Up)) n = Math.Min(n + 10, max);
            else if (Input.IsActionJustPressed(Controls.Down)) n = Math.Max(n - 10, 1);
            else if (Input.IsActionJustPressed(Controls.Cancel)) { AudioManager.I.PlaySystemSe(2); n = 0; break; }
            else if (Input.IsActionJustPressed(Controls.Confirm)) break;
            if (n != old) { AudioManager.I.PlaySystemSe(0); Draw(); }
        }
        box.QueueFree();
        return n;
    }

    // ------------------------------------------------------------------ drawing

    /// <summary>An item's icon and name, the name squeezed to fit the room.</summary>
    static void ItemName(Control rows, ItemData item, Vector2 at, float room)
    {
        float x = at.X;
        if (item.Icon > 0)
        {
            rows.AddChild(new TextureRect
            {
                Texture = GD.Load<Texture2D>(MessageBox.IconPath(item.Icon)),
                Position = at,
                Size = new Vector2(24, 24),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
            x += 26;
            room -= 26;
        }
        var name = Text(rows, item.Name, new Vector2(x, at.Y - 2));
        float w = RmWindow.Font.GetStringSize(item.Name, HorizontalAlignment.Left, -1, RmWindow.FontSize).X;
        if (w > room) name.Scale = new Vector2(room / w, 1); // squeeze long names, as VX Ace does
    }

    /// <summary>Greys out everything drawn since child number first (one row).</summary>
    static void Dim(Control rows, int first)
    {
        for (int i = first; i < rows.GetChildCount(); i++)
            if (rows.GetChild(i) is CanvasItem c) c.Modulate = new Color(1, 1, 1, 0.5f);
    }

    static void Pair(Control rows, string label, string value, Vector2 at, float width)
    {
        Text(rows, label, at - new Vector2(0, 2)).Modulate = RmWindow.TextColor(16);
        var v = Text(rows, value, at - new Vector2(0, 2));
        v.Size = new Vector2(width, Line);
        v.HorizontalAlignment = HorizontalAlignment.Right;
    }

    static Label Text(Control rows, string text, Vector2 at)
    {
        var l = RmWindow.MakeLabel(text);
        l.Position = at;
        rows.AddChild(l);
        return l;
    }

    static void Clear(Control rows)
    {
        foreach (var c in rows.GetChildren()) { rows.RemoveChild(c); c.QueueFree(); }
    }
}
