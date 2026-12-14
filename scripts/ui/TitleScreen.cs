using System;
using Godot;

namespace JRPGTour;

/// <summary>Title screen (Scene_Title): title images, game title, New Game / Shutdown.</summary>
public partial class TitleScreen : CanvasLayer
{
    public event Action? NewGame;

    readonly string[] _commands = { "New Game", "Shutdown" };
    int _index;
    NinePatchRect _cursor = null!;

    public override void _Ready()
    {
        Layer = 30;
        var sys = Database.I.System;
        AddChild(new ColorRect { Color = Colors.Black, Size = new Vector2(544, 416) });
        foreach (var (folder, key) in new[] { ("Titles1", "title1_name"), ("Titles2", "title2_name") })
        {
            var tex = Assets.Graphic(folder, sys.Str(key));
            if (tex != null) AddChild(new TextureRect { Texture = tex, Size = new Vector2(544, 416) });
        }

        if (sys.Bool("opt_draw_title"))
        {
            var title = RmWindow.MakeLabel(sys.Str("game_title").Trim());
            title.AddThemeFontSizeOverride("font_size", 32);
            title.AddThemeColorOverride("font_outline_color", Colors.Black);
            title.AddThemeConstantOverride("outline_size", 8);
            title.HorizontalAlignment = HorizontalAlignment.Center;
            title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            title.Position = new Vector2(16, 80);
            title.Size = new Vector2(512, 96);
            AddChild(title);
        }

        const int w = 175;
        var window = new RmWindow
        {
            Size = new Vector2(w, _commands.Length * 24 + RmWindow.Padding * 2),
            Position = new Vector2((544 - w) / 2f, 288),
        };
        AddChild(window);
        _cursor = RmWindow.MakeCursor();
        window.AddChild(_cursor);
        for (int i = 0; i < _commands.Length; i++)
        {
            var l = RmWindow.MakeLabel(_commands[i]);
            l.Position = new Vector2(RmWindow.Padding + 4, RmWindow.Padding + i * 24 - 2);
            window.AddChild(l);
        }
        UpdateCursor();
        AudioManager.I.PlayBgm(sys["title_bgm"]);
    }

    void UpdateCursor()
    {
        _cursor.Position = new Vector2(RmWindow.Padding, RmWindow.Padding + _index * 24);
        _cursor.Size = new Vector2(175 - RmWindow.Padding * 2, 24);
    }

    bool _chosen;

    public override void _PhysicsProcess(double delta)
    {
        if (_chosen) return;
        if (Input.IsActionJustPressed(Controls.Down) || Input.IsActionJustPressed(Controls.Up))
        {
            _index = (_index + 1) % _commands.Length;
            AudioManager.I.PlaySystemSe(0);
            UpdateCursor();
        }
        else if (Input.IsActionJustPressed(Controls.Confirm))
        {
            _chosen = true;
            AudioManager.I.PlaySystemSe(1);
            if (_index == 0) NewGame?.Invoke();
            else GetTree().Quit();
        }
    }
}
