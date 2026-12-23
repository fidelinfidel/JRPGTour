using Godot;

namespace JRPGTour;

/// <summary>Shows the map's display name for a moment on entering it (Window_MapName).</summary>
public partial class MapNameBox : CanvasLayer
{
    Control _root = null!;
    Label _label = null!;
    Tween? _tween;

    public override void _Ready()
    {
        Layer = 9;
        _root = new Control { Position = new Vector2(0, 0), Size = new Vector2(240, 48), Modulate = new Color(1, 1, 1, 0) };
        AddChild(_root);
        var grad = new Gradient { Offsets = new[] { 0f, 0.5f, 1f }, Colors = new[] { new Color(0, 0, 0, 0), new Color(0, 0, 0, 0.5f), new Color(0, 0, 0, 0) } };
        _root.AddChild(new TextureRect
        {
            Texture = new GradientTexture2D { Gradient = grad, Width = 240, Height = 24 },
            Position = new Vector2(0, 12),
            Size = new Vector2(240, 24),
        });
        _label = RmWindow.MakeLabel();
        _label.HorizontalAlignment = HorizontalAlignment.Center;
        _label.VerticalAlignment = VerticalAlignment.Center;
        _label.Position = new Vector2(0, 7);
        _label.Size = new Vector2(240, 32);
        _root.AddChild(_label);
    }

    public void ShowName(string name)
    {
        _tween?.Kill();
        if (string.IsNullOrEmpty(name))
        {
            _root.Modulate = new Color(1, 1, 1, 0);
            return;
        }
        _label.Text = name;
        _tween = CreateTween();
        _tween.TweenProperty(_root, "modulate:a", 1f, 0.25f);
        _tween.TweenInterval(2f);
        _tween.TweenProperty(_root, "modulate:a", 0f, 0.25f);
    }
}
