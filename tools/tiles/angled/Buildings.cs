using System;
using System.Collections.Generic;
using Godot;
using static JRPGTour.AngledTiles.Mats;
using R = JRPGTour.AngledTiles.Ramps;

namespace JRPGTour.AngledTiles;

/// <summary>Parts of houses, and the city's buildings. Doors stand on the same tile as in the flat pictures, since maps lead there.</summary>
public static class Buildings
{
    static readonly Mat Chimney = Bricks(R.Brick);

    // ---------------------------------------------------------------- parts

    /// <summary>Walls under a pitched roof. The ridge runs across, or away from the viewer (away), which shows a gable.</summary>
    public static void Gabled(Pic p, double x0, double x1, double d0, double d1, double wall, double rise, bool away, Mat walls, Color[] roof, double over = 6, Color[]? trim = null, bool grooved = false)
    {
        trim ??= R.Beam;
        double mx = (x0 + x1) / 2, hx = (x1 - x0) / 2, md = (d0 + d1) / 2, hd = (d1 - d0) / 2;
        double Roof(double x, double d) => wall + rise * (1 - (away ? Math.Abs(x - mx) / hx : Math.Abs(d - md) / hd));
        p.Add(x0, x1, d0, d1, 0, wall + rise, walls, (x, d, z) => z <= Roof(x, d));
        double back = away ? 0 : over;
        p.Add(x0 - over, x1 + over, d0 - over, d1 + back, wall - rise * over / (away ? hx : hd), wall + rise + 4, (in Hit h) =>
        {
            double v = -(h.D * Pic.KD + h.Z * Pic.KZ);
            if (away)
            {
                bool left = h.X < mx; double run = Math.Abs(h.X - mx);
                if (run < 1.6) return new(roof, .92);
                if (h.D < d0 - over + 3.4) return new(trim, left ? .8 : .48);
                return new(roof, (left ? .69 : .36) + (grooved ? .16 * Math.Cos(h.D * 1.25) : Slates(h.D * Pic.KD, run * 1.15)));
            }
            if (Math.Abs(h.D - md) < 2.2) return new(roof, .86);
            if (h.D < d0 - over + 1.8) return new(trim, .62);
            if (h.X < x0 - over + 4) return new(roof, .8);
            if (h.X > x1 + over - 4) return new(roof, .26);
            return new(roof, (h.D < md ? .6 : .3) + (grooved ? .16 * Math.Cos(h.X * 1.25) : Slates(h.X, v)));
        }, (x, d, z) => { double r = Roof(x, d); return z > r && z <= r + 4; });
    }

    /// <summary>A roof that slopes on all four sides up to a ridge or a point.</summary>
    public static void Hipped(Pic p, double x0, double x1, double d0, double d1, double z0, double rise, double run, Color[] roof, Color[] trim)
    {
        double Side(double x, double d) => Math.Min(Math.Min(x - x0, x1 - x), Math.Min(d - d0, d1 - d));
        p.Add(x0, x1, d0, d1, z0 - 1, z0 + rise + 4, (in Hit h) =>
        {
            double a = h.X - x0, b = x1 - h.X, c = h.D - d0, e = d1 - h.D, m = Side(h.X, h.D);
            if (h.Z < z0 + 4 && m < 2.5) return new(trim, h.Front ? .55 : .8);
            if (m >= run - 1.5 || Math.Abs(a - c) < 1.6 && a < run && c < run || Math.Abs(b - c) < 1.6 && b < run && c < run) return new(roof, .88);
            if (m == c) return new(roof, .6 + Slates(h.X, -(h.D * Pic.KD + h.Z * Pic.KZ)));
            if (m == e) return new(roof, .28 + Slates(h.X, h.D));
            return m == a ? new(roof, .72 + Slates(h.D * Pic.KD, a)) : new(roof, .34 + Slates(h.D * Pic.KD, b));
        }, (x, d, z) => z <= z0 + 3 + rise * Math.Min(1, Side(x, d) / run));
    }

    public static void Stack(Pic p, double x, double d, double w, double z0, double z1, double deep = 9)
    {
        p.Box(x, x + w, d, d + deep, z0, z1 - 5, Chimney);
        p.Box(x - 2, x + w + 2, d - 2, d + deep + 2, z1 - 5, z1, Plain(R.Stone).With(When(h => h.Top && h.X > x + 2 && h.X < x + w - 2 && h.D > d + 1.5 && h.D < d + deep - 1.5, (in Hit h) => new(R.Black, .06))));
    }

    static void Dormer(Pic p, double cx, double d0, double d1, double wall, Color[] roof, Mat walls, bool lit)
    {
        wall += 7; double up = wall * Pic.KZ;
        Gabled(p, cx - 10, cx + 10, d0 - 3, d1, wall, 11, true, walls.With(Window(cx - 5, up - 11, lit, 10, 10)), roof, 2);
    }

    /// <summary>Plaster in a timber frame over a rough stone foot. rails: heights of the cross beams.</summary>
    static Mat Timber(double x0, double x1, double wall, Color[] plaster, params double[] rails) => (in Hit h) =>
    {
        if (h.Up < 12) return Stones(R.Stone)(h);
        if (h.Front)
        {
            double n = Math.Max(2, Math.Floor((x1 - x0) / 30)), step = (x1 - x0 - 5) / n, k = (h.X - x0) % step;
            if (h.Up < 16 || Math.Abs(h.Z - wall) < 2.6) return new(R.Beam, h.Up < 13 ? .75 : .58);
            foreach (double r in rails) if (Math.Abs(h.Up - r) < 2.5) return new(R.Beam, h.Up > r + 1.4 ? .75 : .55);
            if (k < 5 && h.Z < wall + 2) return new(R.Beam, k < 1 ? .75 : k >= 4 ? .3 : .52);
        }
        double damp = h.Up < 30 && Noise(h.X, h.Up, 9, 8) > .15 + (h.Up - 16) * .05 ? -.13 : 0;
        return new(plaster, h.L + .1 + damp + .03 * Noise(h.X, h.Up, 5, 3) - (h.X > x1 - 7 ? .1 : 0));
    };

    static Mat Footed(Mat upper, double x0, double x1, bool quoins = true) => (in Hit h) =>
    {
        if (quoins && h.Front && (h.X < x0 + 6 || h.X > x1 - 6)) { double v = Math.Floor(h.Up) % 9; return new(R.Stone, v == 0 ? .16 : v == 8 ? .8 : h.X > x1 - 6 ? .46 : .62); }
        return h.Up < 12 ? Stones(R.Stone)(h) : upper(h);
    };

    /// <summary>A pale town house front: pilasters between the windows, a gilt cornice, a plinth.</summary>
    static Mat Fine(double x0, double x1, int bays, double wall) => (in Hit h) =>
    {
        double k = (h.X - x0) % ((x1 - x0 - 8) / bays);
        if (h.Up < 9) return new(R.Ivory, h.L - .06 + .03 * Noise(h.X, h.Up, 4));
        if (h.Z > wall - 5) return new(R.Gold, h.Z > wall - 2 ? .78 : k < 8 ? .82 : .6);
        if (k < 8) return new(R.Ivory, k < 1 ? .95 : k >= 7 ? .52 : .82);
        return new(R.Ivory, h.L + .06 + .07 * Noise(h.X, h.Up, 9, 6));
    };

    static void Step(Pic p, double cx, double w, double d, double deep = 4) => p.Box(cx - w / 2, cx + w / 2, d - deep, d + 1, 0, 3, Plain(R.Stone, .06));

    static void Pipe(Pic p, double x, double d, double top)
    {
        p.Cyl(x, d, 3, 0, top, Plain(R.Copper, .08));
        foreach (double z in new[] { 10, top * .52, top - 8 }) p.Cyl(x, d, 4.2, z, z + 4, Plain(R.Copper, .16));
    }

    static void Sign(Pic p, Old art, double x, double up, double d)
    {
        p.Rod((x - 5, d - 3, (up + 25) / Pic.KZ), (x + 24, d - 3, (up + 25) / Pic.KZ), 1, Plain(R.Iron, .2));
        p.Box(x, x + 23, d - 4.5, d - 2, up / Pic.KZ, (up + 21) / Pic.KZ, Plain(R.Umber).With(Paste(art, 5, 9, 23, 21, x, up)));
    }

    // ---------------------------------------------------------------- the city

    public static void House(Pic p, Color[] roof, string walls, int seed, double doorX, double chimneyX, bool leftLit, bool rightLit, double? pipe = null, bool dormer = false, bool wing = false)
    {
        double front = wing ? 16 : 5, wall = 58, d1 = front + 76;
        Mat Wall(double a, double b, bool side) => walls == "stone" ? Footed(Stones(R.Stone, 11), a, b) : walls == "brick" ? Footed(Bricks(R.Brick), a, b) : Timber(a, b, wall, seed % 2 == 1 ? R.Plaster : R.Sooty);
        var main = Wall(9, 119, false);
        if (!wing) main = main.With(Door(doorX), Window(doorX > 60 ? 22 : 74, 23, leftLit), Window(doorX > 60 ? 98 : 98, 23, rightLit, doorX > 60 ? 12 : 12));
        else main = main.With(Window(20, 26, leftLit));
        Gabled(p, 9, 119, front, d1, wall, 32, false, main, roof);
        if (wing)
        {
            double a = doorX - 14, b = doorX + 36;
            Gabled(p, a, b, 3, front + 40, wall - 4, 26, true, Wall(a, b, true).With(Door(doorX), Window(doorX + 5, 44, rightLit, 12, 12)), roof, 5);
        }
        if (dormer) Dormer(p, wing ? 38 : 64, front + 10, front + 38, 80, roof, Plain(R.Plaster, .1), true);
        Stack(p, chimneyX, front + 46, 14, 50, 110);
        if (pipe is { } x) Pipe(p, x, front - 3, 56);
        Step(p, doorX + 11, 32, wing ? 3 : front);
    }

    static void Tavern(Pic p, Old art, Old sign)
    {
        Gabled(p, 9, 151, 22, 106, 64, 36, false, Timber(9, 151, 64, R.Plaster).With(Window(20, 27, true), Window(44, 27, true)), R.Clay);
        Gabled(p, 76, 146, 3, 66, 62, 34, true, Timber(76, 146, 62, R.Plaster).With(Door(101), Window(105, 54, true), Window(82, 26, false, 11)), R.Clay, 5);
        Dormer(p, 46, 34, 66, 87, R.Clay, Plain(R.Plaster, .1), true);
        Stack(p, 20, 78, 15, 60, 122);
        Sign(p, sign, 124, 26, 3);
        Step(p, 112, 32, 3);
    }

    static void ItemShop(Pic p, Old sign)
    {
        var stone = Stones(R.Stone, 11);
        Gabled(p, 9, 151, 12, 96, 88, 36, false, Footed(stone, 9, 151).With(Window(20, 45, true), Window(48, 45, false), Window(78, 45, true), Window(130, 45, true, 12), Window(20, 20, false), Window(48, 20, true), Door(101)), R.Slate);
        // an awning over the door
        p.Add(92, 134, -2, 12, 46, 56, (in Hit h) => new((int)(h.X / 6) % 2 == 0 ? R.Navy : R.Ivory, h.Front ? .5 : .68), (x, d, z) => { double r = 48 + (d + 2) * .5; return z <= r && z > r - 3; });
        p.Rod((93.5, 0, 0), (93.5, 0, 46), 1.3, Plain(R.Beam, .1)); p.Rod((132.5, 0, 0), (132.5, 0, 46), 1.3, Plain(R.Beam, .1));
        Dormer(p, 50, 26, 60, 106, R.Slate, Plain(R.Plaster, .1), true);
        Dormer(p, 108, 26, 60, 106, R.Slate, Plain(R.Plaster, .1), false);
        Stack(p, 18, 70, 15, 80, 140);
        Sign(p, sign, 70, 14, 12);
        Step(p, 112, 32, 12, 12);
    }

    static void Inn(Pic p, Old sign)
    {
        Gabled(p, 9, 183, 20, 110, 92, 38, false, Timber(9, 183, 92, R.Plaster, 42).With(Window(20, 48, true), Window(46, 48, true), Window(152, 48, true), Window(20, 20, true), Window(46, 20, false), Window(152, 20, false)), R.Moss);
        Gabled(p, 70, 144, 3, 66, 86, 36, true, Timber(70, 144, 86, R.Plaster, 44).With(Door(101), Window(82, 51, true), Window(118, 51, true), Window(105, 76, true, 14, 12)), R.Moss, 5);
        Dormer(p, 38, 34, 66, 114, R.Moss, Plain(R.Plaster, .1), true);
        Dormer(p, 168, 34, 66, 114, R.Moss, Plain(R.Plaster, .1), false);
        Stack(p, 158, 80, 15, 90, 150);
        Sign(p, sign, 74, 16, 3);
        Step(p, 112, 32, 3);
    }

    static void Forge(Pic p, Old sign)
    {
        Func<Hit, Ink?> mouth = h =>
        {
            if (!h.Front) return null;
            double x = h.X - 46, y = h.Up - 13;
            bool In(double g) => Math.Abs(x) <= 23 + g && (y <= 14 || x * x + (y - 14) * (y - 14) <= (23 + g) * (23 + g));
            if (!In(5)) return null;
            if (!In(0)) return new(R.Stone, .66 - .1 * ((int)(h.Up / 6) % 2));
            double f = Math.Sqrt(x * x * .8 + y * y);
            if (Math.Abs(x + 9) < 7 && y > 11 && y < 15 || Math.Abs(x + 9) < 2.6 && y <= 11) return new(R.Iron, .35);
            return new(null, 0, new Color(f < 9 ? "ffcc68" : f < 16 ? "f08038" : f < 22 ? "a83c20" : f < 28 ? "54201c" : "120c14"));
        };
        Gabled(p, 9, 151, 12, 98, 66, 36, false, Footed(Bricks(R.Brick), 9, 151).With(mouth, Door(101)), R.Slate);
        // the working side opens onto a lean-to
        p.Add(8, 84, -4, 14, 52, 66, (in Hit h) => h.D < -2 ? new(R.Beam, .6) : new(R.Slate, .62 + Slates(h.X, -(h.D * Pic.KD + h.Z * Pic.KZ))), (x, d, z) => { double r = 55 + (d + 4) * .6; return z <= r && z > r - 3.5; });
        foreach (double x in new[] { 11.0, 81 }) p.Rod((x, -1, 0), (x, -1, 54), 2, Plain(R.Beam, .1));
        Stack(p, 24, 62, 17, 70, 132, 12); Stack(p, 54, 72, 13, 70, 122);
        Sign(p, sign, 126, 14, 11);
        Step(p, 112, 32, 12, 8);
    }

    static void Tenement(Pic p, bool brick)
    {
        double wall = 126, front = 6;
        var roof = brick ? R.Clay : R.Slate;
        var w = (brick ? Footed(Bricks(R.Brick), 9, 119) : Timber(9, 119, wall, R.Plaster, 44, 74)).With(
            Window(20, 78, brick), Window(50, 78, !brick), Window(80, 78, false), Window(20, 50, false), Window(50, 50, brick), Window(98, 50, !brick, 12), Window(20, 22, !brick), Door(69));
        Gabled(p, 9, 119, front, front + 96, wall, 38, false, w, roof);
        if (!brick) Dormer(p, 64, front + 14, front + 46, 148, roof, Plain(R.Plaster, .1), false);
        else Dormer(p, 40, front + 14, front + 46, 148, roof, Plain(R.Plaster, .1), true);
        Stack(p, brick ? 90 : 18, front + 62, 14, 120, 186);
        if (!brick) Stack(p, 98, front + 56, 11, 120, 178);
        Pipe(p, brick ? 14 : 115, front - 3, 122);
        // an iron balcony on the middle floor
        p.Box(46, 92, front - 11, front, 50, 53, Plain(R.Iron, .1));
        for (int x = 47; x <= 91; x += 4) p.Rod((x, front - 10, 53), (x, front - 10, 64), .8, Plain(R.Iron, .15)).Casts = false;
        p.Rod((46, front - 10, 65), (92, front - 10, 65), 1.2, Plain(R.Iron, .25));
        Step(p, 80, 32, front);
    }

    static void Villa(Pic p, Color[] roof)
    {
        double wall = 92, front = 10;
        var w = Fine(14, 146, 5, wall);
        foreach (int i in new[] { 0, 1, 2, 3, 4 }) w = w.With(TallWindow(25 + i * 24.8, 43, 12, 22, R.Gold, R.Navy, 1, true));
        foreach (int i in new[] { 0, 3, 4 }) w = w.With(TallWindow(25 + i * 24.8, 13, 12, 22, R.Gold, R.Navy, 1, true));
        w = w.With(Door(68, 23, 36, R.Cloth, R.Gold, true));
        p.Box(14, 146, front, 98, 0, wall, w);
        Hipped(p, 6, 154, front - 8, 106, wall, 36, 52, roof, R.Gold);
        // a porch on two columns
        p.Box(56, 103, -2, front, 50, 56, Plain(R.Ivory, .12).With(When(h => h.Front && h.Z < 52, R.Gold, .1)));
        foreach (double x in new[] { 60.0, 99 }) p.Cyl(x, 2, 3, 3, 50, Plain(R.Ivory, .16));
        p.Box(54, 105, -4, front, 0, 3, Plain(R.Ivory, .1));
        foreach (double x in new[] { 36.0, 116 }) { p.Box(x, x + 9, 60, 68, 110, 142, Plain(R.Ivory, .05)); p.Box(x - 2, x + 11, 58, 70, 142, 145, Plain(R.Ivory, .1).With(When(h => h.Top && h.X > x + 1 && h.X < x + 8 && h.D > 61 && h.D < 67, R.Black, -.6))); }
    }

    static void TownHall(Pic p, Old old)
    {
        double wall = 118, front = 22;
        var w = Fine(9, 279, 10, wall);
        for (int i = 0; i < 10; i++) for (int j = 0; j < 3; j++)
            if (i is < 4 or > 5) w = w.With(TallWindow(19 + i * 26.2, 13 + j * 25, 12, 20, R.Gold, R.Navy, 1, true));
        p.Box(9, 279, front, 126, 0, wall, w);
        Hipped(p, 1, 287, front - 8, 134, wall, 42, 60, R.Slate, R.Gold);
        // the middle stands forward and carries the clock tower
        var mid = Fine(106, 180, 3, 126);
        mid = mid.With(TallWindow(115, 62, 12, 24, R.Gold, R.Navy, 1, true), TallWindow(137, 62, 12, 24, R.Gold, R.Navy, 1, true), TallWindow(159, 62, 12, 24, R.Gold, R.Navy, 1, true),
            Door(130, 26, 40, R.Cloth, R.Gold, true));
        p.Box(106, 180, 8, 70, 0, 126, mid);
        p.Box(102, 184, 4, 74, 126, 131, Plain(R.Gold, .1));
        double c = 143.5;
        p.Box(114, 173, 18, 66, 131, 206, Plain(R.Ivory, .06, .07).With(Paste(old, 121, 42, 44, 40, c - 22, 121)));
        p.Box(110, 177, 14, 70, 206, 211, Plain(R.Gold, .1));
        Hipped(p, 108, 179, 12, 72, 210, 40, 30, R.Slate, R.Gold);
        p.Box(108, 178, -4, 8, 0, 6, Plain(R.Ivory, .1)); p.Box(116, 170, -8, -4, 0, 3, Plain(R.Ivory, .1));
        foreach (double x in new[] { 112.0, 174 }) p.Cyl(x, 2, 4, 6, 56, Plain(R.Ivory, .16));
        p.Box(105, 181, -4, 8, 56, 63, Plain(R.Ivory, .12).With(When(h => h.Front && h.Z < 59, R.Gold, .1)));
    }

    static void Temple(Pic p, Old old)
    {
        var stone = Stones(R.Stone, 12);
        // the nave, its great gable to the front
        double c = 144;
        Gabled(p, 62, 226, 18, 128, 96, 66, true, stone.With(
            Paste(old, 113, 100, 62, 60, c - 31, 72), TallWindow(76, 30, 15, 46, R.Stone, R.Navy, 4), TallWindow(197, 30, 15, 46, R.Stone, R.Navy, 4)), R.Slate, 6, R.Stone);
        // the porch round the door
        p.Add(110, 178, 3, 20, 0, 70, stone.With(Door(c - 19, 38, 52, null, null, true)), (x, d, z) => z <= 50 || (x - c) * (x - c) / (34 * 34) + (z - 50) * (z - 50) / 400 <= 1);
        foreach (double x in new[] { 9.0, 223 })
        {
            p.Box(x, x + 56, 6, 60, 0, 120, Footed(stone, x, x + 56).With(TallWindow(x + 20, 32, 16, 40, R.Stone, R.Navy, 4)));
            p.Box(x - 3, x + 59, 3, 63, 120, 126, Plain(R.Stone, .1));
            Hipped(p, x - 1, x + 57, 5, 61, 125, 92, 27, R.Slate, R.Stone);
            p.Rod((x + 28, 33, 215), (x + 28, 33, 228), 1.6, Plain(R.Gold, .1)); p.Ball(x + 28, 33, 230, 4, 4, 4, Plain(R.Gold, .15));
        }
        p.Box(100, 188, -3, 4, 0, 5, Plain(R.Stone, .06)); p.Box(92, 196, -4, -1, 0, 2, Plain(R.Stone, .06));
        Pipe(p, 270, 2, 112);
    }

    static void PowerPlant(Pic p, Old old)
    {
        var w = Footed(Bricks(R.Brick), 6, 116, false).With(Door(33, 24, 34, R.Iron));
        foreach (int i in new[] { 0, 1, 2 }) w = w.With(TallWindow(i == 0 ? 13 : 38 + i * 24 - 0, 24, 16, 34, R.Stone, R.Mako, 3));
        Gabled(p, 6, 116, 8, 92, 76, 34, false, w, R.Slate);
        Stack(p, 20, 66, 22, 80, 170, 14); Stack(p, 54, 70, 18, 80, 152, 12);
        // the mako tank
        double cx = 163, cd = 56, r = 49;
        p.Cyl(cx, cd, 53, 0, 14, Stones(R.Stone));
        p.Add(cx - r, cx + r, cd - r, cd + r, 14, 128, (in Hit h) =>
        {
            double q = Math.Sqrt((h.X - cx) * (h.X - cx) + (h.D - cd) * (h.D - cd));
            if (h.Z < 121 && q < r - 9) return Liquid(R.Mako, .72)(h);
            foreach (double z in new[] { 18.0, 66, 114 }) if (h.Z >= z && h.Z < z + 7 && !h.Top) return new(R.Gold, h.L + ((int)(Math.Atan2(h.X - cx, cd - h.D) * r + 400) % 10 == 0 && Math.Abs(h.Z - z - 3) < 1 ? -.3 : .16));
            return new(R.Copper, h.L + .1 + .08 * Noise(Math.Atan2(h.X - cx, cd - h.D) * r, h.Z, 8, 3));
        }, (x, d, z) => { double q = (x - cx) * (x - cx) + (d - cd) * (d - cd); return q <= r * r && (z < 120 || q > (r - 9) * (r - 9)); }).Mat =
            ((Mat)p.Solids[^1].Mat).With(Dial(cx - 15, 48, 10, 1), Dial(cx + 15, 48, 10, 2.6),
                Port(cx - 29, 84), Port(cx, 80), Port(cx + 29, 84));
        foreach (double z in new[] { 26.0, 56 }) { p.LyingX(108, 124, 26, z, _ => 5, Plain(R.Copper, .1)); p.LyingX(114, 118, 26, z, _ => 7, Plain(R.Copper, .16)); }
        Step(p, 45, 34, 8, 8);
        p.Over.Add(q => q.Glow(cx, q.Row(cd, 122), 46, "8cf0b0", .3));
    }
    static Func<Hit, Ink?> Port(double x, double up) => h =>
    {
        if (h.ND > -.3) return null;
        double dx = h.X - x, dy = h.Up - up, q = Math.Sqrt(dx * dx + dy * dy);
        return q > 9 ? null : q > 7 ? new(R.Gold, dx - dy < 0 ? .8 : .5) : Math.Abs(dx) < .8 || Math.Abs(dy) < .8 ? new(R.Gold, .4) : new(R.Mako, .72 + dy * .03);
    };

    static void FactoryChimney(Pic p)
    {
        p.Box(6, 57, 2, 52, 0, 24, Stones(R.Stone).With(When(h => h.Top, R.Stone, .02)));
        p.Lathe(31.5, 27, 24, 154, z => 21 - (z - 24) * .035, Bricks(R.Brick));
        foreach (double z in new[] { 62.0, 112 }) p.Cyl(31.5, 27, 22.5, z, z + 6, Plain(R.Stone, .06));
        p.Add(8, 55, 4, 50, 156, 165, Plain(R.Stone, .08).With(When(h => h.Z < 162 && Math.Sqrt((h.X - 31.5) * (h.X - 31.5) + (h.D - 27) * (h.D - 27)) < 15.5, (in Hit h) => new(R.Black, .1))),
            (x, d, z) => { double q = (x - 31.5) * (x - 31.5) + (d - 27) * (d - 27); return q <= 20 * 20 && (z < 157 || q > 15 * 15); });
    }

    static void SupportPillar(Pic p)
    {
        p.Box(6, 89, 3, 50, 0, 32, Stones(R.Stone).With(When(h => h.Top, R.Stone, .04)));
        var steel = Plain(R.Iron, .16);
        foreach (double d in new[] { 40.0, 10 })
        {
            foreach (double x in new[] { 16.0, 70 }) p.Box(x, x + 9, d, d + 6, 32, 176, steel);
            for (int k = 0; k < 4; k++)
            {
                double z = 34 + k * 35;
                p.Rod((24, d + 3, z), (71, d + 3, z + 32), 1.7, steel); p.Rod((71, d + 3, z), (24, d + 3, z + 32), 1.7, steel);
                p.Box(20, 75, d + 1, d + 5, z + 31, z + 36, steel);
            }
        }
        for (int k = 0; k < 4; k++) foreach (double x in new[] { 18.0, 72 }) p.Box(x, x + 5, 12, 42, 65 + k * 35, 69 + k * 35, steel);
        p.Cyl(47.5, 26, 5, 32, 180, Plain(R.Copper, .1));
        foreach (double z in new[] { 60.0, 128 }) p.Cyl(47.5, 26, 7, z, z + 5, Plain(R.Copper, .18));
    }

    static void Crenels(Pic p, double x0, double x1, double d0, double d1, double z, double tooth, double gap)
    {
        p.Add(x0, x1, d0, d1, z, z + 5, Plain(R.Stone, .06), (x, d, _) => x < x0 + 6 || x > x1 - 6 || d < d0 + 6 || d > d1 - 6);
        double n = Math.Round((x1 - x0 + gap) / (tooth + gap)), step = (x1 - x0 - tooth) / Math.Max(1, n - 1);
        for (int i = 0; i < n; i++) foreach (double d in new[] { d1 - 6, d0 }) p.Box(x0 + i * step, x0 + i * step + tooth, d, d + 6, z + 5, z + 13, Plain(R.Stone, .08));
        double m = Math.Max(2, Math.Round((d1 - d0) / (tooth + gap)));
        for (int i = 1; i < m; i++) foreach (double x in new[] { x0, x1 - 6 }) { double d = d0 + i * (d1 - d0 - tooth) / m; p.Box(x, x + 6, d, d + tooth, z + 5, z + 13, Plain(R.Stone, .08)); }
    }

    static void GateTower(Pic p, Old old)
    {
        p.Box(1, 62, 3, 52, 0, 118, Stones(R.Stone).With(TallWindow(24, 68, 15, 24, R.Stone, R.Black, 1), Paste(old, 23, 96, 17, 34, 23, 24), When(h => h.Top, Planks(R.Umber))));
        p.Box(0, 63, 0, 55, 112, 118, Plain(R.Stone, .05).With(When(h => h.Top, Planks(R.Umber, 6))));
        Crenels(p, 0, 63, 0, 55, 118, 11, 11);
    }

    static void GateArch(Pic p)
    {
        // joins the two towers: two legs standing on the ground, level with the towers' feet, and an opening high enough to
        // walk through three abreast
        static double Round(double x, double z) => Math.Sqrt((x - 48) * (x - 48) / 2.1 + Math.Pow(Math.Max(0, z - 22), 2));
        var m = Stones(R.Stone).With(When(h => h.Top, Planks(R.Umber, 6)), h => h.Front && Round(h.X, h.Z) < 31.5 ? new Ink(R.Stone, .7) : null);
        p.Add(0, 96, 3, 46, 0, 66, m, (x, _, z) => Round(x, z) > 28);
        for (int x = 12; x < 90; x += 9) p.Rod((x, 16, 27), (x, 16, 56), 1.5, Plain(R.Iron, .16)); // the raised portcullis
        // shade on the road under the arch, fading out toward the front
        p.Over.Add(q =>
        {
            double ground = q.Row(3, 0), roof = q.Row(3, 50);
            for (int y = (int)roof; y < ground; y++)
                for (int x = 8; x < 88; x++)
                    if (Round(x + .5, (ground - y) / Pic.KZ) <= 28 && q.Px[y * q.W + x].A == 0) q.Px[y * q.W + x] = new Color(.05f, .04f, .08f, (float)(.62 * (ground - y) / (ground - roof)));
        });
        Crenels(p, 0, 96, 3, 47, 66, 12, 12);
    }

    static void Shack(Pic p, Color[] walls, Color[] roof, Old old, int w, (int X, int Y, int W, int H) face, double doorFrom, double pipeX)
    {
        double x0 = 6, x1 = w - 7;
        // the patched front, door and all, comes from the flat picture
        p.Box(x0, x1, 4, 54, 0, 58, Corrugated(walls).With(Paste(old, face.X, face.Y, face.W, face.H, face.X, 0)));
        p.Add(x0 - 5, x1 + 5, -2, 62, 58, 88, (in Hit h) => h.Front || h.D < -1.5 ? new(R.Beam, .5) : new(roof, .56 + .17 * Math.Cos(h.X * 1.25 - .8) + .12 * Noise(h.X, h.D, 11, 4) + (Math.Abs(h.D - 32) < 1 ? -.25 : 0) + (h.X < x0 - 3 ? .15 : h.X > x1 + 3 ? -.2 : 0)),
            (x, d, z) => { double r = 60 + (d + 3) * .26; return z > r - 3.5 && z <= r; });
        if (pipeX > 0)
        {
            p.Cyl(pipeX, 44, 5, 66, 98, Plain(R.Iron, .12)); p.Cyl(pipeX, 44, 6.5, 82, 86, Plain(R.Iron, .2));
            p.Cyl(pipeX, 44, 7.5, 96, 100, Plain(R.Iron, .2).With(When(h => h.Top && Math.Abs(h.X - pipeX) < 4 && Math.Abs(h.D - 44) < 4, R.Black, -.5)));
        }
        foreach (var (x, d, r) in new[] { (x0 + 26, 16.0, 6.0), (x1 - 26, 24, 7), (x0 + 48, 48, 5) }) p.Ball(x, d, 64 + d * .26, r, r, r * .6, Plain(R.Stone, .08));
        // a loose sheet, patched on
        p.Add(x1 - 40, x1 - 12, 38, 54, 68, 78, Plain(roof == R.Rust ? R.Tin : R.Rust, .04, .1), (x, d, z) => { double r = 61.6 + (d + 3) * .26; return z > r - 2 && z <= r; });
    }

    public static void All(Dictionary<string, Action<Pic, Func<string, Old>>> o)
    {
        o["house slate"] = (p, a) => House(p, R.Slate, "timber", 3, 69, 90, true, true, null, true, true);
        o["house clay"] = (p, a) => House(p, R.Clay, "stone", 8, 37, 22, false, true, 114);
        o["house moss"] = (p, a) => House(p, R.Moss, "timber", 5, 69, 18, false, true);
        o["tavern"] = (p, a) => Tavern(p, a("tavern"), a("sign tavern"));
        o["item shop"] = (p, a) => ItemShop(p, a("sign shop"));
        o["inn"] = (p, a) => Inn(p, a("sign inn"));
        o["forge"] = (p, a) => Forge(p, a("sign forge"));
        o["tenement"] = (p, a) => Tenement(p, false);
        o["tenement brick"] = (p, a) => Tenement(p, true);
        o["villa blue"] = (p, a) => Villa(p, R.Navy);
        o["villa rose"] = (p, a) => Villa(p, R.Rose);
        o["town hall"] = (p, a) => TownHall(p, a("town hall"));
        o["temple"] = (p, a) => Temple(p, a("temple"));
        o["power plant"] = (p, a) => PowerPlant(p, a("power plant"));
        o["factory chimney"] = (p, a) => FactoryChimney(p);
        o["support pillar"] = (p, a) => SupportPillar(p);
        o["gate tower"] = (p, a) => GateTower(p, a("gate tower"));
        o["gate arch"] = (p, a) => GateArch(p);
        o["tin shack"] = (p, a) => Shack(p, R.Tin, R.Rust, a("tin shack"), 128, (15, 63, 80, 61), 0, 22);
        o["rust shack"] = (p, a) => Shack(p, R.Rust, R.Tin, a("rust shack"), 128, (34, 78, 70, 46), 0, 100);
        o["tin lean-to"] = (p, a) => Shack(p, R.Tin, R.Umber, a("tin lean-to"), 96, (10, 60, 82, 64), 0, 0);
    }
}
