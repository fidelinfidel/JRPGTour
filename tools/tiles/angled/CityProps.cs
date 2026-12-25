using System;
using System.Collections.Generic;
using Godot;
using static JRPGTour.AngledTiles.Mats;
using R = JRPGTour.AngledTiles.Ramps;

namespace JRPGTour.AngledTiles;

/// <summary>The city's street furniture and the furniture indoors.</summary>
public static class CityProps
{
    static readonly Mat Iron = Plain(R.Iron, .06), Gilt = Plain(R.Gold, .08), Beam = Plain(R.Beam, .1), Copper = Plain(R.Copper, .06);

    /// <summary>Raised panels on a front: a lit top edge and a dark foot.</summary>
    static Func<Hit, Ink?> Panel(double x, double up, double w, double hh, Color[] r, double add = -.06) => h =>
    {
        if (!h.Front) return null;
        double a = h.X - x, b = h.Up - up;
        if (a < 0 || b < 0 || a >= w || b >= hh) return null;
        return new(r, a < 1 || b >= hh - 1 ? .16 : a >= w - 1 || b < 1 ? .62 : h.L + add);
    };
    static Func<Hit, Ink?> Band(double up, double hh, Color[] r, double l = .62) => h => h.Front && h.Up >= up && h.Up < up + hh ? new Ink(r, l) : null;

    public static void Barrel(Pic p, double cx, double cd, double r, double z1, Color[] wood, Color[] hoop) =>
        p.Lathe(cx, cd, 0, z1, z => r - 1.6 * Math.Pow(z / z1 * 2 - 1, 2), Planks(wood, 5, true, .05).With(
            When(h => !h.Top && (Math.Abs(h.Z - z1 * .22) < 1.3 || Math.Abs(h.Z - z1 * .78) < 1.3), hoop, .14),
            When(h => h.Top && Math.Sqrt((h.X - cx) * (h.X - cx) + (h.D - cd) * (h.D - cd)) > r - 3.4, hoop, .05)));

    public static void Crate(Pic p, double x0, double x1, double d0, double d1, double z0, double z1, Color[] wood)
    {
        double w = x1 - x0;
        p.Box(x0, x1, d0, d1, z0, z1, Planks(wood, 5).With(
            When(h => h.Front && Math.Abs((h.X - x0) / w - (h.Z - z0) / (z1 - z0)) < .08, wood, .14),
            When(h => h.Front && (h.X < x0 + 3 || h.X > x1 - 3 || h.Z < z0 + 3 || h.Z > z1 - 3), wood, .2),
            When(h => h.Top && (h.X < x0 + 3 || h.X > x1 - 3), wood, .12)));
    }

    /// <summary>Coiled, in rings that shrink to a tip.</summary>
    public static void Dung(Pic p, double cx, double cd, double r, double high, int rings, double z0 = 0)
    {
        for (int i = 0; i < rings; i++)
        {
            double k = 1 - i / (rings + .4), t = high / rings;
            p.Ball(cx + (i % 2 == 0 ? .6 : -.6) * i * .5, cd, z0 + t * (i + .5), r * k, r * k, t * .85, Plain(R.Poop, .04, .1));
        }
        p.Ball(cx + 1, cd, z0 + high + 1, Math.Max(1.6, r * .14), Math.Max(1.6, r * .14), 3, Plain(R.Poop, .12));
    }

    public static void Candle(Pic p, double x, double d, double z, double tall = 9)
    {
        p.Cyl(x, d, 1.6, z, z + tall, Plain(R.White, .1));
        p.Over.Add(q => { q.Flame(x - .5, q.Row(d, z + tall) - 2, .5); });
    }

    static Mat Water(Color[] r) => Liquid(r, .5);

    internal static void Stall(Pic p, Color[] cloth, int seed, Color[]? white = null, Color[]? wood = null, Color[][]? fruit = null)
    {
        wood ??= R.Umber;
        p.Box(5, 91, 0, 22, 0, 28, Planks(wood, 7).With(When(h => h.Top, fruit == null ? R.Beam : wood, .02), Band(20, 4, wood, .8)));
        for (int row = 0; row < 3; row++) for (int i = 0; i < 12; i++)
        {
            var c = (fruit ?? new[] { R.Cloth, R.Gold, R.Moss, R.Copper })[(int)(Hash(i / 3, row, seed) * 4)];
            p.Ball(12 + i * 6.6 + row % 2 * 2, 4 + row * 6, 30, 3.6, 3.4, 3.4, Plain(c, fruit == null ? .1 : .3));
        }
        foreach (double x in new[] { 6.0, 86 }) { p.Box(x, x + 4, 0, 4, 28, 52, Beam); p.Box(x, x + 4, 36, 40, 0, 62, Beam); }
        Mat stripes = (in Hit h) => { bool a = (int)((h.X + 7) / 12) % 2 == 0; return new(a ? cloth : white ?? R.Plaster, h.L + (a ? .04 : white == null ? .12 : 0) + .04 * Math.Cos(h.X * .52)); };
        p.Add(1, 95, -5, 42, 49, 72, stripes, (x, d, z) => { double r = 57 + (d + 5) * .27; return z <= r && z > r - 2.5 || d < -3 && z <= 57 && z > 51 - 2.5 * Math.Sqrt(Math.Max(0, 1 - Math.Pow(((x + 7) % 12 - 6) / 6, 2))) + 1; });
    }

    internal static void Fountain(Pic p, Color[] water, Color[]? stone = null, Color[]? upper = null)
    {
        stone ??= R.Stone; upper ??= stone;
        double cx = 63.5, cd = 53, r = 54;
        p.Add(cx - r, cx + r, cd - r, cd + r, 0, 15, (in Hit h) =>
        {
            double q = Math.Sqrt((h.X - cx) * (h.X - cx) + (h.D - cd) * (h.D - cd));
            if (h.Z < 11 && q < r - 8.5) return Liquid(water, .46)(h);
            return h.Top ? new Ink(stone, h.L + .06 + ((int)(Math.Atan2(h.X - cx, h.D - cd) * 6 + 40) % 2 == 0 ? .04 : -.02)) : Stones(stone, 10)(h);
        }, (x, d, z) => { double q = Math.Sqrt((x - cx) * (x - cx) + (d - cd) * (d - cd)); return q <= r && (z <= 10 || q > r - 8); })
            .Wrap = h => h.Top ? (h.X, -h.D * Pic.KD) : (Math.Atan2(h.X - cx, cd - h.D) * r, -h.Z * Pic.KZ);
        p.Cyl(cx, cd, 9, 10, 42, Stones(upper, 9));
        p.Add(cx - 27, cx + 27, cd - 27, cd + 27, 36, 46, (in Hit h) => h.Z < 45 && Math.Sqrt((h.X - cx) * (h.X - cx) + (h.D - cd) * (h.D - cd)) < 22.5 ? Liquid(water, .56)(h) : new Ink(upper, h.L + .06),
            (x, d, z) => { double q = Math.Sqrt((x - cx) * (x - cx) + (d - cd) * (d - cd)); return q <= 18 + (z - 36) * .9 && q <= 27 && (z <= 43 || q > 22); });
        p.Cyl(cx, cd, 5, 43, 70, Plain(upper, .08)); p.Cyl(cx, cd, 7, 68, 72, Plain(upper, .12));
        p.Ball(cx, cd, 78, 7.5, 7.5, 7.5, Plain(R.Gold, .1));
        // four falls over the lip of the upper bowl, and the rings they make below
        foreach (double x in new[] { 45.0, 57, 70, 82 })
        {
            double off = x + 1.5 - cx, d = cd - Math.Sqrt(27 * 27 - off * off) - 1.5;
            int top = (int)p.Row(d, 45), end = (int)p.Row(d - 2, 10);
            p.Over.Add(q =>
            {
                for (int y = top; y < end; y++) for (int i = 0; i < 3; i++)
                    q.Put((int)x + i, y, R.At(water, .7 + (((y - Pic.Frame * 3 + (int)x) % 12 + 12) % 12 < 5 ? .25 : 0) - (i == 2 ? .15 : 0)));
                double w = 5 + .8 * Pic.Beat(x);
                q.Oval(x + 1, end, w, 2.6, R.At(water, .95)); q.Oval(x + 1, end, w - 2, 1.3, R.At(water, .6));
            });
        }
    }

    /// <summary>A hollow built into a front: an arch cut to a depth, dark inside.</summary>
    static Solid Hearth(Pic p, double x0, double x1, double d0, double d1, double z1, double cx, double half, double spring, double deep, Mat wall, Mat inside) =>
        p.Add(x0, x1, d0, d1, 0, z1, (in Hit h) =>
        {
            double a = Math.Abs(h.X - cx), q = h.Z < spring ? a : Math.Sqrt(a * a + (h.Z - spring) * (h.Z - spring));
            if (h.D > d0 + 1 && h.D < d0 + deep + 1.5 && q < half + 1.5) return inside(h);
            if (h.Front && q < half + 7) return new(R.Stone, .66 - ((int)((h.Z < spring ? h.Z : spring + Math.Atan2(h.Z - spring, h.X - cx) * half) / 6 + 20) % 2) * .1);
            return wall(h);
        }, (x, d, z) => { double a = Math.Abs(x - cx); return d > d0 + deep || (z < spring ? a : Math.Sqrt(a * a + (z - spring) * (z - spring))) > half || z < 1; });

    static void Shelf(Pic p, Old art, Color[] board)
    {
        p.Box(0, 96, 0, 15, 0, 55, Plain(R.Beam, .08, .06).With(Paste(art, 0, 10, 96, 22, 0, 24), Paste(art, 0, 36, 96, 22, 0, 2)));
        p.Box(0, 96, -1, 16, 55, 57, Plain(board, .08));
    }

    static void Wheels(Pic p, double[] xs, double r, double front, double back, Color[] rim)
    {
        foreach (double x in xs) { p.Wheel(x, r, back, back + 3, r, rim, R.Iron); p.Wheel(x, r, front, front + 3, r, rim, R.Gold); }
    }

    static void Lamp(Pic p)
    {
        double x = 15.5, d = 8;
        p.Cyl(x, d, 7, 0, 5, Iron); p.Cyl(x, d, 4.5, 5, 9, Iron); p.Cyl(x, d, 2.2, 9, 66, Plain(R.Iron, .12)); p.Cyl(x, d, 3.6, 46, 49, Plain(R.Iron, .16));
        p.Lathe(x, d, 66, 84, z => 4.5 + (z - 66) * .14, (in Hit h) => h.Z < 68 || h.Z > 82 ? new(R.Gold, h.L + .1) : new(null, 0, new Color(Math.Abs(h.X - x) < 1.1 || Math.Abs(h.X - x) > 5.4 ? "8a5c28" : h.Z > 72 && h.Z < 79 ? "fff4c0" : "ffcc68")));
        p.Lathe(x, d, 84, 96, z => 8.4 * (1 - (z - 84) / 13), Iron);
        p.Over.Add(q => { q.Oval(x - .5 + .5 * Pic.Beat(1), q.Row(3, 74), 1.8, 3 + Pic.Beat(), new Color("ffffff")); q.Glow(x, q.Row(d, 76), 15, "ffcc68", .38); });
    }

    static void Engine(Pic p)
    {
        p.Box(6, 186, 6, 38, 9, 16, Plain(R.Iron, .02));
        Wheels(p, new[] { 34.0, 64, 94, 136, 164 }, 11, 2, 38, R.Cloth);
        p.Rod((34, 1, 11), (94, 1, 11), 1.6, Plain(R.Iron, .35));
        p.LyingX(12, 124, 22, 33, x => x < 18 ? 12 + (x - 12) * .6 : 15.6, Plain(R.Iron, .05, .05).With(When(h => new[] { 34.0, 64, 94 }.AsSpan().ToArray() is var a && (Math.Abs(h.X - a[0]) < 2 || Math.Abs(h.X - a[1]) < 2 || Math.Abs(h.X - a[2]) < 2), R.Gold, .14)));
        p.LyingX(8, 13, 22, 33, _ => 6, Gilt);
        p.Lathe(30, 22, 46, 70, z => z < 64 ? 6 : 9, Plain(R.Iron, .08).With(When(h => h.Z > 64 && !h.Top, R.Gold, .12), When(h => h.Top && Math.Sqrt((h.X - 30) * (h.X - 30) + (h.D - 22) * (h.D - 22)) < 6, (in Hit h) => new(R.Black, .08))));
        p.Ball(64, 22, 49, 9, 9, 9, Gilt); p.Ball(98, 22, 49, 5.5, 5.5, 7, Gilt);
        p.Box(124, 182, 4, 40, 16, 56, Plain(R.Cloth, .02).With(Window(131, 26, true, 15, 16, R.Gold), Window(157, 26, true, 15, 16, R.Gold), Band(14, 2, R.Gold, .7)));
        p.Add(119, 187, -1, 45, 56, 63, Plain(R.Iron, .1), (x, d, z) => z < 58 + 4 * Math.Sqrt(Math.Max(0, 1 - Math.Pow((d - 22) / 23, 2))));
        p.Add(0, 13, 4, 40, 0, 14, Planks(R.Cloth, 3, true), (x, d, z) => z < x * 1.1 + 1);
    }

    static void Carriage(Pic p)
    {
        p.Box(3, 156, 6, 40, 8, 14, Plain(R.Iron, .02));
        Wheels(p, new[] { 24.0, 46, 112, 134 }, 9, 2, 38, R.Iron);
        var w = Planks(R.Moss, 8, true).With(Band(16, 2, R.Gold, .7), Panel(118, 12, 24, 36, R.Umber, .02), Window(124, 27, true, 12, 12));
        for (int i = 0; i < 4; i++) w = w.With(Window(15 + i * 25, 25, i != 2, 13, 14));
        p.Box(6, 153, 4, 40, 14, 56, w);
        p.Add(1, 158, -1, 45, 55, 63, Plain(R.Iron, .1, .05).With(When(h => Math.Abs(h.X % 26 - 13) < .8, R.Iron, -.12)), (x, d, z) => z < 57 + 5 * Math.Sqrt(Math.Max(0, 1 - Math.Pow((d - 22) / 23, 2))));
        for (int i = 0; i < 3; i++) p.Box(30 + i * 44, 40 + i * 44, 17, 27, 60, 65, Iron);
    }

    static void Airship(Pic p)
    {
        // the gondola
        p.Add(66, 262, 26, 74, 12, 44, Planks(R.Umber, 6).With(When(h => h.Z > 40, R.Gold, .12), Porthole(108, 28), Porthole(138, 28), Porthole(168, 28), Porthole(198, 28)), (x, d, z) =>
        {
            double k = (z - 12) / 32, half = 14 + 10 * k, a = 90 - 22 * k, b = 232 + 28 * k;
            double nose = x > b - 34 ? (x - b + 34) / 34 : 0;
            return x >= a && x <= b && Math.Abs(d - 50) <= half * Math.Sqrt(1 - nose * nose * .96) && (z < 38 || Math.Abs(d - 50) > half * Math.Sqrt(1 - nose * nose * .96) - 4 || x < a + 4);
        });
        p.LyingX(44, 74, 50, 24, _ => 3.4, Iron);
        p.Add(38, 44, 28, 72, 2, 46, Copper, (x, d, z) => Math.Abs((d - 50) * Math.Cos(Pic.Frame * .4) + (z - 24) * Math.Sin(Pic.Frame * .4)) < 4);
        foreach (double x in new[] { 92.0, 132, 192, 232 }) foreach (double d in new[] { 30.0, 70 }) p.Rod((x, d, 42), (x + (x < 160 ? -4 : 4), d, 96), 1.2, Beam);
        // fins, then the envelope
        p.Add(2, 52, 48, 53, 90, 168, Plain(R.Rose, .02), (x, _, z) => Math.Abs(z - 128) < 38 - (x - 2) * .5 && x > 2 + Math.Abs(z - 128) * .1);
        p.Add(2, 52, 8, 94, 126, 131, Plain(R.Rose, .02), (x, d, _) => Math.Abs(d - 50) < 42 - (x - 2) * .5);
        var hull = p.Add(14, 304, 2, 98, 84, 180, (in Hit h) =>
        {
            double u = (h.X - 159) / 145, a = Math.Atan2(h.Z - 132, 50 - h.D);
            if (Math.Abs(a) < .13) return new(R.Rose, h.L + .06);
            double seam = Math.Abs((Math.Asin(Math.Clamp(u, -1, 1)) + 4) % .36 - .18);
            if (seam > .165) return new(R.Gold, h.L + .04);
            return new(R.Ivory, h.L + .02 + .05 * Noise(h.X, h.Z, 12, 3));
        }, (x, d, z) => { double u = (x - 159) / 145; return (d - 50) * (d - 50) + (z - 132) * (z - 132) <= 48 * 48 * (1 - u * u); });
        hull.Faces = (x, d, z) => ((x - 159) * 48 * 48 / (145.0 * 145), d - 50, z - 132);
    }
    static Func<Hit, Ink?> Porthole(double x, double up) => h =>
    {
        if (h.ND > -.5) return null;
        double q = Math.Sqrt((h.X - x) * (h.X - x) + (h.Up - up) * (h.Up - up));
        return q > 6 ? null : q > 4.4 ? new(R.Gold, .72) : new(R.Azure, .8 - (h.X - x - h.Up + up) * .05);
    };

    internal static void Mound(Pic p, double cx, double cd, double rx, double rd, double high, Color[] r) =>
        p.Add(cx - rx, cx + rx, cd - rd, cd + rd, 0, high + 4, Plain(r, -.04, .14), (x, d, z) =>
        {
            double q = Math.Sqrt((x - cx) * (x - cx) / (rx * rx) + (d - cd) * (d - cd) / (rd * rd));
            return q < 1 && z < high * Math.Pow(1 - q, .8) + 1.5 * Noise(x, d, 7, 3) * (1 - q);
        });
    internal static double On(double cx, double cd, double rx, double rd, double high, double x, double d) =>
        high * Math.Pow(Math.Max(0, 1 - Math.Sqrt((x - cx) * (x - cx) / (rx * rx) + (d - cd) * (d - cd) / (rd * rd))), .8);

    static void Street(Dictionary<string, Action<Pic, Func<string, Old>>> o)
    {
        o["rail buffer"] = (p, a) =>
        {
            p.Box(8, 13, 4, 8, 0, 14, Iron); p.Box(18, 23, 4, 8, 0, 14, Iron); p.Rod((10, 20, 0), (10, 8, 12), 1.8, Iron); p.Rod((20.5, 20, 0), (20.5, 8, 12), 1.8, Iron);
            p.Box(3, 28, 2, 6, 11, 19, Plain(R.Cloth, .06).With(When(h => h.Front && (int)((h.X + h.Up) / 5) % 2 == 0, R.Plaster, .1)));
        };
        o["copper pipe"] = (p, a) => { p.LyingX(-4, 100, 14, 12, _ => 6, Plain(R.Copper, .06, .05)); foreach (double x in new[] { 0.0, 46, 92 }) p.LyingX(x, x + 4, 14, 12, _ => 8, Plain(R.Copper, .14)); };
        o["copper pipe upright"] = (p, a) => { p.Cyl(15, 10, 6.5, -20, 140, Plain(R.Copper, .06, .05)); foreach (double z in new[] { -4.0, 48, 98 }) p.Cyl(15, 10, 8.5, z, z + 4, Plain(R.Copper, .14)); };
        o["main pipe"] = (p, a) =>
        {
            foreach (double x in new[] { 12.0, 76 }) p.Box(x, x + 9, 2, 36, 0, 12, Stones(R.Stone));
            p.LyingX(-4, 100, 20, 23, _ => 16.5, Plain(R.Iron, .04, .07).With(When(h => Noise(h.U, h.V, 9, 5) > .6, R.Rust, .02)));
            foreach (double x in new[] { 0.0, 46, 92 }) p.LyingX(x, x + 4, 20, 23, _ => 19, Plain(R.Iron, .12));
        };
        o["valve"] = (p, a) =>
        {
            p.Cyl(15.5, 11, 10, 0, 4, Plain(R.Copper, .1)); p.Cyl(15.5, 11, 7, 4, 28, Plain(R.Copper, .06, .05)); p.Cyl(15.5, 11, 9, 27, 31, Plain(R.Copper, .12)); p.Cyl(15.5, 11, 1.8, 31, 43, Gilt);
            p.Add(3, 28, -2, 24, 41, 45, Plain(R.Cloth, .1), (x, d, _) => { double q = Math.Sqrt((x - 15.5) * (x - 15.5) + (d - 11) * (d - 11)); return q < 12.4 && (q > 9 || Math.Abs(x - 15.5) < 1.4 || Math.Abs(d - 11) < 1.6); });
            p.Ball(15.5, 11, 45, 3, 3, 3, Gilt);
        };
        o["steam vent"] = (p, a) =>
        {
            p.Box(3, 28, 1, 24, 0, 8, Plain(R.Iron, .04).With(When(h => h.Top && h.X > 6 && h.X < 25 && h.D > 4 && h.D < 21 && (int)(h.D / 3) % 2 == 0, (in Hit h) => new(R.Black, .06))));
            p.Over.Add(q => q.Smoke(14, q.Row(13, 10), 8, "e8f0e8"));
        };
        o["boiler"] = (p, a) =>
        {
            var old = a("boiler");
            p.Cyl(30, 26, 26, 0, 9, Stones(R.Stone));
            var body = Plain(R.Copper, .06, .07).With(When(h => h.Z > 15 && h.Z < 20 || h.Z > 46 && h.Z < 51, R.Gold, .08), Dial(21, 34, 6, .8), Dial(39, 34, 6, 2.4), Paste(old, 20, 72, 19, 21, 21, 4));
            p.Lathe(30, 26, 9, 66, z => z < 52 ? 23 : 23 * Math.Sqrt(Math.Max(0, 1 - Math.Pow((z - 52) / 15, 2))), body);
            p.Cyl(30, 28, 5, 60, 80, Plain(R.Iron, .1)); p.Cyl(30, 28, 7, 72, 75, Plain(R.Iron, .16));
        };
        o["gas lamp"] = (p, a) => Lamp(p);
        o["barrel"] = (p, a) => Barrel(p, 15.5, 11, 10.5, 14, R.Umber, R.Iron);
        o["crate"] = (p, a) => Crate(p, 3, 28, 1, 17, 0, 15, R.Umber);
        o["sacks"] = (p, a) =>
        {
            p.Ball(11, 13, 7, 8, 7.5, 7.5, Plain(R.Plaster, -.06, .08)); p.Ball(21, 7, 6, 8, 6.5, 7, Plain(R.Plaster, -.08, .08));
            p.Cyl(11, 13, 3, 13, 15.5, Plain(R.Cloth, .06)); p.Lathe(11, 13, 15.5, 18, z => 2 + (z - 15.5), Plain(R.Plaster, .02));
        };
        o["copper drum"] = (p, a) => p.Cyl(15.5, 11, 10, 0, 14, Plain(R.Copper, .06, .06).With(When(h => !h.Top && (Math.Abs(h.Z - 4) < 1.2 || Math.Abs(h.Z - 10) < 1.2), R.Gold, .16), When(h => h.Top && Math.Sqrt((h.X - 15.5) * (h.X - 15.5) + (h.D - 11) * (h.D - 11)) > 7.6, R.Gold, .02)));
        o["dung cart"] = (p, a) =>
        {
            Wheels(p, new[] { 28.0, 64 }, 10, 0, 36, R.Beam);
            p.Box(12, 80, 4, 36, 9, 12, Planks(R.Umber, 6));
            p.Add(10, 82, 3, 37, 9, 24, Planks(R.Umber, 6, false, .02).With(When(h => h.Front && (h.X < 14 || h.X > 78 || Math.Abs(h.X - 46) < 2), R.Beam, .16), When(h => h.Top, R.Umber, .16)), (x, d, _) => x < 13 || x > 79 || d < 6 || d > 34);
            foreach (var (x, d, r, z) in new[] { (26.0, 13.0, 11.0, 21.0), (46, 12, 12, 22), (66, 13, 11, 21), (30, 27, 11, 22), (64, 27, 11, 22), (47, 25, 13, 27) }) p.Ball(x, d, z, r, r * .85, r * .62, Plain(R.Poop, .02, .14));
            foreach (double d in new[] { 8.0, 32 }) p.Rod((80, d, 14), (94, d, 21), 1.6, Beam);
            p.Rod((94, 8, 21), (94, 32, 21), 1.4, Beam);
        };
        o["scrap heap"] = (p, a) =>
        {
            Mound(p, 47, 26, 45, 26, 36, R.Earth);
            for (int i = 0; i < 44; i++)
            {
                double an = Hash(i, 1, 9) * 6.28, q = Math.Sqrt(Hash(i, 2, 9)) * .86, x = 47 + Math.Cos(an) * q * 45, d = 26 + Math.Sin(an) * q * 26, z = On(47, 26, 45, 26, 36, x, d);
                var c = new[] { R.Iron, R.Copper, R.Umber, R.Gold, R.Iron, R.Tin }[(int)(Hash(i, 3, 9) * 6)];
                double w = 3 + Hash(i, 4, 9) * 3;
                switch ((int)(Hash(i, 5, 9) * 4))
                {
                    case 0: p.Box(Math.Max(1, x - w), x + w, Math.Max(0, d - 3), d + 3, z - 1, z + 4, Plain(c, .06)); break;
                    case 1: p.Wheel(x, z + 3, Math.Max(0, d - 2), d + 1, 4.6, c, R.Black); break;
                    case 2: p.Rod((x - w * 1.3, d, z + 1), (x + w * 1.3, d + 3, z + 6 * Hash(i, 6, 9)), 1.4, Plain(c, .12)); break;
                    default: p.Cyl(x, d, w * .8, z - 1, z + 4, Plain(c, .06)); break;
                }
            }
        };
        o["coal heap"] = (p, a) =>
        {
            Mound(p, 47, 26, 45, 26, 36, R.Coal);
            for (int i = 0; i < 110; i++)
            {
                double an = Hash(i, 1, 3) * 6.28, q = Math.Sqrt(Hash(i, 2, 3)) * .93, x = 47 + Math.Cos(an) * q * 45, d = 26 + Math.Sin(an) * q * 26, r = 2.6 + Hash(i, 3, 3) * 2.6;
                p.Ball(x, Math.Max(r, d), On(47, 26, 45, 26, 36, x, d) + r * .3, r, r, r * .8, Plain(R.Coal, .02, .1));
            }
        };
        o["iron fence"] = (p, a) =>
        {
            for (int x = 5; x < 96; x += 8) { p.Rod((x, 4, 0), (x, 4, 44), 1.4, Plain(R.Iron, .12)); p.Lathe(x, 4, 44, 52, z => 2.6 * (1 - (z - 44) / 8), Plain(R.Iron, .22)); }
            foreach (double z in new[] { 8.0, 37 }) p.Box(-2, 98, 3, 6.5, z, z + 3, Plain(R.Iron, .14));
        };
        o["market stall red"] = (p, a) => Stall(p, R.Cloth, 1);
        o["market stall blue"] = (p, a) => Stall(p, R.Navy, 2);
        o["notice board"] = (p, a) =>
        {
            foreach (double x in new[] { 10.0, 80 }) p.Box(x, x + 6, 9, 15, 0, 84, Beam);
            p.Box(4, 92, 7, 11, 24, 78, Plain(R.Umber, .06, .05).With(Panel(7, 23, 82, 40, R.Beam), Paste(a("notice board"), 11, 21, 72, 38, 11, 24)));
            p.Add(0, 96, -4, 24, 72, 92, (in Hit h) => new(h.D < -2 ? R.Beam : R.Clay, (h.D < 10 ? .6 : .32) + (h.D < -2 ? 0 : Slates(h.X, -(h.D * .8 + h.Z * .85)))), (x, d, z) => { double r = 90 - Math.Abs(d - 10) * .75; return z <= r && z > r - 4; });
        };
        o["coffee billboard"] = (p, a) =>
        {
            foreach (double x in new[] { 22.0, 98 }) { p.Box(x, x + 7, 6, 11, 0, 90, Beam); p.Rod((x + 3, 26, 0), (x + 3, 11, 60), 2, Beam); }
            p.Box(3, 124, 2, 7, 35, 96, Plain(R.Umber, .08).With(Paste(a("coffee billboard"), 4, 7, 119, 48, 4, 31)));
        };
        o["no poop sign"] = (p, a) =>
        {
            p.Box(13, 18, 6, 10, 0, 32, Beam);
            p.Box(3, 28, 4, 8, 28, 56, Plain(R.Umber, .06).With(Paste(a("no poop sign"), 4, 9, 24, 21, 4, 25)));
        };
        o["poop small"] = (p, a) => Dung(p, 16, 9, 8, 11, 3);
        o["poop"] = (p, a) => Dung(p, 16, 11, 12, 18, 4);
        o["poop heap"] = (p, a) =>
        {
            Dung(p, 31, 25, 27, 38, 5);
            p.Over.Add(q => { foreach (int x in new[] { 8, 48 }) for (int y = 0; y < 14; y++) q.Put(x + (int)Math.Round(1.6 * Math.Sin(y * .8 + Pic.Frame * Math.PI / 2)), 6 + y, R.At(R.Sludge, .8), .75 * (1 - y / 18.0)); });
        };
        o["well"] = (p, a) =>
        {
            double cx = 31.5, cd = 23;
            p.Add(9, 54, 0, 46, 0, 16, (in Hit h) => { double q = Math.Sqrt((h.X - cx) * (h.X - cx) + (h.D - cd) * (h.D - cd)); return h.Z < 10 && q < 16 ? Liquid(R.Sludge, .42)(h) : h.Top ? new(R.Stone, h.L + .06) : Stones(R.Stone, 9)(h); },
                (x, d, z) => { double q = Math.Sqrt((x - cx) * (x - cx) + (d - cd) * (d - cd)); return q <= 22 && (z < 9 || q > 15.5); }).Wrap = h => h.Top ? (h.X, -h.D) : (Math.Atan2(h.X - cx, cd - h.D) * 22, -h.Z * Pic.KZ);
            foreach (double x in new[] { 9.0, 50 }) p.Box(x, x + 4, 21, 25, 12, 44, Beam);
            p.LyingX(12, 51, 23, 31, _ => 1.8, Beam); p.Rod((31, 23, 18), (31, 23, 30), .7, Plain(R.Plaster));
            p.Add(3, 60, 10, 36, 32, 48, (in Hit h) => new(h.D < 12 ? R.Beam : R.Clay, (h.D < 24 ? .6 : .32) + (h.D < 12 ? 0 : Slates(h.X, -(h.D * .8 + h.Z * .85)))), (x, d, z) => { double r = 46 - Math.Abs(d - 24) * .7; return z <= r && z > r - 3.5; });
        };
        o["barricade"] = (p, a) =>
        {
            foreach (double x in new[] { 10.0, 53 }) { p.Rod((x, 0, 0), (x, 11, 44), 2, Beam); p.Rod((x, 24, 0), (x, 12, 44), 2, Beam); }
            foreach (double z in new[] { 14.0, 31 }) p.Box(1, 63, z * .25 - 2, z * .25 + 1.5, z, z + 10, Plain(R.Plaster, .12).With(When(h => ((int)(h.X + h.Up + h.D) % 14 + 14) % 14 < 7, R.Cloth, .06)));
            foreach (double x in new[] { 10.0, 53 }) p.Ball(x, 11, 48, 4.4, 4.4, 4.4, Plain(R.Gold, .22));
        };
        o["foul fountain"] = (p, a) => Fountain(p, R.Sludge);
        o["clean fountain"] = (p, a) => Fountain(p, R.Azure);
        o["mayor statue"] = (p, a) =>
        {
            var old = a("mayor statue"); double cx = 31, cd = 20;
            p.Box(3, 60, 0, 40, 0, 6, Plain(R.Stone, .04)); p.Box(6, 57, 2, 37, 6, 30, Stones(R.Stone).With(Paste(old, 17, 98, 30, 15, 17, 8))); p.Box(4, 59, 0, 39, 30, 35, Plain(R.Stone, .08));
            var metal = Plain(R.Copper, .02, .08).With(When(h => Noise(h.X, h.Z, 7, 2) > .5 && h.Z > 40, R.Mako, -.05));
            p.Lathe(cx, cd, 35, 82, z => 15 - (z - 35) * .15, metal.With(When(h => !h.Top && Math.Abs(Math.Sin(h.U * .55)) > .93 && h.Z < 74, R.Copper, -.22)));
            p.Ball(cx, cd, 80, 11, 8, 8, metal);
            p.Rod((cx + 9, cd, 78), (cx + 21, cd - 2, 102), 3.4, metal); p.Ball(cx + 22, cd - 2, 108, 6.5, 6.5, 6.5, Plain(R.Mako, .16));
            p.Rod((cx - 10, cd - 2, 78), (cx - 15, cd - 8, 58), 3.4, metal);
            p.Ball(cx, cd, 95, 8, 8, 9.5, metal); p.Ball(cx, cd - 8, 94, 1.8, 1.8, 2, metal);
            p.Add(cx - 9, cx + 9, cd - 9, cd + 9, 100, 111, Gilt, (x, d, z) => { double q = Math.Sqrt((x - cx) * (x - cx) + (d - cd) * (d - cd)); return q < 9 && q > 6 && z < 104 + 6 * Math.Abs(Math.Sin(Math.Atan2(x - cx, d - cd) * 3)); });
        };
        o["cage lift"] = (p, a) =>
        {
            p.Box(4, 91, 0, 36, 0, 6, Plain(R.Stone, .04));
            p.Box(8, 87, 2, 34, 6, 9, Plain(R.Iron, .06)); p.Box(8, 87, 31, 34, 9, 84, Plain(R.Black, .02)).Casts = false;
            foreach (double x in new[] { 7.0, 83 }) foreach (double d in new[] { 1.0, 30 }) p.Box(x, x + 5, d, d + 5, 6, 86, Iron);
            for (int x = 17; x < 82; x += 9) p.Rod((x, 3, 8), (x, 3, 84), 1.3, Plain(R.Gold, .1)).Casts = false;
            for (int d = 10; d < 30; d += 7) foreach (double x in new[] { 9.0, 85 }) p.Rod((x, d, 8), (x, d, 84), 1.2, Plain(R.Gold, .1)).Casts = false;
            foreach (double z in new[] { 10.0, 45, 80 }) p.Box(7, 88, 0, 3, z, z + 4, Gilt);
            p.Box(3, 92, -2, 38, 84, 92, Plain(R.Iron, .06));
            foreach (double x in new[] { 32.0, 59 }) p.Box(x, x + 5, 14, 22, 92, 108, Iron);
            p.LyingD(47.5, 106, 12, 24, 11, Plain(R.Iron, .1)); p.LyingD(47.5, 106, 10, 12, 6, Copper);
            p.LyingD(79, 101, 8, 12, 8, Gilt.With(Dial(79, 101 * Pic.KZ, 7.5, 1)));
        };
        o["sewer mouth"] = (p, a) =>
        {
            Mat dark = (in Hit h) => h.Top ? new(R.Stone, .3 - h.D * .008) : new(R.Black, .26 - h.D * .008);
            Hearth(p, 1, 95, 6, 40, 92, 47.5, 27, 44, 27, Stones(R.Stone, 12), dark);
            p.Box(-1, 97, 3, 43, 92, 99, Plain(R.Stone, .08));
            // steps going down into the dark
            for (int i = 0; i < 4; i++) p.Box(21, 74, 6 + i * 6, 12 + i * 6, 0, 9 - i * 2.4, (in Hit h) => new(R.Stone, h.L - .12 - h.D * .011));
            for (int x = 26; x < 74; x += 7) p.Rod((x, 9, 46 + Hash(x, 0) * 14), (x, 9, 74), 1.2, Plain(R.Iron, .1)).Casts = false;
            foreach (var (x, z0) in new[] { (9.0, 26.0), (84, 14), (79, 50) }) p.Box(x, x + 4, 4.6, 6.5, z0, 88, (in Hit h) => new(R.Sludge, .55 + (((int)(h.Up + Pic.Frame * 3)) % 12 < 5 ? .22 : 0)));
            p.Add(14, 82, -3, 12, 0, 1.4, Liquid(R.Sludge, .52), (x, d, _) => Math.Pow((x - 47.5) / 33, 2) + Math.Pow((d - 4) / 7, 2) < 1).Outlined = false;
            p.Over.Add(q => q.Glow(47, 90, 28, "8cf0b0", .2));
        };
        o["great cog"] = (p, a) =>
        {
            double cx = 31.5, cd = 33;
            p.Add(1, 63, 2, 64, 3, 11, Plain(R.Copper, .02, .08).With(When(h => h.Top && Math.Abs(Math.Sqrt((h.X - cx) * (h.X - cx) + (h.D - cd) * (h.D - cd)) - 22) < 1.4, R.Copper, -.16)), (x, d, _) =>
            {
                double q = Math.Sqrt((x - cx) * (x - cx) + (d - cd) * (d - cd)), k = Math.Atan2(d - cd, x - cx) - Pic.Frame * Math.PI / 20;
                return q < (Math.Sin(k * 10) > 0 ? 30.5 : 25.5) && !(q < 18 && q > 8 && Math.Sin(k * 5) < .55);
            });
            p.Cyl(cx, cd, 5, 0, 16, Plain(R.Iron, .1));
        };
        o["washing line"] = (p, a) =>
        {
            foreach (double x in new[] { 6.0, 121 }) { p.Rod((x, 6, 0), (x, 6, 59), 2.2, Beam); p.Rod((x, 1, 56), (x, 10, 56), 1.6, Beam); }
            var old = a("washing line");
            p.Cut(old, 8, 5, 112, 50, 8, 1, 4, 6); p.Rod((6, 6, 56), (121, 6, 56), .8, Plain(R.Plaster, .1)).Casts = false;
        };
        o["fire drum"] = (p, a) =>
        {
            double cx = 15.5, cd = 12;
            p.Add(4, 27, 0, 24, 0, 28, Plain(R.Rust, -.02, .12).With(When(h => !h.Top && (Math.Abs(h.Z - 9) < 1.4 || Math.Abs(h.Z - 20) < 1.4), R.Iron, .06), h => !h.Top && ((int)(h.U + 40) % 9 is 3 or 4) && Math.Abs(h.Z - 14.5) < 2 ? new Ink(null, 0, new Color("ff8038")) : null, When(h => h.Top && h.Z < 26, (in Hit h) => new(null, 0, new Color("c04c24")))),
                (x, d, z) => { double q = Math.Sqrt((x - cx) * (x - cx) + (d - cd) * (d - cd)); return q <= 11 && (z < 24 || q > 8.6); }).Wrap = h => (Math.Atan2(h.X - cx, cd - h.D) * 11, -h.Z);
            p.Over.Add(q => { double y = q.Row(cd, 27) + 2; q.Flame(10, y, .8); q.Flame(21, y, .9); q.Flame(15.5, y + 2, 1.3); q.Glow(15, y - 6, 15, "ffcc68", .3); });
        };
        o["hedge"] = (p, a) => p.Box(-3, 35, -4, 18, 0, 17, Leaves(R.Lawn, .02).With(When(h => h.Front && h.Up < 3, R.Lawn, -.2), When(h => h.Top && h.D < -2.4, R.Lawn, .12)));
        o["topiary"] = (p, a) =>
        {
            p.Lathe(15.5, 12, 0, 12, z => 7 + z * .22, Plain(R.Clay, .06).With(When(h => h.Z > 9 && !h.Top, R.Clay, .16))); p.Cyl(15.5, 12, 1.6, 12, 40, Beam);
            foreach (var (z, r) in new[] { (22.0, 11.0), (38, 8.4), (50, 5.6) }) p.Ball(15.5, 12, z, r, r, r * .95, Leaves(R.Lawn, .02));
        };
        o["flower bed"] = (p, a) =>
        {
            p.Add(1, 63, 0, 27, 0, 6, Plain(R.Stone, .06).With(When(h => h.Z < 4.5 && h.Top, R.Earth, -.1)), (x, d, z) => z < 4 || x < 4 || x > 60 || d < 3 || d > 24);
            for (int i = 0; i < 40; i++)
            {
                double x = 7 + Hash(i, 1, 6) * 50, d = 5 + Hash(i, 2, 6) * 16;
                p.Ball(x, d, 5, 4.4, 4, 4, Leaves(R.Lawn)).Outlined = false;
                if (i % 2 == 0) p.Ball(x, d, 9, 2, 2, 1.8, Plain(new[] { R.Rose, R.Gold, R.White, R.Azure }[i / 2 % 4], .2)).Casts = false;
            }
        };
        o["brass railing"] = (p, a) =>
        {
            foreach (double z in new[] { 5.0, 25 }) p.LyingX(-3, 99, 5, z, _ => 1.7, Plain(R.Gold, .12)).Casts = false;
            for (int x = 6; x < 96; x += 12) p.Rod((x, 5, 0), (x, 5, 25), 1.4, Plain(R.Gold, .1));
        };
        o["telescope"] = (p, a) =>
        {
            foreach (var (x, d) in new[] { (5.0, 3.0), (26, 3), (16, 24) }) p.Rod((15.5, 12, 31), (x, d, 0), 1.7, Beam);
            p.Ball(15.5, 12, 31, 3.4, 3.4, 3.4, Iron);
            p.Rod((6, 7, 32), (23, 15, 42), 3.8, Plain(R.Gold, .1)); p.Rod((21, 14, 41), (25, 16, 43.4), 5, Plain(R.Gold, .16)); p.Rod((4, 6, 31), (7, 7, 32.6), 2.4, Plain(R.Azure, .2));
        };
        o["steam engine"] = (p, a) => Engine(p);
        o["train carriage"] = (p, a) => Carriage(p);
        o["airship"] = (p, a) => Airship(p);
    }

    static void Indoors(Dictionary<string, Action<Pic, Func<string, Old>>> o)
    {
        Mat Drawers(double x0, double step, double w, double up, double hh, int n)
        {
            var m = Plain(R.Beam, .02, .05).With(When(h => h.Top, Planks(R.Umber, 7, false, .02)));
            for (int i = 0; i < n; i++) m = m.With(Panel(x0 + i * step, up, w, hh, R.Umber, -.1));
            return m;
        }
        o["counter"] = (p, a) => { p.Box(-3, 99, 2, 24, 0, 30, Drawers(4, 23, 19, 4, 17, 4)); p.Box(-3, 99, 0, 25, 30, 34, Planks(R.Umber, 7, false, .04).With(Band(25, 5, R.Gold, .66))); };
        o["low counter"] = (p, a) => { p.Box(-3, 99, -4, 12, 0, 16, Drawers(3, 23, 20, -2, 13, 4)); p.Box(-3, 99, -5, 15, 16, 19, Planks(R.Umber, 7, false, .04).With(Band(13, 4, R.Gold, .66))); };
        o["bottle shelf"] = (p, a) => Shelf(p, a("bottle shelf"), R.Umber);
        o["goods shelf"] = (p, a) => Shelf(p, a("goods shelf"), R.Umber);
        o["bookshelf"] = (p, a) => Shelf(p, a("bookshelf"), R.Umber);
        o["trophy case"] = (p, a) => Shelf(p, a("trophy case"), R.Gold);
        o["stool"] = (p, a) => { foreach (var (x, d) in new[] { (10.0, 4.0), (21, 4), (10, 15), (21, 15) }) p.Rod((x, d, 0), (15.5 + (x - 15.5) * .6, 9.5 + (d - 9.5) * .6, 14), 1.5, Beam); p.Cyl(15.5, 9.5, 8.5, 13, 16.5, Plain(R.Umber, .06)); };
        o["round table"] = (p, a) =>
        {
            p.Cyl(31.5, 17, 10, 0, 3, Beam); p.Cyl(31.5, 18, 4, 3, 19, Beam);
            p.Cyl(31.5, 26, 25, 18, 22, Planks(R.Umber, 8, false, .02).With(When(h => h.Top && Math.Sqrt((h.X - 31.5) * (h.X - 31.5) + (h.D - 26) * (h.D - 26)) > 22.8, R.Umber, .14)));
            p.Cyl(21, 24, 3.4, 22, 29, Gilt); Candle(p, 41, 29, 22);
        };
        o["couch"] = (p, a) =>
        {
            var cloth = Plain(R.Cloth, .02, .04).With(When(h => Math.Abs(h.X - 33) < .8 || Math.Abs(h.X - 62) < .8, R.Cloth, -.2));
            p.Box(6, 90, 1, 24, 2, 14, cloth.With(When(h => h.Top, (in Hit h) => new(R.Cloth, h.L + .1 - (Math.Abs(h.X - 33) < .8 || Math.Abs(h.X - 62) < .8 ? .3 : 0)))));
            p.Add(4, 92, 22, 34, 0, 34, cloth, (x, d, z) => z < 28 + 5 * Math.Sqrt(Math.Max(0, 1 - Math.Pow((d - 28) / 6.2, 2))));
            foreach (double x in new[] { 0.0, 86 }) p.Add(x, x + 10, 0, 32, 0, 22, Plain(R.Beam, .1), (px, _, z) => z < 17 + 5 * Math.Sqrt(Math.Max(0, 1 - Math.Pow((px - x - 5) / 5.2, 2))));
        };
        o["bed"] = (p, a) =>
        {
            p.Box(2, 30, 56, 60, 0, 17, Beam); p.Box(2, 30, 0, 4, 0, 11, Beam); p.Box(3, 29, 2, 58, 0, 6, Beam);
            p.Box(4, 28, 4, 56, 6, 10, Plain(R.Plaster, .12)); p.Ball(16, 48, 11, 10, 7, 4, Plain(R.Plaster, .18));
            p.Add(3, 29, 3, 41, 5, 14, Plain(R.Navy, .06, .06).With(When(h => h.D > 35, R.Plaster, .12), When(h => Math.Abs(h.D - 18) < 1.2 || Math.Abs(h.D - 26) < 1.2, R.Navy, .2)), (x, d, z) => z < 10 + 3 * Math.Sqrt(Math.Max(0, 1 - Math.Pow((x - 16) / 13.2, 2))));
        };
        o["wardrobe"] = (p, a) =>
        {
            p.Box(3, 60, 1, 18, 0, 50, Plain(R.Beam, .06, .05).With(Panel(7, 13, 23, 27, R.Umber, -.02), Panel(33, 13, 23, 27, R.Umber, -.02), Panel(7, 3, 49, 8, R.Umber, -.02),
                h => h.Front && Math.Abs(h.Up - 26) < 1.6 && (Math.Abs(h.X - 28) < 1.4 || Math.Abs(h.X - 35.5) < 1.4) ? new Ink(R.Gold, .8) : null));
            p.Box(1, 62, -1, 19, 50, 53, Plain(R.Umber, .06));
        };
        o["fireplace"] = (p, a) =>
        {
            Hearth(p, 3, 93, 0, 24, 60, 47.5, 23, 22, 17, Stones(R.Stone, 11), (in Hit h) => new(R.Black, .2 + (h.Top ? .1 : 0)));
            p.Box(-1, 97, -4, 25, 60, 66, Plain(R.Umber, .08)); p.Box(5, 91, 12, 25, 66, 84, Stones(R.Stone, 11));
            foreach (double d in new[] { 4.0, 10 }) p.LyingX(33, 62, d, 3, _ => 2.8, Beam);
            p.Over.Add(q => { q.Flame(38, 80, .8); q.Flame(57, 80, .9); q.Flame(47.5, 82, 1.4); q.Glow(47, 80, 30, "ffcc68", .25 + .03 * Pic.Beat()); });
            Candle(p, 14, 3, 66, 7); Candle(p, 82, 3, 66, 7);
        };
        o["stove"] = (p, a) =>
        {
            p.Box(2, 61, 1, 27, 0, 26, Plain(R.Iron, -.02, .05).With(Paste(a("stove"), 8, 36, 22, 18, 7, 2), Panel(35, 2, 21, 17, R.Iron, -.08)));
            p.Box(1, 62, 0, 28, 26, 29, Plain(R.Iron, .06).With(When(h => h.Top && (Math.Pow(h.X - 18, 2) + Math.Pow(h.D - 13, 2) < 64 || Math.Pow(h.X - 40, 2) + Math.Pow(h.D - 13, 2) < 50), (in Hit h) => new(R.Black, .2))));
            p.Cyl(18, 13, 9, 29, 38, Copper); p.Cyl(18, 13, 3, 38, 41, Plain(R.Copper, .2));
            p.Cyl(53, 20, 4.4, 29, 52, Plain(R.Iron, .1)); p.Cyl(53, 20, 6, 38, 41, Plain(R.Iron, .16));
        };
        o["gauge console"] = (p, a) =>
        {
            p.Box(4, 92, 24, 38, 0, 66, Plain(R.Copper, 0, .07).With(Paste(a("gauge console"), 9, 21, 78, 26, 9, 29), h => h.Front && h.Up > 53 && (int)h.X % 11 < 2 ? new Ink(R.Gold, .8) : null));
            p.Add(2, 94, 0, 26, 0, 30, Plain(R.Iron, 0, .05).With(When(h => h.Front && Math.Abs(h.Up - 17) < 1, R.Gold, .1)), (x, d, z) => z < 21 + d * .3);
            for (int i = 0; i < 5; i++) { double x = 14 + i * 16.5, t = i % 2 == 0 ? 4 : -4; p.Rod((x, 10, 23), (x + t, 10, 34), 1.3, Plain(R.Iron, .3)); p.Ball(x + t, 10, 35, 2.8, 2.8, 2.8, Plain(R.Cloth, .16)); }
            p.LyingX(9, 87, 31, 70, _ => 4.6, Copper); foreach (double x in new[] { 11.0, 45, 79 }) p.LyingX(x, x + 5, 31, 70, _ => 6, Plain(R.Copper, .14));
        };
        o["anvil"] = (p, a) =>
        {
            p.Box(8, 24, 3, 15, 0, 4, Iron); p.Box(12, 20, 5, 13, 4, 10, Iron);
            p.Add(2, 29, 2, 16, 9, 16, Plain(R.Iron, .1), (x, d, z) => x > 11 ? true : Math.Abs(d - 9) < 7 * (x - 1) / 10 && z > 15 - (x - 1) * .6);
        };
        o["weapon rack"] = (p, a) => p.Box(1, 95, 2, 11, 0, 58, Plain(R.Beam, .04, .05).With(Paste(a("weapon rack"), 2, 8, 92, 47, 2, 1)));
        o["pew"] = (p, a) =>
        {
            p.Box(3, 93, 3, 15, 7, 10, Planks(R.Umber, 5, false, .08)); p.Box(3, 93, 0, 3, 2, 16, Plain(R.Umber, -.02, .06).With(When(h => h.Top, R.Umber, .1)));
            foreach (double x in new[] { 0.0, 91 }) p.Add(x, x + 5, -1, 16, 0, 19, Plain(R.Umber, .04), (_, d, z) => z < (d < 5 ? 19 : 13));
        };
        o["altar"] = (p, a) =>
        {
            p.Box(5, 91, 3, 30, 0, 32, Stones(R.Stone, 11)); p.Box(0, 96, 0, 33, 32, 38, Plain(R.Stone, .08));
            foreach (var (d0, d1, z0, z1) in new[] { (-1.4, 34.0, 38.0, 39.2), (-1.4, 0, 5, 39) }) p.Box(33, 63, d0, d1, z0, z1, Plain(R.Navy, .06).With(When(h => Math.Abs(h.X - 48) > 11 && Math.Abs(h.X - 48) < 13 || h.Front && h.Up > 6 && h.Up < 9, R.Gold, .1)));
            p.Lathe(47.5, 18, 39, 50, z => 8 - 4 * Math.Sin((z - 39) / 11 * Math.PI) + 1, Gilt); p.Ball(47.5, 18, 60, 11, 11, 11, Plain(R.Mako, .16));
            foreach (double x in new[] { 10.0, 20, 76, 86 }) Candle(p, x, 16, 38, 13);
            p.Over.Add(q => q.Glow(47, q.Row(18, 60), 20, "8cf0b0", .3));
        };
        o["sword display"] = (p, a) =>
        {
            var old = a("sword display");
            p.Box(5, 59, 2, 26, 0, 20, Plain(R.Beam, .06, .05).With(Paste(old, 40, 76, 16, 10, 40, 4))); p.Box(2, 62, 0, 28, 20, 24, Plain(R.Umber, .06));
            p.Cut(old, 13, 4, 40, 62, 13, 15, 12, 16);
        };
        o["temple pillar"] = (p, a) =>
        {
            p.Box(1, 31, 0, 28, 0, 7, Plain(R.Stone, .04)); p.Cyl(15.5, 14, 13, 7, 12, Plain(R.Stone, .08));
            p.Cyl(15.5, 14, 11, 12, 100, Plain(R.Stone, .06).With(When(h => Math.Abs(h.U % 5.2) < 1, R.Stone, -.18)));
            p.Cyl(15.5, 14, 12.5, 98, 103, Gilt); p.Box(1, 31, 2, 24, 103, 113, Plain(R.Stone, .08));
        };
        o["candelabra"] = (p, a) =>
        {
            p.Cyl(15.5, 9, 8, 0, 3, Gilt); p.Cyl(15.5, 9, 4, 3, 6, Gilt); p.Rod((15.5, 9, 4), (15.5, 9, 42), 1.8, Gilt); p.Ball(15.5, 9, 24, 3.2, 3.2, 3.2, Gilt);
            p.LyingX(4, 27, 9, 38, _ => 1.6, Gilt);
            foreach (var (x, z) in new[] { (5.0, 40.0), (15.5, 43), (26, 40) }) { p.Cyl(x, 9, 3, z - 2, z, Gilt); Candle(p, x, 9, z, 8); }
            p.Over.Add(q => q.Glow(15, 14, 15, "ffcc68", .3));
        };
        o["old mattress"] = (p, a) => { p.Box(3, 29, 2, 62, 0, 7, Plain(R.Plaster, -.06, .08).With(When(h => (int)(h.D / 4) % 2 == 0, R.Navy, .02), When(h => Noise(h.X, h.D, 9, 3) > .5, R.Umber, .05))); p.Ball(16, 53, 8, 11, 7, 4, Plain(R.Plaster, .08, .06)); };
        o["forge fire"] = (p, a) =>
        {
            Hearth(p, 6, 122, 2, 44, 74, 64, 33, 30, 32, Bricks(R.Brick), (in Hit h) => new(R.Black, .22 + (h.Top ? .1 : 0)));
            p.Box(0, 128, -2, 46, 74, 80, Plain(R.Stone, .08)); p.Box(39, 89, 18, 44, 80, 104, Bricks(R.Brick));
            p.Add(32, 96, 4, 32, 0, 12, (in Hit h) => { double n = Noise(h.X + Pic.Frame * 5, h.D * 1.4, 5, 7); return new(null, 0, new Color(n > .3 ? "ffcc68" : n > -.1 ? "ff8038" : n > -.5 ? "a83c20" : "3c1a1c")); }, (x, d, z) => z < 11 * (1 - Math.Pow((x - 64) / 33, 2)) + 2);
            p.Box(20, 108, -4, 5, 0, 9, Iron);
            p.Over.Add(q => { q.Flame(47, 104, 1.4); q.Flame(81, 104, 1.5); q.Flame(64, 106, 2); q.Glow(64, 96, 46, "ff8038", .3 + .03 * Pic.Beat()); });
        };
        o["bellows"] = (p, a) =>
        {
            p.Box(8, 48, 6, 30, 0, 8, Beam);
            double open = 13;
            p.Add(4, 52, 2, 36, 8, 40, Plain(R.Umber, .02).With(When(h => Math.Abs(h.Z - 22) > open * (1 - (h.X - 4) / 60) - 2.6, R.Beam, .2), When(h => (int)(h.X / 5) % 2 == 0, R.Umber, -.2)),
                (x, d, z) => { double t = (x - 4) / 48; return Math.Abs(z - 22) < open * (1 - t * .8) && Math.Abs(d - 19) < 16 * Math.Sqrt(Math.Max(0, Math.Min(1, .5 + 2 * t))) * (1 - t * t * .75); });
            p.LyingX(48, 63, 19, 22, x => 4 - (x - 48) * .08, Iron); p.Rod((10, 19, 35), (24, 19, 48), 2, Beam);
        };
        o["quench trough"] = (p, a) => p.Add(2, 61, 0, 32, 0, 22, Planks(R.Umber, 7).With(When(h => h.X > 11 && h.X < 15 || h.X > 48 && h.X < 52, R.Iron, .08), When(h => h.Z < 17 && h.Top, (in Hit h) => Liquid(R.Navy, .55)(h))), (x, d, z) => z < 16 || x < 5 || x > 58 || d < 3 || d > 29);
        o["big axe"] = (p, a) => { p.Box(3, 29, 0, 9, 0, 5, Beam); p.Cut(a("big axe"), 0, 2, 32, 60, 0, -5, 3, 7); };
        o["beer barrels"] = (p, a) =>
        {
            p.Box(1, 94, 2, 32, 0, 6, Beam);
            foreach (var (x, z) in new[] { (47.5, 57.0), (24, 25), (71, 25) })
            {
                p.LyingD(x, z, 4, 30, 20, Planks(R.Umber, 6, true, -.02).With(When(h => !h.Front && (Math.Abs(h.D - 10) < 1.8 || Math.Abs(h.D - 24) < 1.8), R.Iron, .1),
                    When(h => h.Front && Math.Sqrt(Math.Pow(h.X - x, 2) + Math.Pow(h.Z - z, 2)) > 16.6, R.Iron, .16), When(h => h.Front && Math.Abs(Math.Sqrt(Math.Pow(h.X - x, 2) + Math.Pow(h.Z - z, 2)) - 15) < 1, R.Umber, -.34)));
                p.Box(x - 1.8, x + 1.8, -1, 5, z - 11, z - 6, Gilt); p.Rod((x, 0, z - 6), (x, 0, z - 1), 1.2, Gilt);
            }
        };
        o["piano"] = (p, a) =>
        {
            var old = a("piano");
            p.Box(3, 93, 10, 27, 0, 42, Plain(R.Umber, -.02, .05).With(Panel(8, 24, 80, 10, R.Beam, -.1), Paste(old, 36, 14, 23, 13, 36, 23))); p.Box(2, 94, 8, 28, 42, 45, Plain(R.Umber, .08));
            p.Box(3, 93, 0, 12, 17, 21, Plain(R.Umber, .06)); p.Box(7, 89, 1.4, 10, 21, 22.4, (in Hit h) => { int k = (int)((h.X - 7) / 5), e = (int)(h.X - 7) % 5; return h.Top && h.D > 5 && e >= 3 && k % 7 is not (2 or 6) ? new(R.Black, .14) : e == 4 ? new(R.Plaster, .3) : new(R.Plaster, h.Top ? .95 : .7); });
            foreach (double x in new[] { 4.0, 87 }) p.Box(x, x + 5, 1, 6, 0, 17, Beam);
            Candle(p, 14, 15, 45, 5); Candle(p, 80, 15, 45, 5);
        };
        o["mayor desk"] = (p, a) =>
        {
            var m = Plain(R.Beam, .04, .05);
            foreach (double x in new[] { 9.0, 47, 85 }) m = m.With(Panel(x, 4, 33, 17, R.Umber, -.08), h => h.Front && Math.Abs(h.Up - 13) < 1 && Math.Abs(h.X - x - 16) < 3 ? new Ink(R.Gold, .8) : null);
            p.Box(4, 124, 2, 28, 0, 29, m);
            Func<Hit, Ink?> paper(double x, double d, double w, double t) => h => { double u = h.X - x - (h.D - d) * t; return h.Top && u > 0 && u < w && h.D > d && h.D < d + 13 ? new Ink(R.Plaster, u > 2 && u < w - 3 && (int)h.D % 4 == 0 ? .5 : .92) : null; };
            p.Box(1, 127, 0, 30, 29, 33, Planks(R.Umber, 7, false, .04).With(Band(25, 3, R.Gold, .66), paper(18, 11, 17, .2), paper(26, 6, 16, -.1), paper(86, 9, 17, .1)));
            p.Cyl(61, 16, 4, 33, 39, Plain(R.Navy, .1)); p.Rod((62, 16, 38), (67, 18, 47), .9, Plain(R.White, .1)); Candle(p, 114, 17, 33, 8);
        };
        o["tall clock"] = (p, a) =>
        {
            var old = a("tall clock");
            p.Box(2, 30, 0, 18, 0, 7, Plain(R.Beam, .06));
            Buildings.Gabled(p, 4, 28, 2, 16, 81, 9, true, Plain(R.Umber, -.04, .05).With(Paste(old, 7, 17, 19, 20, 7, 47), Paste(old, 7, 40, 18, 39, 7, 7)), R.Umber, 2, R.Umber);
        };
    }

    public static void All(Dictionary<string, Action<Pic, Func<string, Old>>> o) { Street(o); Indoors(o); }
}
