using System;
using System.Linq;
using Godot;

namespace JRPGTour;

/// <summary>A line that pops up over a character's head and goes away by itself, while the game carries on.</summary>
public partial class PunPopup : Node2D
{
    const int MaxWidth = 280, LineHeight = 24, Pad = 8;

    readonly string _text;
    PunPopup(string text) => _text = text;

    /// <summary>Shows it, instead of the one that character may still have up.</summary>
    public static PunPopup Show(Character who, string text)
    {
        foreach (var old in who.GetChildren().OfType<PunPopup>()) old.QueueFree();
        var popup = new PunPopup(text) { ZIndex = 20 };
        who.AddChild(popup);
        return popup;
    }

    public override void _Ready()
    {
        var lines = TextBox.Wrap(_text, MaxWidth);
        float w = lines.Max(l => RmWindow.Font.GetStringSize(l, HorizontalAlignment.Left, -1, RmWindow.FontSize).X) + Pad * 2;
        float h = lines.Count * LineHeight + Pad;
        var who = GetParent<Character>();
        // Over the head, slid sideways where that would leave the map.
        float x = Mathf.Clamp(-w / 2, -who.Position.X + 4, who.Map.Width * Character.Tile - 4 - w - who.Position.X);
        var box = new Panel { Size = new Vector2(w, h), Position = new Vector2(x, -h), MouseFilter = Control.MouseFilterEnum.Ignore };
        var style = new StyleBoxFlat { BgColor = new Color(0.05f, 0.05f, 0.12f, 0.88f), BorderColor = Colors.White };
        style.SetBorderWidthAll(2);
        style.SetCornerRadiusAll(6);
        box.AddThemeStyleboxOverride("panel", style);
        AddChild(box);
        box.AddChild(new TextBox(new Vector2(MaxWidth, h)) { MaxLines = lines.Count, Position = new Vector2(Pad, Pad / 2 - 2), Text = _text });
        AddChild(new Polygon2D { Color = Colors.White, Polygon = new[] { new Vector2(-6, 0), new Vector2(6, 0), new Vector2(0, 8) } });

        const float up = -52;
        Position = new Vector2(0, up + 14);
        Scale = new Vector2(0.3f, 0.3f);
        var tw = CreateTween();
        tw.SetParallel();
        tw.TweenProperty(this, "scale", Vector2.One, 0.18f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tw.TweenProperty(this, "position:y", up, 0.18f);
        tw.SetParallel(false);
        tw.TweenInterval(1.6f + _text.Length * 0.045f); // longer lines stay longer
        tw.TweenProperty(this, "modulate:a", 0f, 0.3f);
        tw.TweenCallback(Callable.From(QueueFree));
    }
}
