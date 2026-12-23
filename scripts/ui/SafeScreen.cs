using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// A safe with three picture dials (Miza_Waltz's first puzzle). Left/Right picks a dial, Up/Down turns it, Confirm
/// tries the handle and Cancel walks away. The pictures are the palace hall's own paintings.
/// </summary>
public partial class SafeScreen : CanvasLayer
{
    const int W = 544, H = 416, P = RmWindow.Padding, Pic = 64, Gap = 24;

    /// <summary>Each picture and the tile where its painting starts in the heist sheet.</summary>
    static readonly (string name, Vector2I tile)[] Pictures = { ("mask", new(2, 5)), ("ship", new(0, 3)), ("king", new(0, 5)) };

    readonly Main _main;
    readonly int[] _answer, _dials;
    readonly TextureRect[] _faces;
    NinePatchRect _cursor = null!;
    int _dial;

    public SafeScreen(Main main, string answer)
    {
        _main = main;
        _answer = answer.Split(',', StringSplitOptions.TrimEntries)
            .Select(a => Array.FindIndex(Pictures, p => p.name == a.ToLowerInvariant())).ToArray();
        if (_answer.Contains(-1)) GD.PushError($"Safe: unknown picture in \"{answer}\"");
        _dials = new int[_answer.Length]; // every dial starts on the mask
        _faces = new TextureRect[_answer.Length];
        Layer = 45;
    }

    public override void _Ready()
    {
        AddChild(new ColorRect { Color = new Color(0, 0, 0, 0.6f), Size = new Vector2(W, H) });
        int n = _dials.Length;
        var box = new RmWindow { Size = new Vector2(P * 4 + n * Pic + (n - 1) * Gap, Pic + P * 6) };
        box.Position = (new Vector2(W, H) - box.Size) / 2;
        AddChild(box);
        _cursor = RmWindow.MakeCursor();
        _cursor.Size = new Vector2(Pic + 12, Pic + 12);
        box.AddChild(_cursor);
        for (int i = 0; i < n; i++)
        {
            var at = At(i);
            _faces[i] = new TextureRect { Position = at, MouseFilter = Control.MouseFilterEnum.Ignore };
            box.AddChild(_faces[i]);
            box.AddChild(Arrow(at + new Vector2(Pic / 2, -18), -1));
            box.AddChild(Arrow(at + new Vector2(Pic / 2, Pic + 18), 1));
        }
        Refresh();
    }

    static Vector2 At(int dial) => new(P * 2 + dial * (Pic + Gap), P * 3);

    static Polygon2D Arrow(Vector2 at, int down) => new()
    {
        Position = at, Color = Colors.White,
        Polygon = new[] { new Vector2(-8, -4 * down), new Vector2(8, -4 * down), new Vector2(0, 5 * down) },
    };

    void Refresh()
    {
        for (int i = 0; i < _dials.Length; i++)
            _faces[i].Texture = new AtlasTexture
            {
                Atlas = GD.Load<Texture2D>("res://assets/tilesets/areas/heist_objects.png"),
                Region = new Rect2(Pictures[_dials[i]].tile * 32, new Vector2(Pic, Pic)),
            };
        _cursor.Position = At(_dial) - new Vector2(6, 6);
    }

    /// <summary>One try: 1 if the safe opened, 0 if the pictures were wrong, -1 if the player walked away.</summary>
    public async Task<int> Run()
    {
        await _main.NextFrame(); // ignore the key press that opened the screen
        while (true)
        {
            await _main.NextFrame();
            int side = Step(Controls.Left, Controls.Right), turn = Step(Controls.Up, Controls.Down);
            if (side != 0) _dial = (_dial + side + _dials.Length) % _dials.Length;
            else if (turn != 0) _dials[_dial] = (_dials[_dial] + turn + Pictures.Length) % Pictures.Length;
            else if (Input.IsActionJustPressed(Controls.Cancel)) { AudioManager.I.PlaySystemSe(2); return -1; }
            else if (Input.IsActionJustPressed(Controls.Confirm))
            {
                bool open = _dials.SequenceEqual(_answer);
                AudioManager.I.PlaySystemSe(open ? 1 : 3);
                return open ? 1 : 0;
            }
            else continue;
            AudioManager.I.PlaySystemSe(0);
            Refresh();
        }
    }

    static int Step(string back, string forward) => Input.IsActionJustPressed(forward) ? 1 : Input.IsActionJustPressed(back) ? -1 : 0;
}
