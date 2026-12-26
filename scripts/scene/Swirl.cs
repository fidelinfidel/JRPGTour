using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The hallucination: an EarthBound battle background over the whole screen, and the hooded figure laughing in front of it.
/// It lies over the map and the fades but under the message box, and stays up while the map changes under it.
/// </summary>
public partial class Swirl : CanvasLayer
{
    const int W = 544, H = 416;
    readonly ShaderMaterial _shader = new() { Shader = GD.Load<Shader>("res://scripts/scene/swirl.gdshader") };
    readonly Texture2D[] _faces = { Assets.Graphic("Pictures", "BGG_Laugh_1")!, Assets.Graphic("Pictures", "BGG_Laugh_2")! };
    readonly List<(Vector2 at, float turn, float born, int size)> _has = new();
    Control _figure = null!;
    float _clock, _laughing = -1, _shown;

    /// <summary>0 unseen, 1 the whole screen.</summary>
    public float Amount { get; private set; }

    public Swirl() => Layer = 9;

    public override void _Ready()
    {
        AddChild(new ColorRect { Size = new Vector2(W, H), Material = _shader, MouseFilter = Control.MouseFilterEnum.Ignore });
        AddChild(_figure = new Control { Size = new Vector2(W, H), TextureFilter = CanvasItem.TextureFilterEnum.Nearest, MouseFilter = Control.MouseFilterEnum.Ignore });
        _figure.Draw += DrawFigure;
        Apply();
    }

    public override void _PhysicsProcess(double delta)
    {
        _clock += 1 / 60f;
        _shown = Mathf.MoveToward(_shown, _laughing >= 0 ? 1 : 0, 1 / 30f);
        if (_laughing >= 0) _laughing += 1 / 60f;
        Apply();
        _figure.QueueRedraw();
    }

    void Apply()
    {
        _shader.SetShaderParameter("amount", Amount);
        _shader.SetShaderParameter("clock", _clock);
    }

    public async Task FadeTo(Main main, float to, int frames)
    {
        float from = Amount;
        for (int i = 1; i <= Math.Max(frames, 1); i++)
        {
            Amount = Mathf.Lerp(from, to, i / (float)Math.Max(frames, 1));
            await main.NextFrame();
        }
    }

    /// <summary>He fades in, laughs for as long as the sound lasts, and fades out again.</summary>
    public async Task Laugh(Main main)
    {
        // A recording called Tidus_Laugh takes the place of the stand-in as soon as there is one in assets/audio/SE.
        string sound = "BGG_Laugh";
        foreach (var ext in new[] { "ogg", "wav", "mp3" })
            if (ResourceLoader.Exists($"res://assets/audio/SE/Tidus_Laugh.{ext}")) sound = "Tidus_Laugh";
        var stream = AudioManager.LoadStream("SE", sound, false);
        int frames = (int)(Math.Clamp(stream?.GetLength() ?? 4, 2, 12) * 60);
        _laughing = 0;
        for (int i = 0; i < 30; i++) await main.NextFrame();
        AudioManager.I.PlaySe(new AudioCue { Name = sound, Volume = 100, Pitch = 100 }.ToJson());
        for (int i = 0; i < frames; i++)
        {
            if (i % 14 == 0)
            {
                float side = i % 28 == 0 ? 90 : W - 90;
                _has.Add((new Vector2(side + (GD.Randf() - 0.5f) * 90, 60 + GD.Randf() * 260), (GD.Randf() - 0.5f) * 0.7f, _clock, 28 + (int)(GD.Randi() % 24)));
            }
            await main.NextFrame();
        }
        _laughing = -1;
        for (int i = 0; i < 40; i++) await main.NextFrame();
        _has.Clear();
    }

    void DrawFigure()
    {
        foreach (var (at, turn, born, size) in _has)
        {
            float age = _clock - born;
            if (age > 1.2f) continue;
            float grow = Math.Min(1, age * 6) + age * 0.25f;
            _figure.DrawSetTransform(at, turn, Vector2.One * grow);
            var color = new Color(1, 0.85f, 1, Math.Clamp((1.2f - age) * 2, 0, 1) * _shown);
            float half = RmWindow.Font.GetStringSize("HA", HorizontalAlignment.Left, -1, size).X / 2;
            _figure.DrawStringOutline(RmWindow.Font, new Vector2(-half, 0), "HA", HorizontalAlignment.Left, -1, size, 8, new Color(0.15f, 0, 0.2f, color.A));
            _figure.DrawString(RmWindow.Font, new Vector2(-half, 0), "HA", HorizontalAlignment.Left, -1, size, color);
        }
        _figure.DrawSetTransform(Vector2.Zero);
        if (_shown <= 0) return;
        // His shoulders go up and down with every "ha".
        bool open = _laughing > 0.5f && (int)(_laughing * 60) % 14 < 8;
        var face = _faces[open ? 1 : 0];
        var box = face.GetSize() * 2;
        _figure.DrawTextureRect(face, new Rect2((W - box.X) / 2, H - box.Y + (1 - _shown) * 60 + (open ? -6 : 4) + 6, box), false, new Color(1, 1, 1, _shown));
    }
}

public partial class GameApi
{
    // Shared: the scene that takes it away is often another one than the scene that put it up.
    static Swirl? _swirl;

    /// <summary>Fades to the swirl. It stays over everything but the messages until SwirlOut().</summary>
    public async Task SwirlIn(float seconds = 2f)
    {
        Cmd();
        if (_swirl == null || !IsInstanceValid(_swirl)) M.AddChild(_swirl = new Swirl());
        await _swirl.FadeTo(M, 1, Frames(seconds));
    }

    /// <summary>The hooded figure laughs in front of the swirl.</summary>
    public async Task SwirlLaugh()
    {
        Cmd();
        if (_swirl != null && IsInstanceValid(_swirl)) await _swirl.Laugh(M);
    }

    public async Task SwirlOut(float seconds = 2f)
    {
        Cmd();
        if (_swirl == null || !IsInstanceValid(_swirl)) { _swirl = null; return; }
        await _swirl.FadeTo(M, 0, Frames(seconds));
        _swirl.QueueFree();
        _swirl = null;
    }
}
