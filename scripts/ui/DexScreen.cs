using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The JRPGRPG List Dex: every tour game as a card in list order, filterable by dungeon (doc: Menus and
/// screens). Beaten games show their box art (a title card until art is added); the rest are grey "???"
/// cards. The bottom box describes the highlighted game (with the caught count in its own box beside it),
/// and Confirm opens its full entry.
/// Up from the top row reaches the dungeon tabs, where Left/Right changes the filter.
/// To keep the list's length a mystery, only games up to the furthest one caught are shown, only the
/// dungeons reached so far get tabs, and the counter shows how many are caught with no total.
/// </summary>
public partial class DexScreen : CanvasLayer
{
    const int W = 544, H = 416, Line = 24, P = RmWindow.Padding;
    // InfoH has 8px spare so the second row's descenders ("by", "hours") clear the frame; TextY centres the rows in it.
    const int TabsH = 48, InfoH = Line * 2 + P * 2 + 8, TextY = P + 2, GridY = TabsH, GridH = H - TabsH - InfoH;
    const int CountW = 112, InfoW = W - CountW; // the caught count gets its own box at the bottom right
    const int Cols = 8, CardW = 60, CardH = 80, GapX = (W - P * 2 - Cols * CardW) / (Cols - 1), GapY = 6;
    const int Rows = (GridH - P * 2 + GapY) / (CardH + GapY);
    static readonly string[] Tabs = { "All", "Dungeon 1", "Dungeon 2", "Dungeon 3", "Dungeon 4", "Tower" };

    readonly Main _main;
    int _tab, _index, _top, _tabCount, _furthest;
    bool _onTabs;
    List<TourGame> _games = new();
    RmWindow _tabs = null!, _grid = null!, _info = null!, _count = null!;
    Label _countNumber = null!;
    Control _gridRows = null!, _infoRows = null!;
    NinePatchRect _tabCursor = null!, _cardCursor = null!;

    public DexScreen(Main main)
    {
        _main = main;
        Layer = 40;
    }

    public override void _Ready()
    {
        AddChild(new ColorRect { Color = new Color(0, 0, 0, 0.6f), Size = new Vector2(W, H) });
        _tabs = new RmWindow { Size = new Vector2(W, TabsH) };
        AddChild(_tabs);
        _tabCursor = RmWindow.MakeCursor();
        _tabs.AddChild(_tabCursor);
        // The furthest game caught decides how much of the list exists so far (dungeons run in list order).
        _furthest = GameState.I.Dex.Count > 0 ? GameState.I.Dex.Max() : 0;
        var furthest = Database.I.Tour.Games.FirstOrDefault(g => g.Number == _furthest);
        _tabCount = 1 + (furthest == null ? 0 : Math.Clamp(furthest.Dungeon, 1, Tabs.Length - 1));
        float tabW = (W - P * 2) / (float)Tabs.Length;
        for (int i = 0; i < _tabCount; i++)
        {
            var l = Small(Tabs[i], 16);
            l.HorizontalAlignment = HorizontalAlignment.Center;
            l.Position = new Vector2(P + i * tabW, P + 2);
            l.Size = new Vector2(tabW, Line);
            _tabs.AddChild(l);
        }

        _grid = new RmWindow { Position = new Vector2(0, GridY), Size = new Vector2(W, GridH) };
        AddChild(_grid);
        _gridRows = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        _grid.AddChild(_gridRows);
        _cardCursor = RmWindow.MakeCursor();
        _grid.AddChild(_cardCursor);

        _info = new RmWindow { Position = new Vector2(0, H - InfoH), Size = new Vector2(InfoW, InfoH) };
        AddChild(_info);
        _infoRows = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        _info.AddChild(_infoRows);

        _count = new RmWindow { Position = new Vector2(InfoW, H - InfoH), Size = new Vector2(CountW, InfoH) };
        AddChild(_count);
        var caught = Text(_count, "Caught", new Vector2(P, TextY));
        caught.Modulate = RmWindow.TextColor(16);
        _countNumber = Text(_count, "", new Vector2(P, TextY + Line));
        foreach (var l in new[] { caught, _countNumber })
        {
            l.Size = new Vector2(CountW - P * 2, Line);
            l.HorizontalAlignment = HorizontalAlignment.Center;
        }

        Filter();
        Refresh();
    }

    /// <summary>Runs the screen until the player backs out.</summary>
    public async Task Run()
    {
        await _main.NextFrame(); // ignore the key press that opened the screen
        while (true)
        {
            await _main.NextFrame();
            int old = _index, oldTab = _tab;
            bool oldOnTabs = _onTabs;
            if (Input.IsActionJustPressed(Controls.Cancel)) { AudioManager.I.PlaySystemSe(2); return; }
            if (_onTabs)
            {
                if (Input.IsActionJustPressed(Controls.Right)) _tab = (_tab + 1) % _tabCount;
                else if (Input.IsActionJustPressed(Controls.Left)) _tab = (_tab + _tabCount - 1) % _tabCount;
                else if ((Input.IsActionJustPressed(Controls.Down) || Input.IsActionJustPressed(Controls.Confirm)) && _games.Count > 0) _onTabs = false;
                if (_tab != oldTab) { _index = _top = 0; Filter(); }
            }
            else if (Input.IsActionJustPressed(Controls.Right)) _index = Math.Min(_index + 1, _games.Count - 1);
            else if (Input.IsActionJustPressed(Controls.Left)) _index = Math.Max(_index - 1, 0);
            else if (Input.IsActionJustPressed(Controls.Down)) _index = Math.Min(_index + Cols, _games.Count - 1);
            else if (Input.IsActionJustPressed(Controls.Up))
            {
                if (_index < Cols) _onTabs = true;
                else _index -= Cols;
            }
            else if (Input.IsActionJustPressed(Controls.Confirm))
            {
                var g = _games[_index];
                if (!Beaten(g)) { AudioManager.I.PlaySystemSe(3); continue; }
                AudioManager.I.PlaySystemSe(1);
                await ShowEntry(g);
                continue;
            }
            if (_index != old || _tab != oldTab || _onTabs != oldOnTabs)
            {
                AudioManager.I.PlaySystemSe(0);
                Refresh();
            }
        }
    }

    static bool Beaten(TourGame g) => GameState.I.Dex.Contains(g.Number);

    void Filter() => _games = Database.I.Tour.Games
        .Where(g => g.Number <= _furthest && (_tab == 0 || g.Dungeon == _tab)).ToList();

    void Refresh()
    {
        float tabW = (W - P * 2) / (float)Tabs.Length;
        _tabCursor.Position = new Vector2(P + _tab * tabW, P);
        _tabCursor.Size = new Vector2(tabW, Line);
        _tabCursor.Modulate = new Color(1, 1, 1, _onTabs ? 1 : 0.5f);

        // Cards for the visible rows.
        int row = _index / Cols;
        if (row < _top) _top = row;
        if (row >= _top + Rows) _top = row - Rows + 1;
        Clear(_gridRows);
        for (int slot = 0; slot < Rows * Cols; slot++)
        {
            int i = _top * Cols + slot;
            if (i >= _games.Count) break;
            var card = Card(_games[i], new Vector2(CardW, CardH), 11);
            card.Position = CardPos(slot);
            _gridRows.AddChild(card);
        }
        _cardCursor.Visible = !_onTabs && _games.Count > 0;
        _cardCursor.Position = CardPos(_index - _top * Cols) - new Vector2(3, 3);
        _cardCursor.Size = new Vector2(CardW + 6, CardH + 6);

        // The highlighted game, and how many in view are caught (never the total).
        Clear(_infoRows);
        _countNumber.Text = _games.Count(Beaten).ToString();
        if (_onTabs || _games.Count == 0)
        {
            Text(_infoRows, Tabs[_tab], new Vector2(P + 4, TextY));
            return;
        }
        var g = _games[_index];
        if (!Beaten(g))
        {
            Text(_infoRows, $"#{g.Number}  ???", new Vector2(P + 4, TextY));
            return;
        }
        ScrollingLabel.Sync(
            Scrolling(_infoRows, $"#{g.Number}  {g.Name}", new Vector2(P + 4, TextY), InfoW - P * 2 - 8),
            Scrolling(_infoRows, Summary(g), new Vector2(P + 4, TextY + Line), InfoW - P * 2 - 8));
    }

    static string Summary(TourGame g)
    {
        var parts = new List<string> { $"Picked by {g.PickedBy}" };
        if (g.Rating > 0) parts.Add($"Rating {g.Rating:0.#}/10");
        if (g.Hours > 0) parts.Add($"{g.Hours:0.#} hours");
        return string.Join("   ", parts);
    }

    Vector2 CardPos(int slot) => new(P + slot % Cols * (CardW + GapX), P + slot / Cols * (CardH + GapY));

    /// <summary>The full entry: box art (or title card) beside the name, picker, rating, hours and verdict.</summary>
    async Task ShowEntry(TourGame g)
    {
        var w = new RmWindow { Size = new Vector2(480, 288) }; // room under a two-line verdict
        w.Position = new Vector2((W - w.Size.X) / 2, (H - w.Size.Y) / 2);
        AddChild(w);
        var art = Card(g, new Vector2(144, 192), 18);
        art.Position = new Vector2(P + 4, P + 4);
        w.AddChild(art);
        float x = P + 164, y = P;
        var name = new TextBox(new Vector2(w.Size.X - x - P, Line * 2)) { Position = new Vector2(x, y - 2) };
        w.AddChild(name);
        name.Text = g.Name;
        y += Line * 2 + 8;
        var values = new List<ScrollingLabel>();
        foreach (var (label, value) in new[]
        {
            ("No.", g.Number.ToString()),
            ("Picked by", g.PickedBy),
            ("Rating", g.Rating > 0 ? $"{g.Rating:0.#} / 10" : "—"),
            ("Hours", g.Hours > 0 ? $"{g.Hours:0.#}" : "—"),
            ("Where", TourGame.DungeonNames[Math.Clamp(g.Dungeon, 1, 5)]),
        })
        {
            Text(w, label, new Vector2(x, y - 2)).Modulate = RmWindow.TextColor(16);
            values.Add(Scrolling(w, value, new Vector2(x + 124, y - 2), w.Size.X - x - 124 - P));
            y += Line;
        }
        ScrollingLabel.Sync(values.ToArray());
        var verdict = new TextBox(new Vector2(w.Size.X - P * 2 - 8, Line * 2)) { Position = new Vector2(P + 4, P + 204 - 2) };
        w.AddChild(verdict);
        verdict.Text = g.Verdict != "" ? $"\"{g.Verdict}\"" : "";

        await _main.NextFrame();
        while (true)
        {
            await _main.NextFrame();
            if (Input.IsActionJustPressed(Controls.Cancel) || Input.IsActionJustPressed(Controls.Confirm)) break;
        }
        AudioManager.I.PlaySystemSe(2);
        w.QueueFree();
    }

    /// <summary>A game's card: its box art, a title card with its number and name until art is added,
    /// or a grey "???" card if it isn't beaten yet.</summary>
    static Control Card(TourGame g, Vector2 size, int fontSize)
    {
        var card = new Control { Size = size, MouseFilter = Control.MouseFilterEnum.Ignore };
        bool beaten = Beaten(g);
        if (beaten && g.BoxArt != null)
        {
            card.AddChild(new TextureRect
            {
                // ExpandMode before Size: with the default mode the texture's own size is the minimum, so Size wouldn't shrink it
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                Texture = g.BoxArt,
                Size = size,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
            return card;
        }
        // Twitch purple, darker for each later dungeon; unbeaten cards are grey.
        var color = beaten ? Color.FromHsv(0.75f, 0.55f, 0.75f - g.Dungeon * 0.08f) : new Color(0.32f, 0.32f, 0.34f);
        card.AddChild(new ColorRect { Color = color, Size = size, MouseFilter = Control.MouseFilterEnum.Ignore });
        card.AddChild(new ReferenceRect { BorderColor = new Color(1, 1, 1, beaten ? 0.7f : 0.3f), BorderWidth = 1, EditorOnly = false, Size = size, MouseFilter = Control.MouseFilterEnum.Ignore });
        var number = Small($"#{g.Number}", fontSize);
        number.Position = new Vector2(4, 2);
        number.Size = new Vector2(size.X - 8, fontSize + 4);
        number.Modulate = new Color(1, 1, 1, beaten ? 0.8f : 0.5f);
        card.AddChild(number);
        // The name, wrapped and centred in the space under the number.
        float top = fontSize + 6, room = size.X - 6, lineH = fontSize + 2;
        var lines = WrapSmall(beaten ? g.Name : "???", room, fontSize);
        int fit = (int)((size.Y - top - 4) / lineH);
        if (lines.Count > fit) lines = lines.Take(fit).ToList();
        float y = top + (size.Y - top - lines.Count * lineH) / 2;
        foreach (var text in lines)
        {
            var l = Small(text, fontSize);
            float w = RmWindow.Font.GetStringSize(text, HorizontalAlignment.Left, -1, fontSize).X;
            float scale = Math.Min(1, room / Math.Max(1, w));
            l.Scale = new Vector2(scale, 1);
            l.Position = new Vector2(3 + (room - w * scale) / 2, y - 2);
            if (!beaten) l.Modulate = new Color(1, 1, 1, 0.5f);
            card.AddChild(l);
            y += lineH;
        }
        return card;
    }

    /// <summary>Words packed into lines no wider than the room at this font size (a long word gets its own line).</summary>
    static List<string> WrapSmall(string text, float room, int size)
    {
        var lines = new List<string>();
        string line = "";
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            string tryLine = line == "" ? word : line + " " + word;
            if (line != "" && RmWindow.Font.GetStringSize(tryLine, HorizontalAlignment.Left, -1, size).X > room)
            {
                lines.Add(line);
                line = word;
            }
            else line = tryLine;
        }
        if (line != "") lines.Add(line);
        return lines;
    }

    static Label Small(string text, int size)
    {
        var l = RmWindow.MakeLabel(text);
        l.AddThemeFontSizeOverride("font_size", size);
        return l;
    }

    static Label Text(Control parent, string text, Vector2 at)
    {
        var l = RmWindow.MakeLabel(text);
        l.Position = at;
        parent.AddChild(l);
        return l;
    }

    /// <summary>Full-size text in a strip of this width; too-long text scrolls instead of being squeezed.</summary>
    static ScrollingLabel Scrolling(Control parent, string text, Vector2 at, float width)
    {
        var l = new ScrollingLabel(text, width) { Position = at };
        parent.AddChild(l);
        return l;
    }

    static void Clear(Control rows)
    {
        foreach (var c in rows.GetChildren()) { rows.RemoveChild(c); c.QueueFree(); }
    }
}
