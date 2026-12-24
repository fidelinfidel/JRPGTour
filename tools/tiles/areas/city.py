"""The big city: a sooty steam-age town under an iron plate. Slate roofs, timber and rough stone, brass pipes, gaslight,
and poop. The look nods to 16-bit steampunk JRPGs (Cracen's favourite); every tile is drawn here from scratch."""
import numpy as np
import tilekit
from tilekit import Tile, ramp, rgb, noise, T, beat, flow, ripple
from common import *

# Dusty, slightly purple shadows and warm highlights, few steps per colour.
STONE = ramp("#1e1a2a", "#6a6468", "#c0b8a4", 7)
COBBLE = ramp("#1c1826", "#5c5558", "#a89c8c", 7)
EARTH = ramp("#241a22", "#5e4a40", "#a08468", 7)
SLATE = ramp("#161a2c", "#48546a", "#98a4b0", 7)
CLAY = ramp("#28141e", "#764638", "#b88460", 7)
MOSS = ramp("#181e24", "#4c5a4a", "#98a080", 7)
UMBER = ramp("#20141c", "#6a4a3c", "#b8906c", 7)
BEAM = ramp("#180e14", "#4c3028", "#94684a", 7)
PLASTER = ramp("#3c2c30", "#a08c70", "#e4d4a8", 7)
SOOTY = ramp("#2a2430", "#7c7068", "#bcac94", 7)
IRON = ramp("#12121e", "#444858", "#9ca2aa", 7)
COPPER = ramp("#2a1018", "#9a5030", "#f0b070", 7)
GOLD = ramp("#301a14", "#a87830", "#f8dc88", 7)
BRICK = ramp("#24101a", "#74382e", "#b87854", 7)
SLUDGE = ramp("#141c1c", "#5a6c2c", "#c4cc64", 7)
MAKO = ramp("#0c2a30", "#2c9080", "#c8ffd8", 7)
CLOTH = ramp("#2c0c1c", "#8c2c34", "#d87858", 7)
NAVY = ramp("#12142c", "#38487c", "#8ca4c8", 7)
IVORY = ramp("#4a4250", "#a8a098", "#f0e8d4", 7)
LAWN = ramp("#1c3428", "#4c7c44", "#a4c874", 7)
SKY = ramp("#3c5c94", "#7ca8d0", "#dcecf4", 9)
AZURE = ramp("#1c3468", "#4888c0", "#c8f0f8", 7)
ROSE = ramp("#3c1428", "#b0485c", "#f4b0a4", 7)
LAMP, EMBER, GREENLIT = "#ffcc68", "#ff8038", "#8cf0b0"


def cells(t, x, y, w, h, rp, size=9, L=.45, var=.13, seed=3, m=None, wrap=None, flat=.8, gap=1.5):
    """Rough stones: lit on their top left, dark joints. wrap=(w, h) makes them tile."""
    W, H = wrap or (w, h)
    r = np.random.RandomState(seed)
    nx, ny = max(1, round(W / size)), max(1, round(H / (size * flat)))
    best = np.full((t.h, t.w), 1e9); second = best.copy()
    ox = np.zeros_like(best); oy = ox.copy(); tone = ox.copy()
    for j in range(ny):
        for i in range(nx):
            px = (i + .5 + (j % 2) * .5 + r.uniform(-.2, .2)) * W / nx
            py = (j + .5 + r.uniform(-.16, .16)) * H / ny
            k = r.uniform(-var, var)
            dx = (t.X - x - px + W / 2) % W - W / 2
            dy = ((t.Y - y - py + H / 2) % H - H / 2) / flat
            if wrap and (w > W or h > H) or not wrap:
                pass
            d = np.maximum(np.hypot(dx, dy), .86 * np.maximum(abs(dx), abs(dy)) * 1.15)
            near = d < best
            second = np.where(near, best, np.minimum(second, d))
            ox, oy, tone = np.where(near, dx, ox), np.where(near, dy, oy), np.where(near, k, tone)
            best = np.where(near, d, best)
    edge = second - best
    S = L + tone - (ox * .7 + oy) / size * .42
    S = np.where(edge < gap + 1.4, S - .1, S)
    S = np.where(edge < gap, .1, S)
    t.put(t.r(x, y, w, h) & (True if m is None else m), rp, S, .05, seed)


def shingles(t, m, x, y, rp, sw=9, sh=7, L=.48, seed=1, shade=0.0):
    """Overlapping roof slates in courses, each with a rounded, shadowed lower edge."""
    r = np.random.RandomState(seed)
    tint = r.uniform(-.1, .1, (61, 67))
    row = ((t.Y - y) // sh).astype(int)
    xx = t.X - x + (row % 2) * (sw // 2) + 600 * sw
    col, fx, fy = (xx // sw).astype(int), xx % sw, (t.Y - y) % sh
    S = L + tint[row % 61, col % 67] + .2 * (fy / sh) - .02 * abs(fx - sw * .35)
    corner = (fy == sh - 2) & ((fx < 1) | (fx > sw - 3))
    S = np.where(fy == 0, S - .24, S)
    S = np.where(fx == sw - 1, S - .2, S)
    S = np.where((fy == sh - 1) | corner, .1, S)
    t.put(m, rp, S + shade, .03, seed)


def beam_v(t, x, y, h, w=5, rp=BEAM):
    t.panel(x, y, w, h, rp, .5, .08, fall=0)


def beam_h(t, x, y, w, h=5, rp=BEAM):
    t.panel(x, y, w, h, rp, .55, .08, fall=0)


def pane(t, x, y, w, h, lit=LAMP, frame=BEAM):
    """A small leaded window; lit ones are brightest in the middle."""
    t.panel(x - 2, y - 2, w + 4, h + 4, frame, .55, .03, fall=0)
    g = t.r(x, y, w, h)
    if lit:
        d = np.hypot((t.X - x - w / 2) / w, (t.Y - y - h * .55) / h)
        t.flat(g, "#a8582c"); t.flat(g & (d < .52), "#e09840"); t.flat(g & (d < .34), lit)
    else:
        t.put(g, NAVY, .5 - .35 * (t.Y - y) / h)
        t.put(g & (abs((t.X - x) + (t.Y - y) - w * .8) < 1.5), NAVY, .85)
    for i in range(1, max(2, w // 6)):
        t.flat(t.r(x + i * w // max(2, w // 6), y, 1, h), "#2a1820")
    t.flat(t.r(x, y + h // 2, w, 1), "#2a1820"); t.flat(t.r(x, y, w, 1), "#1c1020")
    t.panel(x - 3, y + h + 2, w + 6, 3, frame, .75, 0, fall=0)


def wooden_door(t, x, y, w, h, rp=UMBER, frame=STONE):
    """Arched plank door in a stone surround."""
    t.put(arch(t, x - 4, y - 4, w + 8, h + 4), frame, .62 - .1 * ((t.Y // 7) % 2), .05)
    t.put(arch(t, x - 1, y - 1, w + 2, h + 1), BLACK, .08)
    m = arch(t, x, y, w, h)
    t.planks_v(x, y, w, h, rp, 5, .5, m=m)
    for yy in (y + h // 3, y + h - 8):
        t.put(m & t.r(x, yy, w, 2), IRON, .6)
    t.ball(x + w - 4, y + h * .58, 1.6, 1.6, GOLD, .7)


def eave_roof(t, x, y, w, h, rp, inset=8, seed=1, cap=BEAM):
    """A roof slope facing the viewer: narrower at the ridge, with a shadow under the eave."""
    m = t.poly([(x + inset, y), (x + w - inset, y), (x + w, y + h), (x, y + h)])
    shingles(t, m, x, y, rp, seed=seed, shade=.12 - .24 * (t.Y - y) / h)
    t.put(m & ((t.X - x) < inset * (1 - (t.Y - y) / h) + 3), rp, .72)
    t.put(m & ((x + w - t.X) < inset * (1 - (t.Y - y) / h) + 3), rp, .2)
    t.panel(x + inset - 2, y - 3, w - 2 * inset + 4, 5, rp, .72, .06, fall=0)
    beam_h(t, x, y + h - 1, w, 4, cap)
    t.dim(t.r(x + 3, y + h + 3, w - 6, 5) & (t.px[..., 3] > 0), .5)


def dormer(t, cx, y, w, h, rp, wall=PLASTER, lit=LAMP):
    """A little gabled window standing out of a roof."""
    t.put(t.poly([(cx - w / 2 + 3, y + h), (cx - w / 2 + 3, y + h * .42), (cx, y + 3), (cx + w / 2 - 3, y + h * .42), (cx + w / 2 - 3, y + h)]), wall, .5, .06)
    pane(t, int(cx) - 5, int(y + h * .46), 10, int(h * .36), lit)
    for s, L in ((-1, .72), (1, .32)):
        t.put(t.line(cx, y + 2, cx + s * w / 2, y + h * .5, 5), rp, L)
        t.put(t.line(cx, y, cx + s * (w / 2 + 1), y + h * .5 - 1, 1.4), rp, L + .2)


def chimney(t, x, y, w, h, smoke=True):
    t.bricks(x, y + 4, w, h - 4, BRICK, 7, 4, .45)
    t.dim(t.r(x + w - 3, y + 4, 3, h - 4), .65)
    t.panel(x - 2, y, w + 4, 5, STONE, .6); t.put(t.r(x + 1, y + 1, w - 2, 2), BLACK, .1)


def smoke(t, x, y, n=5, seed=1, ink="#b8b0b8"):
    """Puffs that rise into the next one's place over the frames: a new one swells at the bottom, the top one thins out."""
    r = np.random.RandomState(seed)
    sway = [r.uniform(-1, 1) for _ in range(n)]
    for i in range(-1, n):
        u = i + tilekit.FRAME / tilekit.FRAMES
        a = (.34 - .045 * max(u, 0)) * min(1, u + 1, n - u)
        if a > 0:
            t.flat(t.e(x + 2.6 * u + np.interp(u, range(n), sway), y - u * 4, max(.8, 2.6 + u * .8), max(.8, 2.2 + u * .5)), ink, a)


def hang_sign(t, x, y, icon, w=22, h=20):
    """A wooden sign on an iron arm, with a picture instead of a word."""
    t.put(t.r(x - 3, y - 5, w + 6, 2), IRON, .6)
    t.ball(x - 3, y - 4, 2, 2, IRON, .7)
    for xx in (x + 3, x + w - 5): t.put(t.r(xx, y - 4, 1, 5), IRON, .75)
    t.panel(x, y, w, h, UMBER, .42, .06, fall=0); t.panel(x + 2, y + 2, w - 4, h - 4, BEAM, .35, .05, fall=0)
    cx, cy = x + w / 2 - .5, y + h / 2
    if icon == "mug":
        t.panel(int(cx) - 5, int(cy) - 4, 8, 10, GOLD, .6, 0); t.put(t.e(cx + 4.5, cy + 1, 3, 3.4) & ~t.e(cx + 4.5, cy + 1, 1.6, 2), GOLD, .75)
        for k in (-4, -1, 2): t.ball(cx + k, cy - 4.5, 2.2, 2, WHITE, .7)
    elif icon == "bag":
        t.ball(cx, cy + 2, 6, 5, PLASTER, .55); t.put(t.poly([(cx - 3, cy - 6), (cx + 4, cy - 6), (cx + 2, cy - 2), (cx - 1, cy - 2)]), PLASTER, .75)
        t.put(t.r(int(cx) - 2, int(cy) - 3, 6, 2), CLOTH, .6)
    elif icon == "hammer":
        t.put(t.line(cx - 4, cy + 6, cx + 3, cy - 3, 2.4), UMBER, .85); t.put(t.line(cx - 2, cy - 6, cx + 6, cy + 1, 5), IRON, .85)
    elif icon == "moon":
        t.put(t.e(cx, cy, 6.4, 6.4) & ~t.e(cx + 3.4, cy - 1.5, 5.4, 5.4), GOLD, .85)
        for a, b in ((4, -3), (6, 2)): t.flat(t.r(int(cx) + a, int(cy) + b, 2, 2), "#fff0b0")
    elif icon == "poop":
        for ry, rx, dy in ((3, 7, 4), (2.6, 5, 0), (2.4, 2.6, -4)): t.ball(cx, cy + dy, rx, ry, POOP, .6)
        t.put(t.line(x + 3, y + 3, x + w - 4, y + h - 4, 2.6), RED, .62)


def side_pipe(t, x, y, h, d=6, to=None):
    t.pipe_v(x, y, h, d, COPPER, .5, (y + 8, y + h // 2, y + h - 12))
    if to is not None:
        t.pipe_h(min(x, to), y, abs(to - x) + d, d, COPPER, .5)


def gauge(t, cx, cy, r=6, needle=(3, -3)):
    t.ball(cx, cy, r, r, GOLD, .6); t.put(t.e(cx, cy, r - 1.8, r - 1.8), PLASTER, .92)
    t.put(t.line(cx, cy, cx + needle[0], cy + needle[1], 1), RED, .4); t.flat(t.r(int(cx), int(cy), 1, 1), "#201018")


def house(w, h, roof, seed, walls="timber", roof_h=52, lit=(LAMP, LAMP), icon=None, dorm=(), pipe=None, door_x=None, stacks=()):
    """A town house w x h tiles: rough stone below, timber and plaster above, a slate roof."""
    t = Tile(w, h, seed)
    W, H = t.w, t.h
    top = 18
    x0, x1 = 9, W - 10
    wy = top + roof_h
    fh = H - wy - 3
    base = min(26, fh // 3)
    if walls == "timber":
        t.put(t.r(x0, wy, x1 - x0, fh), PLASTER if seed % 2 else SOOTY, .54 - .2 * (t.Y - wy) / fh + .035 * noise(H, W, seed, 8))
        t.stains(x0, wy, x1 - x0, fh, "#4c3a38", 12, seed, length=18, alpha=.3)
    elif walls == "brick":
        t.bricks(x0, wy, x1 - x0, fh, BRICK, 9, 5, .47, seed=seed)
    else:
        cells(t, x0, wy, x1 - x0, fh, STONE, 11, .5, seed=seed)
    cells(t, x0, H - 3 - base, x1 - x0, base, STONE, 10, .46, seed=seed + 4)
    if walls == "timber":
        n = max(2, (x1 - x0) // 34)
        for i in range(n + 1): beam_v(t, int(x0 + i * (x1 - x0 - 5) / n), wy, fh - base)
        beam_h(t, x0, H - 6 - base, x1 - x0)
        if fh > 96: beam_h(t, x0, wy + (fh - base) // 2 - 2, x1 - x0)
    else:
        for x in (x0, x1 - 6):
            for k in range(0, fh - 6, 10): t.panel(x - (k // 10 % 2), wy + k, 7, 9, STONE, .62, .05, fall=0)
    eave_roof(t, 2, top, W - 5, roof_h, roof, seed=seed)
    for sx, sy in stacks: chimney(t, sx, sy, 15, 34)
    for cx, dl in dorm: dormer(t, cx, top + 6, 30, roof_h - 10, roof, lit=dl)
    dx = door_x if door_x is not None else 32 * (w - 2) + 5     # centred on a tile, so it can be walked into
    wooden_door(t, dx, H - 41, 22, 38)
    t.panel(dx - 6, H - 4, 34, 4, STONE, .66, fall=0)
    rows = [wy + 13] if fh <= 96 else [wy + 12, wy + 12 + (fh - base) // 2]
    for ri, y in enumerate(rows):
        for i, x in enumerate(range(x0 + 13, x1 - 20, 30)):
            if ri == len(rows) - 1 and dx - 22 < x < dx + 28: continue
            pane(t, x, y, 14, 16, lit[(i + ri) % len(lit)])
    if pipe: side_pipe(t, pipe, 30, H - 34)
    if icon: hang_sign(t, dx - 1, H - 74, icon)
    for k in (.5,): t.dim(t.r(x1 - 6, wy + 4, 6, fh - 4) & (t.px[..., 3] > 0), .78)
    return t


def build(Area):
    a = Area("city", "Big city")

    # -- ground --
    def plate(t, L=.42):
        t.panel(0, 0, 32, 32, IRON, L, .09, fall=0)
        t.stains(1, 2, 30, 28, "#5c3428", 5, t.seed, alpha=.3, length=6)
        t.rivets([(3, 3), (27, 3), (3, 27), (27, 27)], IRON, .85)

    a.terrain("Earth", ground(EARTH, 14, .42, 7), wob=1.2, bands=((2, "#241a22", .5), (4, "#241a22", .2)), cut=1)
    a.terrain("Cobbles", tex(lambda t: cells(t, 0, 0, T, T, COBBLE, 8, .46, seed=5, wrap=(T, T))),
              bands=((1, "#1c1826", .75), (3, "#a89c8c", .28), (4, "#1c1826", .4)), radius=6)
    a.terrain("Iron deck", tex(plate), bands=((1, "#a8a49c", .8), (3, "#5c5c68", .7), (4, "#12121e", .6)), radius=4)
    a.terrain("Floorboards", tex(lambda t: t.planks_h(0, 0, T, T, UMBER, 8, .47)), bands=((2, "#20141c", .7),), radius=2)
    a.terrain("Flagstones", tex(lambda t: t.bricks(0, 0, T, T, STONE, 16, 16, .47, .07, .2)), bands=((2, "#1e1a2a", .7),), radius=2)
    a.terrain("Sludge", liquid(SLUDGE), cut=2, bands=((2, "#141c18", .85), (4, "#c4cc64", .35)), wob=1.5, radius=10, solid=True)
    a.terrain("Shaft", tex(lambda t: t.put(t.r(0, 0, T, T), ramp("#050509", "#0c0a16", "#18141f"), .4, .3)),
              bank=(IRON, 16), bands=((2, "#a87830", .95), (3, "#0a0a10", 1)), radius=3, solid=True)

    # Topside, above the plate: pale paving, lawns and nothing but air past the edge
    a.terrain("Pale paving", tex(lambda t: t.bricks(0, 0, T, T, IVORY, 16, 16, .6, .06, .3)), bands=((1, "#4c4450", .8), (3, "#f4ecd8", .35)), radius=3)
    a.terrain("Lawn", ground(LAWN, 21, .5, 0, 9), wob=1, cut=1, bands=((2, "#24402c", .6), (4, "#a8c878", .25)), radius=8)
    a.terrain("Open air", tex(lambda t: t.put(t.r(0, 0, T, T), SKY, .5 + .035 * np.sin((t.X + 2 * t.Y) * np.pi / 16) * np.sin(t.Y * np.pi / 16))), solid=True)

    # -- floor pieces --
    def fl(name, fn, w=1, h=1):
        t = Tile(w, h, len(a.objects) + 1)
        fn(t)
        a.add(name, t, walk=True)

    def grate(t):
        t.put(t.r(0, 0, T, T), BLACK, .08)
        for i in range(0, 32, 4): t.put(t.r(i, 0, 2, 32), IRON, .5); t.put(t.r(i, 0, 1, 32), IRON, .75)
        for i in range(0, 32, 8): t.put(t.r(0, i, 32, 2), IRON, .62)
        t.panel(0, 0, 32, 2, IRON, .6)
    fl("grate", grate)

    def manhole(t):
        t.put(t.e(15.5, 16, 13, 10.5), IRON, .2)
        t.put(t.e(15.5, 15.5, 11.5, 9), IRON, .55 + .16 * ((t.X // 3 + t.Y // 3) % 2))
        t.put(t.e(15.5, 15.5, 11.5, 9) & ~t.e(15.5, 15.5, 9.5, 7.2), GOLD, .45)
        t.put(t.r(10, 15, 3, 2) | t.r(18, 15, 3, 2), BLACK, .1)
    fl("manhole", manhole)

    def cracks(t):
        for p in ((4, 6, 13, 12), (13, 12, 11, 20), (13, 12, 23, 15), (23, 15, 28, 24), (11, 20, 16, 28)):
            t.flat(t.line(*p, 1.2), "#140e18", .7)
    fl("cracks", cracks)

    def rubble(t):
        for x, y, s in ((7, 9, 4), (15, 13, 3), (23, 8, 3), (20, 22, 5), (9, 23, 3)): t.ball(x, y, s, s * .7, STONE, .5)
        t.done()
    fl("loose stones", rubble)

    def track(t):
        for x in range(1, 32, 11): t.planks_v(x, 4, 7, 24, BEAM, 7, .5); t.dim(t.r(x, 27, 7, 1), .5)
        for y in (8, 21): t.put(t.r(0, y, 32, 1), IRON, .95); t.put(t.r(0, y + 1, 32, 2), IRON, .5); t.put(t.r(0, y + 3, 32, 1), BLACK, .05)
    fl("rail track", track)

    def track_end(t):
        t.pipe_v(8, 4, 24, 5, IRON, .5); t.pipe_v(8, 4, 24, 5, IRON, .5)
        t.panel(4, 4, 14, 8, CLOTH, .5); t.panel(4, 18, 14, 8, CLOTH, .5); t.done()
    t = Tile(1, 1); track_end(t); a.add("rail buffer", t)

    def drips(t):
        r = np.random.RandomState(4)
        for _ in range(7): t.ball(r.randint(4, 28), r.randint(4, 28), r.uniform(1, 4), r.uniform(1, 2.4), POOP, .45)
    fl("poop splats", drips)

    # -- walls --
    def stonewall(t): cells(t, 0, 0, 96, 64, STONE, 12, .47, seed=8, wrap=(96, 64))
    wall_set(a, "stone wall", stonewall, STONE, STONE)

    def timberwall(t):
        t.put(t.r(0, 0, 96, 64), PLASTER, .52 - .003 * t.Y + .035 * noise(64, 96, 3, 8))
        cells(t, 0, 44, 96, 20, STONE, 10, .45, seed=4, wrap=(96, 20))
        for x in (0, 32, 64): beam_v(t, x, 0, 44)
        beam_h(t, 0, 40, 96, 5)
    wall_set(a, "timber wall", timberwall, BEAM)

    def ironwall(t):
        for x in range(0, 96, 32):
            t.panel(x, 0, 32, 34, IRON, .48, .1, seed=x + 1); t.panel(x, 34, 32, 30, IRON, .4, .1, seed=x + 2)
            t.rivets([(x + 3, 9), (x + 27, 9), (x + 3, 29), (x + 27, 29), (x + 3, 38), (x + 27, 38)], IRON, .9)
        t.stains(0, 8, 96, 50, "#6c3828", 20, length=16)
        t.pipe_h(0, 22, 96, 6, COPPER, .5, (14, 62))
    wall_set(a, "iron wall", ironwall, IRON, IRON)
    wall_set(a, "brick wall", lambda t: t.bricks(0, 0, 96, 64, BRICK, 12, 6, .46), STONE, STONE)

    # -- pipes and machines --
    t = Tile(3, 1); t.pipe_h(0, 9, 96, 12, COPPER, .5, (0, 46, 92)); a.add("copper pipe", t.done(outline=False))
    t = Tile(1, 3); t.pipe_v(10, 0, 96, 12, COPPER, .5, (0, 46, 92)); a.add("copper pipe upright", t.done(outline=False))
    t = Tile(3, 2); t.pipe_h(0, 10, 96, 40, IRON, .5, (0, 46, 92)); t.rivets([(x, y) for x in range(6, 96, 12) for y in (18, 36)], IRON, .9)
    t.stains(0, 24, 96, 24, "#6c3828", 14, length=14); a.add("main pipe", t.done(outline=False), solid=2)
    t = Tile(1, 2); t.pipe_v(9, 28, 34, 14, COPPER, .45, (28, 56)); t.put(t.r(14, 18, 4, 12), GOLD, .5)
    t.put(t.e(16, 14, 12, 8) & ~t.e(16, 14, 8.5, 5), CLOTH, .75 - .03 * (t.Y - 8)); t.put(t.line(6, 14, 26, 14, 2) | t.line(16, 7, 16, 21, 2), CLOTH, .6)
    t.ball(16, 14, 3, 3, GOLD, .7); a.add("valve", t.done())
    t = Tile(1, 2); t.panel(4, 38, 24, 21, IRON, .4)
    for i in range(4): t.put(t.r(7, 42 + i * 4, 18, 2), BLACK, .1)
    t.done(); smoke(t, 11, 34, 7, 2, "#e0dce0"); a.add("steam vent", t)

    def boiler(t):
        cells(t, 6, 76, 52, 17, STONE, 9, .45); t.drum(31, 24, 23, 58, COPPER, .45, 9)
        t.put(t.e(31, 24, 23, 9), COPPER, .62 - .012 * (t.X - 20)); t.pipe_v(27, 0, 22, 8, IRON, .5, (4, 16))
        for y in (34, 66): t.put(t.r(8, y, 47, 4), GOLD, .55 + .3 * np.cos(((t.X - 8) / 47 - .3) * 3.4)); t.rivets([(x, y + 1) for x in range(10, 54, 7)], GOLD, .8)
        gauge(t, 22, 50, 7); gauge(t, 41, 50, 7, (-3, -3)); m = arch(t, 23, 74, 17, 16); t.put(m, BLACK, .1); t.flat(m & (t.Y > 79 + ripple(t, .9, 0)), EMBER); t.flat(m & (t.Y > 84 + 1.6 * ripple(t, 1.3, 0)), LAMP)
    t = Tile(2, 3); boiler(t); a.add("boiler", t.done())

    # -- buildings --
    a.add("house slate", house(4, 5, SLATE, 3, icon=None, pipe=None, stacks=((92, 2),), dorm=((42, LAMP),)).done(), solid=2)
    a.add("house clay", house(4, 5, CLAY, 8, walls="stone", door_x=37, lit=(None, LAMP), stacks=((24, 2),), pipe=112).done(), solid=2)
    a.add("house moss", house(4, 5, MOSS, 5, lit=(None, LAMP), door_x=69, stacks=((14, 2),)).done(), solid=2)
    a.add("tavern", house(5, 6, CLAY, 7, icon="mug", dorm=((44, LAMP), (106, None)), stacks=((132, 0),), roof_h=58).done(), solid=3)
    a.add("item shop", house(5, 6, SLATE, 11, walls="stone", icon="bag", lit=(LAMP, None, LAMP), dorm=((80, LAMP),), stacks=((16, 2),), roof_h=58).done(), solid=3)
    a.add("inn", house(6, 7, MOSS, 9, icon="moon", lit=(LAMP, LAMP, None), dorm=((40, LAMP), (96, LAMP), (152, None)), stacks=((166, 0),), roof_h=60, door_x=101).done(), solid=3)
    t = house(5, 6, SLATE, 12, walls="brick", icon="hammer", door_x=101, stacks=((22, 0), (44, 6)), roof_h=58, lit=(EMBER,))
    m = arch(t, 22, 132, 52, 56); t.put(arch(t, 17, 127, 62, 62) & ~m, STONE, .6, .1); t.put(m, BLACK, .15); t.flat(m & t.e(48, 188, 24, 26), "#5c2418")
    t.flat(m & t.e(48, 190, 17, 18 + beat()), "#c04c24"); t.flat(m & t.e(48 + beat(1), 190, 9, 10 + 2 * beat()), LAMP); t.put(t.r(30, 172, 14, 4) | t.r(34, 176, 6, 12), IRON, .5)
    a.add("forge", t.done(), solid=3)
    a.add("tenement", house(4, 8, SLATE, 13, stacks=((18, 2),), dorm=((64, None),), lit=(None, LAMP, None), roof_h=48, pipe=114, door_x=69).done(), solid=3)
    a.add("tenement brick", house(4, 8, CLAY, 6, walls="brick", stacks=((90, 0),), lit=(LAMP, None, None, LAMP), roof_h=48, pipe=6, door_x=69).done(), solid=3)

    # power plant: a brick hall with a great copper tank
    t = Tile(7, 7, 2)
    chimney(t, 18, 2, 22, 110); chimney(t, 48, 16, 20, 96)
    t.bricks(8, 100, 104, 121, BRICK, 10, 5, .45); cells(t, 8, 196, 104, 25, STONE, 11, .45)
    eave_roof(t, 2, 74, 116, 34, SLATE, 6, 4)
    for x in (20, 48, 76):
        m = arch(t, x, 124, 18, 46); t.put(arch(t, x - 3, 121, 24, 51), STONE, .6, .08); t.put(m, MAKO, .85 - .008 * (t.Y - 124))
        t.flat(m & ((t.X - x) % 6 == 5), "#18242c"); t.flat(m & ((t.Y - 124) % 9 == 8), "#18242c")
    wooden_door(t, 37, 182, 24, 39, IRON)
    t.drum(165, 54, 48, 152, COPPER, .42, 13); t.put(t.e(165, 54, 48, 13), COPPER, .66 - .004 * (t.X - 117)); t.put(t.e(165, 54, 34, 8), BLACK, .12)
    t.put(t.e(165, 56, 30, 6), MAKO, .8 + .1 * ripple(t, .35, .9))
    for y in (74, 122, 176):
        t.put(t.r(117, y, 97, 7), GOLD, .5 + .4 * np.cos(((t.X - 117) / 97 - .3) * 3.4) - .08); t.rivets([(x, y + 2) for x in range(120, 212, 10)], GOLD, .75)
    for x in (136, 165, 194): t.ball(x, 100, 10, 10, GOLD, .5); t.put(t.e(x, 100, 7, 7), MAKO, .85 - .03 * (t.Y - 96)); t.put(t.r(x, 93, 1, 14), BLACK, .2)
    gauge(t, 150, 150, 11, (5, -5)); gauge(t, 180, 150, 11, (-6, -2))
    t.pipe_h(104, 136, 24, 12, COPPER, .5, (106, 120)); t.pipe_h(104, 190, 24, 12, COPPER, .5, (106, 120))
    cells(t, 112, 206, 106, 15, STONE, 9, .45); t.stains(118, 70, 96, 110, "#3c6c60", 20, length=22, alpha=.35)
    t.done(); t.glow(165, 50, 34, GREENLIT, .3); a.add("power plant", t, solid=4)

    t = Tile(2, 6, 3); t.bricks(12, 8, 38, 160, BRICK, 9, 5, .45); t.dim(t.r(40, 8, 10, 160), .7); t.dim(t.r(12, 8, 4, 160), 1.15)
    for y in (4, 60, 118): t.panel(9, y, 44, 7, STONE, .6)
    t.put(t.r(14, 5, 34, 3), BLACK, .1); cells(t, 6, 164, 50, 24, STONE, 11, .47); a.add("factory chimney", t.done())

    # iron pillar on a stone foot, holding the plate up
    t = Tile(3, 6, 3)
    for y in range(0, 160, 40):
        t.put(t.line(26, y + 4, 69, y + 36, 4) | t.line(69, y + 4, 26, y + 36, 4), IRON, .72)
        t.panel(18, y, 60, 6, IRON, .6); t.rivets([(22, y + 2), (46, y + 2), (72, y + 2)], GOLD, .8)
    for x in (18, 68): t.panel(x, 0, 10, 164, IRON, .68, .08)
    t.pipe_v(43, 0, 164, 10, COPPER, .5, (30, 110)); cells(t, 8, 156, 80, 32, STONE, 13, .48); t.panel(6, 152, 84, 7, STONE, .68)
    a.add("support pillar", t.done(), solid=2)

    # temple: soot-dark stone, twin spires and a round green window
    t = Tile(9, 9, 6)
    cells(t, 44, 96, 200, 186, STONE, 13, .46, seed=6)
    t.put(t.poly([(66, 118), (144, 34), (222, 118)]), STONE, .5, .08)
    cells(t, 66, 34, 156, 90, STONE, 13, .5, seed=9, m=t.poly([(72, 118), (144, 40), (216, 118)]))
    for s, L in ((-1, .78), (1, .4)): t.put(t.line(144, 34, 144 + s * 80, 120, 7), STONE, L)
    for x in (20, 218):
        cells(t, x, 92, 50, 192, STONE, 12, .5, seed=x)
        m = t.poly([(x - 5, 96), (x + 25, 8), (x + 55, 96)]); shingles(t, m, x, 8, SLATE, 8, 7, .5, 3); t.dim(m & (t.X > x + 25), .72)
        t.panel(x - 5, 93, 60, 7, STONE, .7); t.put(t.r(x + 24, 4, 2, 9), GOLD, .7); t.ball(x + 24.5, 4, 3.4, 3.4, GOLD, .7)
        for yy in (116, 176):
            w = arch(t, x + 16, yy, 18, 40); t.put(arch(t, x + 13, yy - 3, 24, 45), STONE, .68); t.put(w, NAVY, .55 - .008 * (t.Y - yy)); t.flat(w & ((t.X - x) % 6 == 0), "#181828")
        for k in range(0, 184, 12): t.panel(x - 2 - (k // 12 % 2), 100 + k, 9, 11, STONE, .66, .05, fall=0); t.panel(x + 43 + (k // 12 % 2), 100 + k, 9, 11, STONE, .4, .05, fall=0)
    t.ball(144, 130, 31, 31, STONE, .62); t.put(t.e(144, 130, 26, 26), BLACK, .1)
    for k in range(8):
        an = k * np.pi / 4 + np.pi / 8; t.put(t.e(144 + 16 * np.cos(an), 130 + 16 * np.sin(an), 6, 6), MAKO, .8 - .1 * (k % 2))
    t.put(t.e(144, 130, 7, 7), GOLD, .75); t.put(t.e(144, 130, 4, 4), MAKO, .95)
    for x in (82, 192):
        w = arch(t, x, 178, 16, 58); t.put(arch(t, x - 3, 175, 22, 63), STONE, .68); t.put(w, NAVY, .55 - .006 * (t.Y - 178)); t.flat(w & ((t.X - x) % 5 == 4), "#181828")
    for i in range(4): t.put(arch(t, 112 + i * 4, 180 + i * 4, 65 - i * 8, 110), STONE, .72 - .13 * i)
    m = arch(t, 126, 194, 37, 90); t.planks_v(126, 194, 37, 90, UMBER, 6, .45, m=m); t.flat(m & (abs(t.X - 144) < 1), "#140c14")
    for y in (218, 250): t.put(m & t.r(126, y, 37, 3), GOLD, .55)
    for x in (139, 149): t.ball(x, 240, 2, 2, GOLD, .8)
    for i in range(2): t.panel(100 - i * 6, 276 + i * 5, 88 + i * 12, 6, STONE, .72 - i * .1, fall=0)
    t.pipe_v(246, 140, 142, 10, COPPER, .5, (150, 210, 262)); a.add("temple", t.done(), solid=4)

    # town gate: two towers and an arch to walk under
    def tower(t, x, w, h):
        cells(t, x, 20, w, h - 23, STONE, 12, .48, seed=x + 5); t.dim(t.r(x + w - 8, 20, 8, h - 23), .72)
        t.panel(x - 3, 16, w + 6, 8, STONE, .66)
        for k in range(3): t.panel(x - 3 + k * (w - 6) // 2, 4, 12, 13, STONE, .6)
    t = Tile(2, 5, 4); tower(t, 6, 50, 160); w = arch(t, 25, 52, 12, 28); t.put(arch(t, 22, 49, 18, 33), STONE, .7); t.put(w, BLACK, .15)
    t.panel(23, 96, 17, 34, CLOTH, .5); t.put(t.poly([(23, 130), (40, 130), (31, 122)]), STONE, .45); t.ball(31, 108, 5, 5, GOLD, .7); a.add("gate tower", t.done(), solid=2)
    t = Tile(3, 3, 4); cells(t, 0, 22, 96, 42, STONE, 12, .48, seed=7, wrap=(96, 42)); t.panel(0, 18, 96, 7, STONE, .66)
    for k in range(4): t.panel(4 + k * 24, 6, 13, 13, STONE, .6)
    hole = t.e(47.5, 96, 47, 44); t.put(t.e(47.5, 96, 52, 50) & (t.Y < 64), STONE, .7 - .12 * ((np.arctan2(t.Y - 96, t.X - 47.5) * 9 // 1) % 2), .05)
    t.px[hole] = 0
    for x in range(8, 92, 10): t.put(t.r(x, 54, 3, 14) & hole, IRON, .55); t.put(t.poly([(x, 68), (x + 3, 68), (x + 1.5, 73)]), IRON, .7)
    a.add("gate arch", t.done(shadow=False), solid=0)

    # -- trains --
    t = Tile(6, 3, 4); t.panel(8, 62, 176, 12, IRON, .4)
    t.pipe_h(14, 26, 108, 38, IRON, .5, (34, 64, 94)); t.ball(16, 45, 9, 18, IRON, .55); t.ball(15, 45, 4, 9, GOLD, .6)
    for x in (34, 64, 94): t.put(t.r(x, 25, 3, 40), GOLD, .55 + .3 * np.cos((t.Y - 34) * .09))
    t.pipe_v(28, 8, 20, 13, IRON, .5, (8,)); t.panel(25, 5, 19, 5, GOLD, .6); t.ball(72, 25, 10, 9, GOLD, .55); t.ball(100, 26, 5, 6, GOLD, .55)
    t.panel(122, 14, 56, 50, CLOTH, .42); t.box(118, 6, 64, 8, 5, IRON, .5); pane(t, 130, 26, 16, 17); pane(t, 155, 26, 14, 17)
    for x in (34, 66, 98, 140, 164): t.put(t.e(x, 76, 13, 13), IRON, .25); t.put(t.e(x, 76, 13, 13) & ~t.e(x, 76, 10, 10), CLOTH, .6); t.put(t.line(x - 9, 76, x + 9, 76, 1.6) | t.line(x, 67, x, 85, 1.6), CLOTH, .7); t.ball(x, 76, 3, 3, GOLD, .6)
    t.put(t.r(34, 74, 66, 4), IRON, .85); t.put(t.poly([(2, 88), (18, 64), (18, 88)]), CLOTH, .5 + .2 * ((t.X // 3) % 2)); a.add("steam engine", t.done(), solid=2)
    t = Tile(5, 3, 5); t.planks_v(6, 24, 146, 46, MOSS, 8, .45); t.box(2, 10, 154, 12, 6, IRON, .48); t.panel(4, 68, 150, 8, IRON, .4); t.put(t.r(6, 52, 146, 2), GOLD, .65)
    for i in range(4): pane(t, 15 + i * 25, 33, 13, 15, LAMP if i != 2 else None)
    t.panel(118, 28, 24, 42, UMBER, .45); pane(t, 124, 33, 12, 12)
    for x in (24, 46, 112, 134): t.put(t.e(x, 80, 9, 9), IRON, .3); t.put(t.e(x, 80, 9, 9) & ~t.e(x, 80, 6.6, 6.6), IRON, .7); t.ball(x, 80, 2.4, 2.4, GOLD, .6)
    a.add("train carriage", t.done(), solid=2)

    # -- street props --
    t = Tile(1, 3); t.pipe_v(13, 30, 56, 5, IRON, .5, (40,)); t.drum(15, 86, 7, 5, IRON, .5); t.put(t.poly([(9, 12), (22, 12), (19, 29), (12, 29)]), GOLD, .5)
    t.flat(t.poly([(11, 14), (20, 14), (18, 27), (13, 27)]), LAMP); t.flat(t.e(15.5 + .5 * beat(1), 21 - .5 * beat(), 2.4, 4 + beat()), "#fff4c0"); t.put(t.poly([(7, 12), (15.5, 3), (24, 12)]), IRON, .5); t.done(); t.glow(15.5, 20, 15, LAMP, .38); a.add("gas lamp", t)
    a.add("barrel", barrel(UMBER, IRON)); a.add("crate", crate(UMBER))
    t = Tile(1, 1); t.ball(11, 20, 8, 8, PLASTER, .42); t.ball(21, 23, 8, 6, PLASTER, .38); t.put(t.r(8, 11, 6, 3), CLOTH, .5); a.add("sacks", t.done())
    t = Tile(1, 1); t.drum(15, 8, 9, 17, COPPER, .5); [t.put(t.r(6, y, 19, 2), GOLD, .8 - .03 * (t.X - 6)) for y in (13, 21)]; a.add("copper drum", t.done())
    t = Tile(3, 2); t.panel(14, 28, 68, 22, UMBER, .42); t.planks_h(14, 28, 68, 22, UMBER, 7, .45, joints=False)
    for cx, cy, rx, ry in ((30, 25, 13, 7), (50, 21, 15, 9), (68, 26, 12, 6), (48, 13, 7, 5)): t.ball(cx, cy, rx, ry, POOP, .48)
    t.put(t.line(80, 32, 93, 24, 3), BEAM, .6)
    for x in (30, 66): t.put(t.e(x, 52, 9, 9) & ~t.e(x, 52, 6.5, 6.5), BEAM, .6); t.put(t.line(x - 7, 52, x + 7, 52, 1.6) | t.line(x, 45, x, 59, 1.6), BEAM, .7); t.ball(x, 52, 2.2, 2.2, IRON, .6)
    a.add("dung cart", t.done())
    t = Tile(3, 2, 5); r = np.random.RandomState(6); t.put(t.poly([(4, 60), (22, 30), (44, 14), (70, 26), (92, 60)]), EARTH, .35, .2)
    for i in range(40):
        y = r.randint(18, 56); half = 4 + (y - 14) * .85; x = 47 + r.uniform(-half, half) * .95; rp = [IRON, COPPER, UMBER, GOLD, IRON][r.randint(5)]; k = r.randint(3)
        if k == 0: t.panel(int(x) - 4, y - 3, r.randint(6, 13), r.randint(4, 8), rp, .5)
        elif k == 1: t.ball(x, y, 5, 5, rp, .5); t.put(t.e(x, y, 2, 2), BLACK, .2)
        else: t.put(t.line(x - 5, y + r.randint(-4, 5), x + 5, y + r.randint(-4, 5), 2.4), rp, .6)
    a.add("scrap heap", t.done())
    t = Tile(3, 2)
    for x in range(4, 96, 8): t.pipe_v(x, 18, 40, 3, IRON, .5); t.put(t.poly([(x - 1, 19), (x + 1.5, 11), (x + 4, 19)]), IRON, .75)
    for y in (24, 50): t.pipe_h(0, y, 96, 3, IRON, .6)
    a.add("iron fence", t.done(outline=False))
    for name, rp, sd in (("market stall red", CLOTH, 1), ("market stall blue", NAVY, 2)):
        t = Tile(3, 3, sd); r = np.random.RandomState(sd)
        for x in (6, 85): beam_v(t, x, 26, 66)
        t.panel(4, 58, 88, 34, UMBER, .42); t.planks_h(4, 66, 88, 26, UMBER, 8, .42); t.panel(4, 54, 88, 12, UMBER, .7)
        for i in range(13): t.ball(12 + i * 6, 55 + r.randint(0, 4), 3.4, 3.2, [CLOTH, GOLD, MOSS, COPPER][r.randint(4)], .6)
        m = t.poly([(8, 8), (88, 8), (95, 36), (1, 36)]) | (t.r(1, 34, 94, 8) & (np.hypot((t.X - 1) % 12 - 5.5, t.Y - 35) < 6.4)); t.put(m, rp, .62 - .009 * (t.Y - 8)); t.put(m & (((t.X - 1) // 12) % 2 == 1), PLASTER, .85 - .01 * (t.Y - 8)); a.add(name, t.done())
    t = Tile(3, 3); [beam_v(t, x, 30, 62) for x in (10, 80)]; t.panel(4, 16, 88, 48, UMBER, .45); t.panel(8, 20, 80, 40, BEAM, .4)
    for x, y, w, h in ((12, 23, 18, 24), (34, 26, 22, 15), (60, 22, 20, 28), (36, 44, 17, 13)):
        t.panel(x, y, w, h, PLASTER, .75); [t.flat(t.r(x + 3, yy, w - 7, 1), "#6c5448") for yy in range(y + 4, y + h - 3, 4)]
    eave_roof(t, 0, 6, 95, 11, CLAY, 3); a.add("notice board", t.done())
    t = Tile(4, 3); [beam_v(t, x, 48, 45, 7) for x in (22, 98)]; t.panel(3, 6, 121, 50, UMBER, .5); t.panel(7, 10, 113, 42, CLOTH, .35, fall=.3); t.put(t.r(9, 12, 109, 38) & ~t.r(11, 14, 105, 34), GOLD, .65)
    t.drum(64, 26, 13, 15, PLASTER, .72, 4); t.put(t.e(64, 26, 10, 2.6), BEAM, .3); t.put(t.e(80, 33, 5, 6) & ~t.e(80, 33, 2.5, 3.5), PLASTER, .8); [smoke(t, x, 21, 3, x, "#fff0d0") for x in (56, 66)]; a.add("coffee billboard", t.done())
    t = Tile(1, 3)
    for y in range(4, 94, 8): t.put(t.r(7, y, 18, 3), IRON, .75); t.put(t.r(7, y + 2, 18, 1), IRON, .15)
    t.pipe_v(5, 0, 96, 4, IRON, .55); t.pipe_v(24, 0, 96, 4, IRON, .55); a.add("iron ladder", t, flag=0x20)
    t = Tile(3, 2)
    for i in range(8): t.panel(4, i * 8, 88, 8, STONE, .64 - i * .035, .06, seed=i); [t.dim(t.r(x + (i % 2) * 14, i * 8, 1, 8), .5) for x in (30, 58)]
    t.panel(0, 0, 6, 64, STONE, .5); t.panel(90, 0, 6, 64, STONE, .5); a.add("stone stairs", t, walk=True)
    for ic, n in (("mug", "sign tavern"), ("bag", "sign shop"), ("hammer", "sign forge"), ("moon", "sign inn")):
        t = Tile(1, 1); hang_sign(t, 5, 8, ic); a.add(n, t.done(), solid=0)
    for i, n in enumerate(("poop small", "poop", "poop heap")): a.add(n, poop(i))
    t = Tile(1, 2); beam_v(t, 13, 26, 34, 5); hang_sign(t, 4, 9, "poop", 24, 22); a.add("no poop sign", t.done())
    t = Tile(2, 2); cells(t, 6, 30, 52, 28, STONE, 10, .48); t.put(t.e(31, 30, 26, 10), STONE, .68); t.put(t.e(31, 30, 20, 7), SLUDGE, .4 + .09 * ripple(t, .4, .9)); [beam_v(t, x, 4, 28, 4) for x in (6, 53)]; eave_roof(t, 0, 2, 63, 10, CLAY, 5); a.add("well", t.done())

    # -- interiors --
    t = Tile(3, 2); t.planks_h(0, 14, 96, 14, UMBER, 7, .66); t.panel(0, 28, 96, 32, BEAM, .45)
    for x in range(4, 96, 23): t.panel(x, 33, 19, 21, UMBER, .35)
    t.put(t.r(0, 27, 96, 2), GOLD, .65); a.add("counter", t, flag=0x8F)

    def shelf(name, goods, sd):
        t = Tile(3, 2, sd); r = np.random.RandomState(sd); t.panel(0, 2, 96, 60, BEAM, .36)
        for j in range(2):
            y = 8 + j * 26; t.flat(t.r(4, y, 88, 19), "#1a1018"); t.put(t.r(2, y + 19, 92, 4), UMBER, .66); goods(t, y + 19, r)
        a.add(name, t, solid=2)

    def bottles(t, y, r):
        for x in range(7, 90, 8): rp = [MOSS, CLOTH, GOLD, NAVY, COPPER][r.randint(5)]; t.panel(x, y - 11, 5, 11, rp, .55); t.put(t.r(x + 1, y - 15, 3, 4), rp, .65)

    def wares(t, y, r):
        for x in range(9, 88, 13):
            k = r.randint(3); rp = [PLASTER, CLOTH, MOSS, GOLD, NAVY][r.randint(5)]
            if k == 0: t.ball(x + 3, y - 5, 5, 5, rp, .55)
            elif k == 1: t.panel(x - 1, y - 11, 10, 11, rp, .5)
            else: t.drum(x + 3, y - 10, 4, 8, rp, .55)

    def books(t, y, r):
        x = 5
        while x < 88: w = r.randint(3, 6); h = r.randint(11, 17); t.panel(x, y - h, w, h, [CLOTH, NAVY, MOSS, UMBER, GOLD][r.randint(5)], .5); x += w
    shelf("bottle shelf", bottles, 2); shelf("goods shelf", wares, 3); shelf("bookshelf", books, 4)
    t = Tile(1, 1); t.pipe_v(14, 14, 12, 4, BEAM, .6); t.drum(16, 26, 6, 1, BEAM, .5); t.drum(16, 12, 8, 3, UMBER, .6); a.add("stool", t.done(), walk=True)
    t = Tile(2, 2); t.pipe_v(28, 40, 14, 8, BEAM, .55); t.drum(32, 26, 25, 5, UMBER, .5, 13, UMBER); t.drum(24, 20, 3, 6, GOLD, .6); candle(t, 38, 28); a.add("round table", t.done())
    t = Tile(3, 2); t.box(4, 12, 88, 8, 24, CLOTH, .45); t.box(4, 34, 88, 14, 12, CLOTH, .5); [t.dim(t.r(x, 14, 1, 34), .55) for x in (33, 62)]; t.box(0, 26, 10, 6, 30, BEAM, .5); t.box(86, 26, 10, 6, 30, BEAM, .5); a.add("couch", t.done())
    t = Tile(1, 2); t.box(3, 4, 26, 6, 54, BEAM, .5); t.panel(5, 9, 22, 13, PLASTER, .85); t.panel(4, 22, 24, 34, NAVY, .5); t.panel(4, 22, 24, 6, PLASTER, .8); a.add("bed", t.done())
    t = Tile(2, 2); t.panel(4, 4, 56, 54, BEAM, .42); t.panel(7, 8, 24, 36, UMBER, .45); t.panel(33, 8, 24, 36, UMBER, .45); t.panel(7, 46, 50, 10, UMBER, .5); [t.ball(x, 28, 1.6, 1.6, GOLD, .7) for x in (28, 35)]; a.add("wardrobe", t.done(), solid=2)
    t = Tile(3, 3, 2); cells(t, 4, 4, 88, 88, STONE, 12, .48); t.panel(0, 26, 96, 9, UMBER, .6); m = arch(t, 24, 44, 48, 48); t.put(m, BLACK, .1); t.put(t.r(30, 84, 36, 6), BEAM, .5); [flame(t, x, 82, s) for x, s in ((38, .8), (57, .9), (47.5, 1.4))]; [candle(t, x, 26) for x in (14, 80)]; t.done(); t.glow(47, 78, 30, LAMP, .25 + .03 * beat()); a.add("fireplace", t, solid=2)
    t = Tile(2, 2); t.box(3, 20, 58, 10, 30, IRON, .5); t.put(t.e(17, 25, 8, 3) | t.e(46, 25, 8, 3), BLACK, .2); t.panel(8, 36, 22, 18, BLACK, .3); t.flat(t.r(11, 45, 16, 6), EMBER); t.flat(t.r(11, 45, 16, 6) & (t.Y > 48 + 1.4 * ripple(t, 1.1, 0)), LAMP); t.panel(36, 36, 20, 18, IRON, .4); t.drum(17, 14, 9, 9, COPPER, .55); t.pipe_v(50, 0, 22, 8, IRON, .5, (10,)); a.add("stove", t.done())
    t = Tile(3, 3, 2); t.panel(4, 14, 88, 46, COPPER, .42); t.box(2, 56, 92, 10, 26, IRON, .45); [gauge(t, x, 34, 11, n) for x, n in ((22, (5, -5)), (48, (-6, -1)), (74, (0, -7)))]; [t.rivets([(x, 17), (x, 54)], GOLD, .8) for x in range(7, 90, 11)]
    for i, x in enumerate((14, 30, 46, 62, 78)): t.put(t.line(x, 66, x + (3 if i % 2 else -3), 55, 2.4), IRON, .9); t.ball(x + (3 if i % 2 else -3), 54, 2.6, 2.6, CLOTH, .65)
    t.pipe_h(10, 4, 76, 9, COPPER, .5, (12, 44, 78)); a.add("gauge console", t.done())
    t = Tile(3, 2, 7); t.put(t.r(3, 5, 90, 54), CLOTH, .42, .08); t.put(t.r(5, 7, 86, 50) & ~t.r(9, 11, 78, 42), GOLD, .5, .06); [t.put((abs(t.X - x) + abs(t.Y - 32) < 13) & ~(abs(t.X - x) + abs(t.Y - 32) < 9), GOLD, .55) for x in (24, 48, 72)]; a.add("rug", t, walk=True)
    t = Tile(1, 1); t.put(t.poly([(3, 10), (28, 10), (22, 17), (19, 17), (20, 24), (24, 28), (7, 28), (12, 24), (12, 17), (9, 16)]), IRON, .6 - .015 * (t.Y - 10), .05); t.put(t.r(4, 10, 24, 2), IRON, .95); a.add("anvil", t.done())
    t = Tile(3, 2); t.panel(2, 6, 92, 50, BEAM, .38); [t.put(t.r(4, y, 88, 4), UMBER, .6) for y in (16, 44)]
    for x, k in ((14, 0), (30, 1), (46, 0), (62, 1), (78, 0)):
        if k: t.put(t.r(x, 10, 3, 44), UMBER, .7); t.put(t.e(x + 1, 17, 8, 7) & (t.X < x + 1), IRON, .8)
        else: t.put(t.poly([(x - 1, 14), (x + 1.5, 9), (x + 4, 14), (x + 4, 42), (x - 1, 42)]), IRON, .85 - .1 * (t.X > x + 1)); t.put(t.r(x - 4, 41, 11, 3), GOLD, .7); t.put(t.r(x, 44, 3, 8), CLOTH, .5)
    a.add("weapon rack", t.done(), solid=2)
    t = Tile(3, 1); t.panel(2, 2, 92, 10, UMBER, .42); t.panel(2, 12, 92, 8, UMBER, .7); t.panel(2, 20, 92, 9, BEAM, .4); [t.panel(x, 1, 5, 29, UMBER, .55) for x in (0, 91)]; a.add("pew", t.done())
    t = Tile(3, 3, 5); cells(t, 4, 52, 88, 40, STONE, 11, .5); t.panel(0, 44, 96, 11, STONE, .72); t.panel(34, 44, 28, 40, NAVY, .5); t.put(t.r(36, 46, 24, 36) & ~t.r(39, 46, 18, 33), GOLD, .7); [candle(t, x, 46, 12) for x in (10, 20, 76, 86)]; t.panel(41, 30, 14, 14, GOLD, .55); t.ball(47.5, 21, 11, 11, MAKO, .6); t.done(); t.glow(47, 21, 20, GREENLIT, .3); a.add("altar", t)


    # -- added for the first maps --
    t = Tile(3, 1); t.planks_h(0, 3, 96, 11, UMBER, 6, .68, joints=False); t.panel(0, 14, 96, 18, BEAM, .45)
    for x in range(3, 96, 23): t.panel(x, 17, 20, 12, UMBER, .36)
    t.put(t.r(0, 13, 96, 2), GOLD, .65); a.add("low counter", t, flag=0x8F)
    t = Tile(2, 3); t.panel(6, 70, 52, 22, BEAM, .45); t.panel(3, 66, 58, 8, UMBER, .65)      # a sword far too big for anyone
    m = t.poly([(18, 6), (46, 16), (46, 50), (18, 50)]); t.put(m, IRON, .78 - .012 * (t.X - 18), .04); t.put(m & (t.X > 40), IRON, .98)
    t.put(t.line(24, 14, 24, 48, 2), IRON, .35); [t.put(t.e(29, y, 2.4, 2.4), BLACK, .2) for y in (40, 46)]
    t.panel(14, 50, 36, 5, GOLD, .6); t.panel(29, 55, 6, 13, CLOTH, .5); [t.put(t.line(29, y, 34, y - 2, 1), CLOTH, .85) for y in (59, 63, 67)]
    t.panel(40, 76, 16, 10, PLASTER, .75); [t.flat(t.r(42, y, 11, 1), "#6c5448") for y in (79, 82)]; a.add("sword display", t.done())
    t = Tile(2, 2); [beam_v(t, x, 26, 35, 5) for x in (6, 53)]
    for y in (28, 42):
        t.panel(1, y, 62, 9, PLASTER, .7); m = t.r(2, y + 1, 60, 7) & (((t.X + t.Y) % 14) < 7); t.put(m, CLOTH, .55)
    t.ball(8, 23, 4, 4, GOLD, .8); t.ball(55, 23, 4, 4, GOLD, .8); a.add("barricade", t.done())

    def mat(t): t.put(t.r(3, 7, 26, 18), UMBER, .4 + .12 * ((t.X // 2 + t.Y // 2) % 2)); t.put(t.r(3, 7, 26, 18) & ~t.r(5, 9, 22, 14), UMBER, .7)
    fl("doormat", mat)

    # -- added for Temple Square, the temple and The Works --
    def fountain(water, stone):
        t = Tile(4, 4, 6); cells(t, 5, 78, 118, 44, stone, 12, .47); t.put(t.e(63.5, 80, 59, 20), stone, .7 - .002 * t.X); t.put(t.e(63.5, 80, 51, 15), water, .42 + .09 * ripple(t, .5, 1))
        cells(t, 54, 44, 20, 40, stone, 9, .5); t.put(t.e(63.5, 46, 31, 9), stone, .66); t.put(t.e(63.5, 45, 25, 6), water, .5 + .1 * ripple(t, .5, 1)); t.panel(58, 16, 12, 28, stone, .6); t.ball(63.5, 12, 8, 8, GOLD, .55)
        for x in (36, 46, 80, 90):      # falling water, and the splash where it lands
            end = 77 + (x % 4) * 2; t.put(t.r(x, 47, 3, end - 47), water, .68 + .2 * flow(t, 10), .04)
            t.put(t.e(x + 1, end, 5 + beat(x / 10), 2.2), water, .88); t.put(t.e(x + 1, end, 2.4, 1), water, .6)
        for x, y in ((28, 82), (52, 88), (100, 80), (84, 89)): t.put(t.e(x + beat(x), y, 5 + beat(y), 2), water, .85)
        return t.done()
    a.add("foul fountain", fountain(SLUDGE, STONE), solid=3)
    a.add("clean fountain", fountain(AZURE, STONE), solid=3)      # the same one after dungeon 2 (build_city.py makes a sprite of it)
    t = Tile(2, 4, 3); cells(t, 6, 88, 52, 36, STONE, 11, .48); t.panel(3, 84, 58, 7, STONE, .68); t.panel(18, 99, 28, 13, GOLD, .5); [t.flat(t.r(22, y, 20, 1), "#50381c") for y in (103, 107)]     # a statue of the mayor
    t.put(t.poly([(22, 38), (42, 38), (49, 85), (15, 85)]), COPPER, .5 - .012 * (t.X - 30), .05); [t.put(t.line(x, 46, x + (x - 32) * .5, 83, 1.4), COPPER, .25) for x in (26, 32, 38)]
    t.put(t.line(40, 42, 52, 22, 6), COPPER, .5); t.ball(53, 15, 7, 7, MAKO, .6); t.put(t.line(24, 42, 16, 60, 6), COPPER, .62); t.ball(32, 28, 8, 10, COPPER, .56); t.put(t.poly([(23, 22), (26, 13), (30, 19), (32, 11), (35, 19), (39, 13), (41, 22)]), GOLD, .7)
    t.stains(16, 30, 32, 50, "#3c8070", 8, length=14, alpha=.4); a.add("mayor statue", t.done(), solid=2)
    t = Tile(1, 4, 2); t.pipe_v(6, 16, 96, 20, STONE, .55); [t.put(t.r(x, 18, 1, 92), STONE, .22) for x in (10, 15, 20)]; t.panel(1, 6, 30, 11, STONE, .7); t.panel(4, 17, 24, 4, GOLD, .5); t.panel(3, 108, 26, 7, STONE, .62); t.panel(0, 114, 32, 11, STONE, .5); a.add("temple pillar", t.done())
    t = Tile(2, 3, 4); t.put(arch(t, 9, 4, 46, 88), STONE, .66); w = arch(t, 14, 9, 36, 80); t.put(w, NAVY, .6)
    for i, rp in enumerate((MAKO, CLOTH, GOLD, NAVY, MAKO, CLOTH, GOLD)):
        t.put(w & (((t.X + 2 * t.Y) // 13 + (t.X - 2 * t.Y) // 17) % 7 == i), rp, .6 - .003 * t.Y, .04)
    t.ball(31.5, 34, 11, 11, MAKO, .7); t.put(t.e(31.5, 34, 5, 5), GOLD, .8)
    t.flat(w & ((abs(t.X - 31.5) < 1) | (t.Y % 19 == 9)), "#181828"); t.done(); t.glow(32, 40, 34, GREENLIT, .18); a.add("stained window", t, solid=3)
    t = Tile(1, 2); t.pipe_v(14, 22, 34, 4, GOLD, .5, (36,)); t.drum(15.5, 55, 8, 3, GOLD, .5); t.put(t.line(4, 22, 27, 22, 3), GOLD, .65); [candle(t, x, 21, 9) for x in (5, 15, 26)]; t.done(); t.glow(15, 12, 15, LAMP, .3); a.add("candelabra", t)
    t = Tile(3, 1); t.put(t.r(2, 0, 92, 32), CLOTH, .42, .07, scale=1); t.put((t.r(6, 0, 3, 32) | t.r(87, 0, 3, 32)), GOLD, .55); a.add("aisle carpet", t, walk=True)
    t = Tile(3, 4, 3); t.panel(6, 30, 84, 92, IRON, .3); t.flat(t.r(12, 38, 72, 78), "#14121c"); t.put(t.r(12, 100, 72, 16), IRON, .45); [t.pipe_v(x, 36, 82, 3, GOLD, .5) for x in range(14, 84, 9)]     # the cage lift up to the plate
    for y in (36, 74, 112): t.panel(8, y, 80, 5, GOLD, .5)
    t.panel(2, 24, 92, 9, IRON, .6); t.ball(47.5, 14, 13, 13, IRON, .5); t.put(t.e(47.5, 14, 7, 7), COPPER, .55); t.put(t.e(47.5, 14, 2.4, 2.4), BLACK, .1); t.panel(6, 118, 84, 7, STONE, .62); gauge(t, 79, 14, 8); a.add("cage lift", t.done(), solid=3)
    t = Tile(3, 4, 5); cells(t, 2, 14, 92, 110, STONE, 13, .46); t.panel(0, 8, 96, 9, STONE, .66); m = arch(t, 21, 40, 54, 84); t.put(arch(t, 13, 32, 70, 92) & ~m, STONE, .64 - .1 * ((np.arctan2(t.Y - 66, t.X - 47.5) * 7 // 1) % 2), .05); t.put(m, BLACK, .12)     # the way down to the sewers
    for i in range(4): t.panel(23 + i * 3, 114 - i * 9, 50 - i * 6, 9, STONE, .5 - i * .11, fall=0)
    [t.put(t.r(x, 44, 3, 34 + (x % 3) * 5) & m, IRON, .55) for x in range(26, 74, 9)]
    for x, h in ((8, 50), (84, 62), (80, 36)): t.put(t.r(x, 40, 4, h), SLUDGE, .55 + .16 * flow(t, 10), .04)
    t.put(t.e(47.5, 122, 30, 3), SLUDGE, .5 + .12 * ripple(t, .4, .9)); t.done(); t.glow(47, 96, 30, GREENLIT, .2); a.add("sewer mouth", t, solid=3)
    t = Tile(3, 2, 8); t.put(t.poly([(3, 60), (20, 30), (42, 12), (66, 22), (93, 60)]), BLACK, .3); r = np.random.RandomState(4)
    for i in range(70): y = r.randint(18, 58); half = 3 + (y - 12) * .85; t.ball(46 + r.uniform(-half, half) * .95, y, r.randint(3, 6), r.randint(3, 5), IRON, .22 + r.uniform(0, .16))
    a.add("coal heap", t.done())
    t = Tile(2, 2); k = np.arctan2(t.Y - 32, t.X - 31.5) - tilekit.FRAME * np.pi / 20; d = np.hypot(t.X - 31.5, t.Y - 32); t.put(d < 23 + 5 * (np.sin(k * 10) > 0), COPPER, .62 - .008 * (t.X + t.Y - 30)); t.put((d < 17) & (d > 8) & (np.sin(k * 10) < .25), BLACK, .15); t.put(d < 3, BLACK, .1); a.add("great cog", t.done())

    # -- added for Tin Row, the bar, the forge and the flat --
    TIN = ramp("#1c1a26", "#667078", "#b4bcb8", 7); RUST = ramp("#28121a", "#8a4c30", "#cc8c58", 7)

    def shack(w, h, sd, main, patch, door_c, lit, stove=None):
        """A home knocked together from sheet tin and planks. door_c: the column its door is on."""
        t = Tile(w, h, sd); W, H = t.w, t.h; r = np.random.RandomState(sd)
        if stove: t.pipe_v(stove, 4, 34, 8, IRON, .5, (10, 24)); t.panel(stove - 3, 2, 15, 4, IRON, .65)
        t.corrugated(7, 44, W - 15, H - 47, main, 5, .5, sd); t.dim(t.r(W - 20, 44, 12, H - 47), .78)
        for k in range(4):
            x, y, pw, ph = r.randint(10, W - 40), r.randint(50, H - 34), r.randint(18, 30), r.randint(14, 24)
            if k % 2: t.planks_v(x, y, pw, ph, UMBER, 6, .45)
            else: t.panel(x, y, pw, ph, patch, .5)
            t.rivets([(x + 2, y + 2), (x + pw - 3, y + 2), (x + 2, y + ph - 3), (x + pw - 3, y + ph - 3)], IRON, .85)
        t.stains(8, 46, W - 18, H - 56, "#6c3828", 8, sd, length=16, alpha=.4)
        roof = t.poly([(3, 30 + sd % 3 * 3), (W - 4, 24 + (sd * 5) % 9), (W - 1, 48), (0, 48)]); t.put(roof, patch, .56 - .1 * ((t.X // 4) % 2) - .008 * (t.Y - 26), .05); t.put(roof & (t.Y > 44), BEAM, .3)
        for x in (W // 4, W * 2 // 3): t.ball(x, 34, 6, 4, STONE, .5)      # stones hold the roof down
        dx = door_c * 32 + 6; t.panel(dx - 3, H - 41, 26, 38, BEAM, .35); t.planks_v(dx, H - 38, 20, 35, UMBER, 5, .5, sd); t.put(t.line(dx + 1, H - 10, dx + 18, H - 32, 3), UMBER, .7); t.ball(dx + 16, H - 20, 1.6, 1.6, GOLD, .7)
        wx = dx - 34 if dx > W // 2 else dx + 36
        pane(t, wx, H - 38, 15, 15, LAMP if lit else None)
        return t.done()
    a.add("tin shack", shack(4, 4, 2, TIN, RUST, 2, True, 18), solid=2)
    a.add("rust shack", shack(4, 4, 7, RUST, TIN, 1, False, 98), solid=2)
    a.add("tin lean-to", shack(3, 4, 12, TIN, UMBER, 1, True), solid=2)
    t = Tile(4, 2, 3); [beam_v(t, x, 6, 55, 4) for x in (4, 119)]; t.put(abs(t.Y - 11 - 5 * np.sin((t.X - 6) / 114 * np.pi)) < .9, PLASTER, .7)
    for x, w, h, rp in ((14, 20, 26, CLOTH), (38, 13, 20, PLASTER), (55, 24, 24, NAVY), (83, 11, 17, MOSS), (98, 16, 27, PLASTER)):
        y = int(11 + 5 * np.sin((x + w / 2 - 6) / 114 * np.pi)); t.put(t.r(x, y, w, h), rp, .62 - .012 * (t.Y - y) + .05 * np.sin(t.X * .9), .04)
        if rp is not PLASTER: t.put(t.r(x - 4, y, w + 8, 7), rp, .55)
        [t.put(t.r(k, y - 2, 2, 4), UMBER, .8) for k in (x + 1, x + w - 3)]
    a.add("washing line", t.done())
    t = Tile(1, 2, 4); t.drum(15.5, 34, 11, 24, RUST, .42, 4); t.put(t.e(15.5, 34, 9, 3), BLACK, .1); [t.put(t.r(5, y, 22, 2), IRON, .5) for y in (42, 51)]; [t.flat(t.e(x, y, 2, 2), EMBER) for x, y in ((10, 47), (20, 48), (15, 55))]
    [flame(t, x, 35, k) for x, k in ((10, .8), (21, .9), (15.5, 1.3))]; t.done(); t.glow(15, 28, 15, LAMP, .3 + .04 * beat()); a.add("fire drum", t)
    t = Tile(1, 2, 5); t.panel(4, 8, 24, 50, PLASTER, .5); [t.put(t.r(5, y, 22, 2), NAVY, .55) for y in range(14, 56, 7)]; t.panel(6, 10, 19, 10, PLASTER, .75); t.stains(6, 20, 20, 34, "#5c4830", 4, length=8); a.add("old mattress", t.done())

    t = Tile(4, 4, 9); t.bricks(6, 34, 116, 90, BRICK, 11, 6, .45); t.bricks(40, 0, 48, 40, BRICK, 10, 6, .42); t.panel(0, 32, 128, 9, STONE, .62)     # the forge fire
    m = arch(t, 30, 56, 68, 66); t.put(arch(t, 22, 48, 84, 74) & ~m, STONE, .64 - .1 * ((np.arctan2(t.Y - 90, t.X - 64) * 8 // 1) % 2), .05); t.put(m, BLACK, .12)
    t.put(m & t.e(64, 122, 34, 30), RUST, .4); t.flat(m & t.e(64, 124, 28, 20), "#c04c24"); t.flat(m & t.e(64, 124, 20 + beat(1), 11 + beat()), LAMP); [flame(t, x, 116, k) for x, k in ((46, 1.4), (82, 1.5), (64, 2.1))]
    t.panel(18, 114, 92, 10, IRON, .5); t.done(); t.glow(64, 104, 46, EMBER, .3 + .03 * beat()); a.add("forge fire", t, solid=3)
    t = Tile(2, 2, 3); t.put(t.poly([(4, 26), (40, 12), (52, 30), (40, 48), (4, 42)]), UMBER, .55 - .01 * (t.Y - 26)); [t.put(t.line(x, 24 - (x - 8) * .3, x, 43 + (x - 8) * .1, 1.4), BEAM, .2) for x in range(10, 42, 6)]; t.pipe_h(50, 27, 13, 7, IRON, .5); t.panel(8, 48, 40, 10, BEAM, .5); t.put(t.line(6, 22, 24, 6, 3), BEAM, .7); a.add("bellows", t.done())
    t = Tile(2, 2, 3); t.panel(3, 30, 58, 28, BEAM, .45); t.planks_h(3, 38, 58, 20, UMBER, 7, .45); t.put(t.r(6, 31, 52, 8), NAVY, .55 + .08 * ripple(t, .6, .3)); [t.put(t.r(x, 30, 3, 28), IRON, .55) for x in (12, 48)]; a.add("quench trough", t.done())
    t = Tile(1, 2, 3); t.put(t.line(13, 6, 13, 60, 4), UMBER, .6); t.put(t.poly([(12, 8), (29, 3), (31, 28), (12, 22)]), IRON, .8 - .012 * (t.X - 12)); t.put(t.line(29, 4, 31, 27, 2), IRON, .98); t.put(t.poly([(12, 9), (4, 13), (4, 18), (12, 21)]), IRON, .55); t.panel(9, 24, 9, 8, CLOTH, .5); a.add("big axe", t.done())

    t = Tile(3, 3, 6)
    for x, y in ((24, 74), (70, 74), (47, 38)):
        t.ball(x, y, 21, 17, UMBER, .48); t.put(t.e(x, y, 21, 17) & ~t.e(x, y, 18, 14.5), IRON, .6); t.put(t.e(x, y, 14, 11) & ~t.e(x, y, 12.8, 9.8), UMBER, .25); t.panel(x - 2, y + 3, 4, 8, GOLD, .65)
    t.panel(2, 88, 92, 5, BEAM, .5); a.add("beer barrels", t.done(), solid=2)
    t = Tile(1, 1); t.ball(15.5, 15.5, 13, 13, UMBER, .4); [t.put(t.e(15.5, 15.5, k, k), rp, L) for k, rp, L in ((11, BLACK, .2), (9, PLASTER, .75), (7, CLOTH, .5), (4.6, PLASTER, .75), (2.4, CLOTH, .6))]; t.put(t.line(17, 13, 26, 6, 1.6), GOLD, .8); a.add("dartboard", t.done(shadow=False))
    t = Tile(3, 2, 6); t.box(3, 4, 90, 7, 50, UMBER, .42); t.panel(8, 15, 80, 12, BEAM, .3); t.panel(3, 32, 90, 9, UMBER, .55); t.put(t.r(8, 33, 80, 6), PLASTER, .9); [t.put(t.r(x, 33, 1, 6), PLASTER, .3) for x in range(12, 88, 5)]; [t.put(t.r(x, 33, 3, 3), BLACK, .15) for i, x in enumerate(range(11, 86, 5)) if i % 7 not in (2, 6)]; [candle(t, x, 14, 7) for x in (14, 80)]; t.panel(36, 14, 23, 13, PLASTER, .75); a.add("piano", t.done())

    # -- added for Topside and the mayor's office --
    def villa(w, h, roof, sd, door_x=None, clock=False):
        """A rich house: ivory walls with pilasters, gold trim and tall lit windows."""
        t = Tile(w, h, sd); W, H = t.w, t.h; top = 18 + (56 if clock else 0); rh = 46; wy = top + rh
        t.put(t.r(8, wy, W - 17, H - wy - 3), IVORY, .66 - .14 * (t.Y - wy) / (H - wy), .03)
        if clock:
            t.panel(W // 2 - 30, 26, 60, top + 14, IVORY, .62); t.put(t.poly([(W // 2 - 36, 30), (W // 2, 2), (W // 2 + 36, 30)]), roof, .5 - .1 * ((t.Y // 5) % 2)); t.panel(W // 2 - 34, 29, 68, 5, GOLD, .6)
        eave_roof(t, 2, top, W - 5, rh, roof, 12, sd, GOLD)
        if clock:
            t.panel(W // 2 - 30, 34, 60, top + 4, IVORY, .62); t.ball(W / 2 - .5, 62, 20, 20, GOLD, .55); t.put(t.e(W / 2 - .5, 62, 16, 16), IVORY, .95); t.put(t.line(W // 2, 62, W // 2, 50, 2) | t.line(W // 2, 62, W // 2 + 9, 66, 2), BLACK, .2)
            [t.put(t.e(W / 2 - .5 + 13 * np.cos(k * np.pi / 6), 62 + 13 * np.sin(k * np.pi / 6), 1.2, 1.2), BLACK, .2) for k in range(12)]
            [t.panel(x, 88, 10, 18, NAVY, .5) for x in (W // 2 - 20, W // 2 + 10)]
        t.panel(6, wy, W - 13, 5, GOLD, .55); t.panel(6, H - 12, W - 13, 9, IVORY, .5)
        for k in range(0, w + 1): x = int(8 + k * (W - 26) / w); t.panel(x, wy + 5, 9, H - wy - 16, IVORY, .8); t.panel(x - 1, wy + 5, 11, 4, GOLD, .6)
        dx = door_x if door_x is not None else 32 * (w // 2) + 3
        rows = range(wy + 16, H - 40, 46) if H - wy > 100 else [wy + 18]
        for y in rows:
            for k in range(w):
                x = int(8 + k * (W - 26) / w) + 13
                if y > H - 76 and dx - 22 < x < dx + 30: continue
                m = arch(t, x, y, 13, 28); t.put(arch(t, x - 2, y - 2, 17, 32), GOLD, .5); t.put(m, NAVY, .6 - .01 * (t.Y - y)); t.flat(m & (t.Y > y + 12), LAMP, .75); t.flat(m & (t.X == x + 6), "#6c5040")
        t.put(arch(t, dx - 5, H - 54, 36, 51), GOLD, .55); m = arch(t, dx, H - 48, 26, 45); t.planks_v(dx, H - 48, 26, 45, CLOTH, 6, .45, m=m); t.flat(m & (t.X == dx + 13), "#2c0c1c"); [t.ball(x, H - 24, 1.8, 1.8, GOLD, .85) for x in (dx + 10, dx + 16)]
        t.panel(dx - 9, H - 5, 44, 4, IVORY, .75, fall=0)
        return t.done()
    a.add("villa blue", villa(5, 6, NAVY, 3), solid=3); a.add("villa rose", villa(5, 6, ROSE, 4), solid=3); a.add("town hall", villa(9, 9, SLATE, 5, clock=True), solid=4)
    t = Tile(1, 1, 3); t.box(0, 2, 32, 12, 17, LAWN, .42, .09); a.add("hedge", t.done(shadow=False))
    t = Tile(1, 2, 3); t.drum(15.5, 48, 9, 9, CLAY, .5); t.pipe_v(14, 38, 10, 4, BEAM, .5); [t.ball(15.5, y, k, k * .85, LAWN, .45, .08) for y, k in ((34, 12), (19, 9), (8, 6))]; a.add("topiary", t.done())
    t = Tile(2, 1, 5); t.put(t.r(1, 8, 62, 22), LAWN, .35, .12); r = np.random.RandomState(8)
    for i in range(26): t.ball(4 + r.randint(0, 56), 10 + r.randint(0, 18), 2.6, 2.4, [ROSE, GOLD, IVORY, NAVY][r.randint(4)], .7)
    a.add("flower bed", t.done(shadow=False))
    t = Tile(3, 1); [t.pipe_v(x, 6, 25, 3, GOLD, .5) for x in range(3, 96, 12)]; t.pipe_h(0, 5, 96, 4, GOLD, .62); t.pipe_h(0, 24, 96, 3, GOLD, .5); a.add("brass railing", t.done(outline=False, shadow=False))
    t = Tile(1, 2, 2); [t.put(t.line(15, 34, x, 60, 3), BEAM, .6) for x in (5, 15, 26)]; t.pipe_h(3, 20, 25, 9, GOLD, .55, (4, 14, 24)); t.ball(29, 24, 2.5, 5, AZURE, .7); t.drum(15, 30, 3, 5, IRON, .5); a.add("telescope", t.done())
    t = Tile(10, 7, 4); W = 320                                            # a small airship at its mooring
    t.ball(160, 62, 146, 56, IVORY, .5, .02, .45); [t.put(t.e(160, 62, 146, 56) & (abs(((t.X - 160) / np.sqrt(np.maximum(1 - ((t.Y - 62) / 57) ** 2, .02))) - k) < 1.6), GOLD, .5) for k in range(-120, 121, 40)]
    t.put(t.e(160, 62, 146, 56) & (abs(t.Y - 66) < 7), ROSE, .55); t.put(t.poly([(6, 30), (44, 56), (44, 74), (6, 100)]), ROSE, .5 - .1 * ((t.Y // 9) % 2)); t.put(t.line(6, 65, 40, 65, 3), GOLD, .6)
    [t.put(t.line(x, 110, x + (160 - x) * .12, 160, 1.6), BEAM, .55) for x in (84, 120, 200, 236)]
    hull = t.poly([(74, 158), (262, 150), (238, 202), (104, 202)]); t.put(hull, UMBER, .56 - .16 * ((t.Y - 150) % 8 == 7) - .004 * (t.Y - 150), .04); t.put(t.line(74, 158, 262, 150, 5), GOLD, .6); t.put(t.line(100, 200, 240, 200, 3), GOLD, .5)
    for x in (112, 142, 172, 202): t.ball(x, 176, 7, 7, GOLD, .55); t.put(t.e(x, 176, 4.6, 4.6), AZURE, .7)
    t.pipe_h(48, 172, 30, 8, IRON, .5); t.put(t.e(48, 176, 4, 24), COPPER, .6); t.put(t.e(48, 176, 4, 4), GOLD, .7); a.add("airship", t.done(shadow=False), solid=2)
    for i, (w, h) in enumerate(((3, 1), (2, 1))):
        t = Tile(w, h, i + 3); [t.put(t.e(x * w * 32, y, rx * w * 32, ry), SKY, .88 - .012 * (t.Y - 6), .03) for x, y, rx, ry in ((.5, 20, .44, 8), (.36, 14, .2, 9), (.62, 13, .16, 8))]; a.add(("cloud", "small cloud")[i], t, solid=h)

    t = Tile(4, 2, 4); t.planks_h(2, 10, 124, 16, UMBER, 8, .68, joints=False); t.panel(4, 26, 120, 33, BEAM, .45); t.put(t.r(2, 25, 124, 2), GOLD, .7); [t.panel(x, 31, 34, 22, UMBER, .38) for x in (9, 47, 85)]; [t.put(t.r(x + 15, 41, 5, 2), GOLD, .8) for x in (9, 47, 85)]     # the mayor's desk
    [t.panel(x, y, 16, 11, PLASTER, L) for x, y, L in ((18, 11, .85), (24, 8, .95), (88, 9, .9))]; t.drum(62, 5, 4, 7, NAVY, .5); t.put(t.line(62, 6, 70, -4, 1.6), IVORY, .9); candle(t, 114, 14, 9); a.add("mayor desk", t.done())
    t = Tile(2, 2, 4); t.panel(4, 2, 56, 58, GOLD, .55); t.panel(9, 7, 46, 48, NAVY, .35); t.put(t.poly([(18, 55), (24, 38), (40, 38), (46, 55)]), CLOTH, .5); t.ball(31.5, 28, 9, 11, PLASTER, .55); t.put(t.poly([(22, 20), (24, 11), (28, 17), (31.5, 9), (35, 17), (39, 11), (41, 20)]), GOLD, .8); t.put(t.r(26, 33, 12, 6), BEAM, .4); a.add("mayor portrait", t.done(), solid=2)
    t = Tile(3, 2, 5); t.panel(1, 2, 94, 60, BEAM, .4)
    for y in (8, 35):
        t.flat(t.r(5, y, 86, 22), "#241828"); t.put(t.r(3, y + 21, 90, 4), GOLD, .6)
        for i, x in enumerate(range(16, 90, 21)): rp = (GOLD, IRON, COPPER, GOLD)[(i + y) % 4]; t.drum(x, y + 4, 6, 7, rp, .6); t.put(t.r(x - 1, y + 11, 3, 6), rp, .6); t.panel(x - 5, y + 17, 11, 4, BEAM, .7)
    a.add("trophy case", t.done(), solid=2)
    t = Tile(1, 3, 3); t.panel(3, 14, 26, 78, UMBER, .42); t.put(t.poly([(2, 16), (15.5, 2), (30, 16)]), UMBER, .55); t.ball(15.5, 28, 9, 9, GOLD, .6); t.put(t.e(15.5, 28, 7, 7), IVORY, .95); t.put(t.line(15, 28, 15, 23, 1.4) | t.line(15, 28, 19, 30, 1.4), BLACK, .2); t.flat(t.r(8, 42, 16, 38), "#1c1018"); t.put(t.r(15, 42, 2, 26), GOLD, .6); t.ball(15.5, 69, 4, 4, GOLD, .7); a.add("tall clock", t.done(), solid=2)
    t = Tile(3, 2, 3); t.panel(2, 4, 92, 56, BEAM, .5); t.panel(6, 8, 84, 48, PLASTER, .75); t.put(t.e(48, 32, 30, 18) & ~t.e(48, 32, 28, 16), BEAM, .5); [t.put(t.line(48, 32, x, y, 1.4), BEAM, .6) for x, y in ((48, 14), (77, 28), (62, 48), (33, 47), (19, 27))]; [t.panel(x, y, 7, 5, rp, .55) for x, y, rp in ((30, 20, CLAY), (56, 20, SLATE), (62, 36, MOSS), (36, 38, CLAY), (22, 32, SLATE))]; t.ball(48, 32, 4, 4, GOLD, .7); t.put(t.line(12, 14, 20, 20, 2) | t.line(20, 14, 12, 20, 2), CLOTH, .6); a.add("city map", t.done(), solid=2)

    def demo(Demo):
        d = Demo(a, 36, 26)
        d.terrain("Earth", [(0, 0, 36, 26)])
        d.terrain("Cobbles", [(0, 11, 36, 4), (16, 10, 9, 16), (5, 10, 4, 2)])
        d.terrain("Iron deck", [(26, 4, 10, 7)])
        d.wall("iron wall", 0, 0, 36)
        d.put("inn", 1, 4, "Ground2"); d.put("tavern", 8, 5, "Ground2"); d.put("temple", 16, 2, "Ground2"); d.put("power plant", 28, 4, "Ground2"); d.put("forge", 1, 16, "Ground2"); d.put("item shop", 7, 16, "Ground2")
        d.put("tenement brick", 12, 15, "Ground2"); d.put("house clay", 25, 16, "Ground2"); d.put("house slate", 30, 16, "Ground2")
        d.put("main pipe", 7, 2, "Ground2"); d.put("main pipe", 10, 2, "Ground2"); d.put("support pillar", 25, 5); d.put("factory chimney", 13, 2, "Ground2")
        for x in range(25, 36): d.put("rail track", x, 23, "Ground2")
        d.put("train carriage", 30, 21); d.put("steam engine", 24, 21)
        d.put("gas lamp", 7, 8); d.put("gas lamp", 24, 13); d.put("gas lamp", 15, 13); d.put("market stall red", 17, 17); d.put("market stall blue", 21, 17); d.put("well", 19, 21)
        d.put("notice board", 28, 13); d.put("dung cart", 10, 12); d.put("scrap heap", 0, 23); d.put("barrel", 7, 22); d.put("barrel", 8, 22); d.put("crate", 9, 22); d.put("sacks", 10, 22); d.put("copper drum", 26, 11); d.put("boiler", 33, 12)
        d.put("poop heap", 4, 12); d.put("poop", 21, 13); d.put("poop small", 13, 14); d.put("no poop sign", 6, 12); d.put("poop splats", 3, 14, "Ground2"); d.put("manhole", 18, 13, "Ground2"); d.put("cracks", 23, 15, "Ground2"); d.put("loose stones", 27, 21, "Ground2")
        d.terrain("Sludge", [(4, 23, 5, 3), (6, 24, 5, 2)], "Ground2"); d.put("iron fence", 12, 24); d.put("steam vent", 23, 22)
        d.person("$Cracen", 19, 14); d.person("$Crono", 20, 14)
        return d
    return a, demo
