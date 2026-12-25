using System;
using System.Collections.Generic;
using Godot;
using static JRPGTour.AngledTiles.Mats;
using R = JRPGTour.AngledTiles.Ramps;

namespace JRPGTour.AngledTiles;

/// <summary>The first dungeon: the cave, the villain's palace inside it, and its ship and war rooms.</summary>
public static class Heist
{
    static readonly Mat Gilt = Plain(R.Bright, .06), Marble = Plain(R.Marble, .08, .05), Noir = Plain(R.Noir, .08), Wood = Plain(R.Wood, .02, .05);
    static readonly Color Ink = new("1a0c14");
    static double Far(double a, double b) => Math.Sqrt(a * a + b * b);

    /// <summary>A rock spire, ridged, thinning to a point.</summary>
    static void Spire(Pic p, double cx, double cd, double r, double high, Color[] ramp, int seed) =>
        p.Add(cx - r * 1.3, cx + r * 1.3, cd - r * 1.3, cd + r * 1.3, 0, high, (in Hit h) => new(ramp, h.L + .05 + .16 * Noise(h.X * 2.4, h.Z * .5, 7, seed) - .1 * Math.Max(0, 1 - h.Z / 8)), (x, d, z) =>
        {
            double lean = Math.Sin(z * .11 + seed) * 1.2, a = Math.Atan2(d - cd, x - cx - lean);
            return Far(x - cx - lean, d - cd) < r * (.16 + .84 * Math.Pow(1 - z / high, 1.15)) * (1 + .1 * Math.Sin(a * 5 + seed + z * .05) + .05 * Math.Sin(a * 3 + z * .3)) && z < high - Far(x - cx - lean, d - cd) * 1.4;
        });

    /// <summary>A six-sided crystal, leaning, cut to a point.</summary>
    static void Crystal(Pic p, double cx, double cd, double r, double high, double lean, Color[] ramp)
    {
        double w = r + Math.Abs(lean) * high;
        p.Add(cx - w, cx + w, cd - r, cd + r, 0, high, (in Hit h) => new(ramp, h.L + .1 + (h.NX < -.3 ? .1 : 0) + (Mats.Hash(Math.Floor((h.X - h.Z * .6) / 5), 1, 3) > .7 ? .12 : 0)), (x, d, z) =>
        {
            double a = x - cx - lean * z, b = d - cd, k = r * Math.Min(1, (high - z) / (high * .34)) * (.8 + .2 * Math.Min(1, z / 6));
            return Math.Abs(a) <= k && Math.Abs(a * .5 + b * .866) <= k && Math.Abs(a * .5 - b * .866) <= k;
        });
    }

    static void Vault(Pic p)
    {
        double cx = 80, cz = 70;
        p.Box(-1, 161, 6, 18, 0, 126, Plain(R.Steel, -.04, .08).With(h => h.Front && (int)(h.X + 8) % 14 < 2 && (h.Up > 100 && h.Up < 102.5 || h.Up > 5 && h.Up < 7.5) ? new Ink(R.Steel, .85) : null, When(h => h.Top, R.Steel, .08)));
        p.LyingD(cx, cz, 4, 7, 60, Plain(R.DarkSteel, -.06));
        p.LyingD(cx, cz, 0, 5, 55, (in Hit h) => new(R.Bright, h.Front ? .56 - (h.X - cx - (h.Z - cz)) * .0036 + .04 * Noise(h.X, h.Z, 5) : h.L + .05));
        p.LyingD(cx, cz, -2, 1, 46, (in Hit h) => new(R.Steel, h.Front ? .5 - (h.X - cx - (h.Z - cz)) * .004 + .07 * Noise(h.X, h.Z, 9, 4) : h.L + .1));
        for (int k = 0; k < 12; k++) p.Ball(cx + 50.5 * Math.Cos(k * Math.PI / 6), -1, cz + 50.5 * Math.Sin(k * Math.PI / 6), 3, 2.4, 3, Plain(R.Bright, .16));
        for (int k = 0; k < 3; k++)
        {
            double c = Math.Cos(k * Math.PI / 3 + .3), s = Math.Sin(k * Math.PI / 3 + .3);
            p.Rod((cx - 26 * c, -8, cz - 26 * s), (cx + 26 * c, -8, cz + 26 * s), 2.2, Gilt);
            foreach (int q in new[] { -1, 1 }) p.Ball(cx + q * 27 * c, -8, cz + q * 27 * s, 4.4, 4, 4.4, Plain(R.Bright, .12));
        }
        p.LyingD(cx, cz, -7, 0, 5, Gilt); p.Ball(cx, -8, cz, 10, 6, 10, Plain(R.Bright, .08));
    }

    static void Door(Pic p)
    {
        Mat leaf = (in Hit h) =>
        {
            double u = (h.X - 11) % 37, v = h.Up;
            bool top = v > 41 && v < 71, low = v > 5 && v < 36, side = u > 5 && u < 31;
            if (!h.Front) return new(R.Crimson, h.L);
            if (side && (top || low)) return new(R.Crimson, u < 6 || v > 70 || v is > 35 and < 41 ? .2 : u > 30 || v < 6 || v is > 41 and < 42 ? .68 : (top ? .5 : .4) + .04 * Noise(h.X, v, 7));
            return new(R.Crimson, .43);
        };
        p.Box(11, 47, 6, 10, 0, 90, leaf); p.Box(48, 84, 6, 10, 0, 90, leaf); p.Box(47, 48, 7, 10, 0, 90, Plain(R.Noir));
        foreach (double x in new[] { 3.0, 84 }) p.Box(x, x + 8, 0, 14, 0, 90, Plain(R.Bright, .04, .06));
        p.Box(1, 94, -2, 16, 88, 95, Plain(R.Bright, .06, .06));
        foreach (double x in new[] { 43.0, 52 }) p.Ball(x, 5, 43, 2.8, 2.8, 2.8, Plain(R.Bright, .16));
        p.Ball(47.5, -2, 88, 15, 5, 9, Plain(R.Bright, .1).With(h => (Far((h.X - 41) / 3.6, (h.Z - 88) / 2.6) < 1 || Far((h.X - 54) / 3.6, (h.Z - 88) / 2.6) < 1) && h.ND < -.2 ? new Ink(null, 0, Ink) : null));
    }

    static void Curtain(Pic p)
    {
        foreach (var (x0, x1, s) in new[] { (2.0, 46.0, 1), (82, 126, -1) })
            p.Add(x0, x1, 0, 12, 0, 88, Plain(R.Crimson, .02, .05).With(When(h => h.Z < 4, R.Bright, .06)), (x, d, _) => d > 4 + 3 * Math.Sin(x * .75 + s));
        foreach (var (x0, x1) in new[] { (1.0, 47.0), (81, 127) }) p.Add(x0, x1, -2, 12, 42, 47, Gilt, (x, d, _) => d > 2.2 + 3 * Math.Sin(x * .75 + (x0 < 60 ? 1 : -1)));
        p.Add(2, 126, -5, 0, 66, 94, Plain(R.Crimson, .06, .04).With(h => { double e = h.Z - 76 + 8 * Math.Abs(Math.Sin(h.X * Math.PI / 20)); return h.Front && e < 3.4 ? new Ink(R.Bright, .7) : null; }), (x, _, z) => z > 76 - 8 * Math.Abs(Math.Sin(x * Math.PI / 20)));
        p.LyingX(0, 128, 3, 97, _ => 3.6, Gilt); foreach (double x in new[] { 3.0, 125 }) p.Ball(x, 3, 97, 5, 5, 5, Plain(R.Bright, .12));
    }

    static void Chandelier(Pic p)
    {
        double cx = 47.5, cd = 36, z = 4, r = 33;
        p.Add(cx - r - 3, cx + r + 3, cd - r - 3, cd + r + 3, z - 2, z + 2.4, Plain(R.Bright, .1), (x, d, _) => Math.Abs(Far(x - cx, d - cd) - r) < 2.6);
        p.Ball(cx, cd, z + 7, 7, 7, 7, Plain(R.Bright, .1)); p.Rod((cx, cd, z + 10), (cx, cd, 60), 1.6, Gilt).Casts = false;
        for (int i = 0; i < 4; i++) { double a = i * Math.PI / 2 + Math.PI / 4; p.Rod((cx, cd, z + 6), (cx + r * Math.Cos(a), cd + r * Math.Sin(a), z), 1.2, Gilt); }
        for (int i = 0; i < 12; i++)
        {
            double a = i * Math.PI / 6 + .26, x = cx + r * Math.Cos(a), d = cd + r * Math.Sin(a);
            if (d < cd + 4) p.Ball(x, d - 1.5, z - 4, 1.8, 1.8, 3.2, Plain(R.Azure, .3));
            CityProps.Candle(p, x, d, z + 2, 5);
        }
    }

    static void Mask(Pic p)
    {
        double cx = 32, cd = 14, cz = 48;
        p.Box(6, 58, 2, 25, 0, 20, Noir.With(h => h.Front && h.Up > 10 && h.Up < 13 ? new Ink(R.Bright, .64) : null)); p.Box(4, 60, 0, 27, 20, 24, Plain(R.Noir, .14));
        for (int k = -2; k <= 2; k++) for (int j = 0; j < 7; j++) { double u = j / 6.0; p.Ball(cx + k * (2 + 6.4 * u), cd + 3 - k * k * .2, cz + 20 + (17 - k * k * 2) * u, 3.4 - Math.Abs(u - .5) * 2.6, 2, 3.4, Plain(R.Crimson, k % 2 == 0 ? .14 : .02)); }
        p.Ball(cx, cd, cz, 22, 15, 26, Marble.With(
            h => { double a = Math.Abs(h.X - cx), v = h.Z - cz + 1 + a * .3; return h.ND < 0 && a > 4 && a < 18 && v > 1 && v < 13 - Math.Max(0, 8 - a) * .5 ? new Ink(null, 0, Ink) : null; },
            h => { double v = h.Z - cz - 19 + Math.Abs(h.X - cx) * .5; return h.ND < .3 && v > 0 && v < 5 ? new Ink(R.Bright, h.L + .1) : null; },
            h => h.ND < 0 && Math.Abs(h.X - cx) < 8 && Math.Abs(h.Z - cz + 14 - (h.X - cx) * .16) < 1.1 ? new Ink(R.Noir, .3) : null));
    }

    static void Gem(Pic p)
    {
        p.Box(4, 28, 1, 21, 0, 20, Noir.With(h => h.Front && h.Up > 11 && h.Up < 14 ? new Ink(R.Bright, .64) : null)); p.Box(3, 29, 0, 22, 20, 23, Plain(R.Noir, .16));
        p.Add(7, 25, 3, 19, 25, 45, (in Hit h) => new(R.Red, h.L + .1 + (h.NX < 0 && h.NZ > 0 ? .16 : 0) + (h.X < 14 && h.Z > 36 ? .1 : 0)), (x, d, z) => Math.Abs(x - 16) / 8 + Math.Abs(d - 11) / 7 + Math.Abs(z - 34) / 10 < 1);
        p.Over.Add(q =>
        {
            int top = (int)q.Row(20, 48), front = (int)q.Row(2, 48), foot = (int)q.Row(2, 23);
            for (int y = top; y <= foot; y++) for (int x = 5; x <= 26; x++)
            {
                bool edge = x is 5 or 26 || y == top || y == front || y == foot;
                q.Put(x, y, new Color(edge ? "f4faff" : y < front ? "cfe8f4" : "9cd0e0"), edge ? .8 : (x + y) % 17 is 3 or 4 ? .5 : .2);
            }
        });
    }

    static void Treasure(Pic p)
    {
        CityProps.Mound(p, 47, 26, 45, 26, 40, R.Bright);
        for (int i = 0; i < 190; i++)
        {
            double an = Hash(i, 1, 4) * 6.28, q = Math.Sqrt(Hash(i, 2, 4)) * .92, x = 47 + Math.Cos(an) * q * 44, d = 26 + Math.Sin(an) * q * 25, l = Hash(i, 3, 4) * .3 - .06;
            p.Cyl(x, Math.Max(3, d), 3, CityProps.On(47, 26, 45, 26, 40, x, d) - .5, CityProps.On(47, 26, 45, 26, 40, x, d) + 1.6, Plain(R.Bright, l)).Outlined = i % 3 == 0;
        }
        foreach (var (x, d, c) in new[] { (30.0, 14.0, R.Red), (58, 10, R.Blue), (46, 24, R.Green), (20, 22, R.White), (66, 24, R.Red) }) p.Ball(x, d, CityProps.On(47, 26, 45, 26, 40, x, d) + 3, 4.4, 4, 4.4, Plain(c, .14));
        double g = CityProps.On(47, 26, 45, 26, 40, 74, 16);
        p.Lathe(74, 16, g, g + 15, z => z - g < 2 ? 4 : z - g < 6 ? 1.6 : 5.4, Plain(R.Bright, .1).With(When(h => h.Top && Far(h.X - 74, h.D - 16) < 4, R.Bright, -.4)));
    }

    static void Roulette(Pic p)
    {
        double cx = 47.5, cd = 25;
        double Q(double x, double d, double rx, double rd) => Far((x - cx) / rx, (d - cd) / rd);
        p.Add(18, 77, 9, 41, 0, 10, Plain(R.DarkWood), (x, d, _) => Q(x, d, 29, 16) < 1);
        p.Add(2, 93, 0, 50, 9, 23, Plain(R.Wood, .02, .07).With(
            When(h => h.Top && Q(h.X, h.D, 40.5, 20) < 1, R.Green, -.12),
            h =>
            {
                double a = h.X - 28, b = h.D - 25, q = Far(a, b);
                if (!h.Top || q > 13) return null;
                if (q > 11.4) return new(R.DarkWood, .7);
                return new((int)((Math.Atan2(b, a) + Math.PI) / (Math.PI / 8) + Pic.Frame * 0) % 2 == 0 ? R.Crimson : R.Noir, q < 6 ? .4 : .55);
            }), (x, d, z) => Q(x, d, 45, 25) < 1 && (z < 20 || Q(x, d, 41, 20.6) > 1));
        p.Cyl(28, 25, 3.4, 20, 23, Gilt); p.Ball(28, 25, 24, 2, 2, 2, Plain(R.Bright, .2)); p.Ball(35, 30, 21, 1.4, 1.4, 1.4, Plain(R.White, .2));
        foreach (var (x, d, n, c) in new[] { (56.0, 31.0, 3, R.Red), (64, 18, 4, R.Blue), (70, 31, 2, R.White), (76, 22, 3, R.Bright), (55, 17, 1, R.Red) })
            for (int i = 0; i < n; i++) p.Cyl(x, d, 3, 20 + i * 2, 22 + i * 2, Plain(c, .04 + i % 2 * .1));
    }

    static void Slots(Pic p, Old old)
    {
        p.Box(3, 27, 0, 17, 0, 38, Plain(R.Crimson, .02).With(Paste(old, 7, 28, 18, 11, 6, 19), h =>
        {
            if (!h.Front) return null;
            if (h.X > 8 && h.X < 22 && h.Up > 5 && h.Up < 13) return new(R.Noir, h.Up > 11 ? .1 : .3);
            return h.Up is > 15 and < 17 ? new(R.Bright, .7) : null;
        }));
        p.Add(3, 27, 0, 17, 36, 52, Plain(R.Bright, .02).With(h =>
        {
            if (h.ND > -.5) return null;
            for (int i = 0; i < 6; i++) { double a = .2 + i * .548; if (Far(h.X - 15 - 9 * Math.Cos(a), h.Z - 38 - 10 * Math.Sin(a)) < 1.5) return new(null, 0, new Color((i + Pic.Frame) % 2 == 0 ? "fff8d0" : "d8242c")); }
            return Far(h.X - 15, h.Z - 41) < 3 ? new Ink(R.Crimson, .6) : null;
        }), (x, _, z) => Far((x - 15) / 12, (z - 36) / 15.5) < 1);
        p.LyingX(26, 30, 8, 18, _ => 2, Plain(R.Steel, .1)); p.Rod((29, 8, 18), (29, 7, 34), 1.2, Plain(R.Steel, .2)); p.Ball(29, 7, 36, 2.6, 2.6, 2.6, Plain(R.Red, .16));
    }

    static void Throne(Pic p)
    {
        p.Add(8, 56, 20, 27, 0, 82, Plain(R.Bright, .02, .05).With(h =>
        {
            if (!h.Front || h.X < 13 || h.X > 51 || h.Z > 76 + 0) return null;
            bool stud = Math.Abs((h.X - 22) % 10 - 0) < 1.6 && Math.Abs((h.Up + 3) % 12) < 1.8;
            return new(R.Crimson, stud ? .16 : .46 + .06 * Math.Sin((h.X - 17) * .63) * Math.Sin(h.Up * .52));
        }), (x, _, z) => z < 74 + 7 * Math.Sqrt(Math.Max(0, 1 - Math.Pow((x - 32) / 24, 2))));
        p.Box(10, 54, 1, 22, 0, 8, Gilt); p.Add(11, 53, 0, 21, 8, 26, Plain(R.Crimson, .08, .04), (x, d, z) => z < 21 + 4 * Math.Sqrt(Math.Max(0, 1 - Math.Pow((x - 32) / 21.5, 2))));
        foreach (double x in new[] { 4.0, 52 }) { p.Box(x, x + 8, -1, 21, 0, 36, Plain(R.Bright, .02)); p.Box(x - 1, x + 9, -2, 21, 36, 40, Plain(R.Bright, .1)); p.Ball(x + 4, -1, 39, 4, 3.4, 3.6, Plain(R.Bright, .16)); }
        foreach (double x in new[] { 10.0, 54 }) p.Ball(x, 23, 79, 4.4, 4.4, 4.4, Plain(R.Bright, .14));
        p.Ball(32, 22, 82, 7, 4.6, 6, Plain(R.Red, .14));
    }

    static void Mast(Pic p)
    {
        double Bulge(double x, double z) => 9 * Math.Sin(Math.Clamp((x - 8) / 79, 0, 1) * Math.PI) * Math.Sin(Math.Clamp((z - 94) / 102, 0, 1) * Math.PI);
        p.Cyl(47.5, 14, 12, 0, 5, Plain(R.DarkWood)); p.Cyl(47.5, 14, 8, 5, 10, Plain(R.DarkWood, .08)); p.Cyl(47.5, 14, 5, 0, 240, Planks(R.Wood, 5, true));
        p.LyingX(5, 90, 8, 198, _ => 3.2, Wood); p.LyingX(7, 88, 8, 92, _ => 3, Wood);
        p.Add(8, 87, -6, 9, 94, 197, (in Hit h) =>
        {
            double q = Far((h.X - 47.5) / 16, (h.Z - 146) / 19);
            if (q < 1 && q > .74) return new(R.Blue, h.L + .08);
            double seam = Math.Abs(h.Z - 128) < .8 || Math.Abs(h.Z - 162) < .8 ? -.2 : 0;
            return new(R.White, h.L + .1 + seam + .05 * Math.Sin(h.X * .3) + .04 * Noise(h.X, h.Z, 11, 2));
        }, (x, d, z) => { double b = 6 - Bulge(x, z); return Math.Abs(x - 47.5) < 39.5 - 5 * Math.Sin((z - 94) / 102 * Math.PI) && d > b && d < b + 2.4; }).Faces = (x, _, z) => (-(Bulge(x + 1, z) - Bulge(x - 1, z)) / 2, -1, -(Bulge(x, z + 1) - Bulge(x, z - 1)) / 2);
    }

    static void WarTable(Pic p, Old old)
    {
        foreach (double x in new[] { 8.0, 112 }) foreach (double d in new[] { 2.0, 42 }) p.Box(x, x + 8, d, d + 7, 0, 22, Plain(R.DarkWood, .04));
        p.Box(5, 123, 2, 50, 20, 34, Plain(R.DarkWood, -.02, .07).With(h => h.Front && h.Up > 18 && h.Up < 27 && (h.X - 9) % 37.5 < 34.5 ? new Ink(R.DarkWood, h.L + .08) : null));
        p.Box(2, 126, 0, 53, 34, 38, Plain(R.DarkWood, .08, .05).With(Laid(old, 12, 23, 104, 34, 12, 48)));
        foreach (var (x, y, c) in new[] { (28, 34, R.Red), (44, 46, R.Red), (84, 32, R.Blue), (100, 44, R.Blue), (68, 40, R.Bright) })
        {
            double d = 48 - (y - 23) / Pic.KD;
            p.Lathe(x, d, 38, 46, z => 4 - (z - 38) * .4, Plain(c, .08)); p.Ball(x, d, 47, 2.8, 2.8, 2.8, Plain(c, .16));
        }
    }

    public static void All(Dictionary<string, Action<Pic, Func<string, Old>>> o)
    {
        var shared = new Dictionary<string, Action<Pic, Func<string, Old>>>();
        CityProps.All(shared);
        o["candelabra"] = shared["candelabra"];
        o["barrel"] = (p, a) => CityProps.Barrel(p, 15.5, 11, 10.5, 14, R.Wood, R.Steel);
        o["crate"] = (p, a) => CityProps.Crate(p, 3, 28, 1, 17, 0, 15, R.Wood);
        o["palace pillar"] = (p, a) =>
        {
            p.Box(2, 30, 0, 25, 0, 6, Gilt); p.Cyl(15.5, 12.5, 12, 6, 10, Plain(R.Bright, .1));
            p.Cyl(15.5, 12.5, 9.5, 10, 74, Marble.With(When(h => Math.Abs(h.U % 5) < 1, R.Marble, -.16)));
            p.Cyl(15.5, 12.5, 11.5, 70, 74, Plain(R.Bright, .1)); p.Box(2, 30, 1, 24, 74, 81, Plain(R.Bright, .06, .05));
        };
        o["vault door"] = (p, a) => Vault(p);
        o["palace door"] = (p, a) => Door(p);
        o["stage curtain"] = (p, a) => Curtain(p);
        o["chandelier"] = (p, a) => Chandelier(p);
        o["velvet rope"] = (p, a) =>
        {
            foreach (double x in new[] { 5.0, 47, 89 }) { p.Cyl(x, 6, 5, 0, 2.4, Gilt); p.Cyl(x, 6, 1.8, 2, 21, Plain(R.Bright, .1)); p.Ball(x, 6, 23, 3.4, 3.4, 3.4, Plain(R.Bright, .14)); }
            foreach (double x0 in new[] { 5.0, 47 }) for (int i = 0; i < 12; i++) { double u = i / 12.0, v = (i + 1) / 12.0; p.Rod((x0 + 42 * u, 6, 19 - 10 * Math.Sin(u * Math.PI)), (x0 + 42 * v, 6, 19 - 10 * Math.Sin(v * Math.PI)), 2, Plain(R.Crimson, .1)); }
        };
        o["mask statue"] = (p, a) => Mask(p);
        o["gem display"] = (p, a) => Gem(p);
        o["safe"] = (p, a) => p.Box(3, 29, 1, 15, 0, 18, Plain(R.DarkSteel, .04).With(h =>
        {
            if (!h.Front) return null;
            double q = Far(h.X - 14, h.Up - 8);
            if (q < 2.4) return new(R.Bright, .7);
            if (q < 5) return new(R.Steel, q > 4 ? .75 : .5);
            if (h.X > 22 && h.X < 25 && h.Up > 4 && h.Up < 12) return new(R.Steel, .8);
            return h.X < 5 || h.X > 27 || h.Up < 2 || h.Up > 13.6 ? new Ink(R.DarkSteel, .66) : null;
        }));
        o["treasure heap"] = (p, a) => Treasure(p);
        o["roulette table"] = (p, a) => Roulette(p);
        o["slot machine"] = (p, a) => Slots(p, a("slot machine"));
        o["villain throne"] = (p, a) => Throne(p);
        o["stalagmite"] = (p, a) => { Spire(p, 15.5, 11, 10, 52, R.Cave, 1); Spire(p, 24, 5, 5, 14, R.Cave, 4); };
        o["stalagmites"] = (p, a) => { Spire(p, 18, 17, 14, 52, R.Cave, 1); Spire(p, 42, 14, 11, 36, R.Cave, 3); Spire(p, 54, 7, 7, 20, R.Cave, 5); Spire(p, 30, 5, 5, 11, R.Cave, 7); };
        o["ruby crystals"] = (p, a) =>
        {
            Crystal(p, 19, 18, 9, 54, -.08, R.Red); Crystal(p, 36, 15, 7.5, 38, .16, R.Red); Crystal(p, 9, 10, 5, 22, -.12, R.Red); Crystal(p, 50, 9, 5.5, 22, .2, R.Red); Crystal(p, 27, 6, 5, 16, .05, R.Red);
            p.Over.Add(q => q.Glow(28, 40, 27, "ff4060", .22));
        };
        o["boulders"] = (p, a) => { p.Ball(11, 13, 5, 10, 9, 10, Plain(R.Cave, .04, .12)); p.Ball(23, 7, 3, 7, 6, 7, Plain(R.Cave, .06, .12)); p.Ball(12, 3, 1, 3.4, 3, 3, Plain(R.Cave, .08)); };
        o["mine cart"] = (p, a) =>
        {
            foreach (double x in new[] { 16.0, 47 }) { p.LyingD(x, 4, 18, 21, 5, Plain(R.DarkSteel)); p.LyingD(x, 5, 0, 3, 5, Plain(R.DarkSteel, .08)); p.LyingD(x, 5, -1, 1, 1.8, Plain(R.Steel, .2)); }
            p.Add(2, 61, 2, 19, 4, 16, Plain(R.Steel, .02, .06).With(When(h => h.Z > 13.6, R.Steel, .16), h => h.Front && (int)(h.X + 1) % 13 < 1.5 && h.Z > 7 ? new Ink(R.Steel, .75) : null), (x, d, z) => { double k = (16 - z) * .55; return x > 2 + k && x < 61 - k && (z < 10 || x < 5 + k || x > 58 - k || d < 4.4 || d > 16.6); });
            for (int i = 0; i < 26; i++) { double x = 9 + Hash(i, 1) * 45, d = 5.6 + Hash(i, 2) * 10; p.Ball(x, d, 13 + 3 * Math.Sin((x - 6) / 51 * Math.PI), 3.4, 3, 2.2, Plain(R.Bright, Hash(i, 3) * .22)); }
        };
        o["ship mast"] = (p, a) => Mast(p);
        o["ship railing"] = (p, a) =>
        {
            p.Box(-3, 99, 0, 8, -5, 1, Plain(R.DarkWood, .04)); for (int x = 6; x < 96; x += 12) p.Lathe(x, 4, 1, 21, z => 1.8 + .9 * Math.Sin((z - 1) / 20 * Math.PI), Wood);
            p.Box(-3, 99, 0, 8, 20, 24, Plain(R.Wood, .08, .05));
        };
        o["ship wheel"] = (p, a) =>
        {
            double cx = 31.5, cz = 40;
            p.Box(20, 43, 4, 18, 0, 5, Plain(R.DarkWood, .04)); p.Lathe(cx, 11, 5, 40, z => 6 - (z - 5) * .06, Plain(R.DarkWood, .06)); p.LyingD(cx, cz, 2, 12, 3, Plain(R.DarkWood, .1));
            p.Add(cx - 20, cx + 20, 1, 5, cz - 20, cz + 20, Plain(R.Wood, .06, .05), (x, _, z) => { double q = Far(x - cx, z - cz); return q < 19 && q > 14; });
            for (int k = 0; k < 4; k++) { double c = Math.Cos(k * Math.PI / 4), s = Math.Sin(k * Math.PI / 4); p.Rod((cx - 24 * c, 2.6, cz - 24 * s), (cx + 24 * c, 2.6, cz + 24 * s), 1.5, Plain(R.Wood, .1)); }
            p.Ball(cx, 1, cz, 4.4, 3, 4.4, Plain(R.Bright, .14));
        };
        o["war map table"] = (p, a) => WarTable(p, a("war map table"));
        o["war banner"] = (p, a) =>
        {
            p.Cyl(15.5, 8, 6, 0, 3, Plain(R.DarkWood, .06)); p.Rod((15.5, 8, 2), (15.5, 8, 58), 1.9, Wood); p.LyingX(2, 30, 6, 55, _ => 1.5, Gilt); p.Ball(15.5, 8, 59, 3, 3, 3, Plain(R.Bright, .14));
            p.Add(3, 29, 0, 7, 15, 55, Plain(R.Crimson, .06).With(h => Far((h.X - 15.5) / 6, (h.Z - 40) / 7) < 1 && h.ND < 0 ? new Ink(R.Bright, h.L + .12) : null, When(h => h.X < 5 || h.X > 27, R.Bright, .04)),
                (x, d, z) => { double w = 4 + 1.3 * Math.Sin(x * .5 + z * .06); return d > w && d < w + 2 && z > 15 + 7 * (1 - Math.Abs(x - 15.5) / 13); });
        };
    }
}
