using System;
using Godot;

namespace JRPGTour.AngledTiles;

/// <summary>Colour ramps, dark to light: the same ones as tools/tiles/areas/*.py.</summary>
public static class Ramps
{
    public static Color[] R(string dark, string mid, string light)
    {
        var (a, b, c) = (new Color(dark), new Color(mid), new Color(light));
        var o = new Color[7];
        for (int i = 0; i < 7; i++) o[i] = i <= 3 ? a.Lerp(b, i / 3f) : b.Lerp(c, (i - 3) / 3f);
        return o;
    }
    public static Color At(Color[] r, double l) => r[Math.Clamp((int)(l * r.Length), 0, r.Length - 1)];

    public static readonly Color[]
        Stone = R("1e1a2a", "6a6468", "c0b8a4"), Earth = R("241a22", "5e4a40", "a08468"), Slate = R("161a2c", "48546a", "98a4b0"),
        Clay = R("28141e", "764638", "b88460"), Moss = R("181e24", "4c5a4a", "98a080"), Umber = R("20141c", "6a4a3c", "b8906c"),
        Beam = R("180e14", "4c3028", "94684a"), Plaster = R("3c2c30", "a08c70", "e4d4a8"), Sooty = R("2a2430", "7c7068", "bcac94"),
        Iron = R("12121e", "444858", "9ca2aa"), Copper = R("2a1018", "9a5030", "f0b070"), Gold = R("301a14", "a87830", "f8dc88"),
        Brick = R("24101a", "74382e", "b87854"), Sludge = R("141c1c", "5a6c2c", "c4cc64"), Mako = R("0c2a30", "2c9080", "c8ffd8"),
        Cloth = R("2c0c1c", "8c2c34", "d87858"), Navy = R("12142c", "38487c", "8ca4c8"), Ivory = R("4a4250", "a8a098", "f0e8d4"),
        Lawn = R("1c3428", "4c7c44", "a4c874"), Azure = R("1c3468", "4888c0", "c8f0f8"), Rose = R("3c1428", "b0485c", "f4b0a4"),
        Tin = R("1a1e2a", "66707c", "b8c4cc"), Rust = R("28120e", "8c4c2c", "d08c54"), Coal = R("0a0a12", "24242e", "62667a"),
        Poop = R("26120e", "7c4a24", "cc9450"), White = R("54587a", "c4c8d8", "ffffff"), Black = R("06060c", "22222e", "626678"),
        // camp and the other areas
        Wood = R("2a1410", "8a5430", "dca868"), Steel = R("14161f", "565f6e", "c3ccd2"), Pine = R("08242a", "1f5c40", "6cac58"),
        Leaf = R("0a2c2a", "27703c", "8cc850"), Canvas = R("54301c", "cc9450", "fff0bc"), CampCloth = R("30102c", "a83c50", "ffa888"),
        Rock = R("262834", "747884", "d0d0cc"), Pot = R("08080e", "30303c", "80889c"), Yellow = R("5c3008", "e8b028", "fff8a0"),
        // the heist
        Cave = R("120c18", "4a3c4c", "9c8c8c"), Crimson = R("22040e", "90142c", "f05048"), Bright = R("3c1c08", "cc9428", "fff2a4"), Marble = R("3c3848", "b8b0b8", "fffaf0"),
        Noir = R("08060e", "2a2434", "74687c"), DarkSteel = R("0c0e18", "343a48", "78828e"), DarkWood = R("180c10", "54301f", "a06c40"), Blue = R("0c1440", "3058a4", "7cc0f4"),
        // the wedding island, also the desert town of the city's arrival scene
        Wash = R("7c84a4", "e4e4ec", "ffffff"), Azul = R("102c70", "2870c8", "84d4ff"), Terra = R("5c2018", "cc6838", "ffc088"), Cob = R("5c4c4c", "bca890", "f4e8cc"),
        Sand = R("8c5c38", "e8c888", "fff4c8"), Sea = R("0c4478", "2c9cc0", "b0fff0"), Pink = R("6c1444", "f07898", "ffe4e8"), Sun = R("5c300c", "e0a830", "fff8b8"), Dream = R("300c58", "d040a8", "ffe068"), Skin = R("6c3c30", "e0a888", "fff0dc"),
        Red = R("2c0814", "a8242c", "ff8068"), Green = R("0c2420", "3a7c40", "b0dc70"), Tree = R("0c3028", "2f8040", "a0dc58");
}

/// <summary>What solids are made of.</summary>
public static class Mats
{
    public static double Hash(double a, double b, int s = 0)
    {
        uint n = (uint)((int)Math.Floor(a) * 374761393 + (int)Math.Floor(b) * 668265263 + s * 1274126177);
        n = (n ^ (n >> 13)) * 1274126177;
        return ((n ^ (n >> 16)) & 0xffffff) / (double)0x1000000;
    }
    /// <summary>Soft blotches, -1..1.</summary>
    public static double Noise(double u, double v, double size, int s = 0)
    {
        u /= size; v /= size;
        double x = Math.Floor(u), y = Math.Floor(v), a = u - x, b = v - y;
        return ((Hash(x, y, s) * (1 - a) + Hash(x + 1, y, s) * a) * (1 - b) + (Hash(x, y + 1, s) * (1 - a) + Hash(x + 1, y + 1, s) * a) * b) * 2 - 1;
    }
    static double Mod(double a, double n) => a - Math.Floor(a / n) * n;

    public static Mat Plain(Color[] r, double add = 0, double grain = .03) => (in Hit h) => new(r, h.L + add + grain * Noise(h.U, h.V, 4));

    public static Mat Leaves(Color[] r, double add = 0) => (in Hit h) =>
    {
        double n = Noise(h.X, h.Z * 1.3 - h.D * .8, 3, 4), m = Noise(h.X + 9, h.Z * 1.3 - h.D * .8, 6, 5);
        return new(r, h.L + add + .13 * n + .09 * m);
    };

    /// <summary>Boards: running across, or upright.</summary>
    public static Mat Planks(Color[] r, double size = 7, bool upright = false, double add = 0) => (in Hit h) =>
    {
        double a = Math.Floor(upright ? h.U : h.V + 4000), b = upright ? h.V : h.U, f = Mod(a, size), k = Math.Floor(a / size);
        double l = h.L + add + (Hash(k, 1, 7) - .5) * .16 + .05 * Noise(b + k * 31, a, 7, 2);
        if (f < 1) l += .1; else if (f >= size - 1) l = Math.Min(l - .28, .16);
        return new(r, l);
    };

    public static Mat Corrugated(Color[] r, double size = 4) => (in Hit h) =>
        new(r, h.L + .02 + .2 * Math.Cos(h.U / size * 2 * Math.PI - .8) + .06 * Noise(h.U, h.V, 9, 3) - (h.Front ? .05 * Math.Max(0, 1 - h.Up / 12) : 0));

    public static Mat Bricks(Color[] r) => (in Hit h) =>
    {
        double v = Math.Floor(h.V + 4000), row = Math.Floor(v / 5), x = Mod(Math.Floor(h.U) + (Mod(row, 2) * 4), 9);
        if (Mod(v, 5) == 4 || x == 8) return new(r, Math.Min(h.L - .3, .16));
        return new(r, h.L + .03 + (Hash(Math.Floor((h.U + Mod(row, 2) * 4) / 9), row, 5) - .5) * .22 + (Mod(v, 5) == 0 ? .1 : 0));
    };

    public static Mat Stones(Color[] r, double size = 10, double add = 0) => (in Hit h) =>
    {
        double u = h.U, v = h.V, b1 = 1e9, b2 = 1e9, bx = 0, by = 0, tone = 0, gy = Math.Floor(v / (size * .8));
        for (double j = gy - 1; j <= gy + 1; j++)
        {
            double off = Mod(j, 2) * .5, gx = Math.Floor(u / size - off);
            for (double i = gx - 1; i <= gx + 1; i++)
            {
                double dx = u - (i + .5 + off + (Hash(i, j, 2) - .5) * .4) * size, dy = v / .8 - (j + .5 + (Hash(i, j, 3) - .5) * .32) * size;
                double d = Math.Max(Math.Sqrt(dx * dx + dy * dy), .99 * Math.Max(Math.Abs(dx), Math.Abs(dy)));
                if (d < b1) { b2 = b1; b1 = d; bx = dx; by = dy; tone = (Hash(i, j, 4) - .5) * .24; } else if (d < b2) b2 = d;
            }
        }
        if (b2 - b1 < 1.5) return new(r, Math.Min(h.L - .34, .14));
        return new(r, h.L + add + tone - (bx * .7 + by) / size * .42 - (b2 - b1 < 2.9 ? .1 : 0));
    };

    /// <summary>Overlapping slates: u along the course, v down the slope.</summary>
    public static double Slates(double u, double v)
    {
        v = Math.Floor(v + 7000); double row = Math.Floor(v / 7), x = Math.Floor(u + 900) + Mod(row, 2) * 4, col = Math.Floor(x / 9), fx = Mod(x, 9), fy = Mod(v, 7);
        double s = (Hash(col, row, 1) - .5) * .17 + .13 * fy / 7;
        if (fy == 0) s -= .2;
        if (fx == 8) s -= .18;
        if (fy == 6 || fy == 5 && (fx < 1 || fx > 6)) s -= .42;
        return s;
    }

    /// <summary>A material with something else in places: decals give null where they don't cover it.</summary>
    public static Mat With(this Mat under, params Func<Hit, Ink?>[] decals) => (in Hit h) =>
    {
        for (int i = decals.Length - 1; i >= 0; i--) if (decals[i](h) is { } ink) return ink;
        return under(h);
    };
    static readonly Color Lead = new("2a1820");

    /// <summary>A small leaded window on a front wall, its corner x across and up pixels above the ground.</summary>
    public static Func<Hit, Ink?> Window(double x, double up, bool lit, int w = 14, int hh = 15, Color[]? frame = null) => h =>
    {
        if (!h.Front) return null;
        double dx = Math.Floor(h.X - x), dy = Math.Floor(up + hh - h.Up);
        if (dx < -3 || dy < -2 || dx >= w + 3 || dy >= hh + 4) return null;
        if (dy >= hh + 1) return new(frame ?? Ramps.Beam, dy == hh + 1 ? .85 : .62);
        if (dx < -2 || dx >= w + 2) return null;
        if (dx < 0 || dy < 0 || dx >= w || dy >= hh) return new(frame ?? Ramps.Beam, .6);
        if (dy < 1 || dx == w / 2 || dy == hh / 2) return new(null, 0, Lead);
        if (!lit) return new(Ramps.Navy, .5 - .3 * dy / hh + (Math.Abs(dx + dy - w * .8) < 1.5 ? .4 : 0));
        double a = (dx - w / 2.0) / w, b = (dy - hh * .55) / hh, r = Math.Sqrt(a * a + b * b);
        return new(null, 0, new Color(r < .34 ? "ffcc68" : r < .52 ? "e09840" : "a8582c"));
    };

    /// <summary>The tall round-topped windows of the rich part of town and the temple.</summary>
    public static Func<Hit, Ink?> TallWindow(double x, double up, int w, int hh, Color[] frame, Color[] glass, int bars = 2, bool blind = false) => h =>
    {
        if (!h.Front) return null;
        double dx = Math.Floor(h.X - x), dy = Math.Floor(up + hh - h.Up);
        if (!Arched(dx, dy, w, hh, 3)) return null;
        if (!Arched(dx, dy, w, hh, 0)) return new(frame, dx < 0 ? .72 : .5);
        if (blind && dy > hh * .42) return dx == w / 2 ? new(Ramps.Beam, .6) : new(Ramps.Gold, dy > hh * .7 ? .68 : .78);
        if (Mod(dx + 1, (w + 1) / bars) == 0 && dx < w - 1 || bars > 2 && Mod(dy, 8) == 7) return new(frame == Ramps.Gold ? Ramps.Beam : Ramps.Black, .3);
        return new(glass, .72 - .45 * dy / hh);
    };

    static bool Arched(double dx, double dy, double w, double h, double grow)
    {
        if (dx < -grow || dx >= w + grow || dy < -grow || dy >= h) return false;
        double r = w / 2;
        return dy >= r || (dx + .5 - r) * (dx + .5 - r) + (dy - r) * (dy - r) <= (r + grow) * (r + grow);
    }

    /// <summary>An arched plank door in a stone surround, standing on the ground.</summary>
    public static Func<Hit, Ink?> Door(double x, int w = 22, int hh = 34, Color[]? wood = null, Color[]? frame = null, bool twin = false, double floor = 0) => h =>
    {
        if (!h.Front) return null;
        double dx = Math.Floor(h.X - x), dy = Math.Floor(floor + hh - h.Up);
        if (!Arched(dx, dy, w, hh, 4)) return null;
        if (!Arched(dx, dy, w, hh, 1)) return new(frame ?? Ramps.Stone, .68 - .12 * Mod(Math.Floor(dy / 7), 2));
        if (!Arched(dx, dy, w, hh, 0)) return new(Ramps.Black, .08);
        if (twin && Math.Abs(dx - w / 2.0) < 1) return new(Ramps.Black, .1);
        if (Math.Abs(dy - hh * .62) < 1.6 && (twin ? Math.Abs(Math.Abs(dx + .5 - w / 2.0) - 4) < 1.4 : Math.Abs(dx - w + 4) < 1.4)) return new(Ramps.Gold, .85);
        if (!twin && (Math.Abs(dy - hh * .36) < 1 || Math.Abs(dy - hh + 7) < 1)) return new(Ramps.Iron, .62);
        return new(wood ?? Ramps.Umber, .56 + (Mod(dx, 5) == 4 ? -.36 : Mod(dx, 5) == 0 ? .1 : 0) - (dy < 4 ? .12 : 0));
    };

    /// <summary>Part of an object's old picture, laid on a front face: x across, up pixels above the ground.</summary>
    public static Func<Hit, Ink?> Paste(Old old, int sx, int sy, int w, int hh, double x, double up) => h =>
    {
        if (!h.Front && h.ND > -.4) return null;
        int dx = (int)Math.Floor(h.X - x), dy = (int)Math.Floor(up + hh - h.Up);
        if (dx < 0 || dy < 0 || dx >= w || dy >= hh) return null;
        var c = old[sx + dx, sy + dy];
        return c.A > .78f ? new(null, 0, c) : null;
    };

    /// <summary>The same on a flat top, its far left corner at x, d.</summary>
    public static Func<Hit, Ink?> Laid(Old old, int sx, int sy, int w, int hh, double x, double d) => h =>
    {
        if (!h.Top) return null;
        int dx = (int)Math.Floor(h.X - x), dy = (int)Math.Floor((d - h.D) * Pic.KD);
        if (dx < 0 || dy < 0 || dx >= w || dy >= hh) return null;
        var c = old[sx + dx, sy + dy];
        return c.A > .78f ? new(null, 0, c) : null;
    };

    public static Func<Hit, Ink?> When(Func<Hit, bool> where, Mat m) => h => where(h) ? m(h) : null;
    public static Func<Hit, Ink?> When(Func<Hit, bool> where, Color[] r, double add = 0) => h => where(h) ? new Ink(r, h.L + add) : null;

    /// <summary>Water, from above: streaks that drift over the frames.</summary>
    public static Mat Liquid(Color[] r, double l = .5) => (in Hit h) =>
    {
        double a = Math.Sin(h.X * .33 + h.D * .5 + Pic.Frame * Math.PI / 2) + .7 * Math.Sin(h.D * .75 - h.X * .12 - Pic.Frame * Math.PI / 2);
        return new(r, l + (a > 1.1 ? .3 : a > .35 ? .1 : a < -1.1 ? -.14 : 0));
    };

    public static Func<Hit, Ink?> Dial(double x, double up, double r, double angle) => h =>
    {
        if (h.ND > -.4) return null;
        double dx = h.X - x, dy = h.Up - up, q = Math.Sqrt(dx * dx + dy * dy);
        if (q > r) return null;
        if (q > r - 1.6) return new(Ramps.Gold, dx + dy < 0 ? .5 : .8);
        double c = Math.Cos(angle), s = Math.Sin(angle), t = dx * c + dy * s;
        return t > 0 && t < r - 3 && Math.Abs(dx * s - dy * c) < .8 ? new(Ramps.Cloth, .5) : new(Ramps.Ivory, .9 - .1 * q / r);
    };
}
