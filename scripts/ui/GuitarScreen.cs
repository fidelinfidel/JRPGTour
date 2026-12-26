using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// Ephemeral Fantasia's guitar playing, laid out as in the game: three strings down the left, the notes rising to a line at the
/// top, and the audience's mood along the top of the screen. Left, Down and Right play a string (Up does for Down). Missed
/// notes go quiet in the music. The score to beat is Cracen's own, from his stream of the game.
/// The songs are in data/guitar, made by tools/sounds/pandule_sounds.gd.
/// </summary>
public partial class GuitarScreen : CanvasLayer
{
    /// <summary>What Cracen really got on stream: The Grand JRPG Tour Game 70, Part 1, at 31:04.</summary>
    public const int CracenScore = 257300, CracenGreat = 15, CracenGood = 6, CracenBad = 80, CracenCombo = 8;

    public const float GreatTime = 0.06f, GoodTime = 0.12f;
    const int W = 544, H = 416, Left = 16, Lane = 34, LineY = 66, Bottom = 396, Speed = 170;
    static readonly Color[] Strings = { new(0.93f, 0.2f, 0.25f), new(0.35f, 0.9f, 0.3f), new(0.3f, 0.45f, 1f) };
    static readonly Color Gold = new(0.78f, 0.56f, 0.2f);

    internal sealed class Note { public float At; public int String; public bool Done; }

    readonly Main _main;
    readonly AudioStreamPlayer _band = new(), _guitar = new();
    readonly float[] _held = new float[3];
    readonly float _length;
    Control _canvas = null!;
    string _said = "";
    float _saidAt = -9, _strum;
    int _nopes;
    bool _results;

    internal List<Note> Notes { get; }
    internal float Time { get; private set; } = -1;
    internal bool Playing { get; private set; }
    internal int Score { get; private set; }
    internal int Great { get; private set; }
    internal int Good { get; private set; }
    internal int Bad { get; private set; }
    internal int Combo { get; private set; }
    internal int MaxCombo { get; private set; }
    /// <summary>How the audience likes it, 0 to 1.</summary>
    internal float Mood { get; private set; } = 0.35f;

    public GuitarScreen(Main main, string song)
    {
        _main = main;
        Layer = 45;
        var data = JsonNode.Parse(FileAccess.GetFileAsString($"res://data/guitar/{song}.json"))!;
        _length = (float)data["length"]!;
        Notes = data["notes"]!.AsArray().Select(n => new Note { At = (float)n![0]!, String = (int)(float)n[1]! }).ToList();
    }

    public override void _Ready()
    {
        AddChild(_canvas = new Control { Size = new Vector2(W, H), TextureFilter = CanvasItem.TextureFilterEnum.Nearest, MouseFilter = Control.MouseFilterEnum.Ignore });
        _canvas.Draw += DrawAll;
        _band.Stream = AudioManager.LoadStream("BGM", "Pandule_Song_Band", false);
        _guitar.Stream = AudioManager.LoadStream("BGM", "Pandule_Song_Guitar", false);
        AddChild(_band);
        AddChild(_guitar);
    }

    /// <summary>Plays the song and shows the results. The score, or -1 if the player put the guitar down.</summary>
    public async Task<int> Run()
    {
        // How to play, until a button is pressed.
        await Frame();
        while (!Input.IsActionJustPressed(Controls.Confirm))
        {
            if (Input.IsActionJustPressed(Controls.Cancel)) { AudioManager.I.PlaySystemSe(2); return -1; }
            await Frame();
        }
        await Frame();
        Time = 0;
        Playing = true;
        _band.Play();
        _guitar.Play();
        while (Time < _length)
        {
            Advance();
            for (int s = 0; s < 3; s++) if (Pressed(s)) Pluck(s);
            foreach (var n in Notes.Where(n => !n.Done && Time - n.At > GoodTime)) Miss(n);
            if (Input.IsActionJustPressed(Controls.Cancel)) { AudioManager.I.PlaySystemSe(2); return -1; }
            await Frame();
        }
        Playing = false;
        _results = true;
        AudioManager.I.PlaySe(new AudioCue { Name = Score > CracenScore ? "Up1" : "Down1", Volume = 90, Pitch = 100 }.ToJson());
        for (int i = 0; i < 40; i++) await Frame();
        while (!Input.IsActionJustPressed(Controls.Confirm) && !Input.IsActionJustPressed(Controls.Cancel)) await Frame();
        AudioManager.I.PlaySystemSe(1);
        return Score;
    }

    async Task Frame()
    {
        _canvas.QueueRedraw();
        await _main.NextFrame();
    }

    /// <summary>Counts frames, and leans towards the music where they drift apart (not in the tests, which run faster than it).</summary>
    void Advance()
    {
        Time += 1 / 60f;
        if (!_band.Playing || Engine.TimeScale != 1 || Engine.PhysicsTicksPerSecond != 60) return;
        float heard = _band.GetPlaybackPosition() + (float)AudioServer.GetTimeSinceLastMix() - (float)AudioServer.GetOutputLatency();
        if (heard > 0.3f && Math.Abs(heard - Time) > 0.012f) Time += Math.Clamp((heard - Time) * 0.12f, -0.012f, 0.05f);
    }

    static bool Pressed(int s) => s switch
    {
        0 => Input.IsActionJustPressed(Controls.Left),
        1 => Input.IsActionJustPressed(Controls.Down) || Input.IsActionJustPressed(Controls.Up),
        _ => Input.IsActionJustPressed(Controls.Right),
    };

    void Pluck(int s)
    {
        _held[s] = 1;
        _strum = 1;
        var note = Notes.Where(n => !n.Done && n.String == s && Math.Abs(n.At - Time) <= GoodTime).MinBy(n => Math.Abs(n.At - Time));
        if (note == null) { Combo = 0; Mood = Math.Max(0, Mood - 0.01f); return; } // nothing there to play
        note.Done = true;
        bool great = Math.Abs(note.At - Time) <= GreatTime;
        Combo++;
        MaxCombo = Math.Max(MaxCombo, Combo);
        if (great) Great++; else Good++;
        Score += (great ? 10000 : 5000) + Math.Min(Combo, 50) * 100;
        Mood = Math.Min(1, Mood + (great ? 0.022f : 0.01f));
        Say(great ? "Great!!" : "Good");
        _guitar.VolumeDb = 0;
    }

    void Miss(Note n)
    {
        n.Done = true;
        Bad++;
        Combo = 0;
        Mood = Math.Max(0, Mood - 0.02f);
        // Cracen's whole verdict on the game: "Nope NOPE nope NOPE nope NOPE nope NOPE".
        Say(_nopes++ == 0 ? "Nope" : _nopes % 2 == 0 ? "NOPE" : "nope");
        _guitar.VolumeDb = -60;
    }

    void Say(string what) => (_said, _saidAt) = (what, Time);

    // ---- drawing

    void DrawAll()
    {
        for (int s = 0; s < 3; s++) _held[s] = Math.Max(0, _held[s] - 0.08f);
        _strum = Math.Max(0, _strum - 0.1f);
        _canvas.DrawRect(new Rect2(0, 0, W, H), new Color(0.04f, 0.02f, 0.1f, 0.72f));
        Stage();
        Fretboard();
        Audience();
        if (Time < 0) HowTo();
        if (_results) Results();
    }

    void Stage()
    {
        // Cracen, with Pattimo in his hands, in a spotlight.
        var middle = new Vector2(342, 330);
        for (int i = 6; i > 0; i--) Oval(middle, new Vector2(24 * i, 7 * i), new Color(1, 0.9f, 0.6f, 0.05f));
        var sheet = Assets.Graphic("Characters", "$Cracen_Guitar")!;
        float beat = Playing ? Math.Abs(MathF.Sin(Time * 108 / 60 * MathF.PI)) * 5 : 0;
        _canvas.DrawTextureRectRegion(sheet, new Rect2(middle.X - 120, middle.Y - 190 - beat, 240, 200), new Rect2(48, _strum > 0.35f ? 80 : 0, 48, 40));
        if (Combo > 1) Write($"COMBO {Combo}", new Vector2(136, 128), 26, new Color(1, 0.9f, 0.35f));
    }

    void Fretboard()
    {
        float right = Left + Lane * 3;
        _canvas.DrawRect(new Rect2(Left - 8, 8, Lane * 3 + 16, H - 16), Gold.Darkened(0.35f));
        _canvas.DrawRect(new Rect2(Left - 5, 11, Lane * 3 + 10, H - 22), Gold);
        _canvas.DrawRect(new Rect2(Left, 44, Lane * 3, Bottom - 40), new Color(0.09f, 0.07f, 0.08f));
        for (int s = 0; s < 3; s++)
        {
            var at = new Vector2(Left + Lane * s + Lane / 2f, 27);
            _canvas.DrawCircle(at, 14, new Color(0.15f, 0.08f, 0.02f));
            _canvas.DrawCircle(at, 12, Strings[s].Lerp(Colors.White, _held[s] * 0.7f));
            Arrow(at, s);
            _canvas.DrawRect(new Rect2(Left + Lane * s, 44, Lane, Bottom - 40), new Color(Strings[s], 0.08f + _held[s] * 0.5f));
            if (s > 0) _canvas.DrawRect(new Rect2(Left + Lane * s - 1, 44, 2, Bottom - 40), new Color(0.6f, 0.58f, 0.5f, 0.7f));
        }
        // The beats go up with the notes.
        const float beat = 60 / 108f;
        for (float b = MathF.Ceiling(Math.Max(0, Time) / beat) * beat; Y(b) < Bottom; b += beat)
            _canvas.DrawRect(new Rect2(Left, Y(b), Lane * 3, 1), new Color(1, 1, 1, 0.22f));
        foreach (var n in Notes)
        {
            float y = Y(n.At);
            if (n.Done || y > Bottom - 2 || y < 46) continue;
            _canvas.DrawRect(new Rect2(Left + Lane * n.String + 2, y - 5, Lane - 4, 10), Strings[n.String].Darkened(0.45f));
            _canvas.DrawRect(new Rect2(Left + Lane * n.String + 3, y - 4, Lane - 6, 6), Strings[n.String].Lightened(0.3f));
        }
        _canvas.DrawRect(new Rect2(Left - 3, LineY - 2, right - Left + 6, 4), Colors.White);
        float age = Time - _saidAt;
        if (_said != "" && age < 0.5f)
        {
            var color = _said == "Great!!" ? new Color(1, 0.88f, 0.35f) : _said == "Good" ? new Color(0.6f, 1, 0.6f) : new Color(1, 0.45f, 0.45f);
            int size = _said == "NOPE" ? 30 : 23;
            float w = RmWindow.Font.GetStringSize(_said, HorizontalAlignment.Left, -1, size).X;
            Write(_said, new Vector2(Left + (Lane * 3 - w) / 2, 116 - age * 16), size, new Color(color, Math.Min(1, (0.5f - age) * 5)));
        }
    }

    float Y(float at) => LineY + (at - Math.Max(Time, 0)) * Speed;

    void Arrow(Vector2 at, int s)
    {
        var way = new[] { Vector2.Left, Vector2.Down, Vector2.Right }[s];
        var side = way.Orthogonal();
        _canvas.DrawColoredPolygon(new[] { at + way * 7, at - way * 4 + side * 6, at - way * 4 - side * 6 }, new Color(0, 0, 0, 0.65f));
    }

    void Audience()
    {
        const int cells = 40, liked = 28;
        var box = new Rect2(136, 12, 392, 34);
        _canvas.DrawRect(box, Gold.Darkened(0.35f));
        _canvas.DrawRect(box.Grow(-3), Gold);
        _canvas.DrawRect(box.Grow(-6), new Color(0.05f, 0.08f, 0.06f));
        for (int i = 0; i < cells; i++)
        {
            bool lit = i < Mathf.RoundToInt(Mood * cells);
            var color = i < liked ? new Color(0.35f, 0.95f, 0.45f) : new Color(1, 0.6f, 0.3f);
            _canvas.DrawRect(new Rect2(box.Position.X + 8 + i * 9.4f, 20, 7, 18), lit ? color : color.Darkened(0.72f));
        }
        Write($"Score  {Score}", new Vector2(138, 72), 24, Score > CracenScore ? new Color(1, 0.9f, 0.4f) : new Color(0.7f, 0.75f, 1));
        Write($"Cracen on stream  {CracenScore}", new Vector2(138, 94), 18, new Color(0.75f, 0.72f, 0.8f));
    }

    void HowTo()
    {
        var box = new Rect2(132, 116, 402, 176);
        Panel(box);
        Centered("Bridal Chorus", box, 34, 28, new Color(1, 0.88f, 0.4f));
        Centered("Left, Down and Right play the three strings.", box, 68, 17, Colors.White);
        Centered("Play a note as it reaches the white line.", box, 92, 17, Colors.White);
        Centered("Beat the score Cracen got on stream.", box, 116, 17, Colors.White);
        Centered($"{Name(Controls.Confirm)}: start      {Name(Controls.Cancel)}: put it down", box, 156, 18, new Color(0.7f, 0.8f, 1));
    }

    static string Name(string action) => Controls.SlotName(action, Controls.MainKey);

    void Results()
    {
        var box = new Rect2(136, 104, 394, 232);
        Panel(box);
        int all = Math.Max(1, Notes.Count);
        string rank = Great >= all * 0.9f ? "S" : Great >= all * 0.7f ? "A" : Score > CracenScore * 2 ? "B" : Score > CracenScore ? "C" : "Nope";
        Write("RANK", new Vector2(152, 138), 22, Colors.White);
        Write(rank, new Vector2(212, 142), 34, new Color(1, 0.85f, 0.3f));
        Write("You", new Vector2(302, 138), 20, new Color(0.7f, 0.85f, 1));
        Write("Cracen, live", new Vector2(396, 138), 20, new Color(1, 0.75f, 0.8f));
        (string, int, int)[] rows = { ("Great", Great, CracenGreat), ("Good", Good, CracenGood), ("Bad", Bad, CracenBad), ("Max Combo", MaxCombo, CracenCombo), ("Score", Score, CracenScore) };
        for (int i = 0; i < rows.Length; i++)
        {
            float y = 172 + i * 25;
            Write(rows[i].Item1, new Vector2(152, y), 20, Colors.White);
            Write($"{rows[i].Item2}", new Vector2(302, y), 20, Colors.White);
            Write($"{rows[i].Item3}", new Vector2(396, y), 20, Colors.White);
        }
        Centered(Score > CracenScore ? "You beat Cracen. It wasn't hard." : "Even Cracen did better than that.", box, 212, 19, new Color(1, 0.9f, 0.5f));
    }

    void Panel(Rect2 box)
    {
        _canvas.DrawRect(box, new Color(0.02f, 0.02f, 0.08f, 0.9f));
        _canvas.DrawRect(box, Gold, false, 2);
    }

    void Oval(Vector2 at, Vector2 r, Color color)
    {
        _canvas.DrawSetTransform(at, 0, new Vector2(r.X / r.Y, 1));
        _canvas.DrawCircle(Vector2.Zero, r.Y, color);
        _canvas.DrawSetTransform(Vector2.Zero);
    }

    void Write(string text, Vector2 at, int size, Color color)
    {
        _canvas.DrawStringOutline(RmWindow.Font, at, text, HorizontalAlignment.Left, -1, size, 5, new Color(0, 0, 0, color.A));
        _canvas.DrawString(RmWindow.Font, at, text, HorizontalAlignment.Left, -1, size, color);
    }

    void Centered(string text, Rect2 box, float down, int size, Color color) =>
        Write(text, box.Position + new Vector2((box.Size.X - RmWindow.Font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X) / 2, down), size, color);
}

public partial class GameApi
{
    /// <summary>The guitar minigame with a song from data/guitar. True if the player beat Cracen's score from his stream.
    /// If they stopped halfway, the flag GuitarPutDown is on.</summary>
    public async Task<bool> PlayGuitar(string song)
    {
        Cmd();
        int score = await M.OpenGuitar(song);
        GameState.I.SetFlag("GuitarPutDown", score < 0);
        return score > GuitarScreen.CracenScore;
    }
}
