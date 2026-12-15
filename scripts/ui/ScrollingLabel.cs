using System;
using Godot;

namespace JRPGTour;

/// <summary>
/// One line of window text at full size that never gets squeezed: if it's wider than its room it
/// scrolls sideways (wait, slide to the end, wait, jump back to the start) inside a clipped strip.
/// </summary>
public partial class ScrollingLabel : Control
{
    const float Speed = 40, Pause = 1.2f; // pixels per second; seconds held at each end

    readonly Label _label;
    readonly float _overflow;
    float _time;

    public ScrollingLabel(string text, float width)
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = true;
        _label = RmWindow.MakeLabel(text);
        AddChild(_label);
        float textW = RmWindow.Font.GetStringSize(text, HorizontalAlignment.Left, -1, RmWindow.FontSize).X;
        _overflow = textW > width ? MathF.Ceiling(textW - width) + 2 : 0; // +2 keeps the shadow in view at the end
        // tall enough for descenders and the drop shadow, which a clip strip would otherwise cut
        Size = new Vector2(width, RmWindow.Font.GetHeight(RmWindow.FontSize) + 4);
        SetProcess(_overflow > 0);
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        float slide = _overflow / Speed;
        float t = _time % (Pause + slide + Pause);
        _label.Position = new Vector2(-MathF.Round(Math.Clamp((t - Pause) * Speed, 0, _overflow)), 0);
    }
}
