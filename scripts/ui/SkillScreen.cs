using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The Skills menu (VX Ace's Scene_Skill): a description box, the member's name, level, HP and MP, and their
/// skills with MP costs. Left/Right switches party member. Skills only work in battle until the battle phase
/// gives them effects, so every one is listed greyed out.
/// </summary>
public partial class SkillScreen : CanvasLayer
{
    const int W = 544, H = 416, Line = 24, P = RmWindow.Padding;
    const int HelpH = 72, StatusH = Line * 2 + P * 2, ListY = HelpH + StatusH;

    readonly Main _main;
    readonly GameActor[] _members;
    int _member, _index;
    TextBox _help = null!;
    RmWindow _status = null!, _list = null!;
    Control _statusRows = null!, _listRows = null!;
    NinePatchRect _cursor = null!;

    public SkillScreen(Main main)
    {
        _main = main;
        _members = GameState.I.Members.ToArray();
        Layer = 40;
    }

    GameActor Actor => _members[_member];
    Godot.Collections.Array<SkillData> Skills => Database.I.Actor(Actor.Id)?.Skills ?? new();

    public override void _Ready()
    {
        AddChild(new ColorRect { Color = new Color(0, 0, 0, 0.6f), Size = new Vector2(W, H) });
        var help = new RmWindow { Size = new Vector2(W, HelpH) };
        AddChild(help);
        _help = new TextBox(new Vector2(W - P * 2 - 8, Line * 2)) { Position = new Vector2(P + 4, P - 2) };
        help.AddChild(_help);

        _status = Window(new Rect2(0, HelpH, W, StatusH), out _statusRows);
        _list = Window(new Rect2(0, ListY, W, H - ListY), out _listRows);
        _cursor = RmWindow.MakeCursor();
        _list.AddChild(_cursor);
        _list.MoveChild(_cursor, _listRows.GetIndex());
        Refresh();
    }

    RmWindow Window(Rect2 r, out Control rows)
    {
        var w = new RmWindow { Position = r.Position, Size = r.Size };
        AddChild(w);
        rows = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        w.AddChild(rows);
        return w;
    }

    /// <summary>Runs the screen until the player backs out.</summary>
    public async Task Run()
    {
        await _main.NextFrame(); // ignore the key press that opened the screen
        while (true)
        {
            await _main.NextFrame();
            int count = Skills.Count;
            if (count > 0 && Input.IsActionJustPressed(Controls.Down)) _index = (_index + 1) % count;
            else if (count > 0 && Input.IsActionJustPressed(Controls.Up)) _index = (_index + count - 1) % count;
            else if (_members.Length > 1 && Input.IsActionJustPressed(Controls.Right)) { _member = (_member + 1) % _members.Length; _index = 0; }
            else if (_members.Length > 1 && Input.IsActionJustPressed(Controls.Left)) { _member = (_member + _members.Length - 1) % _members.Length; _index = 0; }
            else if (Input.IsActionJustPressed(Controls.Cancel)) { AudioManager.I.PlaySystemSe(2); return; }
            else if (Input.IsActionJustPressed(Controls.Confirm)) { AudioManager.I.PlaySystemSe(3); continue; } // battle only
            else continue;
            AudioManager.I.PlaySystemSe(0);
            Refresh();
        }
    }

    void Refresh()
    {
        Clear(_statusRows);
        Clear(_listRows);

        // Name and level on the first line, HP and MP on the second.
        Text(_statusRows, Actor.Name, new Vector2(P + 4, P - 2));
        Caption(_statusRows, "Lv", new Vector2(P + 236, P - 2));
        Text(_statusRows, Actor.Level.ToString(), new Vector2(P + 266, P - 2), 36, HorizontalAlignment.Right);
        Caption(_statusRows, "HP", new Vector2(P + 4, P + Line - 2));
        Text(_statusRows, $"{Actor.Hp} / {Actor.Mhp}", new Vector2(P + 40, P + Line - 2), 160, HorizontalAlignment.Right);
        Caption(_statusRows, "MP", new Vector2(P + 236, P + Line - 2));
        Text(_statusRows, $"{Actor.Mp} / {Actor.Mmp}", new Vector2(P + 272, P + Line - 2), 160, HorizontalAlignment.Right);

        // Skills, greyed out: none can be used outside battle yet.
        var skills = Skills;
        for (int i = 0; i < skills.Count; i++)
        {
            var s = skills[i];
            float y = P + i * Line - 2;
            var name = Text(_listRows, s.Name, new Vector2(P + 28, y));
            name.Modulate = new Color(1, 1, 1, 0.5f);
            if (s.MpCost > 0)
                Text(_listRows, s.MpCost.ToString(), new Vector2(W - P * 2 - 60, y), 52, HorizontalAlignment.Right).Modulate = new Color(1, 1, 1, 0.5f);
        }
        _cursor.Visible = skills.Count > 0;
        _cursor.Position = new Vector2(P, P + _index * Line);
        _cursor.Size = new Vector2(W - P * 2, Line);
        _help.Text = skills.Count > 0 ? skills[_index].Description : "";
    }

    static Label Caption(Control parent, string text, Vector2 at)
    {
        var l = Text(parent, text, at);
        l.Modulate = RmWindow.TextColor(16);
        return l;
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
