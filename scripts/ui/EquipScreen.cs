using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The Equip menu (VX Ace's Scene_Equip): a description box on top, the member's stats on the left (with what
/// they'd become in green or red while choosing), their five slots top right and what can go in the chosen
/// slot below. Left/Right switches party member.
/// </summary>
public partial class EquipScreen : CanvasLayer
{
    const int W = 544, H = 416, Line = 24, P = RmWindow.Padding;
    const int HelpH = 72, StatusW = 208, SlotsH = Line * 5 + P * 2, ListY = HelpH + SlotsH, ListRows = (H - ListY - P * 2) / Line;
    static readonly int SlotCount = Enum.GetValues<EquipSlot>().Length;

    readonly Main _main;
    readonly List<GameActor> _members;
    int _member, _slot, _choice, _top;
    List<string?> _choices = new();
    TextBox _help = null!;
    RmWindow _status = null!, _slots = null!, _list = null!;
    Control _statusRows = null!, _slotRows = null!, _listRows = null!;
    NinePatchRect _slotCursor = null!, _listCursor = null!;

    public EquipScreen(Main main)
    {
        _main = main;
        _members = GameState.I.Members.ToList();
        Layer = 40;
    }

    GameActor Actor => _members[_member];
    EquipSlot Slot => (EquipSlot)_slot;

    public override void _Ready()
    {
        AddChild(new ColorRect { Color = new Color(0, 0, 0, 0.6f), Size = new Vector2(W, H) });
        var help = new RmWindow { Size = new Vector2(W, HelpH) };
        AddChild(help);
        _help = new TextBox(new Vector2(W - P * 2 - 8, Line * 2));
        _help.Position = new Vector2(P + 4, P - 2);
        help.AddChild(_help);

        _status = Window(new Rect2(0, HelpH, StatusW, H - HelpH), out _statusRows);
        _slots = Window(new Rect2(StatusW, HelpH, W - StatusW, SlotsH), out _slotRows);
        _list = Window(new Rect2(StatusW, ListY, W - StatusW, H - ListY), out _listRows);
        _slotCursor = RmWindow.MakeCursor();
        _slots.AddChild(_slotCursor);
        _slots.MoveChild(_slotCursor, _slotRows.GetIndex());
        _listCursor = RmWindow.MakeCursor();
        Refresh(choosing: false);
    }

    RmWindow Window(Rect2 r, out Control rows)
    {
        var w = new RmWindow { Position = r.Position, Size = r.Size };
        AddChild(w);
        rows = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        w.AddChild(rows);
        return w;
    }

    /// <summary>Runs the screen until the player backs out of the slot list.</summary>
    public async Task Run()
    {
        await _main.NextFrame(); // ignore the key press that opened the screen
        while (true)
        {
            await _main.NextFrame();
            if (Input.IsActionJustPressed(Controls.Down)) Move(ref _slot, 1, SlotCount);
            else if (Input.IsActionJustPressed(Controls.Up)) Move(ref _slot, -1, SlotCount);
            else if (_members.Count > 1 && Input.IsActionJustPressed(Controls.Right)) Move(ref _member, 1, _members.Count);
            else if (_members.Count > 1 && Input.IsActionJustPressed(Controls.Left)) Move(ref _member, -1, _members.Count);
            else if (Input.IsActionJustPressed(Controls.Cancel)) { AudioManager.I.PlaySystemSe(2); return; }
            else if (Input.IsActionJustPressed(Controls.Confirm))
            {
                AudioManager.I.PlaySystemSe(1);
                await ChooseItem();
            }
            else continue;
            Refresh(choosing: false);
        }
    }

    void Move(ref int value, int step, int count)
    {
        value = (value + step + count) % count;
        AudioManager.I.PlaySystemSe(0);
    }

    async Task ChooseItem()
    {
        // Start on what's worn now; with the slot empty, on the first item rather than "(Take off)".
        _choice = Actor.Equipped(Slot) is { } worn ? Math.Max(0, _choices.IndexOf(worn)) : 0;
        _top = 0;
        while (true)
        {
            Refresh(choosing: true);
            await _main.NextFrame();
            if (Input.IsActionJustPressed(Controls.Down)) Move(ref _choice, 1, _choices.Count);
            else if (Input.IsActionJustPressed(Controls.Up)) Move(ref _choice, -1, _choices.Count);
            else if (Input.IsActionJustPressed(Controls.Cancel)) { AudioManager.I.PlaySystemSe(2); return; }
            else if (Input.IsActionJustPressed(Controls.Confirm))
            {
                AudioManager.I.PlaySystemSe(4);
                Actor.Equip(Slot, _choices[_choice]);
                return;
            }
        }
    }

    /// <summary>Redraws every window. While choosing, the status shows the stats with the highlighted item worn.</summary>
    void Refresh(bool choosing)
    {
        // What can go in this slot: the bag's items for it, then taking it off.
        _choices = GameState.I.Items.Keys
            .Where(k => Database.I.Item(k) is { } it && it.CanEquip(Actor.Id, Slot))
            .OrderBy(k => Database.I.Item(k)!.Name, StringComparer.OrdinalIgnoreCase)
            .Cast<string?>().ToList();
        _choices.Add(null);
        _choice = Math.Clamp(_choice, 0, _choices.Count - 1);

        Clear(_statusRows);
        Clear(_slotRows);
        Clear(_listRows);

        // Status: name, level, then each stat (and what it would become).
        int y = P;
        Text(_statusRows, Actor.Name, new Vector2(P + 4, y - 2));
        var lv = Text(_statusRows, $"Lv {Actor.Level}", new Vector2(P + 4, y - 2), StatusW - P * 2 - 8, HorizontalAlignment.Right);
        lv.Modulate = RmWindow.TextColor(16);
        y += Line * 2;
        var preview = choosing ? (int[]?)Preview(_choices[_choice]) : null;
        for (int i = 0; i < 8; i++, y += Line)
        {
            var name = Text(_statusRows, StatNames.Short[i], new Vector2(P + 4, y - 2));
            name.Modulate = RmWindow.TextColor(16);
            int now = Actor.Param((Stat)i);
            Text(_statusRows, now.ToString(), new Vector2(P + 82, y - 2), 40, HorizontalAlignment.Right);
            if (preview == null) continue;
            var arrow = Text(_statusRows, "→", new Vector2(P + 124, y - 2));
            arrow.Modulate = RmWindow.TextColor(16);
            var after = Text(_statusRows, preview[i].ToString(), new Vector2(P + 140, y - 2), 40, HorizontalAlignment.Right);
            after.Modulate = RmWindow.TextColor(preview[i] > now ? 24 : preview[i] < now ? 25 : 0);
        }

        // Slots.
        for (int s = 0; s < SlotCount; s++)
        {
            var label = Text(_slotRows, StatNames.Slots[s], new Vector2(P + 4, P + s * Line - 2));
            label.Modulate = RmWindow.TextColor(16);
            ItemRow(_slotRows, Actor.Equipped((EquipSlot)s), new Vector2(P + 92, P + s * Line), W - StatusW - P * 2 - 92, "");
        }
        _slotCursor.Position = new Vector2(P, P + _slot * Line);
        _slotCursor.Size = new Vector2(W - StatusW - P * 2, Line);
        _slotCursor.Modulate = new Color(1, 1, 1, choosing ? 0.5f : 1);

        // Choices for the slot.
        if (_choice < _top) _top = _choice;
        if (_choice >= _top + ListRows) _top = _choice - ListRows + 1;
        for (int r = 0; r < ListRows && _top + r < _choices.Count; r++)
            ItemRow(_listRows, _choices[_top + r], new Vector2(P, P + r * Line), W - StatusW - P * 2, "(Take off)");
        _listCursor.GetParent()?.RemoveChild(_listCursor);
        if (choosing)
        {
            _list.AddChild(_listCursor);
            _list.MoveChild(_listCursor, _listRows.GetIndex());
            _listCursor.Position = new Vector2(P, P + (_choice - _top) * Line);
            _listCursor.Size = new Vector2(W - StatusW - P * 2, Line);
        }

        var shown = choosing ? _choices[_choice] : Actor.Equipped(Slot);
        _help.Text = shown != null ? Database.I.Item(shown)?.Description ?? "" : "";
    }

    /// <summary>The member's eight stats if they wore this item (null = nothing) in the current slot.</summary>
    int[] Preview(string? key)
    {
        var old = Actor.Equipped(Slot) is { } k ? Database.I.Item(k) : null;
        var item = key != null ? Database.I.Item(key) : null;
        return Enumerable.Range(0, 8).Select(i => Actor.Param((Stat)i) - (old?.Bonus((Stat)i) ?? 0) + (item?.Bonus((Stat)i) ?? 0)).ToArray();
    }

    /// <summary>An icon and an item name squeezed to fit, or the empty text for no item.</summary>
    static void ItemRow(Control rows, string? key, Vector2 at, float width, string empty)
    {
        var item = key != null ? Database.I.Item(key) : null;
        if (item == null)
        {
            if (empty != "") Text(rows, empty, at + new Vector2(28, -2)).Modulate = new Color(1, 1, 1, 0.5f);
            return;
        }
        if (item.Icon > 0)
            rows.AddChild(new TextureRect
            {
                Texture = GD.Load<Texture2D>(MessageBox.IconPath(item.Icon)),
                Position = at + new Vector2(2, 0),
                Size = new Vector2(24, 24),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
        var name = Text(rows, item.Name, at + new Vector2(28, -2));
        float room = width - 32;
        float w = RmWindow.Font.GetStringSize(item.Name, HorizontalAlignment.Left, -1, RmWindow.FontSize).X;
        if (w > room) name.Scale = new Vector2(room / w, 1); // squeeze long names, as VX Ace does
    }

    static Label Text(Control parent, string text, Vector2 at, float width = 0, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        var l = RmWindow.MakeLabel(text);
        l.Position = at;
        if (width > 0) l.Size = new Vector2(width, Line);
        l.HorizontalAlignment = align;
        parent.AddChild(l);
        return l;
    }

    static void Clear(Control rows)
    {
        foreach (var c in rows.GetChildren()) { rows.RemoveChild(c); c.QueueFree(); }
    }
}
