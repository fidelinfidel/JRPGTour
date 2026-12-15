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
        foreach (var (folder, image) in new[] { ("Titles1", sys.TitleBackground), ("Titles2", sys.TitleFrame) })
        {
            var tex = Assets.Graphic(folder, image);
            if (tex != null) AddChild(new TextureRect { Texture = tex, Size = new Vector2(544, 416) });
        }

        if (sys.DrawTitle)
        {
            var title = RmWindow.MakeLabel(sys.GameTitle.Trim());
            title.AddThemeFontSizeOverride("font_size", 32);
            title.AddThemeColorOverride("font_outline_color", Colors.Black);
            title.AddThemeConstantOverride("outline_size", 8);
            title.HorizontalAlignment = HorizontalAlignment.Center;
            title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            title.Position = new Vector2(16, 80);
            title.Size = new Vector2(512, 96);
            AddChild(title);
        }

        // The build number (set by tools/build.py) in the corner, so playtest reports say which build.
        // Runs from the editor add "+dev": they're ahead of the last numbered build.
        var version = ProjectSettings.GetSetting("application/config/version", "").AsString();
        if (version == "") version = "0.0.0";
        var ver = RmWindow.MakeLabel($"v{version}{(OS.HasFeature("template") ? "" : "+dev")}");
        ver.AddThemeFontSizeOverride("font_size", 16);
        ver.AddThemeColorOverride("font_outline_color", Colors.Black);
        ver.AddThemeConstantOverride("outline_size", 4);
        ver.HorizontalAlignment = HorizontalAlignment.Right;
        ver.Position = new Vector2(544 - 8 - 200, 416 - 8 - 20);
        ver.Size = new Vector2(200, 20);
        ver.Modulate = new Color(1, 1, 1, 0.7f);
        AddChild(ver);

        bool canContinue = SaveSystem.AnyExists();
        Commands = new CommandWindow(new[] { "New Game", "Continue", "Shutdown" }, 175, new[] { true, canContinue, true })
        {
            Index = canContinue ? Continue : NewGame,
        };
        Commands.Position = new Vector2((544 - Commands.Size.X) / 2f, 280);
        AddChild(Commands);
        AudioManager.I.PlayBgm(sys.TitleMusic?.ToJson());
    }
}
