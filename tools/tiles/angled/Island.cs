using System;
using System.Collections.Generic;
using Godot;
using static JRPGTour.AngledTiles.Mats;
using R = JRPGTour.AngledTiles.Ramps;

namespace JRPGTour.AngledTiles;

/// <summary>The wedding island. Its tiles are also the desert town that the big city is dressed as when the party arrives.</summary>
public static class Island
{
    static readonly Mat White = Plain(R.Wash, 0, .02), Gold = Plain(R.Sun, .06), Wood = Plain(R.Wood, .02, .06);
    static double Far(double a, double b) => Math.Sqrt(a * a + b * b);

    /// <summary>Whitewash over rough stone, which shows where it has come away, on a low stone foot.</summary>
    static Mat Washed(double foot = 7) => (in Hit h) =>
    {
        if (h.Up < foot && !h.Top) return new(R.Cob, h.L + (h.Up > foot - 1.5 ? .16 : 0) + .05 * Noise(h.U, h.V, 5));
        if (!h.Top && Noise(h.U, h.V * 2, 12, 9) > .74) return new(R.Cob, h.L + .1 - ((int)(h.V + 900) % 5 == 0 ? .2 : 0));
        return new(R.Wash, h.L + (h.Top ? .02 : 0) + .02 * Noise(h.U, h.V, 10, 3) - (h.Front ? .1 * Math.Max(0, 1 - h.Up / 30) : 0));
    };

    /// <summary>A pasted picture, less the old wall round it: only what is inside a circle, or an arch of the same width going down.</summary>
    static Func<Hit, Ink?> Within(Func<Hit, Ink?> picture, double x, double up, double r, double down = 0) => h =>
        Math.Abs(h.X - x) < r && h.Up > up - down && h.Up <= up || Far(h.X - x, h.Up - up) < r ? picture(h) : null;

    static void Rose(Pic p, double x, double d, double z, double r, Color[] c) => p.Ball(x, d, z, r, r, r, Plain(c, .06).With(h => h.NZ is > .3 and < .7 && h.NX > 0 ? new Ink(c, .4) : null));

    /// <summary>A shuttered window with a box of flowers under it.</summary>
    static Mat Shutters(this Mat wall, Pic p, double x, double up, double front, Color[] shut)
    {
        double z = up / Pic.KZ;
        foreach (double s in new[] { x - 8, x + 16 }) p.Box(s, s + 7, front - 2, front, z, z + 21, Planks(shut, 3, false, .04));
        p.Box(x - 5, x + 20, front - 7, front, z - 8, z - 2, Plain(R.Terra, .04));
        for (int i = 0; i < 5; i++) { p.Ball(x - 2 + i * 5, front - 4, z, 3.2, 3, 3, Leaves(R.Tree, .02)); Rose(p, x - 2 + i * 5, front - 5.5, z + 3, 1.8, i % 2 == 0 ? R.Pink : R.Wash); }
        return wall.With(Window(x, up + 1, false, 15, 16, R.Wash));
    }

    static void Vine(Pic p, double x, double front, double top)
    {
        for (int i = 0; i < 15; i++)
        {
            double z = 3 + i * (top - 3) / 14, a = x + 4.5 * Math.Sin(i * 1.1);
            p.Ball(a, front - 1, z, 5.4, 4, 4.6, Leaves(R.Tree));
            if (i % 2 == 0) Rose(p, a + i % 3 * 2 - 2, front - 4, z + 1, 2.4, R.Pink);
        }
    }

    /// <summary>A flat roof with a low wall round it.</summary>
    static void Terrace(Pic p, double x0, double x1, double d0, double d1, double z)
    {
        p.Box(x0, x1, d0, d1, z - 2, z, Plain(R.Cob, .1, .06));
        p.Add(x0 - 3, x1 + 3, d0 - 3, d1 + 3, z - 5, z + 8, White, (x, d, _) => x < x0 + 4 || x > x1 - 4 || d < d0 + 4 || d > d1 - 4);
    }

    static void Dome(Pic p, double cx, double cd, double r, double z, bool windows)
    {
        double drum = windows ? 16 : 8;
        p.Cyl(cx, cd, r + 2, z, z + drum, windows ? White.With(h => !h.Top && h.ND < 0 && Math.Abs((h.U + 400) % 15 - 7.5) < 3.4 && h.Z > z + 3 && h.Z < z + 13 ? new Ink(R.Azul, .2) : null) : White);
        p.Cyl(cx, cd, r + 4, z + drum - 2, z + drum + 1, Plain(R.Wash, .06));
        p.Add(cx - r, cx + r, cd - r, cd + r, z + drum, z + drum + r, (in Hit h) =>
        {
            double seam = Math.Abs((Math.Atan2(h.X - cx, cd - h.D) + 6.283) % .5236 - .2618);
            return new(R.Azul, h.L + (seam > .25 ? -.08 : 0) + .03 * Noise(h.X, h.Z - h.D, 9, 2));
        }, (x, d, q) => Far(Far(x - cx, d - cd), q - z - drum) <= r).Faces = (x, d, q) => (x - cx, d - cd, q - z - drum);
    }

    static void House(Pic p, Color[] shut, bool dome)
    {
        double front = 6, wall = 72;
        var w = Washed().With(Buildings_Door(69, shut)).Shutters(p, 27, 28, front, shut).Shutters(p, 114, 28, front, shut);
        if (dome)
        {
            p.Box(10, 150, front, 84, 0, wall, w); Terrace(p, 10, 150, front, 84, wall); Dome(p, 80, 48, 35, wall, false);
            p.Rod((80, 48, wall + 40), (80, 48, wall + 52), 1.4, Gold); p.Ball(80, 48, wall + 53, 2.6, 2.6, 2.6, Gold);
        }
        else Buildings.Gabled(p, 10, 150, front, 82, wall, 24, false, w, R.Terra, 6, R.Terra);
        p.Box(64, 96, 2, front, 0, 3, Plain(R.Cob, .08));
        Vine(p, 141, front, wall - 10);
    }
    static Func<Hit, Ink?> Buildings_Door(double x, Color[] wood) => Door(x, 22, 38, wood, R.Cob);

    static void Chapel(Pic p, Old old)
    {
        double front = 8, wall = 116, c = 111.5;
        var w = Washed().With(Within(Paste(old, 91, 121, 42, 42, 91, 54), 112.5, 75.5, 19.6), Door(90, 44, 48, R.Wood, R.Sun, true), TallWindow(56, 16, 13, 40, R.Sun, R.Azul, 1), TallWindow(154, 16, 13, 40, R.Sun, R.Azul, 1));
        p.Box(24, 200, front, 126, 0, wall, w); Terrace(p, 24, 200, front, 126, wall); Dome(p, c, 66, 42, wall, true);
        double top = wall + 58;
        p.Rod((c, 66, top - 2), (c, 66, top + 18), 1.7, Gold); p.Rod((c - 6, 66, top + 11), (c + 6, 66, top + 11), 1.7, Gold);
        foreach (double x in new[] { 4.0, 184 })
        {
            p.Box(x, x + 36, 3, 42, 0, 146, Washed().With(Within(Paste(old, (int)x + 8, 87, 20, 34, x + 8, 82), x + 18, 106, 9, 23)));
            p.Box(x - 3, x + 39, 0, 45, 144, 149, Plain(R.Wash, .05));
            Buildings.Hipped(p, x - 2, x + 38, 1, 44, 148, 34, 20, R.Azul, R.Azul);
            p.Rod((x + 18, 22.5, 182), (x + 18, 22.5, 194), 1.4, Gold); p.Ball(x + 18, 22.5, 195, 2.6, 2.6, 2.6, Gold);
        }
        for (int i = 0; i < 13; i++) { double t = i / 12.0, x = 84 + 55 * t, z = 58 + 8 * Math.Sin(t * Math.PI); p.Ball(x, front - 2, z, 3.8, 3, 3.4, Leaves(R.Tree)); if (i % 2 == 0) Rose(p, x, front - 4, z, 2.4, i % 4 == 0 ? R.Pink : R.Wash); }
        p.Box(80, 144, 2, front, 0, 4, Plain(R.Cob, .08)); p.Box(74, 150, -2, 3, 0, 2, Plain(R.Cob, .08));
    }

    static void Tower(Pic p, Old old)
    {
        double front = 6;
        p.Box(18, 78, front, 62, 0, 148, Washed().With(Within(Paste(old, 30, 76, 36, 46, 30, 71), 48, 99, 18, 28), Within(Paste(old, 32, 130, 32, 32, 32, 38), 48.5, 53.5, 15.6), Door(37, 22, 32, R.Azul, R.Cob)));
        p.Box(14, 82, front - 4, 66, 146, 153, Plain(R.Wash, .05));
        Buildings.Hipped(p, 12, 84, front - 6, 68, 152, 46, 31, R.Terra, R.Terra);
        p.Rod((48, 34, 196), (48, 34, 212), 1.7, Gold); p.Ball(48, 34, 213, 3.4, 3.4, 3.4, Gold);
        p.Box(32, 64, 2, front, 0, 3, Plain(R.Cob, .08));
    }

    static void Boat(Pic p)
    {
        double Half(double x, double z) => (13 + z * .32) * Math.Sqrt(Math.Max(0, 1 - Math.Pow(Math.Abs(x - 48) / (38 + z * .45), 2.6)));
        p.Add(1, 95, 0, 42, 0, 20, Planks(R.Terra, 6, false, .02).With(When(h => h.Z > 17, R.Wood, .16), When(h => h.D > 5 && h.Top && h.Z < 6, R.DarkWood, -.06)), (x, d, z) =>
        {
            double h = Half(x, z), a = Math.Abs(d - 21);
            return a <= h && (z < 4 || a > h - 3 || Math.Abs(x - 48) > 35 + z * .45);
        });
        foreach (double x in new[] { 28.0, 60 }) p.Add(x, x + 8, 2, 40, 12, 15, Plain(R.Wood, .08), (a, d, z) => Math.Abs(d - 21) < Half(a, z) - 1);
        p.Rod((16, 32, 22), (74, 12, 22), 1.5, Plain(R.Wood, .14)); p.Add(70, 88, 4, 16, 20.6, 23, Plain(R.Wood, .16), (x, d, _) => Math.Abs(d - 12 + (x - 74) * .35) < 3.4);
    }

    static void Parasol(Pic p)
    {
        double cx = 47.5, cd = 36;
        p.Cyl(cx, 9, 7, 0, 3, Plain(R.Cob, .08)); p.Rod((cx, 9, 0), (cx, cd, 58), 2, Wood);
        p.Add(cx - 43, cx + 43, cd - 33, cd + 33, 30, 62, (in Hit h) =>
        {
            double a = (Math.Atan2(h.X - cx, h.D - cd) + Math.PI) / (Math.PI / 6);
            return new((int)a % 2 == 0 ? R.Azul : R.Wash, h.L + .04 - (a % 1 < .07 ? .12 : 0));
        }, (x, d, z) =>
        {
            double q = Far((x - cx) / 42, (d - cd) / 32), a = Math.Atan2(x - cx, d - cd) / (Math.PI / 6);
            double s = 59 - 22 * q * q - 2.4 * q * Math.Abs(Math.Sin(a * Math.PI));
            return q < 1 && z < s && z > s - 3;
        });
        p.Ball(cx, cd, 60, 3, 3, 3.4, Gold);
    }

    static void Cake(Pic p)
    {
        double cx = 31.5, cd = 28, z = 0;
        p.Cyl(cx, cd, 27, 0, 4, Plain(R.Sun, .02));
        foreach (var (r, high) in new[] { (24.0, 16.0), (17.5, 15), (11.5, 13) })
        {
            double z0 = 4 + z; p.Cyl(cx, cd, r, z0, z0 + high, Plain(R.Wash, 0, .02).With(h => !h.Top && h.Z > z0 + high - 4 - 2.4 * Math.Abs(Math.Sin(h.U * .36)) ? new Ink(R.Wash, h.L + .14) : null));
            int n = (int)(r * .75);
            for (int i = 0; i < n; i++) { double a = i * 2 * Math.PI / n; Rose(p, cx + r * Math.Cos(a), cd + r * Math.Sin(a), z0 + 1.6, 2.2, R.Pink); }
            z += high;
        }
        z += 4;
        p.Box(cx - 5.5, cx - 1, cd - 2, cd + 2, z, z + 11, Plain(R.Black, .1)); p.Lathe(cx + 3.4, cd, z, z + 11, h => 4.4 - (h - z) * .28, Plain(R.Wash, .1));
        foreach (double x in new[] { cx - 3.2, cx + 3.4 }) p.Ball(x, cd, z + 13, 2.8, 2.8, 2.8, Plain(R.Skin, .06));
    }

    static void Banquet(Pic p)
    {
        p.Box(3, 157, 0, 34, 0, 29, White.With(h =>
        {
            if (!h.Front) return null;
            double u = (h.X - 6) % 22 - 11;
            return h.X > 6 && h.Up > 13 && h.Up < 23 && Math.Abs(u) < (h.Up - 13) ? new Ink(R.Pink, h.L + .06) : h.Up is > 23 and < 24.4 ? new(R.Wash, .3) : null;
        }));
        foreach (var (x, c) in new[] { (20.0, R.Terra), (50, R.Tree), (108, R.Sun), (138, R.Pink) }) { p.Cyl(x, 16, 9.5, 29, 30.4, Plain(R.Wash, .14)); p.Cyl(x, 16, 7, 30.4, 30.8, Plain(R.Wash, 0)); p.Ball(x, 16, 32, 4.4, 4, 3.6, Plain(c, .08)); p.Cyl(x + 13, 22, 1.8, 29, 35, Plain(R.Azure, .2)); }
        p.Lathe(79, 18, 29, 40, z => 3.6 + (z - 29) * .14, Plain(R.Azure, .12));
        for (int i = 0; i < 7; i++) { double a = i * .9; Rose(p, 79 + (i == 6 ? 0 : 5) * Math.Cos(a), 18 + (i == 6 ? 0 : 4) * Math.Sin(a), i == 6 ? 46 : 43, 3.2, i % 3 == 1 ? R.Wash : R.Pink); }
    }

    static void Arch(Pic p)
    {
        foreach (double x in new[] { 15.0, 112 }) { p.Box(x - 10, x + 10, 0, 18, 0, 8, Plain(R.Wash, .02)); p.Cyl(x, 9, 4.6, 8, 82, White); }
        int n = 0;
        void Bunch(double x, double d, double z)
        {
            p.Ball(x, d, z, 6.4, 6, 6, Leaves(R.Tree)); n++;
            Rose(p, x + n % 3 * 2 - 2, d - 5, z + n % 2 * 2, 3, n % 3 == 1 ? R.Wash : R.Pink);
        }
        for (int i = 0; i < 25; i++) { double a = i / 24.0 * Math.PI; Bunch(63.5 - 48.5 * Math.Cos(a), 9, 82 + 42 * Math.Sin(a)); }
        foreach (double x in new[] { 15.0, 112 }) for (int k = 0; k < 6; k++) Bunch(x + 3 * Math.Sin(k * 1.3), 7, 28 + k * 9);
        foreach (double x in new[] { 57.0, 70 }) p.Lathe(x, 1, 108, 118, z => 5.6 - (z - 108) * .36, Plain(R.Sun, .1));
    }

    static void Stone(Pic p, bool lit)
    {
        p.Add(5, 27, 2, 13, 0, 54, Plain(R.Cob, -.04, .1).With(h =>
        {
            if (!h.Front) return null;
            double q = Far(h.X - 16, h.Up - 28);
            return q < 3 || q > 4.8 && q < 7.4 ? new Ink(lit ? R.Sun : R.Black, lit ? .84 : .26) : null;
        }), (x, _, z) => z < 43 || Far(x - 16, z - 43) < 11);
        p.Ball(6, 3, 0, 5, 3.4, 4, Plain(R.Cob, -.08)); p.Ball(26, 3, 0, 4, 3, 3, Plain(R.Cob, -.08));
        if (lit) p.Over.Add(q => q.Glow(16, q.Row(2, 0) - 28, 15, "ffe070", .35));
    }

    public static void All(Dictionary<string, Action<Pic, Func<string, Old>>> o)
    {
        o["white house"] = (p, a) => House(p, R.Azul, false);
        o["dome house"] = (p, a) => House(p, R.Terra, true);
        o["chapel"] = (p, a) => Chapel(p, a("chapel"));
        o["bell tower"] = (p, a) => Tower(p, a("bell tower"));
        o["mooring post"] = (p, a) => p.Lathe(15.5, 9, 0, 50, z => z > 44 ? 7 : 5.6, Planks(R.Wood, 4, true).With(When(h => !h.Top && (h.Z is > 26 and < 30 || h.Z is > 32 and < 36), R.Sand, .1)));
        o["rowboat"] = (p, a) => Boat(p);
        o["parasol"] = (p, a) => Parasol(p);
        o["amphora"] = (p, a) =>
        {
            p.Lathe(15.5, 7, 0, 20, z => z < 13 ? 3.4 + 5 * Math.Sin(Math.Min(1, z / 12.5) * 2.5) : z < 17.4 ? 3 : 4.4, Plain(R.Terra, .04, .04).With(When(h => h.Z is > 7 and < 9.6, R.Azul, .08), When(h => h.Top && h.Z > 18 && Far(h.X - 15.5, h.D - 7) < 3, R.Terra, -.5)));
            foreach (int s in new[] { -1, 1 }) { p.Rod((15.5 + s * 3, 7, 17.4), (15.5 + s * 7.5, 7, 15), 1, Plain(R.Terra, .1)); p.Rod((15.5 + s * 7.5, 7, 15), (15.5 + s * 7, 7, 10), 1, Plain(R.Terra, .06)); }
        };
        o["fruit stall"] = (p, a) => CityProps.Stall(p, R.Terra, 5, R.Wash, R.Wood, new[] { R.Terra, R.Sun, R.Tree, R.Pink });
        o["fountain"] = (p, a) => CityProps.Fountain(p, R.Sea, R.Cob, R.Wash);
        o["low wall"] = (p, a) => { p.Box(-3, 99, 1, 11, -4, 16, Washed(2)); p.Box(-3, 99, 0, 12, 16, 19, Plain(R.Wash, .05, .04)); };
        o["rose hedge"] = (p, a) =>
        {
            p.Box(-3, 99, 1, 13, -4, 14, Leaves(R.Tree, -.04));
            for (int i = 0; i < 15; i++) p.Ball(-1 + i * 7, 7 + i % 2 * 3, 12, 6, 6, 6, Leaves(R.Tree, .02));
            for (int i = 0; i < 16; i++) Rose(p, 3 + i * 6.1, 1 + i * 5 % 9, i % 3 == 0 ? 8 : 16, 2.5, new[] { R.Pink, R.Dream, R.Wash }[i % 3]);
        };
        o["wedding arch"] = (p, a) => Arch(p);
        o["altar"] = (p, a) =>
        {
            p.Box(5, 91, 3, 24, 0, 27, White.With(TallWindow(14, 4, 11, 15, R.Sun, R.Wash, 1), TallWindow(71, 4, 11, 15, R.Sun, R.Wash, 1))); p.Box(2, 94, 0, 27, 27, 31, Plain(R.Wash, .05));
            foreach (var (d0, d1, z0, z1) in new[] { (-1.4, 28.0, 31.0, 32.2), (-1.4, 0, 3, 32) }) p.Box(37, 59, d0, d1, z0, z1, Plain(R.Pink, .04).With(When(h => h.Front && h.Up < 6, R.Sun, .1)));
            CityProps.Candle(p, 14, 14, 31, 8); CityProps.Candle(p, 82, 14, 31, 8);
            for (int i = 0; i < 5; i++) Rose(p, 40 + i * 4, 16 + i % 2 * 3, 35, 3, i % 2 == 0 ? R.Pink : R.Wash);
        };
        o["pew"] = (p, a) =>
        {
            p.Box(3, 93, 4, 26, 12, 16, Planks(R.Wood, 6, false, .08)); p.Box(3, 93, 0, 4, 3, 32, Planks(R.Wood, 8)); p.Box(2, 94, -1, 5, 31, 34, Plain(R.Wood, .1));
            foreach (double x in new[] { 0.0, 90 }) p.Add(x, x + 6, -1, 28, 0, 37, Plain(R.Wood, .04, .05), (_, d, z) => z < (d < 6 ? 37 : 23));
            p.Box(46.4, 49.4, -2, -.6, 10, 26, Gold); p.Ball(48, -2, 27, 5.6, 3, 5, Plain(R.Wash, .1)); Rose(p, 48, -5, 28, 3.2, R.Pink);
        };
        o["wedding cake"] = (p, a) => Cake(p);
        o["banquet table"] = (p, a) => Banquet(p);
        o["banquet chair"] = (p, a) =>
        {
            foreach (var (x, d) in new[] { (7.0, 2.0), (24, 2), (7, 18), (24, 18) }) p.Rod((x, d, 0), (x, d, 16), 1.5, Plain(R.Wash, .04));
            p.Box(5, 27, 0, 20, 15, 19, White); p.Box(7, 25, 1, 17, 19, 21.4, Plain(R.Pink, .08));
            p.Add(5, 27, 17, 21, 18, 50, White.With(When(h => h.Front && h.X > 9 && h.X < 23 && h.Z > 23 && h.Z < 44, R.Pink, .06)), (x, _, z) => z < 44 + 5 * Math.Sqrt(Math.Max(0, 1 - Math.Pow((x - 16) / 11, 2)))); Rose(p, 16, 16, 49, 3.6, R.Pink);
        };
        o["lantern string"] = (p, a) =>
        {
            double Z(double x) => 58 - 15 * Math.Sin((x - 6) / 116 * Math.PI);
            foreach (double x in new[] { 6.0, 122 }) { p.Cyl(x, 6, 4, 0, 3, Wood); p.Rod((x, 6, 0), (x, 6, 60), 2.2, Wood); }
            for (int i = 0; i < 20; i++) { double u = 6 + i * 5.8, v = u + 5.8; p.Rod((u, 6, Z(u)), (v, 6, Z(v)), .9, Plain(R.DarkWood)).Casts = false; }
            for (int i = 0; i < 6; i++)
            {
                double x = 16 + i * 19.2, z = Z(x) - 8; var c = new[] { R.Sun, R.Pink, R.Azul }[i % 3];
                p.Ball(x, 6, z, 6.4, 6, 6.2, Plain(c, .16).With(When(h => (int)(h.Z + 40) % 4 == 0, c, .02))); p.Cyl(x, 6, 2.4, z + 5, z + 7.4, Plain(R.DarkWood));
                p.Over.Add(q => q.Glow(x, q.Row(6, z), 11, "ffe8a0", .16));
            }
        };
        o["guitar on a stand"] = (p, a) =>
        {
            p.Rod((6, 2, 0), (15.5, 9, 20), 1.4, Wood); p.Rod((26, 2, 0), (15.5, 9, 20), 1.4, Wood); p.Rod((16, 20, 0), (16, 10, 24), 1.4, Wood);
            p.Cut(a("guitar on a stand"), 5, 1, 22, 48, 5, 8, 5, 10);
        };
        o["double bed"] = (p, a) =>
        {
            p.Box(3, 93, 80, 86, 0, 24, Planks(R.Wood, 6, true)); p.Box(2, 94, 79, 87, 23, 26, Plain(R.Wood, .1)); p.Box(3, 93, 0, 5, 0, 14, Planks(R.Wood, 6, true)); p.Box(2, 94, -1, 6, 14, 17, Plain(R.Wood, .1));
            p.Box(5, 91, 4, 82, 0, 8, Wood); p.Box(7, 89, 5, 80, 8, 13, White);
            foreach (double x in new[] { 28.0, 68 }) p.Ball(x, 69, 14, 17, 8.5, 5, Plain(R.Wash, .08));
            p.Add(5, 91, 5, 58, 6, 18, Plain(R.Azul, .02, .07).With(When(h => h.D > 49, R.Wash, .06), When(h => h.D is > 46 and < 47.4, R.Azul, .2)), (x, _, z) => z < 12 + 5 * Math.Pow(Math.Max(0, 1 - Math.Pow((x - 48) / 43.2, 4)), .5));
        };
        o["five-day sundial"] = (p, a) =>
        {
            double cx = 31.5, cd = 27;
            p.Cyl(cx, cd, 27, 0, 4, Plain(R.Cob, -.02, .06)); p.Cyl(cx, cd, 24, 4, 14, Plain(R.Cob, .02, .07).With(When(h => h.Top && Far(h.X - cx, h.D - cd) < 21, R.Wash, 0),
                h => { if (!h.Top) return null; for (int k = 0; k < 5; k++) if (Far(h.X - cx - 16 * Math.Sin(k * 1.2566), h.D - cd - 16 * Math.Cos(k * 1.2566)) < 2.8) return new(k == 0 ? R.Pink : R.Azul, .5); return null; }));
            p.Add(cx - 13, cx + 13, cd - 6, cd + 8, 14, 35, Plain(R.Sun, .08), (x, d, z) => { double u = (x - cx + 12) / 24; return Math.Abs(d - cd - 5 + 9 * u) < 1.6 && z - 14 < 20 * u && u < 1; });
        };
        o["day stone unlit"] = (p, a) => Stone(p, false);
        o["day stone lit"] = (p, a) => Stone(p, true);
        o["melting clock"] = (p, a) =>
        {
            p.Box(4, 60, 3, 28, 0, 17, Planks(R.Wood, 7)); p.Box(2, 62, 1, 30, 17, 20, Plain(R.Wood, .08, .05));
            p.Add(10, 46, 6, 11, 20, 56, Plain(R.Sun, .06).With(h =>
            {
                double x = h.X - 28, z = h.Z - 38;
                if (!h.Front || Far(x / 14.5, z / 15) > 1) return null;
                return Math.Abs(x) < 1.1 && z > 0 && z < 10 || z < 0 && z > -11 && Math.Abs(x + z * .7) < 1.2 ? new Ink(R.Black, .2) : new(R.Wash, .74);
            }), (x, _, z) => Far((x - 28) / 17.5, (z - 38) / 18) < 1);
            // running off the edge
            p.Add(29, 47, 1, 11, 18.6, 23, Plain(R.Sun, .08), (x, d, _) => Math.Abs(x - 38) < 8 - (d < 5 ? 1 : 0)); p.Add(31, 45, -1.6, 1.4, 5, 22, Plain(R.Sun, .06).With(When(h => Math.Abs(h.X - 38) < 3.4 && h.Z > 9, R.Wash, .12)), (x, _, z) => Math.Abs(x - 38) < 4 + 2.6 * Math.Sin(z * .3) * .5 + (z < 9 ? 1.5 : 0));
        };
        o["staring flower"] = (p, a) =>
        {
            double cz = 48;
            p.Rod((15.5, 9, 0), (15.5, 9, cz - 6), 2, Plain(R.Tree, .02)); p.Ball(8, 7, 12, 7.4, 4, 2.6, Leaves(R.Tree, .06)); p.Ball(23.5, 7, 19, 7.4, 4, 2.6, Leaves(R.Tree, .06));
            for (int k = 0; k < 8; k++) p.Ball(15.5 + 9.4 * Math.Cos(k * Math.PI / 4), 9, cz + 10 * Math.Sin(k * Math.PI / 4), 5.4, 3.4, 5.6, Plain(R.Dream, 0));
            p.Ball(15.5, 6, cz, 7.6, 5, 7.6, Plain(R.Wash, .08).With(h => { double q = Far(h.X - 16, h.Z - cz + 1.4); return h.ND > -.2 ? null : q < 1.7 ? new(R.Black, .08) : q < 4 ? new Ink(R.Azul, .6) : null; }));
        };
        o["dream mushroom"] = (p, a) =>
        {
            p.Lathe(15.5, 13, 0, 26, z => 5.4 - Math.Sin(z / 26 * Math.PI) * 1.2, Plain(R.Wash, -.04, .05));
            p.Add(1, 30, -1, 27, 22, 44, Plain(R.Dream, -.1).With(h => { foreach (var (x, d, z, r) in new[] { (8.0, 5.0, 31.0, 4.0), (20, 1, 28, 3.4), (17, 11, 43, 4.6), (27, 7, 33, 3.4), (4, 15, 33, 3.2), (12, 0, 25, 2.6) }) if (Far(Far(h.X - x, h.D - d), h.Z - z) < r) return new Ink(R.Wash, h.L + .1); return null; }),
                (x, d, z) => Far(Far(x - 15.5, d - 13) / 14, (z - 24) / 19) < 1 && z > 24 - 1.4).Faces = (x, d, z) => ((x - 15.5) / 196, (d - 13) / 196, (z - 24) / 361);
        };
        o["barrel"] = (p, a) => CityProps.Barrel(p, 15.5, 11, 10.5, 14, R.Wood, R.Steel);
        o["crate"] = (p, a) => CityProps.Crate(p, 3, 28, 1, 17, 0, 15, R.Wood);
    }
}
