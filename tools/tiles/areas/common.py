"""Colour ramps and props shared by several areas."""
import numpy as np
import tilekit
from tilekit import Tile, ramp, noise, T

STEEL = ramp("#14161f", "#565f6e", "#c3ccd2")
DSTEEL = ramp("#0c0d15", "#363c4a", "#7e8a98")
RUST = ramp("#241016", "#8a4a2c", "#dc9a58")
WOOD = ramp("#2a1410", "#8a5430", "#dca868")
DWOOD = ramp("#1c0f10", "#54332a", "#a0704c")
CONC = ramp("#22222c", "#77767c", "#cfcbc2")
BRASS = ramp("#33180f", "#b07a28", "#ffe58c")
RED = ramp("#2c0814", "#a8242c", "#ff8068")
BLUE = ramp("#0e1638", "#3058a4", "#94ccf4")
GREEN = ramp("#0c2420", "#3a7c40", "#b0dc70")
PURPLE = ramp("#1a0c38", "#6c3cb8", "#cfa8ff")
WHITE = ramp("#54587a", "#c4c8d8", "#ffffff")
BLACK = ramp("#06060c", "#22222e", "#626678")
POOP = ramp("#26120e", "#7c4a24", "#cc9450")
GLASS = ramp("#101c38", "#33668c", "#c4f0f8")
SKINC = ramp("#7a4a30", "#e0b080", "#fff0d0")


def tex(fn, seed=1):
    t = Tile(1, 1, seed)
    fn(t)
    return t


def barrel(rp=WOOD, hoop=STEEL, face=False):
    t = Tile(1, 1)
    bulge = 9.5 + 1.8 * np.sin(np.clip((t.Y - 8) / 19, 0, 1) * np.pi)
    side = (abs(t.X - 15) <= bulge) & (t.Y >= 8) & (t.Y <= 26) | t.e(15, 26, 9.5, 3.4)
    u = (t.X - 15) / bulge
    S = .5 + .42 * np.cos((u + .4) * 1.7) - .22
    S = np.where((np.arcsin(np.clip(u, -1, 1)) * 4.2 % 1) < .16, .12, S)
    t.put(side, rp, S, .05)
    for y in (12, 22):
        yy = t.Y - 2.4 * np.sqrt(np.clip(1 - u ** 2, 0, 1))
        t.put(side & (yy >= y - 1) & (yy < y + 1.4), hoop, .5 + .4 * np.cos((u + .4) * 1.7))
    t.put(t.e(15, 8, 9.8, 3.8), hoop, .55)
    t.put(t.e(15, 8, 8.2, 2.9), rp, .55 + .1 * np.sin(t.X * 1.6))
    if face:
        for x in (11, 18):
            t.flat(t.r(x, 16, 2, 3), "#1a1014")
            t.flat(t.r(x, 16, 1, 1), "#ffffff")
        t.flat(t.r(8, 19, 2, 1) | t.r(21, 19, 2, 1), "#f08080", .8)
        t.flat(t.r(14, 20, 3, 1), "#1a1014")
    return t.done()


def crate(rp=WOOD, L=.5):
    t = Tile(1, 1)
    t.planks_h(4, 3, 24, 9, rp, 3, L + .2, joints=False)
    t.panel(4, 12, 24, 17, rp, L - .1)
    t.planks_v(7, 15, 18, 11, rp, 6, L - .12)
    t.put(t.line(7, 25, 24, 15, 3), rp, L + .16)
    for x in (4, 25):
        t.panel(x, 12, 3, 17, rp, L + .05)
    t.panel(4, 12, 24, 3, rp, L + .1)
    t.panel(4, 26, 24, 3, rp, L)
    return t.done()


def poop(size):
    """The big city's and the sewer's main feature: 0 small, 1 swirl, 2 heap."""
    if size == 2:
        t = Tile(2, 2)
        for cx, cy, rx, ry in ((32, 53, 25, 8), (19, 46, 13, 8), (44, 46, 14, 8), (31, 44, 15, 9), (28, 35, 12, 8),
                               (36, 30, 10, 7), (32, 22, 7, 6), (34, 15, 3, 4)):
            t.ball(cx, cy, rx, ry, POOP, .48)
        steam = ((12, 20), (52, 26))
    else:
        t = Tile(1, 1)
        if size == 0:
            for cx, cy, rx, ry in ((15, 25, 8, 4), (15, 20, 5, 3.6), (16, 16, 2.4, 2.6)):
                t.ball(cx, cy, rx, ry, POOP, .5)
        else:
            for cx, cy, rx, ry in ((15, 25, 12, 5), (15, 19, 9, 4.4), (15, 13, 6, 4), (17, 8, 2.6, 3.4)):
                t.ball(cx, cy, rx, ry, POOP, .5)
        steam = ()
    t.done()
    for x, y in steam:
        for i in range(12):     # the stink wriggles upwards
            t.flat(t.r(round(x + 2 * np.sin(i * .9 - tilekit.FRAME * np.pi / 2)), y - i, 1, 1), "#c8d890", .6)
    return t


def liquid(rp, seed=2, L=.44, amp=.055, glints=9):
    """Four frames of slow swells with drifting glints."""
    out = []
    n = noise(T, T, seed, 16)
    r = np.random.RandomState(seed)
    g = [(r.randint(0, T), r.randint(0, T), r.randint(4, 9), r.randint(4)) for _ in range(glints)]
    for f in range(4):
        t = Tile(1, 1, seed)
        ph = f / 4 * 2 * np.pi
        S = L + amp * np.sin(2 * np.pi * t.Y / 16 + 2.2 * n + ph) * .6 + amp * np.sin(2 * np.pi * (t.X + t.Y) / 32 - ph)
        t.put(t.r(0, 0, T, T), rp, S)
        for x, y, ln, k in g:
            w = [ln, ln - 2, 0, ln - 3][(f + k) % 4]
            for i in range(max(0, w)):
                xx, yy = (x + i) % T, (y + (1 if 0 < i < w - 1 else 0)) % T
                t.put(t.r(xx, yy, 1, 1), rp, .85)
                t.put(t.r(xx, (yy + 1) % T, 1, 1), rp, .2)
        out.append(t)
    return out


def door(t, x, y, w, h, rp=WOOD, frame=DSTEEL, lit=None):
    t.panel(x - 2, y - 2, w + 4, h + 2, frame, .6)
    t.panel(x, y, w, h, rp, .42)
    t.panel(x + 3, y + 4, w - 6, max(6, h // 3), rp, .3)
    t.panel(x + 3, y + h // 2 + 2, w - 6, h // 3, rp, .3)
    if lit:
        t.flat(t.r(x + 4, y + 5, w - 8, max(4, h // 3 - 2)), lit, .85)
    t.ball(x + w - 4, y + h // 2 - 1, 1.6, 1.6, BRASS, .6)


def bigtext(t, s, x, y, ink, k=2, hi="#ffffff"):
    """Text at k times size, centred on x."""
    from tilekit import FONT
    n = t.textw(s)
    x = int(x - n * k / 2)
    for ch in s:
        rows = FONT[ch].split()
        for j, row in enumerate(rows):
            for i, c in enumerate(row):
                if c == "1":
                    t.flat(t.r(x + i * k, y + j * k, k, k), ink)
                    if hi:
                        t.flat(t.r(x + i * k, y + j * k, 1, 1), hi, .6)
        x += (len(rows[0]) + 1) * k


def arch(t, x, y, w, h):
    """Mask: an opening with a round top."""
    return (t.r(x, y + w // 2, w, h - w // 2)) | (t.e(x + w / 2 - .5, y + w / 2, w / 2, w / 2) & (t.Y <= y + w / 2))


def flame(t, x, y, s=1.0, cols=("#d8482c", "#ffa03c", "#fff0a0")):
    # The tip sways and stretches; where the flame stands decides which moment it starts on.
    lean, tall = ((0, 1), (1, 1.16), (0, .86), (-1, 1.08))[(tilekit.FRAME + int(x * 3 + y)) % tilekit.FRAMES]
    for k, c in zip((1, .68, .36), cols):
        w = 5 * s * k
        tip = (x + .5 + lean * max(1, 2.6 * s) * k ** .5, y - 13 * s * k * tall)
        t.flat(t.e(x, y, w, w * 1.05) | t.poly([(x - w, y), tip, (x + w, y)]), c)


def candle(t, x, y, h=8):
    t.pipe_v(x - 1, y - h, h, 3, WHITE, .6)
    flame(t, x + .5, y - h - 2, .45)


def rug_edge(t, x, y, w, h, rp, trim):
    t.put(t.r(x, y, w, h), rp, .42, .05)
    m = t.r(x + 2, y + 2, w - 4, h - 4) & ~t.r(x + 4, y + 4, w - 8, h - 8)
    t.put(m, trim, .6)


def ground(rp, seed, L=.45, pebbles=0, blades=0, amp=.045):
    """Natural ground: soft mottling plus scattered detail, laid out so it doesn't line up in rows."""
    t = Tile(1, 1, seed)
    t.put(t.r(0, 0, T, T), rp, L + amp * noise(T, T, seed, 8) + amp * noise(T, T, seed + 1, 4) + .03 * noise(T, T, seed + 2))
    r = np.random.RandomState(seed)
    for _ in range(pebbles):
        x, y = r.randint(1, 29), r.randint(1, 29)
        w = r.randint(1, 4)
        t.put(t.r(x, y, w, 1), rp, L + .22)
        t.put(t.r(x, y + 1, w + 1, 1), rp, L - .2)
    for _ in range(blades):
        x, y = r.randint(1, 30), r.randint(3, 30)
        t.put(t.r(x, y - 2, 1, 3), rp, L + .16)
        t.put(t.r(x + 1, y - 1, 1, 2), rp, L - .13)
    return t


def wall_set(area, name, paint, cap=None, skirt=None):
    """A wall face two tiles high, three wide (left end, middle, right end; the middle repeats).
    paint(tile) draws a seamless 96x64 face."""
    t = Tile(3, 2)
    paint(t)
    if cap is not None:
        t.panel(0, 0, 96, 5, cap, .7)
        t.dim(t.r(0, 5, 96, 3), .6)
    if skirt is not None:
        t.panel(0, 57, 96, 7, skirt, .45)
        t.dim(t.r(0, 55, 96, 2), .7)
    t.dim(t.r(0, 0, 2, 64) | t.r(94, 0, 2, 64), .5)
    area.add(name, t, solid=2)
    return t
