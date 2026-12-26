using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Godot;
using static JRPGTour.AngledTiles.Mats;
using R = JRPGTour.AngledTiles.Ramps;

namespace JRPGTour.AngledTiles;

/// <summary>
/// Cracen's bedroom upstairs (maps 12 and 13), drawn whole so its furniture and light belong together, then cut into tiles.
/// Writes the pictures, the room_bedroom tileset and the tile layers of both maps:
///   Godot --headless --path . res://tools/tiles/angled/bedroom.tscn       (then --import)
/// With --out=DIR it only writes the pictures there.
/// </summary>
public partial class Bedroom : Node
{
    const int W = 544, H = 416;
    static readonly Color[] Oak = R.R("2a100a", "8a4a2a", "dc9c64"), Dark = R.R("1c0a08", "5c2c1a", "a8683c"), Board = R.R("2c2012", "7c6640", "c0a870"),
        Floor = R.R("201a0e", "665a34", "a89a62"), Cream = R.R("6c5040", "dcc8a4", "fffaea"), Wicker = R.R("2c1408", "8c5428", "d8a060"), Gold = R.R("4c2c0c", "c08c34", "ffeca0"),
        Rouge = R.R("300810", "a02834", "ec6c58"), Slate = R.R("1c1820", "6c6468", "b4acaa"), Teal = R.R("0c2424", "30746c", "84ccb4"), Leaf = R.R("14240c", "48702c", "98b84c"), Fire = R.R("6c1408", "ec5c1c", "ffc05c"), Yellow = R.R("7c4408", "f0b424", "fff08c");
    static double Dp(double y) => (H - y) / Pic.KD;             // how far back a row of the floor is
    static double Zh(double px) => px / Pic.KZ;                 // height that shows as so many pixels
    static double Far(double a, double b) => Math.Sqrt(a * a + b * b);
    static bool OnFloor(double x, double y) => x >= 128 && x < 416 && y >= 64 && y < 227 || x >= 128 && x < 258 && y >= 190 && y < 292;
    static bool Well(double x, double y) => x >= 202 && x < 255 && y >= 234 && y < 285;

    static readonly Mat Wall = (in Hit h) =>
    {
        if (h.Top) return new(Dark, .62);
        double v = ((h.V % 8) + 8) % 8, row = Math.Floor(h.V / 8);
        double joint = Math.Abs((h.U + Hash(row, 3) * 70) % 62) < 1 ? -.2 : 0;
        return new(Board, h.L - .02 + (v < 1 ? -.26 : v < 2 ? -.1 : v > 6.6 ? .13 : 0) + joint + .10 * Noise(h.U * .3, h.V * 1.7, 4, 5) + .05 * Noise(h.U, h.V, 14, 8));
    };
    static readonly Mat Boards = (in Hit h) =>
    {
        double y = H - h.D * Pic.KD, x = h.X + .9 * Math.Sin(y * .11 + 2 * Noise(h.X * .5, y * .3, 12, 3)), plank = Math.Floor(x / 13), u = x - plank * 13;
        double end = Math.Abs((y + Hash(plank, 7) * 90) % 74) < 1.1 ? -.24 : 0;
        return new(Floor, .46 + (Hash(plank, 2) - .5) * .10 + (u < 1.1 ? -.2 : u < 2.2 ? .07 : 0) + end + .17 * Noise(x * 2.6, y * .26, 5, 4) + .11 * Noise(x * 3.4, y * .6, 5, 9));
    };
    static Mat Grain(Color[] r, double add = 0) => (in Hit h) => new(r, h.L + add + .09 * Noise(h.U * .35, h.V * 1.8, 4, 6) + .05 * Noise(h.U, h.V, 11, 2));
    static Mat GrainUp(Color[] r, double add = 0) => (in Hit h) => new(r, h.L + add + .09 * Noise(h.U * 1.8, h.V * .35, 4, 6));
    static void Knob(Pic p, double x, double d, double z) => p.Ball(x, d, z, 1.7, 1.5, 1.7, Plain(Gold, .14));

    static void Draw(Pic p)
    {
        double wall = Dp(64), high = Zh(52);
        // floor, with the stairwell cut out of it
        p.Add(128, 416, Dp(292), Dp(56), -3, 0, Boards, (x, d, _) => { double y = H - d * Pic.KD; return (OnFloor(x, y) || y < 64 && x > 130) && !Well(x, y); });
        // walls: the back one, and the left one coming forward at a slant
        p.Box(156, 416, wall, wall + 8, 0, high, Wall);
        p.Add(128, 158, wall - 34, wall + 8, 0, high, Wall, (x, d, _) => { double f = wall - (156 - x) * 1.15; return d > f && d < f + 9; }).Faces = (_, _, z) => z > high - 1.2 ? (0, 0, 1) : (.45, -.8, .1);
        foreach (double x in new[] { 152.0, 408 }) p.Box(x, x + 8, wall - 3, wall + 8, 0, high + 2, GrainUp(Dark, .08));
        p.Box(156, 416, wall - 2, wall, 0, 5, Grain(Dark, .06));

        // window bay: a surround and a deep sill
        p.Box(254, 354, wall - 5, wall + 9, 0, Zh(62), Grain(Dark, .06));
        p.Box(251, 357, wall - 7, wall + 10, Zh(59), Zh(63), Grain(Oak, .02));
        p.Box(256, 352, wall - 16, wall, 0, 11, Grain(Dark, .02).With(h => h.Front && h.Up > 1.6 && h.Up < 7.4 && (h.X - 258) % 15.6 < 12 ? new Ink(Dark, .16) : null));
        p.Box(252, 356, wall - 18, wall, 11, 14, Grain(Oak, .06));
        int n = 0;
        foreach (var (x, c) in new[] { (266.0, Teal), (281, Wicker), (297, Slate), (313, Wicker), (328, Teal), (343, Gold) }) p.Ball(x, wall - 16, 4.4, 3.4, 2.4, 3.4, Plain(c, .02 + n++ % 2 * .06));
        // the desk: a chest of drawers with a box on it, then the table, lamp, book and papers
        double f0 = Dp(94), b0 = Dp(68);
        p.Box(134, 161, f0, b0, 0, 27, Grain(Dark, .04).With(h => { if (!h.Front || h.X < 137 || h.X > 158) return null; double u = h.Up % 10.4; return h.Up > 1 && h.Up < 21.8 && u > 1.4 && u < 9.4 ? new Ink(Oak, h.L + (u > 8.4 ? .16 : u < 2.4 ? -.14 : .03)) : null; }));
        p.Box(132, 163, f0 - 2, b0, 27, 30, Grain(Oak, .06)); foreach (double z in new[] { 6.4, 18.6 }) Knob(p, 147.5, f0 - 1, z);
        p.Box(138, 158, f0 + 9, f0 + 23, 30, 39, Planks(Wicker, 4).With(When(h => h.Front && Math.Abs(h.X - 148) < 2, Gold, .1))); p.LyingX(138, 158, f0 + 16, 39, _ => 7, Plain(Wicker, .05, .07)); p.Rod((144, f0 + 14, 46.4), (152, f0 + 14, 46.4), 1.2, Plain(Dark, .1));
        foreach (double x in new[] { 165.0, 217 }) foreach (double d in new[] { f0 + 1, b0 - 6 }) p.Box(x, x + 5, d, d + 5, 0, 21, GrainUp(Dark, .1));
        p.Box(166, 221, f0 + 2, f0 + 4, 16, 22, Grain(Dark, .08)); p.Box(163, 224, f0 - 2, b0, 22, 25, Grain(Oak, .07));
        p.Box(170, 191, f0 + 4, f0 + 19, 25, 26.4, Plain(Rouge, .08));
        p.Add(171, 190, f0 + 5, f0 + 18, 26, 29.4, Plain(Cream, .12, .02).With(h => h.Top && Math.Abs(h.X - 180.5) > 1.6 && (int)(h.D * .8 + 100) % 3 == 0 && Math.Abs(h.X - 180.5) < 7.5 ? new Ink(Slate, .62) : null), (x, _, z) => z < 26.6 + 2.6 * Math.Sin(Math.Min(1, Math.Abs(x - 180.5) / 9.5) * 2.7));
        p.Box(196, 204, f0 + 6, f0 + 15, 25, 25.8, Plain(Cream, .1));
        p.Lathe(214, f0 + 17, 25, 36, z => z < 27 ? 4.4 : z < 33 ? 2.4 + Math.Sin((z - 27) * .5) * 1.4 : 1.2, Plain(Gold, .02)); p.Lathe(214, f0 + 17, 35, 47, z => 8.6 - (z - 35) * .38, Plain(Cream, .12).With(When(h => (int)(h.U + 90) % 5 == 0, Cream, 0)));
        // the chair, its back to us
        double c0 = Dp(121);
        foreach (double x in new[] { 166.0, 182 }) { p.Box(x, x + 4, c0, c0 + 4, 0, 36, GrainUp(Oak, -.02)); p.Ball(x + 2, c0 + 2, 37, 2.8, 2.6, 2.8, Plain(Oak, .1)); p.Box(x, x + 4, c0 + 15, c0 + 19, 0, 14, GrainUp(Dark, .08)); }
        p.Box(165, 187, c0 + 2, c0 + 20, 14, 17, Grain(Oak, .04)); foreach (double z in new[] { 6.0, 21, 30 }) p.Box(168, 184, c0 + 1, c0 + 3, z, z + 4, Grain(Oak, .02)); foreach (double x in new[] { 172.5, 177.5 }) p.Box(x, x + 2.4, c0 + 1, c0 + 3, 23, 32, GrainUp(Oak, -.03));
        // basket
        p.Add(224, 256, Dp(95), Dp(63), 0, 19, (in Hit h) => new(Wicker, h.L + .04 + (((int)Math.Floor(h.U / 3) + (int)Math.Floor(h.V / 3)) % 2 == 0 ? .07 : -.05) + (h.Z > 16.5 ? .12 : 0) - (h.Z < 15 && Far(h.X - 240, h.D - Dp(80)) < 9 ? .34 : 0)),
            (x, d, z) => { double q = Far(x - 240, d - Dp(80)), r = 9.4 + z * .22; return q < r && (z < 4 || q > r - 2.4); });
        // bookcase: a cupboard below, two shelves of books above
        double k0 = Dp(95), k1 = Dp(78);
        p.Box(354, 414, k0, wall, 0, 27, Grain(Dark, .05).With(h => { if (!h.Front) return null; double u = (h.X - 356) % 28.5; return h.Up > 3 && h.Up < 20 && u > 2 && u < 25 ? new Ink(Oak, h.L + (u < 3.2 || h.Up > 18.8 ? -.16 : u > 23.8 || h.Up < 4.2 ? .12 : 0) + .05 * Noise(h.X, h.Z * .4, 5)) : null; }));
        p.Box(352, 416, k0 - 2, wall, 27, 30, Grain(Oak, .07)); Knob(p, 381, k0 - 1, 14); Knob(p, 387.5, k0 - 1, 14);
        double s0 = wall - 10;
        p.Box(356, 414, wall - 1, wall + 8, 30, Zh(66), Plain(Dark, -.22));
        foreach (double x in new[] { 354.0, 411 }) p.Box(x, x + 4, s0, wall + 8, 30, Zh(66), GrainUp(Dark, .1));
        foreach (double up in new[] { 28.0, 45, 63 }) p.Box(355, 414, s0, wall + 8, Zh(up), Zh(up + 2.6), Grain(Oak, .02));
        foreach (double up in new[] { 30.6, 47.6 })
            for (double x = 358.5; x < 409;)
            {
                double id = x + up, w = 3 + Math.Floor(Hash(id, 1) * 3), t = 10 + Math.Floor(Hash(id, 2) * 4); if (Hash(id, 5) > .9) { x += 4; continue; }
                var c = new[] { Rouge, Rouge, Slate, Slate, Rouge, Gold, Teal }[(int)(Hash(id, 3) * 7)];
                p.Box(x, x + w - .2, s0 + 2, s0 + 8, Zh(up), Zh(up + t), Plain(c, .08).With(h => h.Front && Math.Abs(h.Up - up - t + 3) < .8 ? new Ink(Gold, .7) : h.Front && h.X > x + w - 1.3 ? new Ink(c, .24) : null)); x += w;
            }
        p.Box(360, 379, k0 + 4, k0 + 14, 30, 38, Plain(Dark, .02).With(h => h.Front && Math.Abs((h.X - 361) % 6 - 3) < Math.Abs(h.Up - 29) * .8 && h.Up > 27 && h.Up < 31 ? new Ink(Cream, .7) : null)); p.Box(359, 380, k0 + 3, k0 + 15, 38, 40.4, Grain(Dark, .14));
        p.Ball(397, k0 + 9, 33, 9, 7, 5, Plain(Cream, .06)); p.Ball(401, k0 + 10, 39, 6, 5, 7, Plain(Cream, .1)); p.Ball(403, k0 + 10, 45, 3, 3, 4, Plain(Cream, .12));

        // bed: curved ends, no posts, and a puffy blanket that hangs over the sides
        double bf = Dp(168), bh = Dp(108), bx = 352, hw = 22;
        double Curve(double x, double low, double rise, double pow) => low + rise * Math.Pow(Math.Max(0, 1 - Math.Pow(Math.Abs(x - bx) / hw, pow)), 1 / pow);
        Mat End(double low, double rise, double pow) => (in Hit h) =>
        {
            double rim = Curve(h.X, low, rise, pow) - h.Z, side = hw - Math.Abs(h.X - bx);
            double edge = Math.Min(rim, side);
            return new(Oak, h.L + .06 * Noise(h.U * 1.8, h.V * .35, 4, 6) + (!h.Front ? .06 : edge < 3.4 ? .1 : edge < 4.8 ? -.2 : -.02));
        };
        p.Add(bx - hw, bx + hw, bh, bh + 5, 0, 37, End(12, 24, 2.3), (x, _, z) => z < Curve(x, 12, 24, 2.3));
        p.Add(bx - hw, bx + hw, bf, bf + 5, 0, 21, End(5, 14, 2.6), (x, _, z) => z < Curve(x, 5, 14, 2.6));
        p.Box(bx - 19, bx + 19, bf + 4, bh, 3, 10, Plain(Cream, -.04));
        p.Ball(bx, bh - 12, 13, 17.5, 10, 6.5, Plain(Cream, .1));
        double q0 = bf + 4, q1 = bh - 24, qm = (q0 + q1) / 2, ql = (q1 - q0) / 2;
        p.Add(bx - 21, bx + 21, q0, q1, 3, 19, (in Hit h) => new(Cream, h.L + .02 + .06 * Math.Sin(h.X * .36 + 1.5 * Math.Sin(h.D * .08)) * Math.Clamp((q1 - 8 - h.D) / 24, 0, 1) + .05 * Noise(h.X, h.D * .5, 9, 2) + (h.D > q1 - 6 ? .09 : h.D > q1 - 7.6 ? -.13 : 0)),
            (x, d, z) => Math.Pow(Math.Abs(x - bx) / 21, 3.4) + Math.Pow(Math.Abs(d - qm) / ql, 7) + Math.Pow(Math.Max(0, z - 5) / 13.5, 2.4) < 1);

        // stairs: in from the left, down to the right, with the plank wall of the well behind them
        double sb = Dp(234), sf = Dp(285);
        p.Box(202, 255, sb, sb + 4, -70, 0, Wall);
        for (int i = 0; i < 7; i++) { int k = i; double x = 202 + i * 7.6; p.Box(x, x + 7.6, sf, sb, -80, -6.4 * (i + 1), (in Hit h) => new(Oak, .60 - k * .058 + (h.X - x < 1.6 ? -.3 : h.X - x > 5.8 ? .12 : 0) + .06 * Noise(h.U * 1.8, h.V * .4, 4, 3))).Casts = false; }
        p.Box(194, 202, sf, sb, -1, 1.5, GrainUp(Oak, .06));
        p.Box(194, 258, Dp(292), sf, -80, 0, Grain(Dark, 0)).Casts = false;
        // the rail along the back of the well, and its low twin at the front
        double r0 = sb - 1;
        for (int i = 0; i < 5; i++) p.Lathe(207.5 + i * 9.2, r0 + 3, 2, 21, z => 1.9 + 1.1 * Math.Sin((z - 2) / 19 * Math.PI * 2), Plain(Oak, 0));
        p.Box(196, 255, r0 + .5, r0 + 5.5, 0, 3, Grain(Dark, .08)); p.Box(194, 257, r0 - .5, r0 + 6.5, 21, 25, Grain(Oak, .07));
        foreach (double x in new[] { 197.5, 253.5 }) { p.Box(x - 4, x + 4, r0 - 1, r0 + 7, 0, 28, GrainUp(Oak, .02)); p.Box(x - 5.2, x + 5.2, r0 - 2, r0 + 8, 28, 31, Grain(Oak, .1)); }
        p.Box(198, 254, Dp(292), Dp(287), 0, 3, Grain(Oak, .07)).Casts = false;
        foreach (double x in new[] { 197.5, 253.5 }) { p.Box(x - 4, x + 4, Dp(292), Dp(285), 0, 8, GrainUp(Oak, .02)); p.Box(x - 5.2, x + 5.2, Dp(292), Dp(284), 8, 11, Grain(Oak, .1)); }
        CityProps.Barrel(p, 144, Dp(247), 10.5, 17, Oak, Gold);
        // window-box flowers
        for (int i = 0; i < 26; i++) { double x = 288 + Hash(i, 1, 6) * 32, z = 16 + Hash(i, 2, 6) * 9; p.Ball(x, wall - 10 - Hash(i, 3, 6) * 5, z, 2.7, 2.4, 2.5, i % 3 == 0 ? Leaves(Leaf) : Plain(i % 3 == 1 ? Fire : Yellow, .06)).Casts = false; }
        p.Box(286, 322, wall - 16, wall - 7, 14, 18, Grain(Wicker, .04));
    }

    // ---- flat work: pictures on the wall, the window, its curtains, the light

    static void Frames(Pic p)
    {
        void Frame(double cx, double cy, double rx, double ry, bool round, Color inside)
        {
            bool In(double x, double y, double k) => round ? Far((x - cx) / (rx - k), (y - cy) / (ry - k)) < 1 : Math.Abs(x - cx) < rx - k && Math.Abs(y - cy) < ry - k;
            p.Paint((x, y) => In(x - 1.5, y - 2, 0), new Color("1c0a08"), .45);
            p.Paint((x, y) => In(x, y, -1), new Color("2c140a"));
            for (int y = (int)(cy - ry); y <= cy + ry; y++) for (int x = (int)(cx - rx); x <= cx + rx; x++) if (In(x, y, 0)) p.Put(x, y, In(x, y, 2.4) ? inside.Lerp(new Color("fffdf0"), (float)Math.Clamp(.5 + (cx - x + cy - y) / 26 + Noise(x, y, 3) * .4, 0, 1)) : R.At(Gold, .62 - (x - cx + y - cy) * .02));
        }
        Frame(178, 23, 9, 9, true, new Color("c8ac7c")); Frame(207, 20, 8, 8, true, new Color("a8a090")); Frame(236, 25, 8, 7, false, new Color("d8ccac"));
        p.Paint((x, y) => Math.Abs(x - 207) < 3.4 - (y - 16) * .3 && y > 15 && y < 25, new Color("fffaf0")); p.Paint((x, y) => Far(x - 178, y - 21) < 2.6 || y > 23 && y < 28 && Math.Abs(x - 178) < 4, new Color("7c5838"), .8);
        for (int y = 21; y < 30; y += 2) p.Paint((x, b) => b == y && x > 231 && x < 241 - y % 4, new Color("7c6c58"));
    }

    const int GX = 261, GR = 347, GT = 5, GB = 53;
    static void Glass(Pic p, double open)
    {
        for (int y = GT; y <= GB; y++) for (int x = GX; x <= GR; x++)
        {
            double q = Far((x - 304) / 46.0, (y - 26) / 32.0);
            var c = new Color("fffef4").Lerp(new Color("ffe49c"), (float)Math.Clamp(q * .9 - .15, 0, 1)).Lerp(new Color("d8c878"), (float)Math.Clamp((y - 40) / 34.0 + .16 * Noise(x, y, 7, 3), 0, 1));
            p.Put(x, y, c);
        }
        for (int y = GT; y <= GB; y++) for (int x = GX; x <= GR; x++)
        {
            int u = x - GX; bool bar = u % 17 is 0 or 16 || (y - GT) % 16 is 0 or 15; bool mid = Math.Abs(x - 304) <= 1;
            if (bar || mid || x == GR) p.Put(x, y, new Color(mid ? "b08850" : "d8b878"), .85);
        }
    }

    /// <summary>Two lace curtains. open 0: drawn across; 1: gathered to the sides and tied back.</summary>
    static void Curtains(Pic p, double open)
    {
        double e = open * open * (3 - 2 * open);
        for (int side = 0; side < 2; side++)
            for (int y = GT - 1; y <= GB + 4; y++)
            {
                double v = (y - GT) / (double)(GB - GT), tie = Math.Exp(-Math.Pow((v - .66) / .2, 2));
                double w = 44 * (1 - e) + e * (24 - 13 * tie - 5 * v + (v > .7 ? (v - .7) * 14 : 0));
                for (int i = 0; i <= w; i++)
                {
                    int x = side == 0 ? GX - 3 + i : GR + 3 - i;
                    double u = i / w, folds = Math.Sin(u * (10 + 6 * (1 - e)) + v * 1.2 * e + side) * .5 + Math.Sin(u * 23 + v * 2) * .2;
                    double l = .60 + folds * .20 + (e > .5 ? .12 * u : 0) - .06 * v; bool hem = i > w - 1.6;
                    var lit = R.At(Cream, Math.Clamp(l + .12, .1, .95)); var shut = R.At(R.R("4c2814", "c08444", "ffdc94"), Math.Clamp(l - .02 + .16 * Math.Exp(-Far((x - 304) / 30.0, (y - 26) / 22.0)), .1, .95));
                    var c = shut.Lerp(lit, (float)e); if (hem) c = c.Lerp(new Color("fffdf0"), .5f);
                    p.Put(x, y, c, e > .5 ? .94 : 1);
                }
                if (e > .8 && Math.Abs(v - .66) < .035) for (int i = -1; i <= w + 1; i++) p.Put(side == 0 ? GX - 3 + i : GR + 3 - i, y, R.At(Gold, .7 - .3 * i / w));
            }
        // a lace pelmet along the top
        for (int x = GX - 4; x <= GR + 4; x++) { int drop = 6 + (int)(2.4 * Math.Abs(Math.Sin((x - GX) * .21))); for (int y = GT - 2; y < GT + drop; y++) p.Put(x, y, R.At(Cream, .66 + .12 * Math.Sin(x * .9) - (y > GT + drop - 2 ? .22 : 0) - (1 - e) * .2)); }
        p.Paint((x, y) => y >= GT - 4 && y < GT - 1 && x >= GX - 6 && x <= GR + 6, R.At(Gold, .5));
    }

    static Color Lit(Color c, int x, int y, double e, bool glass)
    {
        if (glass) return c;
        double near = Math.Exp(-Math.Pow(Far((x - 304) / 125.0, (y - 74) / 88.0), 2));
        double left = 252 - (y - 64) * .42, right = 356 - (y - 64) * .30, k = Math.Clamp(Math.Min(x - left, right - x) / 22, 0, 1) * Math.Clamp((206 - y) / 90.0, 0, 1) * (y > 62 ? 1 : 0);
        var shut = new Vector3(.40f, .36f, .44f) + new Vector3(.34f, .22f, .06f) * (float)near;
        var wide = new Vector3(.80f, .73f, .69f) + new Vector3(.50f, .44f, .28f) * (float)near + new Vector3(.34f, .30f, .16f) * (float)k;
        var m = shut.Lerp(wide, (float)e);
        return new Color(Math.Min(1, c.R * m.X), Math.Min(1, c.G * m.Y), Math.Min(1, c.B * m.Z), 1);
    }

    public static Pic Room(double open)
    {
        var p = new Pic(W, H, 0); Draw(p);
        p.Over.Add(Frames); p.Over.Add(q => { Glass(q, open); Curtains(q, open); });
        p.Render();
        for (int y = 293; y < H; y++) for (int x = 0; x < W; x++) p.Px[y * W + x] = default; // the stairs go on down out of sight
        var flat = (Color[])p.Px.Clone();
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
        {
            int i = y * W + x; double e = open;
            if (p.Px[i].A < .5)
            {
                bool rim = false; for (int a = -3; a <= 3 && !rim; a++) for (int b = -3; b <= 3; b++) { int j = (y + b) * W + x + a; if (y + b >= 0 && y + b < H && x + a >= 0 && x + a < W && flat[j].A > .5) { rim = true; break; } }
                p.Px[i] = rim ? Lit(new Color("5c381c"), x, y, e, false) : new Color("180808"); continue;
            }
            p.Px[i] = Lit(p.Px[i], x, y, e, x >= GX - 4 && x <= GR + 4 && y >= GT - 3 && y <= GB + 1);
        }
        if (open > 0) // the brightness spills over the edges of the window
            for (int y = 0; y < 130; y++) for (int x = 190; x < 420; x++) { double g = Math.Exp(-Math.Pow(Far((x - 304) / 62.0, (y - 28) / 44.0), 2)) * .30 * open; if (g > .01) p.Put(x, y, new Color("fff0b8"), g); }
        return p;
    }

    const int Source = 5; // the numbers below are for ground that joins up by itself
    const int T = 32, Wide = W / T, High = H / T, RailTop = 283;
    // Where one can walk, a row of tiles to a line: "." floor, "#" not.
    static readonly string[] Walk =
    {
        "#################",
        "#################",
        "########..#######",
        "####.#....##.####",
        "####......##.####",
        "####.........####",
        "####..##.....####",
        "#####..##########",
        "####..###########",
        "#################",
        "#################",
        "#################",
        "#################",
    };

    static Image Picture(double open)
    {
        var p = Room(open);
        var image = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        for (int i = 0; i < p.Px.Length; i++) image.SetPixel(i % W, i / W, p.Px[i]);
        return image;
    }

    public override void _Ready()
    {
        string dir = "";
        foreach (var a in OS.GetCmdlineUserArgs()) if (a.StartsWith("--out=")) dir = a[6..];
        // The curtains from shut to open, side by side.
        var steps = new[] { 0, .25, .5, .75, 1 }.Select(Picture).ToArray();
        var strip = Image.CreateEmpty(W * steps.Length, H, false, Image.Format.Rgba8);
        for (int i = 0; i < steps.Length; i++) strip.BlitRect(steps[i], new Rect2I(0, 0, W, H), new Vector2I(i * W, 0));
        // The tiles: the dim room, the bright room under it, and the front rail that people on the stairs pass behind.
        var tiles = Image.CreateEmpty(W, H * 2 + T, false, Image.Format.Rgba8);
        tiles.BlitRect(steps[0], new Rect2I(0, 0, W, H), Vector2I.Zero);
        tiles.BlitRect(steps[^1], new Rect2I(0, 0, W, H), new Vector2I(0, H));
        tiles.BlitRect(steps[^1], new Rect2I(6 * T, RailTop, 2 * T, 288 - RailTop), new Vector2I(6 * T, H * 2 + RailTop - 256));
        string pictures = dir == "" ? ProjectSettings.GlobalizePath("res://assets/tilesets/areas") : dir;
        strip.SavePng($"{pictures}/bedroom_curtains.png");
        tiles.SavePng($"{pictures}/bedroom_room.png");
        if (dir == "")
        {
            WriteTileSet();
            WriteMap(12, 0, "\n[node name=\"WakeUpRoom\" type=\"Node2D\" parent=\".\"]\nscript = ExtResource(\"3\")\n");
            WriteMap(13, High, "");
        }
        GetTree().Quit();
    }

    static void Write(string path, string text) { using var f = FileAccess.Open(path, FileAccess.ModeFlags.Write); f.StoreString(text); }

    static void WriteTileSet()
    {
        var s = new StringBuilder("[gd_resource type=\"TileSet\" load_steps=3 format=3]\n\n[ext_resource type=\"Texture2D\" path=\"res://assets/tilesets/areas/bedroom_room.png\" id=\"1\"]\n\n"
            + "[sub_resource type=\"TileSetAtlasSource\" id=\"src_0\"]\nresource_name = \"Cracen's bedroom\"\ntexture = ExtResource(\"1\")\ntexture_region_size = Vector2i(32, 32)\n");
        for (int y = 0; y < High * 2; y++) for (int x = 0; x < Wide; x++) s.Append($"{x}:{y}/0 = 0\n{x}:{y}/0/custom_data_0 = {(Walk[y % High][x] == '.' ? 0 : 15)}\n");
        foreach (int x in new[] { 6, 7 }) s.Append($"{x}:{High * 2}/0 = 0\n{x}:{High * 2}/0/z_index = 2\n{x}:{High * 2}/0/custom_data_0 = 16\n");
        s.Append("\n[resource]\ntile_size = Vector2i(32, 32)\ncustom_data_layer_0/name = \"rm_flags\"\ncustom_data_layer_0/type = 2\nsources/5 = SubResource(\"src_0\")\n");
        Write("res://resources/tilesets/room_bedroom.tres", s.ToString());
    }

    static void WriteMap(int id, int row, string extra)
    {
        static string Cells(IEnumerable<(int X, int Y, int Ax, int Ay)> cells)
        {
            var b = new List<byte> { 0, 0 };
            foreach (var (x, y, ax, ay) in cells) foreach (int v in new[] { x, y, Source, ax, ay, 0 }) { b.Add((byte)v); b.Add((byte)(v >> 8)); }
            return Convert.ToBase64String(b.ToArray());
        }
        string Layer(string name, string cells) => $"[node name=\"{name}\" type=\"TileMapLayer\" parent=\".\"]\n{(cells == "" ? "" : $"tile_map_data = PackedByteArray(\"{cells}\")\n")}tile_set = ExtResource(\"2\")\n\n";
        var all = from y in Enumerable.Range(0, High) from x in Enumerable.Range(0, Wide) select (x, y, x, y + row);
        var rail = new[] { (6, 8, 6, High * 2), (7, 8, 7, High * 2) };
        Write($"res://scenes/maps/Map{id:000}.tscn", $"[gd_scene load_steps={(extra == "" ? 3 : 4)} format=3]\n\n[ext_resource type=\"Script\" path=\"res://scripts/map/GameMap.cs\" id=\"1\"]\n"
            + "[ext_resource type=\"TileSet\" path=\"res://resources/tilesets/room_bedroom.tres\" id=\"2\"]\n" + (extra == "" ? "" : "[ext_resource type=\"Script\" path=\"res://scripts/scene/WakeUpRoom.cs\" id=\"3\"]\n")
            + $"\n[node name=\"Map{id:000}\" type=\"Node2D\"]\nscript = ExtResource(\"1\")\nMapId = {id}\n\n" + Layer("Ground", Cells(all)) + Layer("Ground2", "") + Layer("Shadows", "")
            + Layer("Upper", extra == "" ? Cells(rail) : "") + extra.TrimStart('\n') + (extra == "" ? "" : "\n") + "[node name=\"Characters\" type=\"Node2D\" parent=\".\"]\ny_sort_enabled = true\n");
    }
}
