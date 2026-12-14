using System.Collections.Generic;
using Godot;

namespace JRPGTour;

/// <summary>"Show Picture" / "Move Picture" / "Erase Picture" (Game_Pictures + Sprite_Picture).</summary>
public partial class PictureLayer : CanvasLayer
{
    readonly Dictionary<int, Sprite2D> _pictures = new();

    public PictureLayer() => Layer = 5;

    public void Show(int number, string name, int origin, float x, float y, int zoomX, int zoomY, int opacity)
    {
        Erase(number);
        var tex = Assets.Graphic("Pictures", name);
        if (tex == null) return;
        var sprite = new Sprite2D
        {
            Texture = tex,
            Centered = origin == 1,
            Position = new Vector2(x, y),
            Scale = new Vector2(zoomX / 100f, zoomY / 100f),
            Modulate = new Color(1, 1, 1, opacity / 255f),
            ZIndex = number,
        };
        _pictures[number] = sprite;
        AddChild(sprite);
    }

    public void Move(int number, int origin, float x, float y, int zoomX, int zoomY, int opacity, int durationFrames)
    {
        if (!_pictures.TryGetValue(number, out var sprite)) return;
        sprite.Centered = origin == 1;
        var tw = CreateTween().SetParallel();
        float t = Mathf.Max(durationFrames, 1) / 60f;
        tw.TweenProperty(sprite, "position", new Vector2(x, y), t);
        tw.TweenProperty(sprite, "scale", new Vector2(zoomX / 100f, zoomY / 100f), t);
        tw.TweenProperty(sprite, "modulate:a", opacity / 255f, t);
    }

    public void Erase(int number)
    {
        if (_pictures.Remove(number, out var sprite)) sprite.QueueFree();
    }

    public void Clear()
    {
        foreach (var s in _pictures.Values) s.QueueFree();
        _pictures.Clear();
    }
}
