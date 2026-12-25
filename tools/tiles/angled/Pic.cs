using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour.AngledTiles;

/// <summary>A place on a solid that is being painted. X runs right, D away from the viewer, Z up, all in pixels.</summary>
public struct Hit
{
    public double X, D, Z;
    /// <summary>Which way the surface faces (length 1).</summary>
    public double NX, ND, NZ;
    /// <summary>Where on the material: U across, V down.</summary>
    public double U, V;
    /// <summary>Brightness from the light, 0..1, before cast shadows.</summary>
    public double L;
    public readonly bool Front => ND < -.7;
    public readonly bool Top => NZ > .7;
    /// <summary>Pixels above the ground, as a front face shows them.</summary>
    public readonly double Up => Z * Pic.KZ;
}

/// <summary>What a material puts at a place: a ramp at a brightness, or a plain colour that light doesn't touch.</summary>
public readonly record struct Ink(Color[]? Ramp, double L, Color Plain = default);

public delegate Ink Mat(in Hit h);

public class Solid
{
    public double X0, X1, D0, D1, Z0, Z1;
    public Func<double, double, double, bool> In = null!;
    public Mat Mat = null!;
    /// <summary>Material coordinates; by default the flat of whichever way the surface faces.</summary>
    public Func<Hit, (double U, double V)>? Wrap;
    /// <summary>Which way a curved surface faces, where that is known exactly.</summary>
    public Func<double, double, double, (double X, double D, double Z)>? Faces;
    public bool Casts = true, Outlined = true;
}

/// <summary>
/// A picture of some solids, all seen from the same raised angle and lit from the upper left. This is what makes the
/// angled tiles share one look: the ground and roofs recede by KD pixels a unit, and heights rise by KZ.
/// </summary>
public class Pic
{
    public const double KD = .8, KZ = .85;
    static readonly (double X, double D, double Z) Light = Unit(-.5, -.34, .8);
    /// <summary>Which of the four moments of a moving object is being drawn.</summary>
    public static int Frame;

    public readonly int W, H;
    /// <summary>The picture row where the ground at D = 0 meets the solids.</summary>
    public readonly int Base;
    public readonly List<Solid> Solids = new();
    /// <summary>Painted flat over the finished picture: flames, smoke, glows.</summary>
    public readonly List<Action<Pic>> Over = new();
    public readonly Color[] Px;

    public Pic(int w, int h, int up = 4) { W = w; H = h; Base = h - up; Px = new Color[w * h]; }

    public double Row(double d, double z) => Base - d * KD - z * KZ;

    static (double, double, double) Unit(double x, double d, double z) { double l = Math.Sqrt(x * x + d * d + z * z); return (x / l, d / l, z / l); }

    static bool Inside(Solid s, double x, double d, double z) =>
        x >= s.X0 && x <= s.X1 && d >= s.D0 && d <= s.D1 && z >= s.Z0 && z <= s.Z1 && s.In(x, d, z);

    static readonly (double X, double D, double Z)[] Around = MakeAround();
    static (double, double, double)[] MakeAround()
    {
        var l = new List<(double, double, double)>();
        foreach (double r in new[] { .9, 1.7 })
            for (int x = -1; x <= 1; x++) for (int d = -1; d <= 1; d++) for (int z = -1; z <= 1; z++)
                if (x != 0 || d != 0 || z != 0) { var (a, b, c) = Unit(x, d, z); l.Add((a * r, b * r, c * r)); }
        return l.ToArray();
    }

    public Pic Render()
    {
        var who = new Solid?[W * H];
        var near = new double[W * H];
        var hits = new Hit[W * H];
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                double best = double.NegativeInfinity, bd = 0, px = x + .5, up = Base - (y + .5);
                Solid? hit = null;
                foreach (var s in Solids)
                {
                    if (px < s.X0 || px > s.X1 || up < s.D0 * KD + s.Z0 * KZ - 1 || up > s.D1 * KD + s.Z1 * KZ + 1) continue;
                    for (double z = Math.Min(s.Z1, (up - s.D0 * KD) / KZ); z >= s.Z0 && z >= best; z -= .4)
                    {
                        double d = (up - z * KZ) / KD;
                        if (d > s.D1) break;
                        if (!Inside(s, px, d, z)) continue;
                        best = z; bd = d; hit = s;
                        break;
                    }
                }
                if (hit == null) continue;
                who[i] = hit;
                near[i] = best * KD - bd * KZ;
                double nx = 0, nd = 0, nz = 0;
                foreach (var (ax, ad, az) in Around)
                    if (!Inside(hit, px + ax, bd + ad, best + az)) { nx += ax; nd += ad; nz += az; }
                if (hit.Faces != null) (nx, nd, nz) = hit.Faces(px, bd, best);
                double l = Math.Sqrt(nx * nx + nd * nd + nz * nz);
                if (l < .01) { nd = -1; l = 1; }
                var h = new Hit { X = px, D = bd, Z = best, NX = nx / l, ND = nd / l, NZ = nz / l };
                h.L = Math.Clamp(.29 + .46 * (h.NX * Light.X + h.ND * Light.D + h.NZ * Light.Z), .06, .95);
                (h.U, h.V) = hit.Wrap?.Invoke(h) ?? Flat(h);
                hits[i] = h;
                bool shaded = Shaded(hit, h);
                var ink = hit.Mat(h);
                if (ink.Ramp == null) { Px[i] = ink.Plain; continue; }
                var c = Ramps.At(ink.Ramp, ink.L - (shaded ? .15 : 0));
                Px[i] = shaded ? new Color(c.R * .84f, c.G * .83f, c.B * .93f) : c;
            }
        });
        // Dark edges: round the outside, and where something nearer stands in front.
        var src = (Color[])Px.Clone();
        var sides = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) };
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            int i = y * W + x;
            foreach (var (ax, ay) in sides)
            {
                int a = x + ax, b = y + ay, j = b * W + a;
                if (a < 0 || b < 0 || a >= W || b >= H || who[j] == null || !who[j]!.Outlined) continue;
                if (who[i] == null) { Px[i] = Dim(src[j], .28f); break; }
                if (near[j] > near[i] + (who[i] == who[j] ? 9 : 4)) { Px[i] = Dim(src[i], .45f); break; }
            }
        }
        foreach (var o in Over) o(this);
        return this;
    }

    static Color Dim(Color c, float f) => new(c.R * f, c.G * f, c.B * f);

    static (double, double) Flat(in Hit h)
    {
        double ax = Math.Abs(h.NX);
        if (ax > Math.Abs(h.ND) && ax > Math.Abs(h.NZ)) return (h.D * KD, -h.Z * KZ);
        return (h.X, -(h.D * KD + h.Z * KZ));
    }

    bool Shaded(Solid self, in Hit h)
    {
        double x = h.X + h.NX * 1.6, d = h.D + h.ND * 1.6, z = h.Z + h.NZ * 1.6;
        for (double s = 1; s < 84; s += 1.3)
        {
            double a = x + Light.X * s, b = d + Light.D * s, c = z + Light.Z * s;
            foreach (var o in Solids)
                if (o.Casts && Inside(o, a, b, c)) return true;
        }
        return false;
    }

    // ---------------------------------------------------------------- flat painting, for Over

    public void Put(int x, int y, Color c, double a = 1)
    {
        if (x < 0 || y < 0 || x >= W || y >= H) return;
        var p = Px[y * W + x];
        float n = (float)(a + p.A * (1 - a));
        if (n <= 0) return;
        float k = (float)(a / n);
        Px[y * W + x] = new Color(c.R * k + p.R * (1 - k), c.G * k + p.G * (1 - k), c.B * k + p.B * (1 - k), n);
    }

    public void Paint(Func<double, double, bool> where, Color c, double a = 1)
    {
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) if (where(x, y)) Put(x, y, c, a);
    }

    public void Oval(double cx, double cy, double rx, double ry, Color c, double a = 1) =>
        Paint((x, y) => (x - cx) * (x - cx) / (rx * rx) + (y - cy) * (y - cy) / (ry * ry) <= 1, c, a);

    /// <summary>A soft light in three steps, so it still reads as pixels.</summary>
    public void Glow(double cx, double cy, double r, string hex, double strength)
    {
        for (int i = 0; i < 3; i++) { double k = new[] { 1, .72, .45 }[i] * r; Oval(cx, cy, k, k, new Color(hex), strength * (.3 + .2 * i)); }
    }

    /// <summary>-1..1, once round over the four frames.</summary>
    public static double Beat(double k = 0) => Math.Sin((Frame + k) * Math.PI / 2);

    public void Flame(double x, double y, double s)
    {
        var (lean, tall) = new[] { (0d, 1d), (1d, 1.16), (0d, .86), (-1d, 1.08) }[((int)(Frame + x * 3 + y) % 4 + 4) % 4];
        var cols = new[] { "d8482c", "ffa03c", "fff0a0" };
        for (int i = 0; i < 3; i++)
        {
            double k = new[] { 1, .68, .36 }[i], w = 5 * s * k, tx = x + .5 + lean * Math.Max(1, 2.6 * s) * Math.Sqrt(k), ty = y - 13 * s * k * tall;
            Paint((a, b) => (a - x) * (a - x) / (w * w) + (b - y) * (b - y) / (w * w * 1.1) <= 1
                || b <= y && b >= ty && Math.Abs(a - (x + (tx - x) * (y - b) / (y - ty))) <= w * (1 - (y - b) / (y - ty)), new Color(cols[i]));
        }
    }

    public void Smoke(double x, double y, int n, string hex)
    {
        for (int i = -1; i < n; i++)
        {
            double u = i + Frame / 4.0, a = (.34 - .045 * Math.Max(u, 0)) * Math.Min(1, Math.Min(u + 1, n - u));
            if (a > 0) Oval(x + 2.4 * u + Math.Sin(u * 2.3), y - u * 4, Math.Max(.8, 2.6 + u * .8), Math.Max(.8, 2.2 + u * .5), new Color(hex), a);
        }
    }

    // ---------------------------------------------------------------- solids

    public Solid Add(double x0, double x1, double d0, double d1, double z0, double z1, Mat m, Func<double, double, double, bool>? inside = null)
    {
        var s = new Solid { X0 = x0, X1 = x1, D0 = d0, D1 = d1, Z0 = z0, Z1 = z1, In = inside ?? ((_, _, _) => true), Mat = m };
        Solids.Add(s);
        return s;
    }

    public Solid Box(double x0, double x1, double d0, double d1, double z0, double z1, Mat m) => Add(x0, x1, d0, d1, z0, z1, m);

    /// <summary>Something round standing up: r gives the radius at each height.</summary>
    public Solid Lathe(double cx, double cd, double z0, double z1, Func<double, double> r, Mat m)
    {
        double most = 0;
        for (double z = z0; z <= z1; z += .5) most = Math.Max(most, r(z));
        var s = Add(cx - most, cx + most, cd - most, cd + most, z0, z1, m, (x, d, z) => { double q = r(z); return (x - cx) * (x - cx) + (d - cd) * (d - cd) <= q * q; });
        s.Wrap = h => h.Top ? (h.X, -h.D * KD) : (Math.Atan2(h.X - cx, cd - h.D) * most, -h.Z * KZ);
        return s;
    }
    public Solid Cyl(double cx, double cd, double r, double z0, double z1, Mat m) => Lathe(cx, cd, z0, z1, _ => r, m);

    /// <summary>Something round lying along X.</summary>
    public Solid LyingX(double x0, double x1, double cd, double cz, Func<double, double> r, Mat m)
    {
        double most = 0;
        for (double x = x0; x <= x1; x += .5) most = Math.Max(most, r(x));
        var s = Add(x0, x1, cd - most, cd + most, cz - most, cz + most, m, (x, d, z) => { double q = r(x); return (z - cz) * (z - cz) + (d - cd) * (d - cd) <= q * q; });
        s.Wrap = h => (h.X, -Math.Atan2(h.Z - cz, cd - h.D) * most);
        return s;
    }

    /// <summary>Something round lying along D, its end facing the viewer.</summary>
    public Solid LyingD(double cx, double cz, double d0, double d1, double r, Mat m)
    {
        var s = Add(cx - r, cx + r, d0, d1, cz - r, cz + r, m, (x, _, z) => (x - cx) * (x - cx) + (z - cz) * (z - cz) <= r * r);
        s.Wrap = h => h.Front ? (h.X, -h.Z * KZ) : (Math.Atan2(h.X - cx, h.Z - cz) * r, -h.D * KD);
        return s;
    }

    public Solid Ball(double cx, double cd, double cz, double rx, double rd, double rz, Mat m)
    {
        var s = Add(cx - rx, cx + rx, cd - rd, cd + rd, cz - rz, cz + rz, m,
            (x, d, z) => (x - cx) * (x - cx) / (rx * rx) + (d - cd) * (d - cd) / (rd * rd) + (z - cz) * (z - cz) / (rz * rz) <= 1);
        s.Faces = (x, d, z) => ((x - cx) / (rx * rx), (d - cd) / (rd * rd), (z - cz) / (rz * rz));
        return s;
    }

    /// <summary>A straight rod between two points.</summary>
    public Solid Rod((double X, double D, double Z) a, (double X, double D, double Z) b, double r, Mat m)
    {
        double vx = b.X - a.X, vd = b.D - a.D, vz = b.Z - a.Z, len = vx * vx + vd * vd + vz * vz;
        return Add(Math.Min(a.X, b.X) - r, Math.Max(a.X, b.X) + r, Math.Min(a.D, b.D) - r, Math.Max(a.D, b.D) + r, Math.Min(a.Z, b.Z) - r, Math.Max(a.Z, b.Z) + r, m, (x, d, z) =>
        {
            double t = Math.Clamp(((x - a.X) * vx + (d - a.D) * vd + (z - a.Z) * vz) / len, 0, 1);
            double p = x - a.X - t * vx, q = d - a.D - t * vd, s = z - a.Z - t * vz;
            return p * p + q * q + s * s <= r * r;
        });
    }

    /// <summary>A wheel facing the viewer: a rim, four spokes and a hub.</summary>
    public void Wheel(double cx, double cz, double d0, double d1, double r, Color[] rim, Color[] hub, bool open = true)
    {
        Add(cx - r, cx + r, d0, d1, cz - r, cz + r, Mats.Plain(rim), (x, _, z) =>
        {
            double a = x - cx, b = z - cz, q = Math.Sqrt(a * a + b * b);
            return q <= r && (!open || q >= r - 2.6 || Math.Abs(a) < 1.1 || Math.Abs(b) < 1.1);
        });
        LyingD(cx, cz, d0 - 1.4, d1, Math.Max(2, r * .26), Mats.Plain(hub, .1));
    }

    /// <summary>A flat picture from the old sheet given some thickness, for things like tools and washing.</summary>
    public Solid Cut(Old old, int sx, int sy, int w, int h, double x, double up, double d0, double d1)
    {
        double z0 = up / KZ, z1 = (up + h) / KZ;
        bool At(double px, double z, out Color c)
        {
            int ax = (int)Math.Floor(px - x), ay = (int)Math.Floor(up + h - z * KZ);
            c = ax < 0 || ay < 0 || ax >= w || ay >= h ? default : old[sx + ax, sy + ay];
            return c.A > .78f;
        }
        return Add(x, x + w, d0, d1, z0, z1, (in Hit t) =>
        {
            if (!At(t.X, t.Z, out var c)) At(t.X, t.Z - .8, out c);
            return new Ink(null, 0, t.Front ? c : t.Top ? c.Lightened(.18f) : Dim(c, t.NX < 0 ? .95f : .65f));
        }, (px, _, z) => At(px, z, out Color none));
    }
}

/// <summary>An object's flat picture on the old sheet, as it was at the frame being drawn.</summary>
public class Old
{
    readonly Image _sheet;
    readonly int _x, _y, _w, _h, _step;
    public Old(Image sheet, int x, int y, int w, int h, int step) { _sheet = sheet; _x = x; _y = y; _w = w; _h = h; _step = step; }
    public Color this[int x, int y]
    {
        get
        {
            if (x < 0 || y < 0 || x >= _w || y >= _h) return default;
            var c = _sheet.GetPixel(_x + x + Pic.Frame * _step, _y + y);
            return _step == 0 || c.A > 0 ? c : _sheet.GetPixel(_x + x, _y + y); // still parts are only on the first frame
        }
    }
}
