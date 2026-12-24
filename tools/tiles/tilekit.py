"""Pixel-art drawing kit for 32px map tiles.

Everything is lit from the top left and snapped to short colour ramps, so all
areas share one look with the stock tiles. A Tile is a canvas a whole number
of 32px cells big; area scripts draw objects on it, and Area collects them
into sheets plus a Godot TileSet (see build_tiles.py).
"""
import numpy as np

T = 32


def rgb(h):
    h = h.lstrip("#")
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], float)


def ramp(dark, mid, light, n=8):
    """n colours from dark through mid to light."""
    d, m, l = rgb(dark), rgb(mid), rgb(light)
    out = []
    for i in range(n):
        t = i / (n - 1) * 2
        out.append(d + (m - d) * t if t <= 1 else m + (l - m) * (t - 1))
    return np.array(out)


def noise(h, w, seed=0, scale=1):
    """Tileable value noise in -1..1 (periodic in its own size)."""
    r = np.random.RandomState(seed)
    gh, gw = max(1, h // scale), max(1, w // scale)
    g = r.uniform(-1, 1, (gh, gw))
    if scale == 1:
        return g
    ys, xs = np.arange(h) / scale, np.arange(w) / scale
    y0, x0 = np.floor(ys).astype(int), np.floor(xs).astype(int)
    fy, fx = (ys - y0)[:, None], (xs - x0)[None, :]
    a, b = g[y0 % gh][:, x0 % gw], g[y0 % gh][:, (x0 + 1) % gw]
    c, d = g[(y0 + 1) % gh][:, x0 % gw], g[(y0 + 1) % gh][:, (x0 + 1) % gw]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


# 5x5 letters for shop signs.
FONT = {
    "A": "01110 10001 11111 10001 10001", "B": "11110 10001 11110 10001 11110", "C": "01111 10000 10000 10000 01111",
    "D": "11110 10001 10001 10001 11110", "E": "11111 10000 11110 10000 11111", "F": "11111 10000 11110 10000 10000",
    "G": "01111 10000 10011 10001 01111", "H": "10001 10001 11111 10001 10001", "I": "111 010 010 010 111",
    "K": "10001 10010 11100 10010 10001", "L": "10000 10000 10000 10000 11111", "M": "10001 11011 10101 10001 10001",
    "N": "10001 11001 10101 10011 10001", "O": "01110 10001 10001 10001 01110", "P": "11110 10001 11110 10000 10000",
    "R": "11110 10001 11110 10010 10001", "S": "01111 10000 01110 00001 11110", "T": "11111 00100 00100 00100 00100",
    "U": "10001 10001 10001 10001 01110", "V": "10001 10001 01010 01010 00100", "W": "10001 10001 10101 11011 10001",
    "X": "10001 01010 00100 01010 10001", "Y": "10001 01010 00100 00100 00100", "Z": "11111 00010 00100 01000 11111",
    "0": "01110 10001 10001 10001 01110", "1": "010 110 010 010 111", "2": "11110 00001 01110 10000 11111",
    "7": "11111 00001 00010 00100 00100", " ": "00 00 00 00 00", "!": "1 1 1 0 1", "+": "00000 00100 01110 00100 00000",
}


# Which of the FRAMES moments of a moving tile is being drawn. build_tiles.py draws every object once per frame;
# the ones that come out different are animated, so an object moves by using beat(), flow() or ripple().
FRAMES = 4
FRAME = 0


def beat(k=0.0):
    """-1..1, once round over the frames. k (in frames) shifts it, so neighbours don't move together."""
    return np.sin((FRAME + k) * 2 * np.pi / FRAMES)


def flow(t, length=8):
    """-1..1 streaks running down the tile, for falling water."""
    return np.sin((t.Y / length - FRAME / FRAMES) * 2 * np.pi)


def ripple(t, kx=.5, ky=1.0):
    """-1..1 waves drifting across the tile, for standing water."""
    return np.sin(t.X * kx + t.Y * ky + FRAME * 2 * np.pi / FRAMES)


class Tile:
    def __init__(self, cw, ch, seed=1):
        self.cw, self.ch = cw, ch
        self.w, self.h = cw * T, ch * T
        self.px = np.zeros((self.h, self.w, 4))
        self.Y, self.X = np.mgrid[0:self.h, 0:self.w].astype(float)
        self.seed = seed

    # -- masks --
    def r(self, x, y, w, h):
        return (self.X >= x) & (self.X < x + w) & (self.Y >= y) & (self.Y < y + h)

    def rr(self, x, y, w, h, rad):
        """Rounded rectangle."""
        cx = np.clip(self.X, x + rad, x + w - 1 - rad)
        cy = np.clip(self.Y, y + rad, y + h - 1 - rad)
        return self.r(x, y, w, h) & (np.hypot(self.X - cx, self.Y - cy) <= rad + .4)

    def e(self, cx, cy, rx, ry):
        return ((self.X - cx) / rx) ** 2 + ((self.Y - cy) / ry) ** 2 <= 1

    def poly(self, pts):
        inside = np.zeros((self.h, self.w), bool)
        X, Y = self.X + .5, self.Y + .5
        for i in range(len(pts)):
            (x1, y1), (x2, y2) = pts[i - 1], pts[i]
            if y1 == y2:
                continue
            c = ((y1 > Y) != (y2 > Y)) & (X < (x2 - x1) * (Y - y1) / (y2 - y1) + x1)
            inside ^= c
        return inside

    def line(self, x1, y1, x2, y2, w=1):
        L = max(1e-6, (x2 - x1) ** 2 + (y2 - y1) ** 2)
        t = np.clip(((self.X - x1) * (x2 - x1) + (self.Y - y1) * (y2 - y1)) / L, 0, 1)
        return np.hypot(self.X - x1 - t * (x2 - x1), self.Y - y1 - t * (y2 - y1)) <= w / 2

    # -- painting --
    def put(self, mask, rp, L=.5, grain=.0, seed=None, scale=1, alpha=1.0):
        """Paint mask with ramp rp at brightness L (0..1, number or array)."""
        L = np.broadcast_to(np.asarray(L, float), (self.h, self.w))
        if grain:      # mostly soft clumps, a little speckle
            sd = self.seed if seed is None else seed
            L = L + grain * (.9 * noise(self.h, self.w, sd, 4) + .28 * noise(self.h, self.w, sd + 50))
        idx = np.clip((L * len(rp)).astype(int), 0, len(rp) - 1)
        col = rp[idx]
        a = alpha
        old = self.px[mask]
        new = np.empty_like(old)
        oa = old[:, 3:4] / 255
        new[:, :3] = np.where(oa > 0, old[:, :3] * (1 - a) + col[mask] * a, col[mask])
        new[:, 3] = 255 * np.maximum(a, oa[:, 0])
        self.px[mask] = new

    def flat(self, mask, hexcol, alpha=1.0):
        self.put(mask, np.array([rgb(hexcol)]), 0, alpha=alpha)

    def dim(self, mask, f):
        """Darken (f<1) or brighten what's already painted."""
        self.px[mask, :3] = np.clip(self.px[mask, :3] * f, 0, 255)

    # -- lit solids --
    def panel(self, x, y, w, h, rp, L=.5, grain=.06, bevel=1, seed=None, fall=.12):
        """A front face: lighter towards the top, with lit top/left and dark bottom/right edges."""
        m = self.r(x, y, w, h)
        self.put(m, rp, L + fall * (.5 - (self.Y - y) / max(1, h)), grain, seed)
        for i in range(bevel):
            self.put(self.r(x + i, y + i, w - 2 * i, 1), rp, L + .3)
            self.put(self.r(x + i, y + i, 1, h - 2 * i), rp, L + .18)
            self.put(self.r(x + i, y + h - 1 - i, w - 2 * i, 1), rp, L - .28)
            self.put(self.r(x + w - 1 - i, y + i, 1, h - 2 * i), rp, L - .22)

    def box(self, x, y, w, top, front, rp, L=.45, grain=.05, seed=None):
        """A box seen from above-front: a light top face over a darker front face."""
        self.panel(x, y, w, top, rp, L + .25, grain, seed=seed, fall=.05)
        self.panel(x, y + top, w, front, rp, L, grain, seed=seed)

    def ball(self, cx, cy, rx, ry, rp, L=.5, grain=.03, k=.55):
        m = self.e(cx, cy, rx, ry)
        nx, ny = (self.X - cx) / rx, (self.Y - cy) / ry
        nz = np.sqrt(np.clip(1 - nx ** 2 - ny ** 2, 0, 1))
        self.put(m, rp, L + k * (-.5 * nx - .62 * ny + .6 * nz - .35), grain)

    def pipe_h(self, x, y, w, d, rp, L=.5, flanges=()):
        t = (self.Y - y + .5) / d
        self.put(self.r(x, y, w, d), rp, L + .42 * np.cos((t - .3) * 3.6) - .12, .03)
        for f in flanges:
            m = self.r(f, y - 2, 4, d + 4)
            t2 = (self.Y - y + 2.5) / (d + 4)
            self.put(m, rp, L + .42 * np.cos((t2 - .3) * 3.6), 0)
            self.put(self.r(f + 3, y - 2, 1, d + 4), rp, L - .3)

    def pipe_v(self, x, y, h, d, rp, L=.5, flanges=()):
        t = (self.X - x + .5) / d
        self.put(self.r(x, y, d, h), rp, L + .42 * np.cos((t - .3) * 3.6) - .12, .03)
        for f in flanges:
            m = self.r(x - 2, f, d + 4, 4)
            t2 = (self.X - x + 2.5) / (d + 4)
            self.put(m, rp, L + .42 * np.cos((t2 - .3) * 3.6), 0)
            self.put(self.r(x - 2, f + 3, d + 4, 1), rp, L - .3)

    def drum(self, cx, y, rx, h, rp, L=.5, ry=None, lid=None):
        """Upright cylinder: elliptical lid on a shaded side. y is the lid's centre."""
        ry = ry or max(2, rx * .38)
        side = (self.r(cx - rx, y, 2 * rx + 1, h) & (abs(self.X - cx) <= rx)) | self.e(cx, y + h, rx + .3, ry)
        t = (self.X - cx + rx) / (2 * rx)
        self.put(side, rp, L + .42 * np.cos((t - .3) * 3.4) - .14, .05)
        self.put(self.e(cx, y, rx + .3, ry), lid if lid is not None else rp, L + .28 - .1 * (self.X - cx) / rx, .03)

    # -- textures --
    def bricks(self, x, y, w, h, rp, bw=12, bh=6, L=.5, var=.12, mortar=.12, seed=3, m=None):
        r = np.random.RandomState(seed)
        tint = r.uniform(-var, var, (97, 89))
        row = ((self.Y - y) // bh).astype(int)
        xx = self.X - x + (row % 2) * (bw // 2)
        per = max(1, int(round(w / bw)))
        col = (xx // bw).astype(int) % per
        fx, fy = xx % bw, (self.Y - y) % bh
        S = L + tint[row % 97, col % 89]
        S = np.where(fy == 0, S + .16, S)
        S = np.where(fx == 0, S + .06, S)
        S = np.where(fy == bh - 1, mortar, S)
        S = np.where(fx == bw - 1, mortar, S)
        self.put(self.r(x, y, w, h) & (True if m is None else m), rp, S, .05, seed)

    def planks_h(self, x, y, w, h, rp, ph=8, L=.5, seed=4, joints=True):
        r = np.random.RandomState(seed)
        row = ((self.Y - y) // ph).astype(int)
        t = r.uniform(-.09, .09, 64)
        j = r.randint(4, 28, 64)
        S = L + t[row % 64]
        S = S + .05 * np.sin(self.X * .35 + row * 2 + np.sin(self.X * .12) * 2)
        fy = (self.Y - y) % ph
        S = np.where(fy == 0, S + .13, S)
        S = np.where(fy == ph - 1, .06, S)
        if joints:
            S = np.where(((self.X - x) % 32 == j[row % 64]) & (row % 4 == seed % 4), .1, S)
        self.put(self.r(x, y, w, h), rp, S, .06, seed)

    def planks_v(self, x, y, w, h, rp, pw=8, L=.5, seed=4, m=None):
        r = np.random.RandomState(seed)
        c = ((self.X - x) // pw).astype(int)
        S = L + r.uniform(-.1, .1, 64)[c % 64] + .05 * np.sin(self.Y * .4 + c * 2)
        fx = (self.X - x) % pw
        S = np.where(fx == 0, S + .12, S)
        S = np.where(fx == pw - 1, .06, S)
        self.put(self.r(x, y, w, h) & (True if m is None else m), rp, S, .06, seed)

    def corrugated(self, x, y, w, h, rp, pw=4, L=.5, seed=5):
        S = L + .24 * np.cos((self.X - x) / pw * 2 * np.pi - .8) - .1 * (self.Y - y) / h
        self.put(self.r(x, y, w, h), rp, S, .05, seed)

    def stains(self, x, y, w, h, hexcol, n=4, seed=6, alpha=.45, length=9):
        """Rust or slime streaks running down a surface."""
        r = np.random.RandomState(seed)
        for _ in range(n):
            sx, sy, ln = r.randint(x, x + w), r.randint(y, max(y + 1, y + h // 2)), r.randint(3, length + 1)
            m = self.r(sx, sy, r.randint(1, 3), ln) & self.r(x, y, w, h) & (self.px[..., 3] > 0)
            self.flat(m, hexcol, alpha)

    def rivets(self, pts, rp, L=.8):
        for (x, y) in pts:
            self.put(self.r(x, y, 2, 2), rp, L - .45)
            self.put(self.r(x, y, 1, 1), rp, L + .1)

    def window(self, x, y, w, h, frame, glass, lit=None, cross=True, L=.5):
        self.panel(x, y, w, h, frame, L, .02)
        self.put(self.r(x + 2, y + 2, w - 4, h - 4), glass, .15 + .5 * (1 - (self.Y - y) / h))
        if lit:
            self.flat(self.r(x + 2, y + 2, w - 4, h - 4), lit, .75)
        g = self.r(x + 2, y + 2, w - 4, h - 4)
        d = (self.X - x) + (self.Y - y)
        self.put(g & (d >= w * .55) & (d < w * .55 + 3), glass, .95, alpha=.7)
        if cross:
            self.put(self.r(x + w // 2 - 1, y + 2, 2, h - 4), frame, L + .1)
            self.put(self.r(x + 2, y + h // 2 - 1, w - 4, 2), frame, L)
        self.put(self.r(x + 2, y + 2, w - 4, 1), frame, .05)

    def text(self, s, x, y, hexcol, shadow=None):
        for ch in s:
            rows = FONT[ch].split()
            for j, row in enumerate(rows):
                for i, b in enumerate(row):
                    if b == "1":
                        if shadow:
                            self.flat(self.r(x + i + 1, y + j + 1, 1, 1), shadow)
                        self.flat(self.r(x + i, y + j, 1, 1), hexcol)
            x += len(rows[0]) + 1
        return x

    @staticmethod
    def textw(s):
        return sum(len(FONT[c].split()[0]) + 1 for c in s) - 1

    def sign(self, x, y, w, h, s, board, ink, glow=False, L=.5):
        self.panel(x, y, w, h, board, L, .03)
        tx = x + (w - self.textw(s)) // 2
        ty = y + (h - 5) // 2
        if glow:
            self.flat(self.r(tx - 2, ty - 2, self.textw(s) + 4, 9), ink, .22)
        self.text(s, tx, ty, ink, None if glow else "#1a1014")

    def glow(self, cx, cy, rad, hexcol, strength=.5):
        """A soft light, stepped so it still reads as pixels."""
        d = np.hypot(self.X - cx, self.Y - cy) / rad
        for i, lim in enumerate((1, .72, .45)):
            m = d <= lim
            c = rgb(hexcol)
            a = strength * (.3 + .2 * i)
            p = self.px[m]
            oa = p[:, 3:4] / 255
            na = a + oa * (1 - a)
            p[:, :3] = (c * a + p[:, :3] * oa * (1 - a)) / na
            p[:, 3] = na[:, 0] * 255
            self.px[m] = p

    # -- finishing --
    def outline(self, dark=.28):
        """Dark edge around the silhouette, tinted by the colour next to it."""
        a = self.px[..., 3] >= 200
        src = self.px.copy()
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            sh = np.zeros_like(a)
            ys, yd = (slice(max(0, dy), self.h + min(0, dy)), slice(max(0, -dy), self.h + min(0, -dy)))
            xs, xd = (slice(max(0, dx), self.w + min(0, dx)), slice(max(0, -dx), self.w + min(0, -dx)))
            sh[yd, xd] = a[ys, xs]
            col = np.zeros_like(src)
            col[yd, xd] = src[ys, xs]
            m = sh & ~a & (self.px[..., 3] < 200)
            self.px[m, :3] = col[m, :3] * dark
            self.px[m, 3] = 255
        return self

    def shadow(self, dx=4, frac=.65, a=80):
        """Soft shadow cast to the right, under the lower part of the object."""
        al = self.px[..., 3] >= 200
        sh = np.zeros_like(al)
        for k in range(1, dx + 1):
            sh[:, k:] |= al[:, :-k]
        ys = np.where(al.any(1))[0]
        if len(ys):
            sh[:int(ys[-1] - (ys[-1] - ys[0]) * frac)] = False
        m = sh & ~al & (self.px[..., 3] < a)
        self.px[m] = [10, 8, 20, a]
        return self

    def done(self, shadow=True, outline=True):
        if outline:
            self.outline()
        if shadow:
            self.shadow()
        return self


# --- Autotiles ------------------------------------------------------------------
def edge_distance(conn, radius=6, wob=0, seed=0):
    """Distance in pixels from the edge of a blob tile, given which of its 8 neighbours match."""
    Y, X = np.mgrid[0:T, 0:T].astype(float)
    X, Y = X + .5, Y + .5
    far = np.full((T, T), 99.0)
    L = X if not conn[(-1, 0)] else far
    R = T - X if not conn[(1, 0)] else far
    U = Y if not conn[(0, -1)] else far
    D = T - Y if not conn[(0, 1)] else far
    d = np.minimum(np.minimum(L, R), np.minimum(U, D))
    for h, v in ((L, U), (R, U), (L, D), (R, D)):
        m = (h < radius) & (v < radius)
        d = np.where(m, np.minimum(d, radius - np.hypot(radius - h, radius - v)), d)
    for (dx, dy) in ((-1, -1), (1, -1), (-1, 1), (1, 1)):
        if conn[(dx, 0)] and conn[(0, dy)] and not conn[(dx, dy)]:
            d = np.minimum(d, np.hypot(X if dx < 0 else T - X, Y if dy < 0 else T - Y))
    if wob:
        d = d + wob * np.where(d < 90, noise(T, T, seed, 4), 0)
    return d
