using System;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The full screen cutscene when a boss digivolves (Digimon World 2). As in the show: the old form spins in a tunnel of
/// data and turns to light; the light flickers between the two shapes; a flash; the camera climbs the new form with its
/// name running past behind; then it strikes its pose. Holding Confirm hurries it along, like battle messages.
/// The names and the joke come from BossFights.cs.
/// </summary>
public partial class DigivolveScene : Control
{
    const int W = 544, H = 416;
    // When each part ends, in frames (60 a second).
    const float Spin = 130, Morph = 215, Burst = 235, Climb = 350, End = 500;
    public const string Joke = "It is still poop.";

    readonly BossFight.Form _from, _to;
    readonly Texture2D _old, _new, _oldLight, _newLight;
    readonly Color _tint;
    float _t;

    /// <param name="boxArt">The game's box art, for when it digivolves into the game itself.</param>
    public DigivolveScene(BossFight.Form from, BossFight.Form to, Color tint, Texture2D? boxArt)
    {
        (_from, _to, _tint) = (from, to, tint);
        _old = Assets.Graphic("Battlers", from.Battler)!;
        _new = to.Battler != "" ? Assets.Graphic("Battlers", to.Battler)! : boxArt!;
        (_oldLight, _newLight) = (Light(_old), Light(_new));
        Size = new Vector2(W, H);
        ClipContents = true;
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = to.Battler != "" ? TextureFilterEnum.Nearest : TextureFilterEnum.Linear; // box art isn't pixel art
    }

    /// <summary>The same shape, all white.</summary>
    static Texture2D Light(Texture2D t)
    {
        var img = t.GetImage();
        if (img.IsCompressed()) img.Decompress();
        img.Convert(Image.Format.Rgba8);
        for (int y = 0; y < img.GetHeight(); y++)
            for (int x = 0; x < img.GetWidth(); x++)
                img.SetPixel(x, y, new Color(1, 1, 1, img.GetPixel(x, y).A));
        return ImageTexture.CreateFromImage(img);
    }

    public async Task Play(Main main, Action<string> sound)
    {
        (float At, string Name)[] sounds = { (0, "Teleport"), (60, "Up1"), (Spin, "Starlight"), (Morph, "Flash3"), (Burst + 8, "Wind7"), (Climb, _to.Sound), (Climb + 70, "Fart") };
        int next = 0;
        while (_t < End)
        {
            while (next < sounds.Length && _t >= sounds[next].At) sound(sounds[next++].Name);
            QueueRedraw();
            await main.NextFrame();
            _t += Input.IsActionPressed(Controls.Confirm) ? 3 : 1;
        }
    }

    public override void _Draw()
    {
        var middle = new Vector2(W / 2f, H / 2f - 10);
        if (_t < Morph) Tunnel(middle);
        if (_t < Spin) SpinPart(middle);
        else if (_t < Morph) MorphPart(middle);
        else if (_t < Climb) ClimbPart();
        else PosePart(middle);

        // White in at the start, out of the change, and into the pose.
        float white = Math.Max(1 - _t / 14, _t < Morph ? (_t - Morph + 14) / 14 : _t < Climb ? 1 - (_t - Morph - 6) / (Burst - Morph) : 1 - (_t - Climb) / 14);
        if (white > 0) DrawRect(new Rect2(0, 0, W, H), new Color(1, 1, 1, Math.Min(1, white)));
    }

    // ---- the parts

    void SpinPart(Vector2 middle)
    {
        float p = _t / Spin;
        float turn = Mathf.Cos(p * p * Mathf.Tau * 5); // faster and faster
        float size = Fit(_old, 150) * (1 + p * 0.25f);
        Picture(_old, middle, new Vector2(turn, 1) * size, Colors.White);
        Picture(_oldLight, middle, new Vector2(turn, 1) * size, new Color(1, 1, 1, Mathf.Clamp(p * 1.5f - 0.4f, 0, 1)));
        Caption($"{_from.Name} digivolve to...", H - 46, 22, Math.Min(1, (_t - 14) / 20));
    }

    void MorphPart(Vector2 middle)
    {
        float p = (_t - Spin) / (Morph - Spin);
        // Rings closing in, and the two shapes swapping quicker and quicker until only the new one is left.
        for (int i = 0; i < 4; i++)
        {
            float r = 1 - (p * 2 + i / 4f) % 1;
            DrawArc(middle, r * 300, 0, Mathf.Tau, 64, new Color(_tint.Lightened(0.5f), 1 - r), 3 + 5 * (1 - r));
        }
        bool isNew = p > 0.85f || Mathf.Sin(p * p * Mathf.Tau * 9) > 0.2f;
        float size = 1.25f + p * 0.35f + 0.06f * Mathf.Sin(_t * 0.7f);
        var shape = isNew ? _newLight : _oldLight;
        for (int i = 3; i > 0; i--) Picture(shape, middle, Vector2.One * Fit(shape, 150) * (size + i * 0.05f), new Color(_tint.Lightened(0.4f), 0.25f));
        Picture(shape, middle, Vector2.One * Fit(shape, 150) * size, Colors.White);
    }

    void ClimbPart()
    {
        float p = (_t - Morph) / (Climb - Morph);
        DrawRect(new Rect2(0, 0, W, H), Colors.Black);
        NameRows(0.55f);
        // Three looks close up, as the show does: from its foot to its top, drifting sideways.
        int look = Math.Min(2, (int)(p * 3));
        float q = p * 3 - look, zoom = Fit(_new, 150) * 3.6f;
        var size = _new.GetSize() * zoom;
        float x = W / 2f + new[] { -110f, 120f, 0f }[look] + (q - 0.5f) * new[] { 70f, -70f, 0f }[look];
        float y = H / 2f + size.Y * (new[] { -0.32f, -0.02f, 0.2f }[look] + (q - 0.5f) * 0.12f);
        Picture(_new, new Vector2(x, y), Vector2.One * zoom, Colors.White);
        Glow();
    }

    void PosePart(Vector2 middle)
    {
        float t = _t - Climb;
        DrawRect(new Rect2(0, 0, W, H), _tint.Darkened(0.72f));
        for (int i = 0; i < 14; i++) // rays turning behind it
        {
            float a = Mathf.Tau * i / 14 + t * 0.006f;
            DrawColoredPolygon(new[] { middle, middle + Vector2.FromAngle(a) * 420, middle + Vector2.FromAngle(a + 0.2f) * 420 }, new Color(_tint, 0.35f));
        }
        NameRows(0.22f);
        float land = Math.Min(1, t / 16), size = Fit(_new, _to.Battler != "" ? 230 : 196) * (1 + (1 - land) * (1 - land) * 1.4f);
        var shake = t is > 14 and < 34 ? new Vector2(Mathf.Sin(t * 2.4f), Mathf.Cos(t * 3.1f)) * (34 - t) * 0.4f : Vector2.Zero;
        Picture(_new, middle + shake + new Vector2(0, -14), Vector2.One * size, Colors.White);
        for (int i = 0; i < 5; i++) // flies, whatever it has become
        {
            float a = t * (0.05f + i * 0.011f) + i * 1.9f;
            var at = middle + new Vector2(Mathf.Cos(a) * (120 + i * 12), Mathf.Sin(a * 1.7f) * 60 - 60);
            DrawCircle(at, 2.5f, Colors.Black);
            DrawCircle(at + new Vector2(-2, -2 - Mathf.Sin(t + i)), 1.5f, new Color(1, 1, 1, 0.8f));
        }
        Glow();
        Caption(_to.Level.ToUpperInvariant(), H - 118, 20, Math.Min(1, (t - 14) / 10), _tint.Lightened(0.55f));
        float pop = Mathf.Clamp((t - 20) / 10, 0, 1);
        Caption(_to.Name, H - 78, (int)(40 + (1 - pop) * 30), pop);
        Caption(Joke, H - 36, 20, Math.Min(1, (t - 70) / 8));
    }

    // ---- pieces

    /// <summary>Streaks and digits rushing out from the middle.</summary>
    void Tunnel(Vector2 middle)
    {
        DrawRect(new Rect2(0, 0, W, H), new Color("050a24"));
        var rng = new Random(7);
        for (int i = 0; i < 150; i++)
        {
            float angle = (float)rng.NextDouble() * Mathf.Tau + _t * 0.004f, speed = 0.6f + (float)rng.NextDouble();
            float d = ((float)rng.NextDouble() + _t * 0.012f * speed) % 1;
            d *= d;
            var way = Vector2.FromAngle(angle);
            var color = (i % 5 == 0 ? _tint.Lightened(0.3f) : i % 2 == 0 ? new Color("38b8ff") : new Color("2050d8")) with { A = Math.Min(1, d * 4) };
            if (i % 6 == 0) DrawString(RmWindow.Font, middle + way * d * 380, i % 4 == 0 ? "1" : "0", HorizontalAlignment.Left, -1, 10 + (int)(d * 26), color);
            else DrawLine(middle + way * d * 380, middle + way * (d * 380 + 6 + d * 60), color, 1 + d * 4);
        }
    }

    /// <summary>The new form's name in huge letters, running past behind it.</summary>
    void NameRows(float alpha)
    {
        string name = _to.Name.ToUpperInvariant() + "   ";
        for (int row = 0; row < 4; row++)
        {
            int size = row % 2 == 0 ? 84 : 48;
            float wide = RmWindow.Font.GetStringSize(name, HorizontalAlignment.Left, -1, size).X;
            float x = -(_t * (row % 2 == 0 ? 3.2f : 2f) % wide);
            if (row % 2 == 1) x = -wide - x;
            for (; x < W; x += wide)
                DrawString(RmWindow.Font, new Vector2(x, 84 + row * 100), name, HorizontalAlignment.Left, -1, size, new Color(row % 2 == 0 ? Colors.White : _tint.Lightened(0.3f), alpha));
        }
    }

    /// <summary>Flames of light licking up from the bottom.</summary>
    void Glow()
    {
        for (int i = 0; i < 24; i++)
        {
            float h = 40 + 26 * Mathf.Sin(_t * 0.13f + i * 2.1f) + 14 * Mathf.Sin(_t * 0.31f + i);
            DrawColoredPolygon(new[] { new Vector2(i * 24 - 20, H), new Vector2(i * 24 + 40, H), new Vector2(i * 24 + 10, H - h) }, new Color(_tint, 0.3f));
        }
    }

    static float Fit(Texture2D t, float height) => height / t.GetHeight();

    void Picture(Texture2D t, Vector2 centre, Vector2 scale, Color color)
    {
        DrawSetTransform(centre, 0, scale);
        DrawTexture(t, -t.GetSize() / 2, color);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    void Caption(string text, float y, int size, float alpha, Color? color = null)
    {
        if (alpha <= 0) return;
        DrawStringOutline(RmWindow.Font, new Vector2(0, y), text, HorizontalAlignment.Center, W, size, 10, new Color(0, 0, 0, alpha));
        DrawString(RmWindow.Font, new Vector2(0, y), text, HorizontalAlignment.Center, W, size, new Color(color ?? Colors.White, alpha));
    }
}
