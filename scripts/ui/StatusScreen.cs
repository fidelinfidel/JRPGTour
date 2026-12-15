using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The Status menu (VX Ace's Scene_Status), one window: name and nickname; face, level, HP and MP (and for
/// Cracen his Love of JRPGs and followers); stats beside what they're wearing; and their bio.
/// Left/Right switches party member.
/// </summary>
public partial class StatusScreen : CanvasLayer
{
    const int W = 544, H = 416, Line = 24, P = RmWindow.Padding;

    readonly Main _main;
    readonly GameActor[] _members;
    int _member;
    RmWindow _window = null!;
    Control _rows = null!;

    public StatusScreen(Main main)
    {
        _main = main;
        _members = GameState.I.Members.ToArray();
        Layer = 40;
    }

    GameActor Actor => _members[_member];

    public override void _Ready()
    {
        AddChild(new ColorRect { Color = new Color(0, 0, 0, 0.6f), Size = new Vector2(W, H) });
        _window = new RmWindow { Size = new Vector2(W, H) };
        AddChild(_window);
        _rows = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        _window.AddChild(_rows);
        Refresh();
    }

    /// <summary>Runs the screen until the player backs out.</summary>
    public async Task Run()
    {
        await _main.NextFrame(); // ignore the key press that opened the screen
        while (true)
        {
            await _main.NextFrame();
            if (Input.IsActionJustPressed(Controls.Cancel) || Input.IsActionJustPressed(Controls.Confirm))
            {
                AudioManager.I.PlaySystemSe(2);
                return;
            }
            int step = Input.IsActionJustPressed(Controls.Right) ? 1 : Input.IsActionJustPressed(Controls.Left) ? -1 : 0;
            if (step == 0 || _members.Length < 2) continue;
            _member = (_member + step + _members.Length) % _members.Length;
            AudioManager.I.PlaySystemSe(0);
            Refresh();
        }
    }

    void Refresh()
    {
        foreach (var c in _rows.GetChildren()) { _rows.RemoveChild(c); c.QueueFree(); }
        var data = Database.I.Actor(Actor.Id);
        float x = P + 4, y = P;

        // Name and nickname.
        Text(Actor.Name, new Vector2(x, y - 2));
        if (data?.Nickname is { Length: > 0 } nick && nick != Actor.Name)
            Text(nick, new Vector2(x + 200, y - 2));
        y += Line;
        Divider(y + Line / 2f);
        y += Line;

        // Face, then level, HP and MP; Cracen also shows Love of JRPGs and followers.
        var face = Assets.Graphic("Faces", Actor.FaceName);
        if (face != null)
            _rows.AddChild(new TextureRect
            {
                Texture = new AtlasTexture { Atlas = face, Region = new Rect2(Actor.FaceIndex % 4 * 96, Actor.FaceIndex / 4 * 96, 96, 96) },
                Position = new Vector2(x, y),
                Size = new Vector2(96, 96),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
        float bx = x + 112;
        Pair("Lv", Actor.Level.ToString(), new Vector2(bx, y), 160);
        Pair("HP", $"{Actor.Hp} / {Actor.Mhp}", new Vector2(bx, y + Line), 160);
        Pair("MP", $"{Actor.Mp} / {Actor.Mmp}", new Vector2(bx, y + Line * 2), 160);
        if (Actor.Id == GameActor.CracenId)
        {
            Pair("Love of JRPGs", GameState.I.LoveOfJrpgs.ToString(), new Vector2(bx + 196, y), 200);
            Pair("Followers", GameState.I.Followers.ToString(), new Vector2(bx + 196, y + Line), 200);
        }
        y += 96 + Line / 2f;
        Divider(y);
        y += Line / 2f;

        // Stats on the left, what they're wearing on the right.
        for (int i = 0; i < 6; i++)
            Pair(StatNames.Short[i + 2], Actor.Param((Stat)(i + 2)).ToString(), new Vector2(x + 28, y + i * Line), 150);
        for (int s = 0; s < StatNames.Slots.Length; s++)
        {
            var key = Actor.Equipped((EquipSlot)s);
            var item = key != null ? Database.I.Item(key) : null;
            var at = new Vector2(x + 240, y + s * Line);
            Caption(StatNames.Slots[s], at - new Vector2(0, 2));
            if (item == null) continue;
            if (item.Icon > 0)
                _rows.AddChild(new TextureRect
                {
                    Texture = GD.Load<Texture2D>(MessageBox.IconPath(item.Icon)),
                    Position = at + new Vector2(96, 0),
                    Size = new Vector2(24, 24),
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                });
            var name = Text(item.Name, at + new Vector2(122, -2));
            float room = W - P * 2 - (at.X + 122 - P);
            float w = RmWindow.Font.GetStringSize(item.Name, HorizontalAlignment.Left, -1, RmWindow.FontSize).X;
            if (w > room) name.Scale = new Vector2(room / w, 1); // squeeze long names, as VX Ace does
        }
        y += Line * 6 + Line / 2f;
        Divider(y);
        y += Line / 2f;

        // Bio.
        var bio = new TextBox(new Vector2(W - P * 2 - 8, Line * 2)) { Position = new Vector2(x, y - 2) };
        _rows.AddChild(bio);
        bio.Text = data?.Description ?? "";
    }

    /// <summary>A blue label and its value right-aligned within the given width.</summary>
    void Pair(string label, string value, Vector2 at, float width)
    {
        Caption(label, at - new Vector2(0, 2));
        var v = Text(value, at - new Vector2(0, 2));
        v.Size = new Vector2(width, Line);
        v.HorizontalAlignment = HorizontalAlignment.Right;
    }

    Label Caption(string text, Vector2 at)
    {
        var l = Text(text, at);
        l.Modulate = RmWindow.TextColor(16);
        return l;
    }

    Label Text(string text, Vector2 at)
    {
        var l = RmWindow.MakeLabel(text);
        l.Position = at;
        _rows.AddChild(l);
        return l;
    }

    void Divider(float y) => _rows.AddChild(new ColorRect
    {
        Color = new Color(1, 1, 1, 0.5f),
        Position = new Vector2(P, y - 1),
        Size = new Vector2(W - P * 2, 2),
        MouseFilter = Control.MouseFilterEnum.Ignore,
    });
}
