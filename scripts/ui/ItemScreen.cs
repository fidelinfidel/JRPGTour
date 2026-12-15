using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The Items menu (VX Ace's Scene_Item): a description box on top, a row of categories, the items carried in
/// two columns, and a party list to pick who an item is used on. Only healing items can be used here;
/// Equipment and key items (gag items included) are listed greyed out.
/// </summary>
public partial class ItemScreen : CanvasLayer
{
    const int W = 544, H = 416, Line = 24, P = RmWindow.Padding;
    const int HelpH = 72, CatH = 48, ListY = HelpH + CatH, ListH = H - ListY;
    const int Cols = 2, ColW = (W - P * 2) / Cols, Rows = (ListH - P * 2) / Line;

    /// <summary>Tabs and the item kinds each lists. Gag items sit with the key items.</summary>
    static readonly (string name, ItemData.Kinds[] kinds)[] Categories =
    {
        ("Items", new[] { ItemData.Kinds.Consumable }), ("Equip", new[] { ItemData.Kinds.Equip }),
        ("Key Items", new[] { ItemData.Kinds.Key, ItemData.Kinds.Gag }),
    };

    readonly Main _main;
    Label _help = null!;
    RmWindow _cats = null!, _list = null!;
    Control _rows = null!; // the list's icons and labels, rebuilt on every refresh
    NinePatchRect _catCursor = null!, _listCursor = null!;
    int _cat, _index, _top;
    List<string> _keys = new();

    public ItemScreen(Main main)
    {
        _main = main;
        Layer = 40;
    }

    public override void _Ready()
    {
        AddChild(new ColorRect { Color = new Color(0, 0, 0, 0.6f), Size = new Vector2(W, H) });
        var help = new RmWindow { Size = new Vector2(W, HelpH) };
        AddChild(help);
        _help = RmWindow.MakeLabel();
        _help.Position = new Vector2(P + 4, P - 2);
        _help.Size = new Vector2(W - P * 2 - 8, Line * 2);
        _help.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        help.AddChild(_help);

        _cats = new RmWindow { Size = new Vector2(W, CatH), Position = new Vector2(0, HelpH) };
        AddChild(_cats);
        _catCursor = RmWindow.MakeCursor();
        _cats.AddChild(_catCursor);
        float catW = (W - P * 2) / (float)Categories.Length;
        for (int i = 0; i < Categories.Length; i++)
        {
            var l = RmWindow.MakeLabel(Categories[i].name);
            l.HorizontalAlignment = HorizontalAlignment.Center;
            l.Position = new Vector2(P + i * catW, P - 2);
            l.Size = new Vector2(catW, Line);
            _cats.AddChild(l);
        }

        _list = new RmWindow { Size = new Vector2(W, ListH), Position = new Vector2(0, ListY) };
        AddChild(_list);
        _listCursor = RmWindow.MakeCursor();
        _rows = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        _list.AddChild(_rows);
        RefreshList();
    }

    /// <summary>Runs the screen until the player backs out of the categories.</summary>
    public async Task Run()
    {
        await _main.NextFrame(); // ignore the key press that opened the screen
        while (true)
        {
            // Choosing a category.
            ShowCategoryCursor(true);
            _help.Text = "";
            while (true)
            {
                await _main.NextFrame();
                if (Input.IsActionJustPressed(Controls.Right) || Input.IsActionJustPressed(Controls.Left))
                {
                    int step = Input.IsActionJustPressed(Controls.Right) ? 1 : Categories.Length - 1;
                    _cat = (_cat + step) % Categories.Length;
                    _index = _top = 0;
                    AudioManager.I.PlaySystemSe(0);
                    ShowCategoryCursor(true);
                    RefreshList();
                }
                else if (Input.IsActionJustPressed(Controls.Confirm))
                {
                    AudioManager.I.PlaySystemSe(1);
                    break;
                }
                else if (Input.IsActionJustPressed(Controls.Cancel))
                {
                    AudioManager.I.PlaySystemSe(2);
                    return;
                }
            }

            // Choosing an item; cancel goes back to the categories.
            ShowCategoryCursor(false);
            await ChooseItems();
        }
    }

    async Task ChooseItems()
    {
        while (true)
        {
            UpdateListCursor();
            await _main.NextFrame();
            int n = _keys.Count;
            int old = _index;
            if (n > 0 && Input.IsActionJustPressed(Controls.Right)) _index = Math.Min(_index + 1, n - 1);
            else if (n > 0 && Input.IsActionJustPressed(Controls.Left)) _index = Math.Max(_index - 1, 0);
            else if (n > 0 && Input.IsActionJustPressed(Controls.Down)) _index = Math.Min(_index + Cols, n - 1);
            else if (n > 0 && Input.IsActionJustPressed(Controls.Up)) _index = Math.Max(_index - Cols, 0);
            else if (Input.IsActionJustPressed(Controls.Cancel))
            {
                AudioManager.I.PlaySystemSe(2);
                _listCursor.GetParent()?.RemoveChild(_listCursor);
                return;
            }
            else if (Input.IsActionJustPressed(Controls.Confirm))
            {
                var item = n > 0 ? Database.I.Item(_keys[_index]) : null;
                if (item == null || !item.HasMenuEffect) { AudioManager.I.PlaySystemSe(3); continue; }
                AudioManager.I.PlaySystemSe(1);
                await UseOnSomeone(_keys[_index], item);
                RefreshList();
            }
            if (_index != old) AudioManager.I.PlaySystemSe(0);
        }
    }

    /// <summary>Picks a party member and uses the item on them, until the item runs out or the player backs out.</summary>
    async Task UseOnSomeone(string key, ItemData item)
    {
        var members = GameState.I.Members.ToList();
        var targets = new RmWindow { Size = new Vector2(300, members.Count * Line * 2 + P * 2) };
        targets.Position = new Vector2(W - targets.Size.X, ListY);
        AddChild(targets);
        var cursor = RmWindow.MakeCursor();
        targets.AddChild(cursor);
        var hpLabels = new List<Label>();
        for (int i = 0; i < members.Count; i++)
        {
            var name = RmWindow.MakeLabel(members[i].Name);
            name.Position = new Vector2(P + 4, P + i * Line * 2 - 2);
            targets.AddChild(name);
            var hp = RmWindow.MakeLabel();
            hp.Position = new Vector2(P + 4, P + i * Line * 2 + Line - 2);
            hp.Size = new Vector2(targets.Size.X - P * 2 - 8, Line);
            hp.HorizontalAlignment = HorizontalAlignment.Right;
            targets.AddChild(hp);
            hpLabels.Add(hp);
        }
        void RefreshHp()
        {
            for (int i = 0; i < members.Count; i++)
                hpLabels[i].Text = $"HP {members[i].Hp} / {members[i].Mhp}";
        }
        RefreshHp();

        int index = 0;
        await _main.NextFrame();
        while (GameState.I.ItemCount(key) > 0)
        {
            cursor.Position = new Vector2(P, P + index * Line * 2);
            cursor.Size = new Vector2(targets.Size.X - P * 2, Line * 2);
            await _main.NextFrame();
            if (Input.IsActionJustPressed(Controls.Down)) { index = (index + 1) % members.Count; AudioManager.I.PlaySystemSe(0); }
            else if (Input.IsActionJustPressed(Controls.Up)) { index = (index + members.Count - 1) % members.Count; AudioManager.I.PlaySystemSe(0); }
            else if (Input.IsActionJustPressed(Controls.Cancel)) { AudioManager.I.PlaySystemSe(2); break; }
            else if (Input.IsActionJustPressed(Controls.Confirm))
            {
                if (!Use(item, members[index])) { AudioManager.I.PlaySystemSe(3); continue; }
                AudioManager.I.PlaySystemSe(22);
                GameState.I.GainItem(key, -1);
                RefreshHp();
                RefreshList();
            }
        }
        targets.QueueFree();
    }

    /// <summary>Applies an item to one party member. False if it would do nothing.</summary>
    static bool Use(ItemData item, GameActor a)
    {
        bool down = a.Hp <= 0;
        if (down && !item.Revives) return false;
        int hp = item.FullHeal || item.FullHealsActor == a.Id ? a.Mhp : Math.Min(a.Mhp, Math.Max(a.Hp, down ? 1 : 0) + item.HealHp);
        if (hp <= a.Hp) return false;
        a.Hp = hp;
        if (item.FullHeal) a.Mp = a.Mmp;
        return true;
    }

    void ShowCategoryCursor(bool active)
    {
        float catW = (W - P * 2) / (float)Categories.Length;
        _catCursor.Position = new Vector2(P + _cat * catW, P);
        _catCursor.Size = new Vector2(catW, Line);
        _catCursor.Modulate = new Color(1, 1, 1, active ? 1 : 0.5f);
    }

    void RefreshList()
    {
        var kinds = Categories[_cat].kinds;
        _keys = GameState.I.Items.Keys
            .Where(k => Database.I.Item(k) is { } it && kinds.Contains(it.Kind))
            .OrderBy(k => Database.I.Item(k)!.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        _index = Math.Clamp(_index, 0, Math.Max(0, _keys.Count - 1));

        _listCursor.GetParent()?.RemoveChild(_listCursor);
        foreach (var c in _rows.GetChildren()) { _rows.RemoveChild(c); c.QueueFree(); }

        ScrollToIndex();
        for (int slot = 0; slot < Rows * Cols; slot++)
        {
            int i = _top * Cols + slot;
            if (i >= _keys.Count) break;
            var item = Database.I.Item(_keys[i])!;
            var at = new Vector2(P + slot % Cols * ColW, P + slot / Cols * Line);
            float alpha = item.HasMenuEffect ? 1 : 0.5f;
            if (item.Icon > 0)
                _rows.AddChild(new TextureRect
                {
                    Texture = GD.Load<Texture2D>(MessageBox.IconPath(item.Icon)),
                    Position = at + new Vector2(2, 0),
                    Size = new Vector2(24, 24),
                    Modulate = new Color(1, 1, 1, alpha),
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                });
            var count = RmWindow.MakeLabel($":{GameState.I.ItemCount(_keys[i]),2}");
            count.HorizontalAlignment = HorizontalAlignment.Right;
            count.Position = at + new Vector2(ColW - 52, -2);
            count.Size = new Vector2(44, Line);
            count.Modulate = new Color(1, 1, 1, alpha);
            _rows.AddChild(count);
            var name = RmWindow.MakeLabel(item.Name);
            name.Position = at + new Vector2(28, -2);
            name.Modulate = new Color(1, 1, 1, alpha);
            float room = ColW - 28 - 52;
            float width = RmWindow.Font.GetStringSize(item.Name, HorizontalAlignment.Left, -1, RmWindow.FontSize).X;
            if (width > room) name.Scale = new Vector2(room / width, 1); // squeeze long names, as VX Ace does
            _rows.AddChild(name);
        }
        UpdateListCursor();
    }

    void ScrollToIndex()
    {
        int row = _index / Cols;
        if (row < _top) _top = row;
        if (row >= _top + Rows) _top = row - Rows + 1;
    }

    void UpdateListCursor()
    {
        if (_keys.Count == 0 || _catCursor.Modulate.A >= 1)
        {
            _listCursor.GetParent()?.RemoveChild(_listCursor);
            _help.Text = _keys.Count == 0 && _catCursor.Modulate.A < 1 ? "" : _help.Text;
            return;
        }
        int oldTop = _top;
        ScrollToIndex();
        if (_top != oldTop) { RefreshList(); return; }
        if (_listCursor.GetParent() == null) _list.AddChild(_listCursor);
        int slot = _index - _top * Cols;
        _listCursor.Position = new Vector2(P + slot % Cols * ColW, P + slot / Cols * Line);
        _listCursor.Size = new Vector2(ColW, Line);
        _help.Text = Database.I.Item(_keys[_index])!.Description;
    }
}
