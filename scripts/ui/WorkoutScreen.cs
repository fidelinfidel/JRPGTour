using System;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// ManaDryad's workout at camp: a marker sweeps along a bar and Confirm lifts the weights. In the bright zone the lift
/// is good; the marker speeds up and the zone shrinks with each one. A light fills in for every lift, so there are no
/// words here. Cancel puts the weights down (the lifts left don't count).
/// </summary>
public partial class WorkoutScreen : CanvasLayer
{
    const int W = 544, H = 416, BarW = 288, BarH = 20, P = RmWindow.Padding;
    static readonly Color Good = new(0.45f, 0.9f, 0.4f), Bad = new(0.85f, 0.25f, 0.25f), Unlit = new(1, 1, 1, 0.2f);

    readonly Main _main;
    readonly ColorRect[] _lights = new ColorRect[Camp.Lifts];
    RmWindow _box = null!;
    ColorRect _zone = null!, _marker = null!;
    TextureRect _weights = null!;

    /// <summary>Where the marker and the zone's middle are along the bar (0..1), and half the zone's width.</summary>
    internal float Marker { get; private set; }
    internal float Zone { get; private set; }
    internal float Half { get; private set; }
    internal int Lift { get; private set; }

    public WorkoutScreen(Main main)
    {
        _main = main;
        Layer = 45;
    }

    public override void _Ready()
    {
        _box = new RmWindow { Size = new Vector2(BarW + P * 4, 132) };
        _box.Position = new Vector2((W - _box.Size.X) / 2, H - _box.Size.Y - 16);
        AddChild(_box);
        var sheet = Assets.Graphic("Characters", "$!Camp_Weights")!;
        _weights = new TextureRect
        {
            Texture = new AtlasTexture { Atlas = sheet, Region = new Rect2(0, 0, 64, 32) },
            Position = WeightsAt, MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _box.AddChild(_weights);
        for (int i = 0; i < _lights.Length; i++)
            _box.AddChild(_lights[i] = new ColorRect
            {
                Color = Unlit, Size = new Vector2(16, 16), Position = new Vector2((_box.Size.X - _lights.Length * 28 + 12) / 2 + i * 28, 66),
            });
        _box.AddChild(new ColorRect { Color = Colors.Black, Size = new Vector2(BarW + 4, BarH + 4), Position = BarAt - new Vector2(2, 2) });
        _box.AddChild(new ColorRect { Color = new Color(0.25f, 0.27f, 0.4f), Size = new Vector2(BarW, BarH), Position = BarAt });
        _box.AddChild(_zone = new ColorRect { Color = Good });
        _box.AddChild(_marker = new ColorRect { Color = Colors.White, Size = new Vector2(4, BarH + 8) });
    }

    Vector2 BarAt => new((_box.Size.X - BarW) / 2, 92);
    Vector2 WeightsAt => new((_box.Size.X - 64) / 2, 28);

    /// <summary>Runs the exercise and returns how many lifts were on time.</summary>
    public async Task<int> Run()
    {
        await _main.NextFrame(); // ignore the key press that opened the screen
        int hits = 0;
        for (Lift = 0; Lift < Camp.Lifts; Lift++)
        {
            Half = 0.11f - 0.012f * Lift;
            Zone = 0.3f + 0.45f * BattleRules.Rng.NextSingle();
            _zone.Size = new Vector2(Half * 2 * BarW, BarH);
            _zone.Position = BarAt + new Vector2((Zone - Half) * BarW, 0);
            float step = (0.011f + 0.0018f * Lift), at = 0;
            while (true)
            {
                await _main.NextFrame();
                at += step;
                Marker = 1 - Math.Abs(at % 2 - 1); // there and back again until a button is pressed
                _marker.Position = BarAt + new Vector2(Marker * BarW - 2, -4);
                if (Input.IsActionJustPressed(Controls.Cancel)) { AudioManager.I.PlaySystemSe(2); return hits; }
                if (Input.IsActionJustPressed(Controls.Confirm)) break;
            }
            bool good = Math.Abs(Marker - Zone) <= Half;
            if (good) hits++;
            _lights[Lift].Color = good ? Good : Bad;
            if (good) AudioManager.I.PlaySe(new AudioCue { Name = "Up1", Volume = 80, Pitch = 100 + Lift * 8 }.ToJson());
            else AudioManager.I.PlaySystemSe(3);
            for (int i = 0; i < 30; i++) // up and down again; a bad one barely leaves the ground
            {
                _weights.Position = WeightsAt - new Vector2(0, MathF.Sin(i / 29f * MathF.PI) * (good ? 18 : 3));
                await _main.NextFrame();
            }
        }
        for (int i = 0; i < 20; i++) await _main.NextFrame();
        return hits;
    }
}
