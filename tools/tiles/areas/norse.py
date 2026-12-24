"""Dungeon 4: a frozen Norse ruin at dusk, played twice. Rune stones, blue fire, winged statues and a
hall of heroes."""
import numpy as np
from tilekit import Tile, ramp, noise, T, beat
from common import *

SNOW = ramp("#5c74a8", "#ccdcf0", "#ffffff")
STONE = ramp("#1c1e34", "#5c6480", "#b8c4d4")
DARK = ramp("#10101f", "#343852", "#74809c")
ICE = ramp("#1c4c88", "#68b8e4", "#f0ffff")
FROSTW = ramp("#1c1620", "#5c4848", "#b09c90")
NAVYB = ramp("#0c1238", "#2c4490", "#8cb8f0")
GOLD = ramp("#40240c", "#c49434", "#fff0a8")
PINEG = ramp("#0c2430", "#2c5c58", "#84b49c")
RUNE = "#7ce8ff"
FEATH = ramp("#6c7cac", "#dce4f8", "#ffffff")

RUNES = {0: ((0, 0, 0, 8), (0, 0, 4, 3), (4, 3, 0, 5)), 1: ((2, 0, 2, 8), (2, 1, 5, 4), (2, 1, -1, 4)), 2: ((0, 0, 0, 8), (0, 0, 4, 2), (0, 3, 4, 5)),
         3: ((0, 0, 0, 8), (4, 0, 4, 8), (0, 2, 4, 6)), 4: ((4, 0, 0, 4), (0, 4, 4, 8)), 5: ((0, 0, 0, 8), (0, 0, 4, 2), (4, 2, 0, 4), (0, 4, 4, 8))}


def rune(t, k, x, y, col=RUNE, a=1.0):
    for (x1, y1, x2, y2) in RUNES[k % 6]:
        t.flat(t.line(x + x1, y + y1, x + x2, y + y2, 1.3), col, a)


def snowcap(t, x, y, w, h=4):
    m = t.r(x, y, w, h + 3) & (t.Y < y + h + 2 * np.sin(t.X * .8) * np.cos(t.X * .33))
    t.put(m, SNOW, .85 - .06 * (t.Y - y))


def build(Area):
    a = Area("norse", "Frozen ruins")
    a.terrain("Snow", ground(SNOW, 51, .56, 4), cut=1, wob=1.6, radius=11, bands=((2, "#8ca4d0", .7), (4, "#8ca4d0", .25)))
    def flag(t):
        t.put(t.r(0, 0, 32, 32), STONE, .12)
        for i, (x, y, w, h) in enumerate(((0, 0, 19, 12), (20, 0, 12, 20), (0, 13, 10, 19), (11, 13, 8, 10), (11, 24, 8, 8), (20, 21, 12, 11))): t.panel(x, y, w, h, STONE, .4 + (i % 3) * .05, .1, seed=i, fall=0)
    a.terrain("Ruin flagstones", tex(flag), bands=((2, "#10101f", .7), (4, "#b8c4d4", .3)), radius=4)
    def hall(t):
        t.panel(0, 0, 32, 32, DARK, .45, .05, fall=0); q = abs(t.X - 15.5) + abs(t.Y - 15.5); t.put((q < 13) & (q >= 11), NAVYB, .55); t.put(q < 3, GOLD, .5)
    a.terrain("Hall floor", tex(hall), bands=((3, "#c49434", .85), (4, "#10101f", .8)), radius=3)
    def ice(t):
        t.put(t.r(0, 0, 32, 32), ICE, .55 + .06 * noise(32, 32, 7, 8)); 
        for p in ((6, 22, 13, 15), (13, 15, 20, 14)): t.put(t.line(*p, 1), ICE, .92)
        t.put(t.line(20, 28, 28, 20, 2) | t.line(4, 9, 9, 4, 2), ICE, .85)
    a.terrain("Ice", tex(ice), cut=1, wob=1.2, radius=11, bands=((2, "#ffffff", .9), (4, "#1c4c88", .4)))
    a.terrain("Cloud sea", [_cloud(f) for f in range(4)], bank=(STONE, 20), bands=((2, "#dce8f8", .95), (3, "#1c1e34", .8)), wob=1, radius=7, solid=True)
    def crp(t): t.put(t.r(0, 0, 32, 32), NAVYB, .4, .05); q = abs((t.X % 16) - 7.5) + abs((t.Y % 16) - 7.5); t.put((q < 6) & (q > 4), NAVYB, .55)
    a.terrain("Blue carpet", tex(crp), bands=((2, "#0c1238", .9), (4, "#dcac4c", .95), (5, "#0c1238", .6)), radius=3)

    def fl(name, fn, **k):
        t = Tile(1, 1, len(a.objects) + 1); fn(t); a.add(name, t, walk=True, **k)
    fl("snow drift", lambda t: (t.put(t.e(16, 18, 14, 8), SNOW, .75 - .035 * (t.Y - 14)), t.put(t.e(9, 23, 8, 4), SNOW, .7)))
    fl("feathers", lambda t: [(t.put(t.line(x, y, x + dx, y + dy, 3), FEATH, .75), t.put(t.line(x, y, x + dx, y + dy, 1), FEATH, .3)) for x, y, dx, dy in ((6, 9, 9, 4), (20, 6, 5, 8), (10, 22, 9, -3), (23, 22, 5, 6))])
    fl("rune circle", lambda t: (t.flat(t.e(15.5, 15.5, 15, 15) & ~t.e(15.5, 15.5, 13.6, 13.6), RUNE, .8), t.flat(t.e(15.5, 15.5, 15, 15), RUNE, .14), rune(t, 1, 13, 11)))
    fl("footprints", lambda t: [t.put(t.e(x, y, 2.4, 3.4), SNOW, .3) for x, y in ((11, 26), (20, 20), (11, 13), (20, 6))])
    fl("cracked flag", lambda t: [t.flat(t.line(*p, 1.4), "#10101f", .8) for p in ((3, 5, 12, 11), (12, 11, 10, 21), (12, 11, 25, 14), (25, 14, 29, 26))])
    def bridge(t):
        for i, c in enumerate(("#ff7c9c", "#ffb878", "#fff09c", "#98f0a8", "#80d4ff", "#b89cff")): t.flat(t.r(0, 1 + i * 5, 32, 5), c, .82)
        t.flat(t.r(0, 0, 32, 1) | t.r(0, 31, 32, 1), "#ffffff"); t.flat((abs((t.X + t.Y) % 16) < 1) & t.r(0, 1, 32, 30), "#ffffff", .5)
    fl("light bridge", bridge)

    def rw(t):
        t.bricks(0, 0, 96, 64, STONE, 16, 10, .46, .08, .12, 5); snowcap(t, 0, 0, 96, 4); [rune(t, k, 8 + k * 16, 27, "#1c1e34", .8) for k in range(6)]; t.put(t.r(0, 22, 96, 1) | t.r(0, 39, 96, 1), STONE, .15)
    wall_set(a, "ruin wall", rw, None, STONE)
    def hw(t):
        t.planks_v(0, 0, 96, 64, FROSTW, 12, .46, 3); t.panel(0, 0, 96, 9, FROSTW, .65)
        for x in range(0, 96, 32): t.put((abs(t.Y - (30 + 6 * np.sin((t.X) / 32 * 2 * np.pi))) < 2) & t.r(x, 0, 32, 64), GOLD, .5); t.put((abs(t.Y - (30 - 6 * np.sin((t.X) / 32 * 2 * np.pi))) < 2) & t.r(x, 0, 32, 64), GOLD, .68)
        t.panel(0, 52, 96, 12, STONE, .45)
    wall_set(a, "hall wall", hw, FROSTW)
    def cl(t):
        S = .45 + .22 * noise(64, 96, 5, 16) + .15 * noise(64, 96, 6, 8) - .004 * t.Y; q = noise(64, 96, 9, 8); S = np.where(abs(q) < .06, .1, S); t.put(t.r(0, 0, 96, 64), STONE, S, .06)
        h = 11 + 6 * noise(64, 96, 4, 8)[5] + 4 * noise(64, 96, 7, 4)[9]; t.put(t.Y < h[None, :], SNOW, .85 - .02 * t.Y)
        for x in range(6, 92, 11): t.put(t.poly([(x, 10), (x + 6, 10), (x + 3, 22 + (x * 5) % 13)]), ICE, .8)
    wall_set(a, "snowy cliff", cl)

    def pillar(h, broken):
        t = Tile(1, 3, 3); top = 6 if not broken else 46; t.pipe_v(7, top + 6, 80 - top, 18, STONE, .5); [t.dim(t.r(10 + k * 4, top + 8, 1, 76 - top), .7) for k in range(4)]; t.box(3, 80, 26, 5, 9, STONE, .5)
        if broken: t.px[(t.Y < 54 + 3 * np.sin(t.X * .45) + (t.X - 16) * .3) & (t.Y < 80)] = 0; t.put(t.r(7, 40, 18, 40) & (t.Y >= 54 + 3 * np.sin(t.X * .45) + (t.X - 16) * .3) & (t.Y < 58 + 3 * np.sin(t.X * .45) + (t.X - 16) * .3), SNOW, .85)
        else: t.box(3, 2, 26, 6, 7, STONE, .55); snowcap(t, 3, 0, 26, 3)
        return t.done()
    a.add("ruin pillar", pillar(3, False)); a.add("broken pillar", pillar(3, True))
    t = Tile(2, 1); t.pipe_h(3, 9, 54, 17, STONE, .5); t.put(t.e(57, 17, 4, 8.6), STONE, .7); t.put(t.r(8, 7, 24, 4), SNOW, .85); a.add("fallen pillar", t.done())
    for n, lit in (("rune stone", 1), ("rune stone dark", 0)):
        t = Tile(2, 3); t.put(t.poly([(10, 90), (6, 40), (18, 12), (36, 6), (52, 22), (58, 60), (54, 90)]), STONE, .5 - .006 * (t.X - 30) + .08 * noise(96, 64, 4, 8), .06); snowcap(t, 17, 8, 24, 4); [rune(t, k * 2 + j, 21 + j * 15, 30 + k * 16, RUNE if lit else "#1c1e34") for k in range(3) for j in range(2)]; t.put(t.e(32, 90, 28, 4), SNOW, .75); t.done()
        if lit: t.glow(32, 50, 31, RUNE, .2)
        a.add(n, t)
    # winged guardian
    t = Tile(4, 5, 6); t.box(24, 124, 80, 12, 20, STONE, .5); t.put(t.r(24, 137, 80, 2), GOLD, .5)
    for s in (-1, 1):
        for k in range(8): an = -1.25 + k * .24; L = 54 - k * 4; x1, y1 = 64 + s * 10, 62 + k * 2; t.put(t.line(x1, y1, x1 + s * L * np.cos(an), y1 + L * np.sin(an), 7), FEATH, .62 - k * .045 - (.1 if s > 0 else 0)); t.put(t.line(x1, y1 + 3, x1 + s * L * np.cos(an), y1 + 3 + L * np.sin(an), 1), FEATH, .15)
    t.put(t.poly([(52, 58), (76, 58), (84, 124), (44, 124)]), STONE, .62 - .009 * (t.X - 56) + .07 * np.sin(t.X * .8)); t.ball(64, 48, 9, 11, STONE, .62); t.put(t.poly([(53, 46), (64, 30), (75, 46), (70, 42), (58, 42)]), GOLD, .6); [t.put(t.poly([(64 + s * 10, 42), (64 + s * 20, 26), (64 + s * 13, 46)]), FEATH, .75) for s in (-1, 1)]
    t.pipe_v(61, 74, 48, 6, STEEL, .6); t.panel(52, 74, 24, 4, GOLD, .6); t.pipe_v(61, 64, 10, 5, GOLD, .5); a.add("winged guardian", t.done(), solid=1)
    for n, c, cs in (("blue brazier", RUNE, ("#2c64d0", "#5cc4ff", "#e4ffff")), ("fire brazier", "#ffa040", ("#d8482c", "#ffa03c", "#fff0a0"))):
        t = Tile(1, 2); t.put(t.line(7, 61, 12, 40, 3) | t.line(25, 61, 20, 40, 3) | t.line(16, 61, 16, 40, 3), DSTEEL, .55); t.drum(16, 32, 11, 6, DSTEEL, .55, 4); t.done(); flame(t, 16, 27, 1.5, cs); t.glow(16, 24, 16, c, .22 + .03 * beat()); a.add(n, t)
    # great door
    t = Tile(5, 5, 7); t.bricks(0, 14, 160, 146, STONE, 16, 10, .45, .08, .12, 6); t.put(t.poly([(0, 24), (80, 0), (160, 24), (160, 34), (0, 34)]), STONE, .62, .05)
    m = arch(t, 22, 34, 116, 128); t.put(m, GOLD, .45); m = arch(t, 28, 40, 104, 122); S = .42 + .06 * np.sin(t.Y * .4 + (t.X // 13) * 2); S = np.where((t.X - 28) % 13 == 0, .1, S); t.put(m, FROSTW, S, .05); t.put(m & (abs(t.X - 79.5) < 1.2), BLACK, .05)
    for y in (74, 124): t.put(m & t.r(0, y, 160, 8), DSTEEL, .6 - .04 * (t.Y - y)); t.rivets([(x, y + 3) for x in range(34, 128, 12)], STEEL)
    [t.put(t.e(x, 104, 7, 8) & ~t.e(x, 104, 4.6, 5.6), GOLD, .6) for x in (66, 93)]; [rune(t, k, 30 + k * 18, 20, RUNE) for k in range(6)]; a.add("great door", t, solid=5)
    t = Tile(7, 6, 8); t.planks_v(14, 78, 196, 108, FROSTW, 10, .45, 5); m = t.poly([(0, 92), (30, 18), (194, 18), (224, 92)]); S = .5 - .003 * (t.Y - 18) + .1 * np.sin(t.X * .7 + (t.Y // 9) * 1.7); S = np.where((t.Y - 18) % 9 == 8, .16, S); t.put(m, FROSTW, S, .06); t.put(m & (t.Y < 46 + 8 * np.sin(t.X * .13) + 4 * np.sin(t.X * .4)), SNOW, .85 - .012 * (t.Y - 18)); t.dim(t.r(14, 92, 196, 6), .55)
    for s, x in ((-1, 30), (1, 194)): t.put(t.line(x, 24, x + s * 14, 2, 5) | t.line(x + s * 14, 2, x + s * 22, 6, 4), GOLD, .55)
    door(t, 98, 122, 30, 64, WOOD, STONE); [t.window(x, 122, 24, 22, STONE, GLASS, "#ffc060") for x in (44, 158)]; [(t.put(t.e(x, 112, 10, 10), rp, .5), t.put(t.e(x, 112, 10, 10) & ~t.e(x, 112, 7.6, 7.6), DSTEEL, .6), t.ball(x, 112, 3, 3, GOLD, .6)) for x, rp in ((84, RED), (142, NAVYB))]; t.panel(14, 180, 196, 8, STONE, .5); a.add("mead hall", t.done(), solid=3)
    t = Tile(3, 4, 9); t.pipe_v(43, 82, 40, 9, FROSTW, .45)
    for k in range(5): y = 104 - k * 21; w = 42 - k * 7; t.put(t.poly([(48 - w, y), (48, y - 36), (48 + w, y)]) | t.e(48, y - 1, w, 5), PINEG, .46 - (t.X - 48) / w * .2 - .08 * np.sin(t.X * 1.1), .1); t.put((t.poly([(48 - w * .82, y - 6), (48, y - 36), (48 + w * .5, y - 12)])) & (np.sin(t.X * .9 + t.Y * .5) > -.35), SNOW, .8 - (t.X - 48) / w * .2)
    a.add("snowy pine", t.done())
    t = Tile(2, 3, 2); 
    for p in ((32, 92, 30, 50, 9), (30, 52, 14, 24, 5), (30, 52, 46, 26, 5), (14, 24, 6, 8, 3), (14, 24, 22, 6, 3), (46, 26, 58, 12, 3), (46, 26, 42, 8, 3), (31, 66, 52, 50, 4)): t.put(t.line(*p[:4], p[4]), FROSTW, .5 - .008 * (t.X - 30), .08); t.put(t.line(p[0] - 1, p[1] - p[4] / 2, p[2] - 1, p[3] - 1, 1.4), SNOW, .85)
    a.add("dead tree", t.done())
    t = Tile(1, 2); t.pipe_v(14, 20, 32, 5, STEEL, .65); t.put(t.r(16, 22, 1, 28), STEEL, .3); t.panel(7, 17, 18, 4, GOLD, .6); t.pipe_v(14, 6, 11, 4, RED, .4); t.ball(16, 5, 3, 3, GOLD, .7); t.put(t.e(16, 54, 13, 7), SNOW, .75 - .03 * (t.Y - 50)); a.add("sword grave", t.done())
    t = Tile(2, 2); [t.put(t.poly([(x - w, 58), (x - w * .6, 58 - h * .75), (x, 58 - h), (x + w * .7, 58 - h * .7), (x + w, 58)]), ICE, .62 - .5 * (t.X - x) / w * .6) for x, w, h in ((14, 8, 30), (50, 8, 26), (32, 12, 52))]; t.put(t.e(32, 58, 28, 4), SNOW, .8); t.done(); t.glow(32, 36, 28, RUNE, .12); a.add("ice crystals", t)
    t = Tile(1, 3); t.pipe_h(2, 4, 28, 4, GOLD, .55); t.put(t.poly([(4, 7), (28, 7), (28, 80), (16, 68), (4, 80)]), NAVYB, .46 + .1 * np.sin(t.X * .5)); t.put(t.poly([(4, 7), (7, 7), (7, 77), (4, 80)]) | t.poly([(25, 7), (28, 7), (28, 80), (25, 77)]), GOLD, .6); [t.put(t.line(16, 44, 16 + s * 8, 28 + k * 5, 3), FEATH, .75) for s in (-1, 1) for k in range(3)]; t.put(t.line(16, 26, 16, 52, 2.6), GOLD, .7); a.add("wing banner", t.done(), solid=0, flag=0)
    t = Tile(2, 3); t.panel(10, 6, 44, 72, STONE, .55); t.put(t.poly([(10, 8), (18, -6), (26, 8)]) | t.poly([(38, 8), (46, -6), (54, 8)]), GOLD, .6); t.panel(16, 16, 32, 38, NAVYB, .45); [t.put(t.line(32, 44, 32 + s * 11, 24 + k * 6, 3), FEATH, .7) for s in (-1, 1) for k in range(3)]; t.box(8, 54, 48, 14, 18, STONE, .52); t.put(t.r(12, 56, 40, 10), NAVYB, .6); t.panel(3, 48, 9, 42, STONE, .55); t.panel(52, 48, 9, 42, STONE, .45); t.ball(8, 47, 4, 4, GOLD, .65); t.ball(56, 47, 4, 4, GOLD, .65); a.add("stone throne", t.done())
    t = Tile(4, 2, 3); t.box(3, 14, 122, 18, 14, FROSTW, .52); t.panel(12, 46, 8, 14, FROSTW, .4); t.panel(108, 46, 8, 14, FROSTW, .4); t.put(t.e(62, 21, 16, 6), WOOD, .6); t.ball(60, 16, 12, 8, RUST, .55); t.pipe_h(70, 12, 10, 4, WHITE, .7)
    for x in (18, 36, 92, 110): t.drum(x, 14, 4.4, 9, WOOD, .55); t.put(t.e(x, 14, 4, 1.8), WHITE, .85); t.put(t.r(x + 4, 16, 3, 6) & ~t.r(x + 4, 18, 1, 2), WOOD, .4)
    a.add("feast table", t.done())
    t = Tile(3, 1); t.box(3, 10, 90, 7, 6, FROSTW, .55); t.panel(10, 21, 6, 9, FROSTW, .4); t.panel(80, 21, 6, 9, FROSTW, .4); a.add("hall bench", t.done())
    t = Tile(2, 2); t.panel(3, 8, 58, 6, FROSTW, .55); t.panel(3, 44, 58, 6, FROSTW, .5); t.panel(5, 6, 5, 54, FROSTW, .5); t.panel(54, 6, 5, 54, FROSTW, .45); t.pipe_v(17, 2, 54, 3, WOOD, .5); t.put(t.poly([(15, 4), (18, -6), (22, 4), (18, 10)]), STEEL, .7); t.pipe_v(30, 10, 44, 3, WOOD, .5); t.put(t.poly([(24, 12), (31, 9), (40, 6), (42, 18), (38, 26), (31, 20), (24, 19)]), STEEL, .65); t.pipe_v(47, 14, 38, 4, STEEL, .6); t.panel(43, 12, 12, 3, GOLD, .6); a.add("weapon rack", t.done())
    t = Tile(2, 3, 4); t.box(6, 20, 52, 58, 14, STONE, .5); t.panel(12, 26, 40, 46, STONE, .65); t.ball(32, 36, 6, 7, STONE, .7); t.put(t.poly([(24, 44), (40, 44), (42, 70), (22, 70)]), STONE, .62); t.put(t.line(32, 44, 32, 68, 3) | t.line(27, 49, 37, 49, 2), GOLD, .6); snowcap(t, 6, 18, 52, 3); a.add("hero tomb", t.done(), solid=2)
    t = Tile(2, 3); t.put(t.e(32, 46, 27, 40), GOLD, .5 - .008 * (t.X - 30)); t.put(t.e(32, 46, 22, 35), ICE, .5); an = np.arctan2(t.Y - 46, t.X - 32); q = np.hypot((t.X - 32) / 22, (t.Y - 46) / 35); t.put(q < 1, ICE, .5 + .35 * np.sin(an * 2 + q * 9) + .3 * (1 - q)); t.box(8, 82, 48, 5, 7, STONE, .5); t.done(); t.glow(32, 46, 31, RUNE, .16); a.add("spirit mirror", t)
    t = Tile(1, 1); t.box(5, 18, 22, 5, 7, STONE, .5); t.put(t.line(16, 20, 10, 6, 3), GOLD, .6); t.ball(10, 5, 3.4, 3.4, ICE, .7); a.add("fate switch", t.done())
    t = Tile(3, 2); [t.panel(4, k * 8, 88, 8, STONE, .62 - k * .035, .08) for k in range(8)]; t.panel(0, 0, 6, 64, STONE, .5); t.panel(90, 0, 6, 64, STONE, .4); [t.put(t.r(6, k * 8, 9 + (k * 5) % 9, 3), SNOW, .85) for k in range(8)]; a.add("ruin stairs", t, walk=True)
    t = Tile(1, 1); t.ball(11, 21, 9, 7, STONE, .5); t.ball(23, 23, 6, 5, STONE, .5); t.put(t.e(10, 16, 7, 2.6), SNOW, .85); t.put(t.e(23, 19.5, 4, 1.6), SNOW, .85); a.add("snowy boulders", t.done())
    t = barrel(FROSTW); t.put(t.e(15, 7, 8.6, 3), SNOW, .85); a.add("snowy barrel", t); a.add("barrel", barrel()); a.add("crate", crate(FROSTW, .55))

    def demo(Demo):
        d = Demo(a, 28, 21)
        d.terrain("Snow", [(0, 0, 28, 21)]); d.terrain("Ruin flagstones", [(10, 5, 8, 16)]); d.terrain("Snow", [(10, 15, 1, 3), (17, 18, 1, 3)], "Ground2"); d.terrain("Cloud sea", [(0, 14, 7, 7)], "Ground2"); d.terrain("Ice", [(20, 15, 6, 4), (22, 14, 3, 6)], "Ground2"); d.terrain("Hall floor", [(19, 2, 9, 9)], "Ground2"); d.terrain("Blue carpet", [(13, 5, 2, 16), (22, 3, 3, 8)], "Upper")
        d.wall("snowy cliff", 0, 0, 11)
        d.put("great door", 11, 0, "Ground2"); d.wall("snowy cliff", 16, 0, 3); d.wall("hall wall", 19, 0, 9)
        d.put("winged guardian", 8, 3)
        d.put("mead hall", 0, 4); [d.put("ruin pillar", x, y) for x, y in ((11, 8), (16, 8), (11, 13))]; d.put("broken pillar", 16, 13); d.put("fallen pillar", 15, 17)
        [d.put("blue brazier", x, y) for x, y in ((12, 5), (15, 5))]; d.put("rune stone", 8, 12); d.put("rune stone dark", 18, 11); d.put("snowy pine", 24, 11); d.put("dead tree", 7, 16); d.put("ice crystals", 25, 16); d.put("sword grave", 19, 18); d.put("sword grave", 21, 19); d.put("sword grave", 18, 19)
        d.put("stone throne", 22, 1, "Upper"); d.put("wing banner", 20, 0); d.put("wing banner", 26, 0); d.put("fire brazier", 21, 2); d.put("fire brazier", 25, 2); d.put("weapon rack", 19, 3); d.put("spirit mirror", 26, 3); d.put("hero tomb", 19, 7); d.put("hero tomb", 26, 7)
        d.fill("light bridge", 0, 17, 7, 1, "Upper"); d.put("snowy barrel", 2, 11); d.put("snowy barrel", 3, 11); d.put("crate", 1, 11); d.put("snowy boulders", 9, 19); d.put("feathers", 12, 16, "Ground2"); d.put("cracked flag", 15, 11, "Ground2"); d.put("footprints", 9, 16, "Ground2"); d.put("fate switch", 12, 18)
        d.person("$Cracen", 13, 13, 3); d.person("$Crono", 14, 13, 3)
        return d
    return a, demo


def _cloud(f):
    t = Tile(1, 1, 4)
    c = ramp("#4c4c88", "#a48cc4", "#ffe0e0")
    X = ((t.X - f * 2) % 32).astype(int)
    t.put(t.r(0, 0, 32, 32), c, .42)
    for bx, by, w in ((8, 10, 10), (24, 26, 11)):          # soft rolling banks, lit along the top
        for dx in (-32, 0, 32):
            for ox, r in ((-w * .6, 4), (0, 6), (w * .6, 4.5)):
                m = t.e(bx + dx + ox + f * 2, by, r + 2, r); t.put(m, c, .66 - .035 * (t.Y - by))
    return t
