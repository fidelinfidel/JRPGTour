using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Godot;
using static JRPGTour.AngledTiles.Mats;
using R = JRPGTour.AngledTiles.Ramps;

namespace JRPGTour.AngledTiles;

/// <summary>
/// MisterJRPG's lair: shelves packed with games, walls, the streaming desk and the rest, from the same raised angle as the
/// other areas. There were never any flat pictures of these, so this makes the whole area: its sheet, its layout list, its
/// tileset (the ground is the city's) and the props that events change, which are sprites:
///   $!Lair (the landmark), $!Lair_Seal, $!Lair_Pedestal (cartridge / empty / disc case), $!Lair_Sword (there / taken),
///   $!Lair_Door (wants Disc 2 / open / the PS2 wing)
///   Godot --headless --path . res://tools/tiles/angled/build.tscn -- lair
/// </summary>
public static class Lair
{
    const int T = 32, Wide = 16;

    /// <summary>Tiles across, tiles down, how many of the bottom rows are solid (one can walk behind the rest; -1: behind all of it), the drawing.</summary>
    record Thing(int W, int H, int Solid, Action<Pic> Draw);

    static readonly Color[] Grey = R.White, Dark = R.Black;
    static readonly Color[] Labels = new[] { "d84848", "4878d8", "48a858", "e8b838", "a050c0", "e87830", "f0f0f0", "38b8c0", "303050" }.Select(c => new Color(c)).ToArray();
    static readonly Mat Black = Plain(R.Noir, .04, .04);

    // ---- lettering, five dots high

    static readonly Dictionary<char, string> Font = new()
    {
        ['L'] = "4,4,4,4,7", ['I'] = "7,2,2,2,7", ['V'] = "5,5,5,5,2", ['E'] = "7,4,6,4,7", ['D'] = "6,5,5,5,6", ['S'] = "7,4,7,1,7", ['C'] = "7,4,4,4,7", ['2'] = "7,1,7,4,7",
    };

    static void Say(Pic p, string text, int x, int y, Color c)
    {
        foreach (char ch in text)
        {
            if (Font.TryGetValue(ch, out var rows))
                for (int j = 0; j < 5; j++) for (int i = 0; i < 3; i++) if ((int.Parse(rows.Split(',')[j]) >> (2 - i) & 1) == 1) p.Put(x + i, y + j, c);
            x += ch == ' ' ? 2 : 4;
        }
    }

    // ---- the shelves

    static Ink? Cartridge(int slot, int row, double sx, double y, int seed)
    {
        if (y >= 8) return null;
        if (sx >= 3) return new(null, 0, new Color("5c5a68"));
        var label = Labels[(int)(Hash(slot, row, seed) * Labels.Length)];
        if (y >= 7) return new(null, 0, new Color("e4e2ea"));                                     // the tops catch the light
        if (sx is >= 1 and < 3 && y is >= 2 and < 6) return new(null, 0, y >= 5 ? label.Lightened(.25f) : label);
        return new(null, 0, new Color(sx < 1 ? "c4c2cc" : "a6a4b0"));
    }

    static Ink? Case(int slot, int row, double sx, double y, int seed)
    {
        double tall = Hash(slot / 6, row, seed + 5) < .15 ? 9 : 8;
        if (sx >= 2) return new(null, 0, new Color("0e0e16"));
        if (y >= tall) return null;
        if (y >= tall - 1) return new(null, 0, new Color("9aa4b8"));
        double k = Hash(slot, row, seed);
        var spine = new Color(k < .45 ? "20222e" : k < .6 ? "e8e8ec" : k < .72 ? "28407c" : k < .84 ? "7c2430" : k < .93 ? "3c5c40" : "c89c38");
        if (y is >= 2 and < 6) return new(null, 0, k < .45 ? Labels[(int)(Hash(slot, row, seed + 1) * Labels.Length)] : spine.Darkened(.3f));
        return new(null, 0, sx < 1 ? spine.Lightened(.12f) : spine);
    }

    /// <summary>A black case of three bays, shelf over shelf. full is how much of each shelf has games on it.</summary>
    static void Shelf(Pic p, bool discs, int seed, double full = 1, int rows = 6, Action<Pic, double>? above = null)
    {
        const double pitch = 10;
        double z1 = (rows * pitch + 6) / Pic.KZ;
        int pic = discs ? 3 : 4;
        p.Box(1, 95, 0, 16, 0, z1, Black.With(h =>
        {
            if (!h.Front || h.Up < 4 || h.Up >= 4 + rows * pitch) return null;
            double x = Math.Floor(h.X) - 4, bay = Math.Floor(x / 30), bx = x - bay * 30, row = Math.Floor((h.Up - 4) / pitch), y = Math.Floor(h.Up - 4 - row * pitch);
            if (x < 0 || bay > 2 || bx >= 28) return null;
            if (y >= pitch - 1) return new Ink(R.Noir, .62);                                       // the board above
            int slot = (int)(bx / pic);
            double here = full >= 1 ? 1 : Math.Clamp(full + (Hash(bay, row, seed + 9) - .5) * .9, 0, 1);
            bool there = slot < here * 28 / pic && (slot + 1) * pic <= 29;
            int id = slot + (int)bay * 40;
            var ink = !there ? null : discs ? Case(id, (int)row, bx - slot * pic, y, seed) : Cartridge(id, (int)row, bx - slot * pic, y, seed);
            return ink ?? new Ink(null, 0, new Color(y < 1 ? "2c2836" : "14121c"));                // the back of the shelf
        }));
        p.Box(-1, 97, -1, 17, z1, z1 + 3, Plain(R.Noir, .14, .04));
        above?.Invoke(p, z1 + 3);
    }

    static void Console(Pic p, double x, double d, double z)
    {
        p.Box(x, x + 26, d, d + 12, z, z + 6, Plain(Grey, -.02).With(When(h => h.Front && h.Z < z + 2, Grey, -.18)));
        p.Box(x + 6, x + 20, d + 5, d + 10, z + 6, z + 8, Plain(Grey, -.12));
        foreach (double b in new[] { 3.0, 20 }) p.Box(x + b, x + b + 4, d + 1.5, d + 4, z + 6, z + 7.4, Plain(new[] { new Color("30204c"), new Color("6c50a8"), new Color("a890e0") }));
    }

    static void Handheld(Pic p, double x, double d, double z, string shell)
    {
        var c = new Color(shell);
        var ramp = new[] { c.Darkened(.6f), c.Darkened(.3f), c, c.Lightened(.3f) };
        p.Box(x, x + 20, d, d + 3, z, z + 10, Plain(ramp).With(h => h.Front && h.X > x + 4 && h.X < x + 16 && h.Z > z + 2 && h.Z < z + 8.5 ? new Ink(R.Azure, .25 + (h.X - x) / 60) : null,
            h => h.Front && Math.Abs(h.X - x - 2) < 1 && Math.Abs(h.Z - z - 6) < 1 || h.Front && Math.Abs(h.X - x - 18) < 1 && Math.Abs(h.Z - z - 6) < 1 ? new Ink(Dark, .2) : null));
    }

    static void Figure(Pic p, double x, double d, double z, Color[] coat)
    {
        p.Cyl(x, d, 4, z, z + 1.5, Plain(Dark, .2)); p.Cyl(x, d, 2.6, z + 1.5, z + 8, Plain(coat, .08)); p.Ball(x, d, z + 11.5, 3.6, 3.4, 3.8, Plain(R.Skin, .06)); p.Ball(x, d + 1, z + 13, 3.8, 3.4, 3, Plain(R.Beam));
    }

    // ---- the rest of the furniture

    /// <summary>A row of flat cases for each step up, not quite straight.</summary>
    static void Stack(Pic p, double cx, double d, int n, int seed)
    {
        for (int i = 0; i < n; i++)
        {
            double off = (Hash(i, 3, seed) - .5) * 4 + Math.Sin(i * .5 + seed) * 1.6;
            var c = Labels[(int)(Hash(i, 1, seed) * Labels.Length)];
            bool dark = Hash(i, 2, seed) < .6;
            p.Box(cx - 9 + off, cx + 9 + off, d, d + 13, i * 3.6, i * 3.6 + 3.2, Plain(dark ? R.DarkSteel : Grey, dark ? .06 : -.06, .02).With(
                h => h.Front && h.X > cx - 6 + off && h.X < cx + 4 + off ? new Ink(null, 0, c) : null,
                h => h.Top && Math.Abs(h.X - cx - off) < 6.5 && h.D > d + 2 && h.D < d + 11 ? new Ink(null, 0, c.Lightened(.1f)) : null));
        }
    }

    static void Box(Pic p, double x0, double x1, double d0, double d1, double z0, double z1) =>
        p.Box(x0, x1, d0, d1, z0, z1, Plain(R.Sand, -.12, .04).With(When(h => (h.Top || h.Front) && Math.Abs(h.X - (x0 + x1) / 2) < 2, R.Sand, .06)));

    /// <summary>A monitor on a stand, something different on each.</summary>
    static void Monitor(Pic p, double x0, double x1, double d, double z, double tall, Func<double, double, Color> screen)
    {
        double mid = (x0 + x1) / 2;
        p.Box(mid - 5, mid + 5, d + 1, d + 8, z, z + 1.5, Black); p.Box(mid - 1.5, mid + 1.5, d + 3, d + 5, z, z + 6, Black);
        p.Box(x0, x1, d, d + 4, z + 5, z + 5 + tall, Plain(Dark, .1).With(h =>
        {
            double u = Math.Floor(h.X - x0) - 2, v = Math.Floor((z + 5 + tall - h.Z) * Pic.KZ) - 2;
            return h.Front && u >= 0 && u < x1 - x0 - 4 && v >= 0 && v < tall * Pic.KZ - 4 ? new Ink(null, 0, screen(u, v)) : null;
        }));
    }

    static Color Chat(double u, double v) => v % 3 == 2 || u < 1 || u > 5 + Hash(Math.Floor(v / 3), 4) * 14 ? new Color("18142a") : u < 5 ? Labels[(int)(Hash(Math.Floor(v / 3), 8) * 6)] : new Color("d8d4e8");

    /// <summary>Someone else's very long cutscene: two people on a cliff at sunset, and black bars.</summary>
    static Color Cutscene(double u, double v)
    {
        if (v < 3 || v > 21) return new Color("06060c");
        if (u is 9 or 10 && v > 11 && v < 17) return new Color(v < 13 ? "f0c8a0" : "4858b0");
        if (u is 15 or 16 && v > 11 && v < 17) return new Color(v < 13 ? "f0c8a0" : "b04858");
        if (v >= 17) return new Color(v < 18 ? "6c4c40" : "38283c");
        if ((u - 26) * (u - 26) + (v - 12) * (v - 12) < 14) return new Color("fff0b0");
        return new Color(v < 7 ? "683c78" : v < 11 ? "c05870" : v < 14 ? "f09058" : "f8c070");
    }

    static Color Self(double u, double v)
    {
        double a = u - 9, b = v - 9;
        if (a * a + b * b < 14 && b > -2) return new Color(b > 1 ? "28180f" : "e0b090");
        if (a * a + (b + 1) * (b + 1) < 26 && b < 4) return new Color("1c1210");
        return new Color(v > 14 && Math.Abs(a) < 7 ? "a83840" : "503c88");
    }

    static void Desk(Pic p)
    {
        p.Box(3, 9, 3, 28, 0, 27, Black); p.Box(87, 93, 3, 28, 0, 27, Black); p.Box(64, 87, 5, 27, 0, 27, Black.With(h => h.Front && Math.Abs(h.Z % 9 - 5) < .8 && Math.Abs(h.X - 75) < 4 ? new Ink(Grey, .5) : null));
        p.Box(12, 30, 12, 27, 0, 24, Plain(Dark, .12).With(h => h.Front && h.X > 26 && h.Z % 4 < 2 ? new Ink(null, 0, new Color("a058f0")) : null)); // the PC
        p.Box(1, 95, 0, 31, 27, 30, Plain(R.Noir, .16, .05).With(h => h.Front && h.Z < 28.2 ? new Ink(null, 0, new Color("8048d0")) : null));
        Monitor(p, 3, 27, 18, 30, 27, Chat); Monitor(p, 28, 68, 20, 30, 34, Cutscene); Monitor(p, 69, 93, 18, 30, 27, Self);
        p.Box(34, 62, 4, 11, 30, 31.4, Plain(R.DarkSteel, .1).With(h => h.Top && (int)h.X % 3 != 0 && (int)h.D % 3 != 0 ? new Ink(Grey, .35) : null));      // keys
        p.Ball(68, 7, 31, 2, 3, 1.6, Plain(Grey)); p.Rod((14, 8, 30), (20, 6, 42), 1, Plain(R.Iron, .2)); p.Ball(21, 6, 43, 3, 3, 4, Plain(Dark, .3)); // mouse, microphone
        p.Cyl(82, 7, 3, 30, 36, Plain(R.Rose, .1));                                                // coffee
    }

    /// <summary>The back of it, for whoever sits at the desk to be behind.</summary>
    static void Chair(Pic p)
    {
        p.Cyl(15.5, 6, 6, 0, 2, Plain(Dark, .1)); p.Cyl(15.5, 6, 1.5, 2, 7, Plain(R.Iron));
        p.Add(6, 25, 2, 6, 5, 15, Plain(Dark, .14).With(When(h => Math.Abs(h.X - 15.5) < 4.5 && h.Front, Purple, .1)), (x, _, z) => z < 12 || Math.Abs(x - 15.5) < 9.5 - (z - 12));
    }

    static void Sofa(Pic p, string name)
    {
        var o = new Dictionary<string, Action<Pic, Func<string, Old>>>();
        CityProps.All(o);
        o[name](p, _ => throw new InvalidOperationException(name + " needs a flat picture"));
    }

    static void Wall(Pic p) => p.Box(-9, 105, -5, 9, 0, 62, (in Hit h) =>
    {
        if (h.Top) return new(R.Noir, .5);
        double u = h.U + 960, v = h.Up;
        if (v < 7) return new(R.Noir, v is >= 5 ? .62 : .3);
        if (v >= 49) return new(R.Noir, .7);
        double a = u % 16, b = (v - 7) % 14;                                                       // foam panels, every other one turned
        bool turn = ((int)(u / 16) + (int)((v - 7) / 14)) % 2 == 0;
        double t = (turn ? a : b) % 4;
        return new(Purple, a < 1 || b < 1 ? .2 : t < 1 ? .66 : t < 2 ? .5 : .36);
    });
    static readonly Color[] Purple = { new("1c1630"), new("2a2244"), new("3a3058"), new("4c406e"), new("605488"), new("7a6ca4") };

    static void LiveSign(Pic p)
    {
        p.Box(10, 54, 0, 5, 3, 25, Plain(Dark, .16).With(h => h.Front && h.X > 12 && h.X < 52 && h.Z > 5.5 && h.Z < 22.5 ? new Ink(null, 0, new Color("e02838")) : null));
        p.Over.Add(q =>
        {
            q.Oval(18, 17, 2.6, 2.6, new Color("ffffff"));
            Say(q, "LIVE", 26, 15, new Color("ffffff"));
        });
    }

    /// <summary>A game pad from before sticks, as a rug.</summary>
    static void PadRug(Pic p) => p.Over.Add(whole =>
    {
        var q = new Pic(128, 64);
        bool Shape(double x, double y, double g) =>
            Math.Pow((x - 31) / (28 + g), 2) + Math.Pow((y - 33) / (24 + g), 2) <= 1 || Math.Pow((x - 97) / (28 + g), 2) + Math.Pow((y - 33) / (24 + g), 2) <= 1 || x > 31 && x < 97 && Math.Abs(y - 27) < 15 + g;
        q.Paint((x, y) => Shape(x, y, 1.5), new Color("504e60")); q.Paint((x, y) => Shape(x, y, 0), new Color("c4c2cc"));
        q.Paint((x, y) => Shape(x, y, -3) && !Shape(x, y, -4.5), new Color("a8a6b4"));
        q.Oval(97, 32, 19, 15, new Color("8c8a9a"));
        q.Paint((x, y) => Math.Abs(x - 31) < 4 && Math.Abs(y - 33) < 11 || Math.Abs(x - 31) < 13 && Math.Abs(y - 33) < 3.4, new Color("3c3a48"));
        foreach (var (x, y, c) in new[] { (97, 22, "8878c8"), (85, 32, "8878c8"), (109, 32, "5c40a0"), (97, 42, "5c40a0") }) q.Oval(x, y, 5, 4, new Color(c));
        foreach (double x in new[] { 56.0, 68 }) q.Paint((a, b) => Math.Abs(a - x - (30 - b) * .6) < 4 && Math.Abs(b - 30) < 3, new Color("5c5a6a"));
        q.Paint((x, y) => Shape(x, y, 0) && ((int)x + (int)y * 3) % 7 == 0, new Color("000000"), .05);   // it's woven
        for (int y = 0; y < 64; y++) for (int x = 0; x < 128; x++) whole.Px[y * whole.W + x + 16] = q.Px[y * 128 + x];   // in the middle of five tiles
    });

    static void PurpleRug(Pic p) => p.Over.Add(q =>
    {
        q.Paint((x, y) => x >= 2 && x < 94 && y >= 4 && y < 60, new Color("3c2c68"));
        q.Paint((x, y) => x >= 5 && x < 91 && y >= 7 && y < 57, new Color("6c50a8"));
        q.Paint((x, y) => x >= 8 && x < 88 && y >= 10 && y < 54, new Color("543c88"));
        q.Paint((x, y) => x >= 8 && x < 88 && y >= 10 && y < 54 && ((int)(x / 4) + (int)(y / 3)) % 2 == 0, new Color("5c4494"));
        q.Paint((x, y) => (x < 2 || x >= 94) && x >= 0 && x < 96 && y >= 4 && y < 60 && (int)y % 3 != 0, new Color("a890e0"));
    });

    static readonly Dictionary<string, Thing> Things = new()
    {
        ["lair wall"] = new(3, 2, 2, Wall),
        ["cartridge shelf"] = new(3, 3, 1, p => Shelf(p, false, 1, above: (q, z) => { Console(q, 8, 2, z); Figure(q, 48, 7, z, R.Cloth); Figure(q, 62, 7, z, R.Navy); Console(q, 70, 2, z); })),
        ["cartridge shelf B"] = new(3, 3, 1, p => Shelf(p, false, 2, above: (q, z) => { Handheld(q, 6, 5, z, "b8b8a8"); Handheld(q, 29, 5, z, "a82838"); Handheld(q, 52, 5, z, "e8e8f0"); Figure(q, 84, 7, z, R.Moss); })),
        ["cartridge shelf C"] = new(3, 3, 1, p => Shelf(p, false, 3, above: (q, z) => { Box(q, 6, 30, 2, 13, z, z + 9); Figure(q, 44, 7, z, R.Gold); Handheld(q, 60, 5, z, "384c98"); })),
        ["disc shelf"] = new(3, 3, 1, p => Shelf(p, true, 4, above: (q, z) => { Handheld(q, 5, 5, z, "e8e8f0"); Figure(q, 38, 7, z, R.Navy); Handheld(q, 52, 5, z, "a82838"); Figure(q, 86, 7, z, R.Rose); })),
        ["disc shelf B"] = new(3, 3, 1, p => Shelf(p, true, 5, above: (q, z) => { Box(q, 60, 88, 2, 13, z, z + 8); Figure(q, 16, 7, z, R.Azul); })),
        ["disc shelf half"] = new(3, 3, 1, p => Shelf(p, true, 6, .45, above: (q, z) => Box(q, 10, 38, 2, 13, z, z + 9))),
        ["stream desk"] = new(3, 3, 1, Desk),
        ["gaming chair"] = new(1, 1, -1, Chair),
        ["live sign"] = new(2, 1, 1, LiveSign),
        ["case tower"] = new(1, 2, 1, p => Stack(p, 16, 2, 13, 3)),
        ["case tower B"] = new(1, 2, 1, p => Stack(p, 16, 2, 11, 8)),
        ["case tower C"] = new(1, 2, 1, p => Stack(p, 16, 2, 14, 12)),
        ["case piles"] = new(2, 2, 1, p => { Stack(p, 18, 9, 9, 21); Stack(p, 45, 10, 12, 22); Stack(p, 32, -2, 4, 23); }),
        ["cardboard box"] = new(1, 1, 1, p => Box(p, 3, 29, 0, 16, 0, 15)),
        ["cardboard boxes"] = new(2, 2, 1, p => { Box(p, 3, 31, 2, 20, 0, 18); Box(p, 34, 60, 0, 17, 0, 14); Box(p, 9, 34, 4, 19, 18, 33); }),
        ["barrel"] = new(1, 1, 1, p => CityProps.Barrel(p, 15.5, 11, 10.5, 20, R.Umber, R.Iron)),
        ["couch"] = new(3, 2, 1, p => Sofa(p, "couch")),
        ["pad rug"] = new(5, 2, 0, PadRug),
        ["purple rug"] = new(3, 2, 0, PurpleRug),
    };

    // ---- what events change

    static void Pedestal(Pic p, int kind)
    {
        p.Box(5, 27, 1, 19, 0, 4, Plain(R.Stone, .04)); p.Box(8, 24, 3, 17, 4, 21, Plain(R.Stone, .08).With(h => h.Front && h.Up > 9 && h.Up < 14 && h.X > 10 && h.X < 22 ? new Ink(R.Gold, h.Up > 13 ? .9 : .72) : null));
        p.Box(6, 26, 1, 19, 21, 24, Plain(R.Stone, .14).With(When(h => h.Top && h.X > 8 && h.X < 24 && h.D > 3 && h.D < 17, kind == 1 ? R.Noir : R.Cloth, .02)));
        if (kind == 0)
            p.Box(7, 25, 8, 12, 24, 41, Plain(Grey, -.1).With(h => h.Front && h.X > 10 && h.X < 22 && h.Z > 28 && h.Z < 38 ? new Ink(null, 0, new Color(h.Z > 35 ? "f0e8d0" : h.X - 10 > h.Z - 28 ? "c84850" : "4868c0")) : null, When(h => h.Front && (h.X < 9 || h.X > 23) && (int)h.Z % 3 == 0, Grey, -.3)));
        if (kind == 2)
        {
            p.Box(9, 24, 8, 11, 24, 41, Plain(R.DarkSteel, .1).With(h => h.Front && h.X > 11.5 && h.Z > 25.5 && h.Z < 39.5 ? new Ink(null, 0, new Color(h.Z > 36 ? "e8e8f0" : (h.X + h.Z) % 9 < 4 ? "386cb0" : "284878")) : null));
            p.Over.Add(q => { double y = q.Row(4, 27); q.Oval(20, y, 5, 5, new Color("aab4c8")); q.Oval(19, y - 1, 3, 3, new Color("dce8f4")); q.Oval(20, y, 1.4, 1.4, new Color("40405c")); });
        }
    }

    static void Sword(Pic p, bool there)
    {
        p.Box(4, 28, 2, 16, 0, 6, Plain(R.Umber, .02)); p.Box(6, 26, 4, 14, 6, 9, Plain(R.Cloth, .06));
        if (!there) return;
        p.Box(14, 18, 8, 10, 9, 42, Plain(R.Steel, .22).With(When(h => h.Front && h.X > 16, R.Steel, .02)));
        p.Box(15, 17, 8, 10, 42, 45, Plain(R.Steel, .3));
        p.Over.Add(q => { foreach (var (x, y) in new[] { (15, 22), (12, 27), (20, 17) }) { q.Put(x, y, new Color("ffffff")); q.Put(x - 1, y, new Color("ffffff"), .5); q.Put(x + 1, y, new Color("ffffff"), .5); q.Put(x, y - 1, new Color("ffffff"), .5); q.Put(x, y + 1, new Color("ffffff"), .5); } });
        p.Box(9, 23, 7, 11, 13, 16, Plain(R.Gold, .12));
    }

    /// <summary>In a wall two tiles high. kind: 0 wants Disc 2, 1 open, 2 the PS2 wing.</summary>
    static void Doorway(Pic p, int kind)
    {
        var frame = kind == 2 ? Plain(Dark, .1) : Plain(Grey, -.24);
        p.Box(4, 44, -4, 3, 0, 58, frame.With(h =>
        {
            if (!h.Front || h.X < 9 || h.X >= 39 || h.Up >= 44) return null;
            if (kind == 1) return new Ink(null, 0, new Color(h.Up < 5 ? "463a68" : h.Up < 9 ? "2a2244" : "100c1c"));
            bool seam = Math.Abs(h.X - 24) < .9;
            if (kind == 2) return seam ? new Ink(null, 0, new Color("58a0ff")) : new Ink(Dark, .22 + ((int)h.X % 5 == 0 ? .14 : 0));
            return new Ink(R.DarkSteel, h.Up >= 42 ? .7 : (int)h.Up % 11 == 0 ? .2 : .44);
        }));
        if (kind == 0) p.Over.Add(q =>
        {
            q.Oval(23.5, 39, 11, 11, new Color("6c7890")); q.Oval(23.5, 39, 10, 10, new Color("b8c4d8"));
            q.Paint((x, y) => (x - 23.5) * (x - 23.5) + (y - 39) * (y - 39) < 90 && Math.Abs(x - 23.5 - (y - 39)) < 3, new Color("f4f8ff"));
            q.Oval(23.5, 39, 3.4, 3.4, new Color("6c7890")); q.Oval(23.5, 39, 1.8, 1.8, new Color("181824"));
            q.Paint((x, y) => x > 12 && x < 36 && y > 51 && y < 55, new Color("0c0c14")); q.Paint((x, y) => x > 12 && x < 36 && y == 55, new Color("e02838"));
            Say(q, "DISC 2", 13, 9, new Color("ffffff"));
        });
        if (kind == 2) p.Over.Add(q =>                                                           // a paper sign, taped on
        {
            q.Paint((x, y) => x >= 14 && x < 34 && y >= 27 && y < 41, new Color("f0ecd8")); q.Paint((x, y) => x >= 16 && x < 32 && y >= 30 && y < 39 && y % 3 == 0 && x % 5 != 0, new Color("504858"));
            q.Paint((x, y) => x >= 21 && x < 27 && y >= 25 && y < 29, new Color("d8c878"));
        });
    }

    /// <summary>A hill with a console for a roof, and a light over the door.</summary>
    static void Landmark(Pic p)
    {
        p.Ball(48, 34, 0, 45, 36, 30, Leaves(R.Green, .04));
        foreach (var (x, d) in new[] { (12.0, 6.0), (84, 8), (76, -1) }) p.Ball(x, d + 4, 3, 7, 6, 7, Leaves(R.Tree, .06));
        p.Box(17, 79, 14, 58, 24, 36, Plain(Grey, -.08).With(When(h => h.Front && h.Up < 25, Grey, -.24), h => h.Front && (Math.Abs(h.X - 32) < 6 || Math.Abs(h.X - 64) < 6) && h.Z > 27 && h.Z < 33 ? new Ink(Dark, .24) : null));
        p.Box(25, 71, 28, 58, 36, 41, Plain(Grey, -.02));
        p.Box(33, 63, 36, 50, 41, 43, Plain(Grey, -.2).With(When(h => h.Top && h.D > 40 && h.D < 46, Dark, .02)));
        p.Box(38, 58, 41, 45, 43, 54, Plain(Grey, -.12).With(h => h.Front && h.X > 41 && h.X < 55 && h.Z > 45 && h.Z < 52 ? new Ink(null, 0, new Color("c84850")) : null)); // and a game in it
        foreach (double x in new[] { 21.0, 67 }) p.Box(x, x + 8, 18, 25, 36, 38.6, Plain(new[] { new Color("30204c"), new Color("6c50a8"), new Color("b098e8") }));
        p.Box(36, 60, -4, 16, 0, 26, Stones(R.Stone, 7, .04).With(Door(42, 12, 17, R.Umber, R.Noir)));
        p.Box(34, 62, -5, 14, 26, 28, Plain(R.Stone, .1));
        p.Box(38, 58, -5, -2, 28, 38, Plain(Dark, .1).With(h => h.Front && h.X > 39 && h.X < 57 && h.Z > 29 ? new Ink(null, 0, new Color("e02838")) : null));
        p.Over.Add(q => { Say(q, "LIVE", 41, (int)q.Row(-5, 38) + 2, new Color("ffffff")); q.Glow(48, q.Row(-5, 33), 13, "ff5060", .3); });
    }

    /// <summary>A slab over the cave's mouth, with a memory card's worth of small print.</summary>
    static void Seal(Pic p)
    {
        p.Box(2, 30, -3, 2, 0, 30, Plain(R.Stone, .06, .07).With(h => h.Front && (h.X < 4 || h.X > 28 || h.Up > 24) ? new Ink(R.Stone, .82) : null));
        p.Over.Add(q =>
        {
            q.Paint((x, y) => x >= 8 && x < 24 && y >= 10 && y < 19, new Color("3a3440"));
            q.Paint((x, y) => x >= 10 && x < 22 && y >= 11 && y < 18 && y % 2 == 0 && (x + y) % 5 != 0, new Color("e8d890"));
            q.Oval(15.5, 23.5, 3, 2.4, new Color("a83840")); q.Oval(15, 23, 1.4, 1, new Color("f0a890"));
        });
    }

    // ---- writing it all out

    static Color[] Render(int w, int h, Action<Pic> draw) { var p = new Pic(w, h); draw(p); return p.Render().Px; }

    static void Lay(Image im, Color[] px, int w, int h, int x, int y) { for (int b = 0; b < h; b++) for (int a = 0; a < w; a++) im.SetPixel(x + a, y + b, px[b * w + a]); }

    static void Sprite(string name, int w, int h, params Action<Pic>[] rows)
    {
        var im = Image.CreateEmpty(w * 3, h * 4, false, Image.Format.Rgba8);
        for (int r = 0; r < 4; r++) { var px = Render(w, h, rows[Math.Min(r, rows.Length - 1)]); for (int c = 0; c < 3; c++) Lay(im, px, w, h, c * w, r * h); }
        im.SavePng(ProjectSettings.GlobalizePath($"res://assets/graphics/Characters/{name}.png"));
    }

    public static int Build()
    {
        string At(string res) => ProjectSettings.GlobalizePath("res://" + res);
        var taken = new HashSet<(int, int)>();
        var place = new Dictionary<string, (int X, int Y)>();
        foreach (var (name, t) in Things)
            for (int i = 0; !place.ContainsKey(name); i++)
            {
                int x = i % Wide, y = i / Wide;
                var cells = Enumerable.Range(0, t.W * t.H).Select(k => (x + k % t.W, y + k / t.W)).ToList();
                if (x + t.W > Wide || cells.Any(taken.Contains)) continue;
                taken.UnionWith(cells); place[name] = (x, y);
            }
        int rows = taken.Max(c => c.Item2) + 1;
        var sheet = Image.CreateEmpty(Wide * T, rows * T, false, Image.Format.Rgba8);
        var tiles = new StringBuilder();
        foreach (var (name, t) in Things)
        {
            var (x, y) = place[name];
            var px = Render(t.W * T, t.H * T, t.Draw);
            Lay(sheet, px, t.W * T, t.H * T, x * T, y * T);
            for (int j = 0; j < t.H; j++) for (int i = 0; i < t.W; i++)
                tiles.Append($"{x + i}:{y + j}/0 = 0\n{x + i}:{y + j}/0/custom_data_0 = {(t.Solid == 0 ? 0 : t.Solid > 0 && j >= t.H - t.Solid ? 15 : 16)}\n{(t.Solid == 0 || t.Solid > 0 && j >= t.H - t.Solid ? "" : $"{x + i}:{y + j}/0/z_index = 2\n")}");
        }
        sheet.SavePng(At("assets/tilesets/areas/lair_objects.png"));
        System.IO.File.WriteAllText(At("tools/tiles/layout/lair.json"), "{\n" + string.Join(",\n", Things.Select(t => $" \"{t.Key}\": [{place[t.Key].X}, {place[t.Key].Y}, {t.Value.W}, {t.Value.H}]")) + "\n}\n");

        // The tileset is the city's, with these objects in place of its own.
        string city = System.IO.File.ReadAllText(At("resources/tilesets/area_city.tres")).Replace("\r", "");
        int from = city.IndexOf("[sub_resource type=\"TileSetAtlasSource\" id=\"src_1\"]", StringComparison.Ordinal), to = city.IndexOf("[sub_resource type=\"TileSetAtlasSource\" id=\"src_9\"]", StringComparison.Ordinal);
        string ours = "[sub_resource type=\"TileSetAtlasSource\" id=\"src_1\"]\nresource_name = \"Lair objects\"\ntexture = ExtResource(\"2\")\ntexture_region_size = Vector2i(32, 32)\n" + tiles + "\n";
        System.IO.File.WriteAllText(At("resources/tilesets/area_lair.tres"), (city[..from] + ours + city[to..]).Replace("city_objects.png", "lair_objects.png"));

        Sprite("$!Lair", 96, 96, Landmark);
        Sprite("$!Lair_Seal", 32, 32, Seal);
        Sprite("$!Lair_Pedestal", 32, 64, p => Pedestal(p, 0), p => Pedestal(p, 1), p => Pedestal(p, 2));
        Sprite("$!Lair_Sword", 32, 64, p => Sword(p, true), p => Sword(p, false));
        Sprite("$!Lair_Door", 48, 64, p => Doorway(p, 0), p => Doorway(p, 1), p => Doorway(p, 2));
        GD.Print($"lair: {Things.Count} objects");
        return 0;
    }
}
