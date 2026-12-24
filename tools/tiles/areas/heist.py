"""Dungeon 1: a cave with a villain's pleasure palace inside. Crimson, black and gold among the rocks,
plus set pieces for its themed rooms (sky ship, battle map, war council)."""
import numpy as np
import tilekit
from tilekit import Tile, ramp, noise, T, beat
from common import *

ROCK = ramp("#120c18", "#4a3c4c", "#9c8c8c")
CRIM = ramp("#22040e", "#90142c", "#f05048")
GOLD = ramp("#3c1c08", "#cc9428", "#fff2a4")
MARB = ramp("#3c3848", "#b8b0b8", "#fffaf0")
NOIR = ramp("#08060e", "#2a2434", "#74687c")
SKY = ramp("#1c3870", "#5ca0dc", "#e8fcff")


def build(Area):
    a = Area("heist", "Heist cave")
    a.terrain("Cave floor", ground(ROCK, 21, .42, 9), wob=1.4, bands=((2, "#120c18", .5),), cut=1)
    def chk(t):
        for i in range(2):
            for j in range(2): t.panel(i * 16, j * 16, 16, 16, MARB if (i + j) % 2 else NOIR, .6 if (i + j) % 2 else .45, .06, fall=0)
    a.terrain("Checkered marble", tex(chk), bands=((3, "#cc9428", .95), (4, "#2a0c08", .8)), radius=3)
    def rug(t):
        t.put(t.r(0, 0, 32, 32), CRIM, .42, .05)
        for cx, cy in ((0, 0), (32, 0), (0, 32), (32, 32), (16, 16)):
            q = abs(t.X + .5 - cx) + abs(t.Y + .5 - cy); t.put((q < 7) & (q >= 5), CRIM, .58); t.put(q < 2, GOLD, .5)
    a.terrain("Red carpet", tex(rug), bands=((2, "#22040e", .9), (5, "#e0ac3c", .95), (6, "#5c0c1c", .9)), radius=4)
    a.terrain("Chasm", tex(lambda t: t.put(t.r(0, 0, 32, 32), ramp("#030206", "#0a0812", "#1a1428"), .35, .3)), bank=(ROCK, 20), bands=((2, "#9c8c8c", .7), (4, "#08060e", .9)), radius=8, wob=1, solid=True)
    a.terrain("Open sky", [_sky(f) for f in range(4)], bands=((3, "#8a5430", 1), (5, "#e0b070", 1), (6, "#1c3870", .5)), radius=3, solid=True)

    def fl(name, fn, **k):
        t = Tile(1, 1, len(a.objects) + 1); fn(t); a.add(name, t, walk=True, **k)
    fl("ship planks", lambda t: t.planks_h(0, 0, 32, 32, WOOD, 8, .52))
    fl("scattered coins", lambda t: [(t.put(t.e(x, y, 2.6, 1.8), GOLD, .7), t.put(t.r(x - 2, y + 1, 4, 1), GOLD, .2)) for x, y in ((6, 9), (15, 6), (24, 12), (10, 19), (20, 22), (27, 25), (6, 27))])
    for n, c in (("move square", "#58b4ff"), ("attack square", "#ff5858")):
        fl(n, lambda t, c=c: (t.flat(t.r(1, 1, 30, 30), c, .32), t.flat(t.r(1, 1, 30, 30) & ~t.r(3, 3, 26, 26), c, .75), t.flat(t.r(3, 3, 8, 1) | t.r(3, 3, 1, 8), "#ffffff", .7)))
    fl("calling card", lambda t: (t.flat(t.poly([(5, 14), (23, 6), (28, 18), (10, 26)]), "#1a0c14"), t.flat(t.poly([(6, 13), (23, 5), (28, 16), (10, 24)]), "#d8242c"), t.flat(t.poly([(11, 14), (22, 9), (24, 14), (13, 19)]), "#fff4e8"), t.flat(t.e(16, 14, 2, 1.4) | t.e(20, 12, 2, 1.4), "#1a0c14")))
    fl("rails", lambda t: ([t.panel(3, 2 + i * 8, 26, 4, DWOOD, .45) for i in range(4)], t.pipe_v(7, 0, 32, 3, STEEL, .6), t.pipe_v(22, 0, 32, 3, STEEL, .6)))
    t = Tile(3, 1); t.flat(t.r(0, 13, 96, 5), "#ff2840", .28 + .1 * beat()); t.flat(t.r(0, 15, 96, 1), "#ff90a0"); a.add("laser beam", t, solid=1)
    t = Tile(3, 2)
    for i in range(8): t.panel(8, i * 8, 80, 8, MARB, .7 - i * .04); t.put(t.r(26, i * 8, 44, 7), CRIM, .55 - i * .03); t.put(t.r(24, i * 8, 2, 7) | t.r(70, i * 8, 2, 7), GOLD, .6)
    t.panel(0, 0, 8, 64, GOLD, .45); t.panel(88, 0, 8, 64, GOLD, .4); a.add("grand stairs", t, walk=True)

    def cave(t):
        S = .42 + .22 * noise(64, 96, 5, 16) + .16 * noise(64, 96, 6, 8) - .003 * t.Y
        q = noise(64, 96, 8, 8); S = np.where(abs(q) < .06, .12, S); S = np.where((abs(q) >= .06) & (abs(q) < .12) & (q > 0), S + .16, S)
        t.put(t.r(0, 0, 96, 64), ROCK, S, .06)
    wall_set(a, "cave wall", cave, ROCK)

    def damask(t):
        t.put(t.r(0, 0, 96, 64), CRIM, .4 - .002 * t.Y, .04)
        for i in range(7):
            for j in range(4):
                cx, cy = i * 16 + (j % 2) * 8, 10 + j * 12
                q = abs(t.X + .5 - cx) / 5 + abs(t.Y - cy) / 6; t.put(q < 1, CRIM, .6); t.put(q < .4, GOLD, .5)
        t.panel(0, 44, 96, 20, NOIR, .45)
        for x in range(0, 96, 32): t.panel(x + 3, 48, 26, 12, NOIR, .35)
        t.put(t.r(0, 42, 96, 3), GOLD, .75 - .15 * (t.Y - 42))
    wall_set(a, "palace wall", damask, GOLD, NOIR)

    def pil(broken=False):
        t = Tile(1, 3)
        t.pipe_v(7, 14, 70, 18, MARB, .5)
        for k in range(4): t.dim(t.r(10 + k * 4, 14, 1, 70), .75)
        t.box(3, 4, 26, 5, 6, GOLD, .5); t.box(3, 80, 26, 5, 9, GOLD, .45); return t
    a.add("palace pillar", pil().done())
    t = Tile(5, 4, 3)
    t.panel(0, 6, 160, 118, STEEL, .4)
    t.rivets([(x, y) for x in range(6, 156, 14) for y in (11, 116)], STEEL)
    t.put(t.e(80, 65, 53, 53), DSTEEL, .3); t.put(t.e(80, 65, 49, 49), GOLD, .55 - .0035 * (t.X + t.Y - 145), .04); t.put(t.e(80, 65, 41, 41), STEEL, .5 - .004 * (t.X + t.Y - 145), .05)
    for k in range(12): x, y = 80 + 45 * np.cos(k * np.pi / 6), 65 + 45 * np.sin(k * np.pi / 6); t.ball(x, y, 2.6, 2.6, GOLD, .7)
    for k in range(3):
        c, s = np.cos(k * np.pi / 3 + .3), np.sin(k * np.pi / 3 + .3); t.put(t.line(80 - 24 * c, 65 - 24 * s, 80 + 24 * c, 65 + 24 * s, 4), GOLD, .6)
        for q in (-1, 1): t.ball(80 + q * 25 * c, 65 + q * 25 * s, 4, 4, GOLD, .7)
    t.ball(80, 65, 10, 10, GOLD, .6); a.add("vault door", t, solid=4)
    t = Tile(3, 3); t.panel(6, 4, 84, 90, GOLD, .5)
    for x in (12, 49): t.panel(x, 10, 35, 84, CRIM, .4); t.panel(x + 5, 16, 25, 30, CRIM, .5); t.panel(x + 5, 54, 25, 32, CRIM, .35)
    t.ball(44, 52, 2.6, 2.6, GOLD, .7); t.ball(52, 52, 2.6, 2.6, GOLD, .7); t.put(t.e(48, 12, 13, 8), GOLD, .7); t.flat(t.e(43, 12, 3, 2) | t.e(53, 12, 3, 2), "#1a0c14")
    a.add("palace door", t.done(), solid=3)
    t = Tile(4, 3); 
    for x0, x1, s in ((2, 46, 1), (82, 126, -1)):
        m = t.r(x0, 8, x1 - x0, 84); t.put(m, CRIM, .45 + .28 * np.cos(t.X * .75 + s * .012 * (t.Y - 50) * 6) - .0015 * t.Y); t.put(m & (t.Y > 88), GOLD, .6)
        t.put(t.r(x0, 54, x1 - x0, 4), GOLD, .6)
    t.put(t.r(2, 6, 124, 18) & (t.Y < 16 + 6 * abs(np.sin(t.X * np.pi / 20))), CRIM, .55 - .015 * t.Y); t.pipe_h(0, 2, 128, 6, GOLD, .55); a.add("stage curtain", t.done(), solid=0)

    def frame(fn):
        t = Tile(2, 2); t.panel(4, 8, 56, 44, GOLD, .55); t.panel(8, 12, 48, 36, GOLD, .3); m = t.r(10, 14, 44, 32); fn(t, m); return t.done()
    a.add("painting storm", frame(lambda t, m: (t.put(m, BLUE, .6 - .02 * (t.Y - 14)), t.put(m & (t.Y > 36 + 3 * np.sin(t.X * .4)), BLUE, .3), t.put(t.poly([(24, 36), (42, 36), (38, 41), (28, 41)]), DWOOD, .5), t.put(t.poly([(32, 20), (32, 34), (42, 34)]), WHITE, .7))), solid=0, flag=0)
    a.add("painting king", frame(lambda t, m: (t.put(m, NOIR, .4), t.put(m & t.e(32, 48, 17, 13), CRIM, .45), t.ball(32, 28, 7, 8, SKINC, .5), t.put(t.poly([(24, 23), (24, 15), (28, 19), (32, 14), (36, 19), (40, 15), (40, 23)]), GOLD, .7), t.flat(t.r(29, 27, 2, 2) | t.r(34, 27, 2, 2), "#1a0c14"))), solid=0, flag=0)
    a.add("painting mask", frame(lambda t, m: (t.put(m, CRIM, .35), t.put(m & (t.e(25, 28, 9, 7) | t.e(39, 28, 9, 7)), WHITE, .75), t.flat(t.e(25, 28, 4, 2.6) | t.e(39, 28, 4, 2.6), "#1a0c14"))), solid=0, flag=0)
    t = Tile(2, 2); t.panel(10, 6, 44, 50, WHITE, .6); t.put(t.r(10, 6, 44, 12), CRIM, .5); 
    for x in range(16, 52, 8): t.pipe_v(x, 2, 8, 3, STEEL, .6)
    for i in range(6):
        for j in range(5): t.put(t.r(14 + i * 6, 22 + j * 6, 4, 4), WHITE, .35)
    for k in range(17): 
        i, j = k % 6, k // 6; t.flat(t.line(14 + i * 6, 22 + j * 6, 18 + i * 6, 26 + j * 6, 1), "#d8242c")
    a.add("wall calendar", t.done(), solid=0, flag=0)
    t = Tile(1, 2); t.pipe_v(14, 20, 34, 4, GOLD, .5); t.drum(16, 55, 8, 3, GOLD, .5); t.put(t.line(5, 26, 27, 26, 3) | t.line(5, 26, 5, 18, 3) | t.line(27, 26, 27, 18, 3), GOLD, .6)
    t.done(shadow=False)
    for x, y in ((5, 18), (16, 20), (27, 18)): candle(t, x, y, 6)
    t.glow(16, 12, 15, "#ffb050", .25); a.add("candelabra", t)
    t = Tile(3, 2); t.pipe_v(47, 0, 18, 3, GOLD, .5); t.put(t.e(48, 34, 38, 12) & ~t.e(48, 32, 33, 9), GOLD, .55); t.ball(48, 22, 8, 7, GOLD, .6); t.put(t.line(48, 22, 14, 34, 2) | t.line(48, 22, 82, 34, 2), GOLD, .6)
    for x in range(14, 84, 11): t.ball(x, 48 - .008 * (x - 48) ** 2, 2, 4, SKY, .8); candle(t, x, 36 - int(3 * np.cos((x - 48) / 34 * 1.5)), 5)
    t.done(shadow=False); a.add("chandelier", t, solid=0)
    t = Tile(3, 1)
    for x in (5, 47, 89): t.pipe_v(x - 2, 6, 20, 5, GOLD, .5); t.ball(x, 6, 3.6, 3.6, GOLD, .7); t.drum(x, 27, 5, 1, GOLD, .5)
    for x0 in (5, 47): t.put((t.X > x0 + 2) & (t.X < x0 + 40) & (abs(t.Y - (10 + 9 * np.sin((t.X - x0) / 42 * np.pi))) < 2), CRIM, .6)
    a.add("velvet rope", t.done())
    t = Tile(2, 3); t.box(6, 62, 52, 10, 20, NOIR, .5); t.put(t.r(6, 74, 52, 3), GOLD, .6)
    t.ball(32, 36, 22, 26, MARB, .5); t.flat(t.poly([(14, 32), (28, 28), (28, 38), (18, 40)]) | t.poly([(50, 32), (36, 28), (36, 38), (46, 40)]), "#1a0c14"); t.put(t.poly([(12, 28), (32, 20), (52, 28), (52, 24), (32, 14), (12, 24)]), GOLD, .6)
    t.put(t.line(24, 50, 40, 47, 2), NOIR, .3); t.put(t.poly([(32, 14), (42, -2), (38, 14)]) | t.poly([(28, 14), (24, 0), (34, 14)]), CRIM, .55); a.add("mask statue", t.done())
    t = Tile(1, 2); t.box(4, 34, 24, 6, 20, NOIR, .5); t.put(t.r(4, 41, 24, 2), GOLD, .6); t.put(t.r(5, 10, 22, 26), GLASS, .75, alpha=.35); t.put(t.r(5, 10, 22, 1) | t.r(5, 10, 1, 26) | t.r(26, 10, 1, 26), WHITE, .8)
    t.put(t.poly([(16, 14), (23, 21), (16, 32), (9, 21)]), RED, .55 + .03 * (21 - t.Y)); t.flat(t.poly([(12, 20), (16, 15), (17, 21)]), "#ffd0c8", .8); a.add("gem display", t.done())
    t = Tile(1, 1); t.box(3, 3, 26, 6, 20, DSTEEL, .5); t.put(t.e(15, 19, 6, 6), STEEL, .6); t.put(t.e(15, 19, 3, 3), GOLD, .6); t.panel(23, 14, 3, 9, STEEL, .7); a.add("safe", t.done())
    t = Tile(3, 2, 6); r = np.random.RandomState(2); t.put(t.poly([(4, 60), (26, 28), (48, 14), (70, 28), (92, 60)]), GOLD, .4, .2)
    for i in range(110):
        y = r.randint(18, 60); hw = (y - 12) * .92; x = 48 + r.uniform(-hw, hw); t.put(t.e(x, y, 2.8, 1.8), GOLD, r.uniform(.5, .95)); t.put(t.r(int(x) - 2, y + 2, 4, 1), GOLD, .15)
    for x, y, rp in ((34, 40, RED), (60, 46, BLUE), (48, 26, GREEN)): t.ball(x, y, 4, 4, rp, .65)
    t.drum(74, 40, 6, 9, GOLD, .6); t.ball(20, 53, 6, 4, WHITE, .6); a.add("treasure heap", t.done())
    t = Tile(3, 2); t.drum(48, 28, 44, 14, WOOD, .45, 16); t.put(t.e(48, 27, 39, 13), GREEN, .42, .04); t.put(t.e(30, 26, 14, 7), DWOOD, .5); 
    for k in range(16):
        an = np.arctan2((t.Y - 26) * 2, t.X - 30); m = t.e(30, 26, 12, 6) & ~t.e(30, 26, 5, 2.5) & (((an + np.pi) // (np.pi / 8)).astype(int) == k); t.put(m, [CRIM, NOIR][k % 2], .5)
    t.ball(30, 25, 4, 3, GOLD, .7)
    for x, y, rp in ((56, 22, RED), (62, 30, BLUE), (70, 23, WHITE), (76, 30, GOLD)): t.drum(x, y, 3, 3, rp, .6)
    a.add("roulette table", t.done())
    t = Tile(1, 2); t.panel(4, 20, 24, 40, CRIM, .45); t.put(t.e(16, 20, 12, 9), GOLD, .55); t.panel(7, 28, 18, 11, WHITE, .7); 
    for i, c in enumerate(("#d8242c", "#cc9428", "#3058a4")): t.put(t.r(13 + i * 6, 29, 1, 9), NOIR, .4); [t.flat(t.e(10 + i * 6, 33 + (3 * tilekit.FRAME + 4 * i) % 12 + dy, 1.6, 2.4) & t.r(8, 29, 16, 9), c) for dy in (-12, 0)]     # the reels roll
    [t.flat(t.e(16 + 9.5 * np.cos(a), 20 + 7 * np.sin(a), 1.1, 1.1), "#fff8d0" if (i + tilekit.FRAME) % 2 else "#d8242c") for i, a in enumerate(np.linspace(-np.pi + .15, -.15, 6))]     # and the lights chase
    t.panel(9, 46, 14, 7, NOIR, .3); t.pipe_v(27, 24, 14, 2, STEEL, .6); t.ball(28, 23, 2.6, 2.6, RED, .7); a.add("slot machine", t.done())
    t = Tile(2, 3); t.panel(8, 8, 48, 74, GOLD, .5); t.panel(13, 14, 38, 44, CRIM, .45)
    for x in (22, 32, 42):
        for y in (22, 34, 46): t.put(t.r(x, y, 2, 2), CRIM, .15)
    t.box(8, 56, 48, 14, 16, CRIM, .5); t.panel(4, 50, 8, 40, GOLD, .5); t.panel(52, 50, 8, 40, GOLD, .45); t.ball(32, 8, 7, 6, RED, .65); t.ball(10, 8, 4, 4, GOLD, .7); t.ball(54, 8, 4, 4, GOLD, .7); a.add("villain throne", t.done())
    t = Tile(1, 1); t.panel(12, 2, 8, 6, STEEL, .5); t.poly; t.put(t.poly([(5, 10), (22, 6), (26, 16), (9, 20)]), DSTEEL, .6); t.ball(8, 16, 4, 4, BLACK, .5); t.flat(t.r(7, 15, 2, 2), "#ff2840"); a.add("security camera", t.done(shadow=False), solid=0)
    def spike(n, rp, glow=None):
        t = Tile(1, 2) if n == 1 else Tile(2, 2)
        for x, y, w, h in (((16, 58, 9, 44),) if n == 1 else ((18, 58, 12, 50), (40, 56, 10, 34), (52, 60, 7, 20))):
            m = t.poly([(x - w, y), (x - w * .3, y - h * .7), (x, y - h), (x + w * .45, y - h * .6), (x + w, y)]); t.put(m, rp, .5 - .4 * (t.X - x) / w * .7 + .08 * np.sin(t.Y * .9), .08)
        t.done()
        if glow: t.glow(28, 40, 28, glow, .22)
        return t
    a.add("stalagmite", spike(1, ROCK)); a.add("stalagmites", spike(2, ROCK)); a.add("ruby crystals", spike(2, RED, "#ff4060"))
    t = Tile(1, 1); t.ball(12, 20, 10, 8, ROCK, .5); t.ball(23, 24, 6, 5, ROCK, .55); a.add("boulders", t.done())
    t = Tile(2, 1); t.put(t.poly([(4, 8), (60, 8), (54, 24), (10, 24)]), STEEL, .45); t.panel(2, 6, 60, 4, STEEL, .6); t.ball(17, 26, 5, 5, DSTEEL, .5); t.ball(47, 26, 5, 5, DSTEEL, .5); t.ball(24, 6, 8, 4, GOLD, .7); t.ball(40, 6, 9, 4, GOLD, .65); a.add("mine cart", t.done())
    a.add("barrel", barrel()); a.add("crate", crate())
    # sky ship room
    t = Tile(3, 6); t.pipe_v(44, 0, 176, 9, WOOD, .5); t.pipe_h(6, 14, 84, 6, WOOD, .5)
    m = t.r(8, 20, 80, 86) & (abs(t.X - 48) < 40 - 5 * np.sin((t.Y - 20) / 86 * np.pi)); t.put(m, WHITE, .62 - .3 * abs(t.X - 48) / 48 + .1 * np.sin(t.Y * .11), .04)
    for y in (48, 78): t.put(m & t.r(0, y, 96, 1), WHITE, .3)
    t.put(m & t.e(48, 62, 16, 16) & ~t.e(48, 62, 12, 12), BLUE, .5); t.pipe_h(8, 104, 80, 5, WOOD, .5); t.drum(48, 178, 10, 6, DWOOD, .5); a.add("ship mast", t.done())
    t = Tile(3, 1); t.pipe_h(0, 6, 96, 6, WOOD, .55)
    for x in range(4, 96, 12): t.pipe_v(x, 11, 16, 5, WOOD, .5)
    t.panel(0, 26, 96, 5, DWOOD, .5); a.add("ship railing", t.done(outline=False))
    t = Tile(2, 2); t.pipe_v(28, 34, 24, 8, DWOOD, .5); t.put(t.e(32, 26, 19, 19) & ~t.e(32, 26, 14, 14), WOOD, .6)
    for k in range(4): c, s = np.cos(k * np.pi / 4), np.sin(k * np.pi / 4); t.put(t.line(32 - 23 * c, 26 - 23 * s, 32 + 23 * c, 26 + 23 * s, 3), WOOD, .55)
    t.ball(32, 26, 4, 4, GOLD, .7); a.add("ship wheel", t.done())
    # war council room
    t = Tile(4, 3); t.box(4, 18, 120, 44, 20, DWOOD, .48); t.panel(8, 80, 8, 14, DWOOD, .4); t.panel(112, 80, 8, 14, DWOOD, .4)
    m = t.r(12, 23, 104, 34); t.put(m, SKINC, .62, .1); g = noise(96, 128, 12, 16); t.put(m & (g > .12), GREEN, .6, .1); t.put(m & (abs(g + .3) < .06), BLUE, .6)
    for x, y, rp in ((28, 34, RED), (44, 46, RED), (84, 32, BLUE), (100, 44, BLUE), (68, 40, GOLD)): t.ball(x, y - 6, 2.6, 2.6, rp, .7); t.put(t.poly([(x - 3, y), (x, y - 6), (x + 4, y)]), rp, .5)
    a.add("war map table", t.done(), solid=2)
    t = Tile(1, 2); t.pipe_v(14, 2, 56, 4, WOOD, .5); t.put(t.poly([(4, 6), (28, 6), (28, 40), (16, 34), (4, 40)]), CRIM, .5); t.put(t.e(16, 19, 6, 6), GOLD, .6); t.ball(16, 3, 3, 3, GOLD, .7); a.add("war banner", t.done())

    def demo(Demo):
        d = Demo(a, 26, 20)
        d.terrain("Cave floor", [(0, 0, 26, 20)]); d.terrain("Checkered marble", [(6, 2, 14, 10)]); d.terrain("Red carpet", [(11, 3, 4, 17)], "Ground2"); d.terrain("Chasm", [(0, 12, 5, 6), (2, 10, 3, 4)])
        d.terrain("Open sky", [(20, 13, 6, 7)]); d.fill("ship planks", 20, 13, 6, 5); 
        d.wall("cave wall", 0, 0, 6); d.wall("palace wall", 6, 0, 14); d.wall("cave wall", 20, 0, 6)
        d.put("painting storm", 7, 0); d.put("painting king", 9, 0); d.put("wall calendar", 15, 0); d.put("painting mask", 17, 0); d.put("security camera", 6, 0)
        d.put("villain throne", 12, 1); d.put("palace pillar", 10, 2); d.put("palace pillar", 15, 2); d.put("palace pillar", 10, 7); d.put("palace pillar", 15, 7)
        d.put("roulette table", 6, 4); d.put("slot machine", 6, 7); d.put("slot machine", 7, 7); d.put("gem display", 17, 3); d.put("gem display", 19, 3); d.put("velvet rope", 16, 5); d.put("mask statue", 17, 8); d.put("candelabra", 9, 8); d.put("candelabra", 16, 8)
        d.put("treasure heap", 22, 3); d.put("safe", 21, 4); d.put("ruby crystals", 1, 7); d.put("stalagmites", 0, 3); d.put("stalagmite", 4, 3); d.put("boulders", 5, 9); d.put("mine cart", 2, 6); d.put("barrel", 24, 8); d.put("barrel", 25, 8); d.put("barrel", 24, 9); d.put("crate", 25, 9)
        d.put("laser beam", 6, 13); d.put("laser beam", 15, 13); d.put("ship mast", 22, 10); d.put("ship railing", 20, 17); d.put("ship railing", 23, 17); d.put("ship wheel", 20, 14)
        for x, y in ((6, 16), (7, 16), (7, 17), (8, 16), (7, 15)): d.put("move square", x, y, "Ground2")
        for x, y in ((9, 16), (8, 17), (8, 15), (6, 17)): d.put("attack square", x, y, "Ground2")
        d.put("war banner", 5, 14); d.put("scattered coins", 21, 6, "Ground2"); d.put("scattered coins", 24, 5, "Ground2"); d.put("calling card", 10, 14, "Ground2"); d.put("war map table", 15, 15)
        d.person("$Cracen", 12, 9, 3); d.person("$Crono", 13, 9, 3)
        return d
    return a, demo


def _sky(f):
    t = Tile(1, 1, 4)
    t.put(t.r(0, 0, 32, 32), SKY, .5)
    X = (t.X - f * 2) % 32
    n = noise(32, 32, 9, 8)[t.Y.astype(int), X.astype(int)]
    t.put(n > .15, SKY, .78); t.put(n > .4, SKY, .95)
    return t
