using System;
using Godot;
using static JRPGTour.AngledTiles.Mats;
using R = JRPGTour.AngledTiles.Ramps;

namespace JRPGTour.AngledTiles;

/// <summary>
/// The harbour of Pandule's bigger props, seen from the raised angle like the tiles, but as sprites, since events show them:
/// $!Pandule_Ship (moored, sails furled), $!Pandule_Tent and $!Pandule_Goods (a crate of another fruit on each row).
///   Godot --headless --path . res://tools/tiles/angled/harbour.tscn    then an --import
/// </summary>
public partial class Harbour : Node
{
    public override void _Ready()
    {
        Save("$!Pandule_Ship", 288, 192, _ => Ship);
        Save("$!Pandule_Tent", 96, 96, _ => Tent);
        Save("$!Pandule_Goods", 32, 32, row => p => Goods(p, new[] { R.Sun, R.Terra, R.Tree, R.Pink }[row]));
        GetTree().Quit();
    }

    static void Save(string name, int w, int h, Func<int, Action<Pic>> what)
    {
        var sheet = Image.CreateEmpty(w * 3, h * 4, false, Image.Format.Rgba8);
        for (int row = 0; row < 4; row++)
        {
            if (row > 0 && what(row) == what(0)) { for (int c = 0; c < 3; c++) sheet.BlitRect(sheet, new Rect2I(0, 0, w, h), new Vector2I(c * w, row * h)); continue; }
            var p = new Pic(w, h);
            what(row)(p);
            p.Render();
            for (int c = 0; c < 3; c++) for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) sheet.SetPixel(c * w + x, row * h + y, p.Px[y * w + x]);
        }
        sheet.SavePng(ProjectSettings.GlobalizePath($"res://assets/graphics/Characters/{name}.png"));
    }

    static void Ship(Pic p)
    {
        const double cd = 36, deck = 26, rail = 34;
        // Half the beam: a pointed bow on the left, a broad stern on the right, narrower at the waterline.
        double Half(double x, double z)
        {
            double flare = .74 + .26 * Math.Min(1, z / deck), bow = 34 - z * .5;
            if (x < bow || x > 272 + z * .2) return 0;
            double t = Math.Min(1, (x - bow) / 105), s = x > 220 ? 1 - .22 * Math.Pow((x - 220) / 56, 2) : 1;
            return 32 * flare * Math.Sqrt(1 - Math.Pow(1 - t, 2.2)) * s;
        }
        var foam = p.Add(20, 284, 0, 76, 0, 1, (in Hit h) => new(R.Sea, .78 + .3 * Noise(h.X, h.D, 5, 3)), (x, d, _) => Math.Abs(d - cd) < Half(Math.Min(x + 5, 268), 0) + (x < 34 ? 0 : 3 + 2 * Math.Sin(x * .3)) && x < 279);
        foam.Outlined = foam.Casts = false;
        p.Add(10, 280, 0, 74, 0, rail, Planks(R.Wood, 6, false, -.08).With(
            When(h => !h.Top && h.Z is > 19 and < 23, R.Gold, .1),
            When(h => !h.Top && h.Z < 6, R.DarkWood),
            When(h => h.Top && h.Z > deck + 2, R.Wood, .14),
            When(h => h.Top && h.Z <= deck + 1 && Math.Floor(h.D) % 6 == 0, R.Wood, -.2),
            When(h => h.Top && h.Z <= deck + 1, R.Wood, .04)),
            (x, d, z) => { double a = Math.Abs(d - cd), h = Half(x, z); return a <= h && (z <= deck || a > h - 3 || x > 273 || Half(x - 5, z) == 0); });
        p.Rod((26, cd, 32), (4, cd, 46), 2.2, Plain(R.Wood));
        // the cabin at the stern, its flat roof with a rail of gold, and a hatch and barrels on the deck
        p.Box(218, 262, cd - 19, cd + 19, deck, deck + 24, Planks(R.Wood, 6, true, -.02).With(Window(226, (deck + 6) * Pic.KZ, true, 9, 9), Window(245, (deck + 6) * Pic.KZ, true, 9, 9)));
        p.Box(215, 265, cd - 22, cd + 22, deck + 24, deck + 27, Planks(R.Terra, 6, false, .04));
        p.Box(130, 154, cd - 11, cd + 11, deck, deck + 5, Plain(R.DarkWood, .06).With(When(h => h.Top && (Math.Floor(h.X) % 6 < 2 || Math.Floor(h.D) % 6 < 2), R.Wood, .1)));
        p.Lathe(72, cd + 6, deck, deck + 14, z => 6.5 - 1.4 * Math.Pow((z - deck - 7) / 7, 2), Planks(R.Wood, 5, true, .05).With(When(h => !h.Top && (Math.Abs(h.Z - deck - 3) < 1.2 || Math.Abs(h.Z - deck - 11) < 1.2), R.Steel, .14)));
        CityProps.Crate(p, 196, 210, cd - 6, cd + 8, deck, deck + 12, R.Wood);
        foreach (var (x, top, from, to) in new[] { (106d, 178d, 62d, 122d), (182d, 158d, 160d, 236d) })
        {
            p.Cyl(x, cd, 3.2, deck, top, Plain(R.Wood, .02));
            p.Cyl(x, cd, 7, top - 34, top - 27, Planks(R.Wood, 4, true));                                  // the lookout
            // the sail, rolled up on its boom and tied
            double z = deck + 44;
            p.LyingX(from, to, cd - 5, z, _ => 1.8, Plain(R.Wood));
            p.LyingX(from + 4, to - 4, cd - 5, z + 5, a => 5.4 - 1.1 * Math.Pow(Math.Abs((a - (from + to) / 2) / ((to - from) / 2)), 4) - ((a - from) % 14 < 2 ? 1.4 : 0),
                Plain(R.Wash, .02, .06).With(When(h => (h.X - from) % 14 < 2, R.Wood)));
            foreach (var (ex, ed) in new[] { (from - 14, -20d), (to + 4, -20d), (from - 14, 20d), (to + 4, 20d) })
                p.Rod((x, cd, top - 26), (Math.Clamp(ex, 46, 262), cd + ed, rail), .6, Plain(R.Beam, .1));
            p.Add(x + 2, x + 24, cd - 1, cd + 1, top - 12, top, Plain(R.Azul, .16), (a, _, h) => Math.Abs(h - top + 6 + Math.Sin(a * .4)) < 5.5 * (1 - (a - x) / 26));
        }
    }

    static void Tent(Pic p)
    {
        const double cx = 47.5, cd = 31;
        static double Out(double x, double d) => Math.Sqrt((x - cx) * (x - cx) / (43 * 43) + (d - cd) * (d - cd) / (30 * 30));
        static double Fold(double x, double d) => (Math.Atan2(x - cx, cd - d) / (Math.PI / 7) + 100.5) % 2;
        Mat cloth = (in Hit h) => new(R.Pine, h.L + (Fold(h.X, h.D) < 1 ? .2 : .02));
        p.Add(4, 92, 1, 62, 0, 29, cloth.With(When(h => h.D < cd && Math.Abs(h.X - cx) < 10 - h.Z * .36, R.Black, -.3)), (x, d, _) => Out(x, d) < .92);
        // the roof: a cone whose cloth sags between the pole and the rim
        p.Add(1, 95, 0, 62, 24, 74, cloth.With(When(h => h.Z < 30, R.Bright, .1)), (x, d, z) =>
        {
            double q = Out(x, d), top = 30 + 40 * Math.Pow(1 - Math.Min(q, 1), 1.35);
            return q < 1 && z <= top && (z > 28 || q > .92 && z > 26 + 2 * Math.Abs(Fold(x, d) - 1));
        });
        p.Ball(cx, cd, 71, 3, 3, 3, Plain(R.Gold, .2));
    }

    static void Goods(Pic p, Color[] fruit)
    {
        p.Add(2, 30, 0, 22, 0, 12, Planks(R.Wood, 5).With(When(h => h.Top, R.Wood, .16)), (x, d, z) => z < 7 || x < 4 || x > 28 || d < 2 || d > 20);
        for (int row = 0; row < 3; row++) for (int i = 0; i < 4; i++) p.Ball(7.5 + i * 5.7 + row % 2 * .8 - .4, 5 + row * 6, 10 + row % 2, 3.3, 3.2, 3.4, Plain(fruit, .2));
    }
}
