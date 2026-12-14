using Godot;

namespace JRPGTour;

/// <summary>Title screen visuals (Scene_Title): title images, game title and the command window.
/// <see cref="Main"/> drives the command selection.</summary>
public partial class TitleScreen : CanvasLayer
{
    public const int NewGame = 0, Continue = 1, Shutdown = 2;
    public CommandWindow Commands { get; private set; } = null!;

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

        bool canContinue = SaveSystem.AnyExists();
        Commands = new CommandWindow(new[] { "New Game", "Continue", "Shutdown" }, 175, new[] { true, canContinue, true })
        {
            Index = canContinue ? Continue : NewGame,
        };
        Commands.Position = new Vector2((544 - Commands.Size.X) / 2f, 280);
        AddChild(Commands);
        AudioManager.I.PlayBgm(sys["title_bgm"]);
    }
}
