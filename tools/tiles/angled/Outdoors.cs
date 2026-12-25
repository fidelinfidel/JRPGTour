using System;
using System.Collections.Generic;
using Godot;
using static JRPGTour.AngledTiles.Mats;
using R = JRPGTour.AngledTiles.Ramps;

namespace JRPGTour.AngledTiles;

/// <summary>The camp, and the trees of the other areas.</summary>
public static class Outdoors
{
    /// <summary>A fir: skirts of ragged branches over a trunk, each narrower than the one below.</summary>
    static void Fir(Pic p, double cx, double cd, double r, double skirt, double top, int tiers, Color[] leaf)
    {
        p.Cyl(cx, cd, 4.5, 0, skirt + 12, Planks(R.Wood, 3, true, -.02));
        double step = (top - skirt) / (tiers + .7);
        for (int i = 0; i < tiers; i++)
        {
            double z0 = skirt + i * step, z1 = i == tiers - 1 ? top : z0 + step * 1.75, big = r * (1 - i / (tiers + .55)); int k = i;
            p.Add(cx - big - 2, cx + big + 2, cd - big - 2, cd + big + 2, z0 - 4, z1, (in Hit h) =>
            {
                double a = Math.Atan2(h.X - cx, h.D - cd), q = Math.Sqrt((h.X - cx) * (h.X - cx) + (h.D - cd) * (h.D - cd)) / big;
                return new(leaf, h.L + .03 + .13 * Math.Sin(a * (16 - k * 2) + k * 2.1 + q * 1.5) * q + .08 * Noise(h.X, h.Z - h.D, 3, 6 + k) + (q > .8 ? .07 : -.03));
            }, (x, d, z) =>
            {
                double a = Math.Atan2(x - cx, d - cd), q = Math.Sqrt((x - cx) * (x - cx) + (d - cd) * (d - cd)), t = (z - z0) / (z1 - z0);
                double edge = big * (.9 + .1 * Math.Sin(a * (16 - k * 2) + k * 2.1));
                return q < edge * (1 - Math.Max(0, t)) && z > z0 - 4 * q / big;         // tips hang a little
            });
        }
    }

    static void Leafy(Pic p, double cx, double cd, double r, double z, double trunk, Color[] leaf, int seed)
    {
        p.Lathe(cx, cd, 0, z, h => trunk + Math.Max(0, 5 - h) * .6, Planks(R.Wood, 3, true, -.02));
        p.Ball(cx, cd, z + r * .5, r * .7, r * .7, r * .62, Leaves(leaf, -.06));
        for (int i = 0; i < 26; i++)
        {
            double a = i * 2.4 + seed, q = r * .62 * Math.Sqrt((i + .5) / 26) * 1.12, s = r * (.27 + .08 * Hash(i, seed));
            p.Ball(cx + Math.Cos(a) * q * 1.1, cd + Math.Sin(a) * q, z + r * (.95 - .55 * q / r * 1.6) , s, s, s * .85, Leaves(leaf, .02));
        }
    }

    static void Log(Pic p, (double X, double D, double Z) a, (double X, double D, double Z) b, double r, double add = 0)
    {
        double vx = b.X - a.X, vd = b.D - a.D, len = vx * vx + vd * vd;
        double T(double x, double d) => ((x - a.X) * vx + (d - a.D) * vd) / len;
        double Q(double x, double d, double z) { double t = T(x, d), m = x - a.X - t * vx, n = d - a.D - t * vd; return Math.Sqrt(m * m + n * n + (z - a.Z) * (z - a.Z)); }
        p.Add(Math.Min(a.X, b.X) - r, Math.Max(a.X, b.X) + r, Math.Min(a.D, b.D) - r, Math.Max(a.D, b.D) + r, a.Z - r, a.Z + r, (in Hit h) =>
        {
            double t = T(h.X, h.D), q = Q(h.X, h.D, h.Z);
            if (t > .985 && q < r - .6) return new(R.Wood, Math.Abs(q - r * .55) < .7 ? .5 : .84);
            double u = Math.Atan2(h.Z - a.Z, a.D - h.D + t * vd) * r;
            return new(R.Wood, h.L + add - .12 + .24 * h.NZ + (Noise(t * 40, u * 2, 3, 5) > .45 ? -.18 : 0) + .05 * Noise(t * 60, u * 3, 4, 2));
        }, (x, d, z) => { double t = T(x, d); return t >= 0 && t <= 1 && Q(x, d, z) <= r; });
    }

    static void Tent(Pic p)
    {
        double c = 63.5, half = 54, top = 70, d0 = 6, d1 = 66;
        double Over(double x) => top * (1 - Math.Abs(x - c) / half);
        var seam = Plain(R.CampCloth, .1);
        p.Add(c - half, c + half, d0, d1, 0, top, (in Hit h) =>
        {
            double a = Math.Abs(h.X - c), edge = Over(h.X) - h.Z;
            if (edge > 4 && h.D > d0 + 6 && h.D < d0 + 26 && h.Z < 3) return new(R.CampCloth, .3);
            if (edge > 4 && h.D > d0 + 2 && h.D < d0 + 34 && a < 27) return new(R.Pot, .12 + h.Z * .001);
            if (h.D < d0 + 2)
            {
                if (edge < 5) return seam(h);
                double flap = 25 * (1 - h.Z / 56);
                if (h.Z < 56 && a < flap + 9) return new(R.Canvas, (h.X < c ? .84 : .56) + .05 * Math.Sin(h.X + h.Z * .2));   // tied back
                return new(R.Canvas, h.L + .12 + .05 * Math.Sin(h.X * .5 + h.Z * .1));
            }
            if (Math.Abs(h.D - d0) < 4 || h.D > d1 - 3) return seam(h);
            return new(R.Canvas, h.L + .06 + .05 * Math.Sin(h.D * .42 + a * .05) + .04 * Noise(h.D, a, 8, 3) - (Math.Abs(h.D - 36) < 1 ? .16 : 0));
        }, (x, d, z) => z <= Over(x) && !(d < d0 + 30 && z < 56 && z > 1 && Math.Abs(x - c) < 25 * (1 - z / 56)));
        p.Add(c - 4, c + 4, d0 - 2, d1 + 2, top - 5, top + 1, Plain(R.Canvas, .16), (x, _, z) => z < top + 1 - Math.Abs(x - c) * 1.2);
        p.Rod((c, d1 - 4, top - 4), (c, d1 - 4, 86), 1.6, Plain(R.Wood, .1));
        double wave = Pic.Beat();
        p.Add(c + 1, c + 22, d1 - 6, d1 - 2, 72, 88, Plain(R.CampCloth, .1), (x, _, z) => Math.Abs(z - 80 - wave * (x - c) * .09) < 6.5 * (1 - (x - c - 1) / 21));
        foreach (int s in new[] { -1, 1 }) foreach (double d in new[] { 10.0, 58 }) { p.Rod((c + s * 30, d, 32), (c + s * 60, d - 5, 1), .6, Plain(R.Canvas, .1)).Casts = false; p.Rod((c + s * 60, d - 5, 0), (c + s * 61, d - 5, 6), 1.6, Plain(R.Wood)); }
    }

    static void Campfire(Pic p)
    {
        double cx = 31, cd = 28;
        for (int i = 0; i < 12; i++) { double a = i / 12.0 * 6.283; p.Ball(cx + 22 * Math.Cos(a), cd + 20 * Math.Sin(a), 3, 6, 5, 5.5, Plain(R.Rock, 0, .06)); }
        p.Add(cx - 18, cx + 18, cd - 16, cd + 16, 0, 1.5, Plain(R.Pot, -.2), (x, d, _) => Math.Pow((x - cx) / 18, 2) + Math.Pow((d - cd) / 16, 2) < 1).Outlined = false;
        foreach (double a in new[] { .4, 1.5, 2.6 }) p.Rod((cx - 14 * Math.Cos(a), cd - 11 * Math.Sin(a), 3), (cx + 14 * Math.Cos(a), cd + 11 * Math.Sin(a), 5), 2.8, Plain(R.Wood));
        var back = (cx + 1.0, cd + 24.0, 0.0);
        foreach (var foot in new[] { (cx - 26.0, cd - 13.0, 0.0), (cx + 26, cd - 13, 0), back }) p.Rod(foot, (cx, cd, 72), 1.8, Plain(R.Wood, .04)).Casts = false;
        foreach (var (x, d) in new[] { (-4.0, -2.0), (4, -2), (0, 4) }) p.Rod((cx, cd, 71), (cx + x, cd + d, 77), 1.6, Plain(R.Wood, .08));
        p.Rod((cx, cd, 48), (cx, cd, 71), .7, Plain(R.Pot, .3));
        p.Lathe(cx, cd, 30, 48, z => 13 * Math.Sqrt(Math.Max(0, 1 - Math.Pow((z - 41) / 11.5, 2))), Plain(R.Pot, .06)); p.Cyl(cx, cd, 11.8, 47, 49.5, Plain(R.Pot, .2)); p.Cyl(cx, cd, 9, 49.4, 50.2, Plain(R.CampCloth, .06));
        p.Over.Add(q =>
        {
            q.Flame(23, 67, 1); q.Flame(39, 67, 1); q.Flame(31, 71, 1.5);
            for (int k = 0; k < 2; k++) { double y = 18 - (k * 9 + 5 * Pic.Frame) % 18; q.Oval(26 + 9 * k + 1.6 * Pic.Beat(k), y, 2.4, 2, new Color("f4f0e8"), .5); }
            // the light on the ground round it, the same as the loose pieces of it that maps lay beside the fire
            double rad = 78 + 3 * Pic.Beat();
            for (int y = 0; y < q.H; y++) for (int x = 0; x < q.W; x++)
            {
                var top = q.Px[y * q.W + x]; q.Px[y * q.W + x] = default;
                double r = Math.Sqrt((x - 31) * (x - 31) + (y - 63) * (y - 63)) / rad;
                for (int i = 0; i < 3; i++) if (r <= new[] { 1, .72, .45 }[i]) q.Put(x, y, new Color("ffb050"), .22 * (.3 + .2 * i));
                q.Put(x, y, top, top.A);
            }
        });
    }

    public static void All(string area, Dictionary<string, Action<Pic, Func<string, Old>>> o)
    {
        if (area == "suburb")
        {
            o["big tree"] = (p, a) => Leafy(p, 47, 26, 42, 40, 6, R.Tree, 2);
            o["tree"] = (p, a) => Leafy(p, 31, 20, 29, 30, 4.5, R.Tree, 5);
            o["pine"] = (p, a) => Fir(p, 31, 16, 26, 22, 88, 4, R.Pine);
            return;
        }
        if (area == "island")
        {
            o["palm tree"] = (p, a) =>
            {
                for (int i = 0; i < 26; i++) { double t = i / 26.0; p.Cyl(40 + 9 * t * t, 22, 5 - 1.6 * t + (i % 2) * .8, t * 66, (t + .045) * 66, Plain(R.Wood, .02 + (i % 2) * .08)).Outlined = true; }
                for (int i = 0; i < 9; i++)
                {
                    double an = i / 9.0 * 6.283 + .3, c = Math.Cos(an), s = Math.Sin(an);
                    p.Add(1, 95, -24, 68, 32, 84, Leaves(R.Tree, .04), (x, d, z) =>
                    {
                        double u = (x - 49) * c + (d - 22) * s, v = -(x - 49) * s + (d - 22) * c, t = u / 37;
                        if (t < 0 || t > 1) return false;
                        double rib = 65 + 26 * t - 44 * t * t - Math.Abs(v) * .5;
                        return Math.Abs(v) < 8.5 * Math.Sin(Math.PI * Math.Min(1, t * .85 + .12)) * (.75 + .25 * Math.Sin(u * 1.3)) && z < rib && z > rib - 3.5;
                    });
                }
                foreach (var (x, d) in new[] { (44.0, 17.0), (53, 16), (49, 26) }) p.Ball(x, d, 62, 4.6, 4.6, 4.8, Plain(R.Wood, -.04));
            };
            return;
        }
        o["tall pine"] = (p, a) => Fir(p, 31, 17, 27, 22, 124, 6, R.Pine);
        o["pine"] = (p, a) => Fir(p, 31, 16, 26, 20, 88, 4, R.Leaf);
        o["bush"] = (p, a) =>
        {
            for (int i = 0; i < 22; i++)
            {
                double an = i * 2.4, q = Math.Sqrt((i + .5) / 22), z = 3 + 8 * (1 - q * q), r = 4.2 + 1.2 * Hash(i, 3);
                p.Ball(15.5 + Math.Cos(an) * q * 9.5, 11 + Math.Sin(an) * q * 7, z, r, r, r * .9, Leaves(R.Leaf, .02 + .08 * (Hash(i, 8) - .5)));
            }
        };
        o["rocks"] = (p, a) => { p.Ball(20, 12, 5, 10.5, 9, 9.5, Plain(R.Rock, 0, .1)); p.Ball(8, 6.5, 3, 7, 5.5, 6, Plain(R.Rock, .02, .1)); p.Ball(26, 4, 1, 3.6, 3, 3.4, Plain(R.Rock, .04)); };
        o["stump"] = (p, a) => p.Lathe(15.5, 12, 0, 13, z => 9.6 + Math.Max(0, 4 - z) * .45, Planks(R.Wood, 3, true, -.04).With(When(h => h.Top, (in Hit h) => { double q = Math.Sqrt(Math.Pow(h.X - 15.5, 2) + Math.Pow(h.D - 12, 2)); return new(R.Wood, q > 8.4 ? .4 : (int)(q + .4) % 3 == 0 ? .58 : .84); })));
        o["log seat"] = (p, a) => { Log(p, (5, 14, 6.5), (56, 9, 6.5), 6.5); p.Over.Add(q => { double y = q.Row(9, 6.5); q.Oval(55.5, y, 3.6, 7.6, new Color("3a2014")); q.Oval(55.5, y, 2.6, 6.6, R.At(R.Wood, .84)); q.Oval(55.5, y, 1.6, 4.2, R.At(R.Wood, .55)); q.Oval(55.5, y, 1, 2.8, R.At(R.Wood, .84)); }); };
        o["tent"] = (p, a) => Tent(p);
        o["campfire"] = (p, a) => Campfire(p);
        o["firewood"] = (p, a) => { for (int j = 0; j < 3; j++) for (int i = 0; i < 4 - j; i++) { double x = 9.5 + j * 7 + i * 14.5, z = 7 + j * 11.5; Log(p, (x, 28, z), (x, 1, z), 7, (Hash(i, j) - .5) * .08); } };
        o["barrel"] = (p, a) => CityProps.Barrel(p, 15.5, 11, 10.5, 14, R.Wood, R.Steel);
        o["crate"] = (p, a) => CityProps.Crate(p, 3, 28, 1, 17, 0, 15, R.Wood);
        o["worktop"] = (p, a) =>
        {
            CityProps.Crate(p, 5, 24, 3, 25, 0, 20, R.Wood); CityProps.Crate(p, 40, 59, 3, 25, 0, 20, R.Wood);
            p.Box(0, 64, 0, 29, 20, 24, Planks(R.Wood, 8, false, .06)); p.Box(5, 28, 6, 20, 24, 25.4, Plain(R.Canvas, .1)); p.Ball(12, 13, 28, 4, 4, 3.4, Plain(R.Red, .1)); p.Box(17, 26, 9, 11, 25.4, 26.6, Plain(R.Steel, .3));
            foreach (var (x, c) in new[] { (37.0, R.Red), (46, R.Yellow), (55, R.Green) }) { p.Cyl(x, 19, 3.8, 24, 33, Plain(c, .08)); p.Cyl(x, 19, 3.8, 33, 35.5, Plain(R.Steel, .1)); }
        };
        o["lantern"] = (p, a) =>
        {
            p.Rod((13, 8, 0), (13, 8, 46), 2.2, Plain(R.Wood, .02)); p.Rod((13, 8, 43), (23, 4, 46), 1.5, Plain(R.Wood, .06)); p.Rod((22, 4, 38), (22, 4, 46), .7, Plain(R.Pot, .3));
            p.Cyl(22, 4, 4.6, 26, 28, Plain(R.Pot, .2)); p.Cyl(22, 4, 3.8, 28, 35, (in Hit h) => new(null, 0, new Color(Math.Abs(h.X - 22) < 1.6 ? "fff0b0" : "ffd070"))); p.Lathe(22, 4, 35, 40, z => 5 - (z - 35) * .7, Plain(R.Pot, .2));
            p.Over.Add(q => q.Glow(22, q.Row(4, 31), 14 + Pic.Beat(1), "ffc860", .25));
        };
        o["backpack"] = (p, a) =>
        {
            p.Add(5, 26, 4, 16, 0, 17, Plain(R.Green, -.02, .05), (x, d, z) => Math.Pow((x - 15.5) / 10.5, 4) + Math.Pow((d - 10) / 6.4, 4) + Math.Pow((z - 6) / 8.6, 4) < 1);
            p.Ball(15.5, 4, 5, 7, 3.4, 5, Plain(R.Green, .04)); p.LyingX(4, 27, 8, 15.5, _ => 3.8, Plain(R.CampCloth, .08)); foreach (double x in new[] { 9.0, 20 }) p.LyingX(x, x + 2, 8, 15.5, _ => 4.3, Plain(R.Wood, .1));
        };
    }
}
