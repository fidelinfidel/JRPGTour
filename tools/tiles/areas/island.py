"""Dungeon 3: a sunny wedding island stuck in a loop, plus the props for when it starts to go wrong."""
import numpy as np
import tilekit
from tilekit import Tile, ramp, noise, T, beat, flow, ripple
from common import *
from suburb import LEAF, tree

SAND = ramp("#8c5c38", "#e8c888", "#fff4c8")
SEA = ramp("#0c4478", "#2c9cc0", "#b0fff0")
COB = ramp("#5c4c4c", "#bca890", "#f4e8cc")
GRASS = ramp("#245c30", "#74b048", "#d4ec78")
WASH = ramp("#7c84a4", "#e4e4ec", "#ffffff")
AZ = ramp("#102c70", "#2870c8", "#84d4ff")
TERRA = ramp("#5c2018", "#cc6838", "#ffc088")
ROSE = ramp("#6c1444", "#f07898", "#ffe4e8")
GOLD = ramp("#5c300c", "#e0a830", "#fff8b8")
TRIP = ramp("#300c58", "#d040a8", "#ffe068")


def rose(t, x, y, r=3, rp=ROSE):
    t.ball(x, y, r, r, rp, .55)
    t.put(t.r(int(x) - 1, int(y), 2, 1), rp, .15)


def garland(t, x1, x2, y, sag, step=6):
    for i, x in enumerate(np.arange(x1, x2 + 1, step)):
        yy = y + sag * np.sin((x - x1) / (x2 - x1) * np.pi)
        t.ball(x, yy, 3.6, 2.8, LEAF, .5)
        if i % 2 == 0: rose(t, x, yy, 2.8, [ROSE, WASH][i // 2 % 2])


def build(Area):
    a = Area("island", "Wedding island")
    a.terrain("Sand", ground(SAND, 41, .54, 5), bands=((1, "#c89858", .5),), wob=1, cut=1, radius=9)
    a.terrain("Sea", liquid(SEA, 43, .46, glints=12), wob=1.6, radius=12, bands=((3, "#f8fffc", .95), (5, "#84e0dc", .8), (9, "#84e0dc", .35)), solid=True)
    a.terrain("Island grass", ground(GRASS, 44, .52, 0, 15), cut=1, wob=1.8, radius=10, bands=((2, "#245c30", .45),))
    def cob(t):
        t.put(t.r(0, 0, 32, 32), COB, .24)
        r = np.random.RandomState(5)
        for j in range(4):
            for i in range(-1, 4):
                x = i * 10.667 + (j % 2) * 5.33 + 5; m = t.rr(int(x) - 4, j * 8 + 0, 9, 7, 3)
                for dx in (0, 32, -32): t.put(t.rr(int(x) - 4 + dx, j * 8, 9, 7, 3), COB, .52 + ((i % 3) * 7 + j * 5) % 6 * .035 - .02 * (t.Y - j * 8 - 3), .05)
    a.terrain("Cobbles", tex(cob), bands=((3, "#f4e8cc", .85), (4, "#5c4c4c", .7)), radius=6)
    def swirl(f):
        t = Tile(1, 1); q = .5 + .5 * np.sin(2 * np.pi * (t.X + 5 * np.sin(2 * np.pi * t.Y / 32)) / 16 + f * np.pi / 2) * np.cos(2 * np.pi * (t.Y + 5 * np.sin(2 * np.pi * t.X / 32)) / 16); t.put(t.r(0, 0, 32, 32), TRIP, q); return t
    a.terrain("Dream swirl", [swirl(f) for f in range(4)], cut=1, wob=2.2, radius=12, bands=((2, "#fff4d0", .8),))

    def fl(name, fn, **k):
        t = Tile(1, 1, len(a.objects) + 1); fn(t); a.add(name, t, walk=True, **k)
    fl("petals", lambda t: [t.put(t.e(x, y, 2.2, 1.4), ROSE, .5 + (x % 4) * .12) for x, y in ((5, 8), (13, 5), (24, 9), (18, 16), (7, 20), (27, 22), (14, 27))])
    fl("aisle runner", lambda t: (t.put(t.r(2, 0, 28, 32), WASH, .62), t.put(t.r(4, 0, 2, 32) | t.r(26, 0, 2, 32), GOLD, .6), t.put(abs(t.X - 15.5) + abs(t.Y - 15.5) < 4, ROSE, .75)))
    fl("shells", lambda t: (t.ball(9, 11, 4, 3.4, ROSE, .7), [t.put(t.line(9, 14, 6 + k * 3, 8, 1), ROSE, .3) for k in range(3)], [t.put(t.line(22, 21, 22 + 6 * np.cos(k * 1.256), 21 + 6 * np.sin(k * 1.256), 3), TERRA, .65) for k in range(5)]))
    fl("dock planks", lambda t: [t.panel(0, k * 8, 32, 8, WOOD, .54 + (k % 2) * .05, .08, seed=k, fall=0) for k in range(4)])
    fl("chapel tiles", lambda t: [t.panel(i * 16, j * 16, 16, 16, [WASH, AZ][(i + j) % 2], .6, .03, fall=0) for i in range(2) for j in range(2)])
    fl("tally marks", lambda t: [t.flat(t.line(7 + k * 4, 9, 6 + k * 4, 22, 1.4), "#5c4c4c") for k in range(4)] + [t.flat(t.line(3, 20, 24, 11, 1.4), "#c02840")])

    def ww(t):
        t.put(t.r(0, 0, 96, 64), WASH, .62 - .0015 * t.Y, .06); t.stains(0, 8, 96, 40, "#a8a4b8", 8, length=8, alpha=.3)
        for x, y in ((14, 40), (52, 22), (70, 46)): t.put(t.r(x, y, 9, 4), COB, .55); t.put(t.r(x + 5, y + 5, 8, 4), COB, .48)
    wall_set(a, "whitewash wall", ww, AZ, COB)
    def cw(t):
        t.put(t.r(0, 0, 96, 64), WASH, .56, .04); t.put(t.r(0, 40, 96, 24), AZ, .45, .03); t.put(t.r(0, 38, 96, 2), GOLD, .6)
        for x in range(0, 96, 32): m = arch(t, x + 8, 8, 16, 28); t.put(m, GOLD, .5); m = arch(t, x + 10, 10, 12, 25); t.put(m, [ROSE, AZ, GOLD, LEAF][x // 32], .5 + .25 * (((t.X // 4 + t.Y // 5) % 2))); t.put(t.r(x + 15, 11, 2, 24) & arch(t, x + 10, 10, 12, 25), DWOOD, .2)
    wall_set(a, "chapel wall", cw, GOLD, DWOOD)

    def house(shut, roofdome, seed):
        t = Tile(5, 5, seed)
        if roofdome: t.ball(80, 34, 38, 32, AZ, .5)
        t.panel(8, 50, 144, 106, WASH, .6, .05, seed=seed); t.box(3, 30, 154, 18, 8, WASH, .62)
        if roofdome: t.panel(38, 34, 84, 16, WASH, .7); t.put(t.r(79, 0, 2, 8), GOLD, .6)
        else:
            for x in range(6, 154, 7): t.put(t.r(x, 28, 6, 18), TERRA, .55 + .3 * np.cos((t.X - x - 2) * .9)); 
            t.put(t.r(4, 37, 152, 1), TERRA, .2); t.put(t.r(4, 46, 152, 3), TERRA, .25)
        m = arch(t, 64, 92, 32, 66); t.put(m, COB, .6); m = arch(t, 67, 95, 26, 63); t.put(m, shut, .5 - .002 * (t.Y - 95)); t.put(m & ((t.X - 67) % 7 == 0), shut, .2); t.ball(88, 130, 2, 2, GOLD, .7)
        for x in (20, 112):
            t.window(x + 2, 84, 24, 32, WASH, GLASS); t.panel(x - 5, 84, 8, 32, shut, .55); t.panel(x + 25, 84, 8, 32, shut, .5); t.box(x, 116, 28, 4, 6, TERRA, .5)
            for i in range(5): t.ball(x + 3 + i * 6, 114, 3.4, 3, LEAF, .5); rose(t, x + 3 + i * 6, 112, 2)
        for i in range(17): y = 58 + i * 5.6; x = 146 + 6 * np.sin(i * 1.1); t.ball(x, y, 6, 4.6, LEAF, .45); rose(t, x + (i % 3) * 2 - 2, y - 1, 2.6)
        t.panel(8, 152, 144, 6, COB, .5); return t.done()
    a.add("white house", house(AZ, False, 2), solid=3); a.add("dome house", house(TERRA, True, 3), solid=3)
    # chapel
    t = Tile(7, 8, 4); t.ball(112, 84, 54, 50, AZ, .5); t.panel(22, 116, 180, 134, WASH, .6, .05); t.box(16, 100, 192, 10, 10, WASH, .62); t.panel(54, 82, 116, 22, WASH, .66); 
    for x in range(62, 168, 18): t.put(arch(t, x, 86, 9, 15), AZ, .25)
    t.put(t.r(110, 18, 4, 18) | t.r(105, 23, 14, 3), GOLD, .65)
    for x0 in (4, 184):
        t.panel(x0, 78, 36, 172, WASH, .64, .05); t.put(arch(t, x0 + 9, 88, 18, 32), AZ, .2); t.ball(x0 + 18, 108, 6, 7, GOLD, .6); t.put(t.r(x0 + 10, 113, 16, 2), GOLD, .4); t.put(t.poly([(x0 - 3, 78), (x0 + 18, 50), (x0 + 39, 78)]), AZ, .55 - .01 * (t.X - x0 - 18)); t.put(t.r(x0 + 17, 40, 2, 12), GOLD, .6)
    m = t.e(112, 142, 19, 19); t.put(m, GOLD, .5); m = t.e(112, 142, 16, 16); an = ((np.arctan2(t.Y - 142, t.X - 112) + np.pi) / (np.pi / 4)).astype(int)
    for k in range(9): t.put(m & (an == k), [ROSE, AZ, GOLD, LEAF][k % 4], .6)
    t.ball(112, 142, 5, 5, WASH, .8)
    m = arch(t, 86, 176, 52, 76); t.put(m, GOLD, .5); m = arch(t, 90, 180, 44, 72); t.put(m, WOOD, .45, .05); t.put(m & (abs(t.X - 111.5) < 1), DWOOD, .1); t.ball(106, 222, 2, 2, GOLD, .7); t.ball(117, 222, 2, 2, GOLD, .7)
    for x in (50, 158): t.put(arch(t, x, 184, 16, 40), GOLD, .5); t.put(arch(t, x + 2, 186, 12, 37), AZ, .5 + .2 * ((t.Y // 5) % 2))
    garland(t, 84, 140, 170, -14, 5); t.panel(16, 246, 192, 7, COB, .55); a.add("chapel", t.done(), solid=4)
    t = Tile(3, 7, 5); t.panel(16, 66, 64, 152, WASH, .62, .05); t.box(12, 60, 72, 8, 8, WASH, .62); t.put(arch(t, 30, 76, 36, 46), AZ, .15); t.ball(48, 100, 13, 14, GOLD, .55); t.put(t.r(32, 111, 32, 4), GOLD, .5); t.ball(48, 117, 3, 3, GOLD, .4); t.put(t.poly([(8, 62), (48, 12), (88, 62)]), TERRA, .55 - .006 * (t.X - 48) - .12 * ((t.Y % 8) == 7)); t.put(t.r(47, 0, 3, 16), GOLD, .6)
    t.put(t.e(48, 146, 15, 15), GOLD, .55); t.put(t.e(48, 146, 12, 12), WASH, .75); t.put(t.line(48, 146, 48, 137, 2) | t.line(48, 146, 55, 149, 2), BLACK, .2); door(t, 37, 180, 22, 38, AZ, COB); a.add("bell tower", t.done(), solid=2)

    # shore and garden
    t = Tile(3, 4, 6)
    for k in range(20): t.ball(48 + 7 * np.sin(k * .1), 120 - k * 4, 5 - k * .08, 4, WOOD, .5 - .1 * (k % 2))
    for an in (-2.95, -2.4, -1.9, -1.2, -.7, -.15, .35, 2.8):
        for q in np.linspace(0, 1, 17): x, y = 54 + 40 * q * np.cos(an), 40 + 25 * q * np.sin(an) + 26 * q * q; t.put(t.poly([(x, y - 3), (x - 5 + 2 * q, y + 8 - 5 * q), (x + 5 - 2 * q, y + 8 - 5 * q)]), LEAF, .72 - .35 * q + .12 * np.cos(an + 2))
    for x, y in ((49, 46), (57, 48), (53, 51)): t.ball(x, y, 4, 4, DWOOD, .6)
    a.add("palm tree", t.done())
    t = Tile(1, 2); t.pipe_v(11, 20, 40, 9, WOOD, .5); t.put(t.e(15.5, 20, 5, 2.4), WOOD, .8); 
    for y in (34, 38): t.put(t.r(10, y, 11, 3), SAND, .6)
    a.add("mooring post", t.done())
    t = Tile(3, 2); t.put(t.poly([(2, 24), (94, 20), (82, 54), (18, 54)]), TERRA, .5 - .012 * (t.Y - 36)); t.put(t.poly([(8, 24), (88, 21), (80, 33), (16, 34)]), DWOOD, .4); t.put(t.line(2, 24, 94, 20, 4), WOOD, .7)
    for x in (30, 58): t.panel(x, 23, 7, 12, WOOD, .6)
    t.put(t.line(20, 16, 60, 40, 3), WOOD, .75); a.add("rowboat", t.done())
    t = Tile(3, 3); t.pipe_v(46, 30, 60, 4, WOOD, .5); m = t.e(48, 34, 44, 30) & (t.Y < 36 + 3 * abs(np.sin(t.X * np.pi / 15))); t.put(m, WASH, .7 - .003 * t.X); an = ((np.arctan2(t.Y - 40, t.X - 48) + np.pi) / (np.pi / 7)).astype(int); t.put(m & (an % 2 == 0), AZ, .6 - .004 * (t.X - 30)); t.ball(48, 5, 3, 3, GOLD, .7); a.add("parasol", t.done())
    t = Tile(1, 1); t.pipe_h(0, 0, 0, 1, WOOD); t.put(t.e(16, 20, 8, 10), TERRA, .55 - .022 * (t.X - 14)); t.panel(12, 5, 8, 7, TERRA, .55); t.put(t.e(16, 5, 6, 2), TERRA, .8); t.put(t.r(8, 18, 16, 2), AZ, .5); a.add("amphora", t.done())
    t = Tile(3, 3, 3); t.box(4, 52, 88, 12, 26, WOOD, .5); t.pipe_v(6, 20, 64, 4, WOOD, .5); t.pipe_v(86, 20, 64, 4, WOOD, .5); m = t.poly([(8, 6), (88, 6), (95, 28), (1, 28)]); t.put(m, WASH, .7); t.put(m & ((t.X // 12) % 2 == 0), TERRA, .55)
    for i in range(16): t.ball(12 + (i % 8) * 10, 54 + (i // 8) * 6, 5, 4, [TERRA, GOLD, LEAF, ROSE][i % 8 // 2], .6)
    a.add("fruit stall", t.done())
    t = Tile(4, 4, 7); t.drum(63, 92, 56, 20, COB, .5, 16); t.put(t.e(63, 92, 49, 12.5), SEA, .55 + .1 * np.sin(np.hypot((t.X - 63) / 4, t.Y - 92) * 1.1 - tilekit.FRAME * np.pi / 2)); t.pipe_v(56, 48, 42, 15, WASH, .5); t.drum(63, 50, 28, 6, WASH, .55, 8); t.put(t.e(63, 50, 23, 5.6), SEA, .7 + .1 * ripple(t)); t.pipe_v(60, 24, 24, 7, WASH, .55); t.ball(63, 21, 6, 7, GOLD, .6)
    for x in (38, 87): t.put(t.r(x, 52, 3, 38), SEA, .8 + .16 * flow(t, 10)); t.put(t.e(x + 1, 90, 5 + beat(), 2), SEA, .95)
    a.add("fountain", t.done(), solid=2)
    t = Tile(3, 1); t.box(0, 6, 96, 7, 17, WASH, .6, .08); [t.put(t.r(x, 16, 11, 5), COB, .55) for x in (8, 38, 70)]; a.add("low wall", t.done(outline=False))
    t = Tile(3, 1); [t.ball(6 + i * 7, 19 + (i % 2) * 3, 7, 7, LEAF, .48) for i in range(13)]; [rose(t, 5 + i * 8, 16 + (i % 3) * 4, 2.8, [ROSE, TRIP, WASH][i % 3]) for i in range(12)]; a.add("rose hedge", t.done(outline=False))

    # wedding
    t = Tile(4, 4, 8)
    for x in (12, 104): t.pipe_v(x, 40, 82, 10, WASH, .55); t.box(x - 5, 114, 20, 4, 8, WASH, .6)
    for k in range(27): an = np.pi + k / 26 * np.pi; x, y = 63 + 48 * np.cos(an), 48 + 38 * np.sin(an); t.ball(x, y, 6, 5, LEAF, .5); rose(t, x + (k % 3) - 1, y - 1, 3.6, [ROSE, WASH, ROSE][k % 3])
    for x in (17, 109): [(t.ball(x + 4 * np.sin(k), 50 + k * 8, 5, 4, LEAF, .5), rose(t, x + 3 * np.cos(k), 50 + k * 8, 3, [WASH, ROSE][k % 2])) for k in range(7)]
    t.ball(56, 14, 5, 6, GOLD, .65); t.ball(70, 14, 5, 6, GOLD, .65); a.add("wedding arch", t.done(), solid=0)
    t = Tile(3, 2); t.box(4, 16, 88, 14, 30, WASH, .6); t.put(t.r(38, 14, 20, 46), ROSE, .55); t.put(t.r(38, 57, 20, 3), GOLD, .6); t.put(t.poly([(36, 14), (48, 10), (60, 14), (60, 22), (48, 19), (36, 22)]), WASH, .8); t.done(shadow=False); candle(t, 14, 17, 9); candle(t, 82, 17, 9); a.add("altar", t)
    t = Tile(3, 2); t.box(2, 16, 92, 10, 14, WOOD, .52); t.box(2, 34, 92, 8, 12, WOOD, .56); t.panel(0, 16, 6, 42, WOOD, .6); t.panel(90, 16, 6, 42, WOOD, .5); [t.put(t.r(47, 18, 2, 10), GOLD, .5), t.ball(48, 16, 5, 4, WASH, .8), rose(t, 48, 15, 3)]; a.add("pew", t.done())
    t = Tile(2, 3); t.drum(32, 82, 26, 6, WASH, .6, 7)
    for y, r, h in ((64, 22, 14), (46, 15, 14), (30, 9, 12)): t.drum(32, y, r, h, WASH, .66, r * .3); [t.ball(32 + r * np.cos(k), y + h - 1 + r * .3 * np.sin(k), 2.4, 2, ROSE, .65) for k in np.linspace(.2, 2.94, max(4, r // 3))]
    t.panel(27, 16, 4, 11, BLACK, .4); t.ball(29, 14, 3, 3, SKINC, .6); t.put(t.poly([(33, 27), (35, 16), (40, 27)]), WASH, .85); t.ball(35.5, 14, 3, 3, SKINC, .6); a.add("wedding cake", t.done())
    t = Tile(5, 2, 2); t.box(3, 14, 154, 22, 20, WASH, .64); [t.put(t.poly([(x, 36), (x + 20, 36), (x + 10, 46)]), ROSE, .6) for x in range(6, 150, 22)]
    for x in (18, 50, 104, 136): t.put(t.e(x, 25, 9, 5), WASH, .4); t.put(t.e(x, 24, 7.4, 3.8), WASH, .85); t.ball(x, 22, 4, 3, [TERRA, LEAF, GOLD, ROSE][x // 40], .6)
    t.drum(78, 14, 5, 9, GLASS, .7); [rose(t, 78 + 5 * np.cos(k), 9 + 4 * np.sin(k), 3) for k in range(6)]; a.add("banquet table", t.done())
    t = Tile(1, 2); t.panel(6, 8, 20, 30, WASH, .65); t.panel(9, 12, 14, 22, ROSE, .6); t.box(5, 34, 22, 8, 5, WASH, .65); t.pipe_v(6, 46, 14, 3, WASH, .5); t.pipe_v(23, 46, 14, 3, WASH, .5); rose(t, 16, 8, 3.4); a.add("banquet chair", t.done())
    t = Tile(4, 2); 
    for x in (4, 120): t.pipe_v(x, 6, 56, 4, WOOD, .5)
    y0 = 10 + 13 * np.sin(np.clip((t.X - 6) / 116, 0, 1) * np.pi); t.put((abs(t.Y - y0) < 1) & (t.X > 5) & (t.X < 122), DWOOD, .3); t.done()
    for i in range(6): x = 16 + i * 19; y = 10 + 13 * np.sin((x - 6) / 116 * np.pi); t.ball(x, y + 6, 6, 6, [GOLD, ROSE, AZ][i % 3], .7); t.glow(x, y + 6, 11, "#ffe8a0", .16)
    a.add("lantern string", t)
    t = Tile(1, 2); t.pipe_v(14, 40, 20, 3, WOOD, .5); t.put(t.line(5, 61, 15, 50, 2) | t.line(27, 61, 15, 50, 2), WOOD, .5); t.ball(16, 40, 9, 8, WOOD, .6); t.ball(16, 30, 6.4, 6, WOOD, .65); t.put(t.e(16, 35, 3, 3), BLACK, .1); t.panel(14, 6, 4, 26, DWOOD, .5); t.panel(12, 2, 8, 6, WOOD, .6); t.put(t.r(15, 8, 1, 36), WHITE, .8); a.add("guitar on a stand", t.done())
    t = Tile(3, 3); t.box(3, 12, 90, 8, 74, WOOD, .5); t.panel(8, 22, 80, 64, WASH, .65); t.panel(8, 44, 80, 42, AZ, .5); t.panel(8, 40, 80, 8, WASH, .75); t.box(14, 24, 30, 5, 9, WASH, .7); t.box(52, 24, 30, 5, 9, WASH, .7); a.add("double bed", t.done(), solid=2)
    # the loop
    t = Tile(2, 2); t.drum(32, 44, 26, 10, COB, .5, 10); t.put(t.e(32, 44, 21, 7.6), WASH, .6); t.put(t.poly([(30, 46), (48, 42), (33, 18)]), GOLD, .6); [t.put(t.e(32 + 18 * np.cos(k * 1.256 - 1.57), 44 + 6.4 * np.sin(k * 1.256 - 1.57), 2, 1.4), AZ if k else ROSE, .5) for k in range(5)]; a.add("five-day sundial", t.done())
    for n, k in (("day stone unlit", 0), ("day stone lit", 1)):
        t = Tile(1, 2); t.put(t.rr(5, 14, 22, 48, 9), COB, .5 - .012 * (t.X - 14), .08); t.put(t.r(5, 40, 22, 20), COB, .45 - .012 * (t.X - 14), .08); t.put(t.e(16, 32, 7, 7) & ~t.e(16, 32, 4.6, 4.6), GOLD if k else BLACK, .7 if k else .3); t.put(t.e(16, 32, 3, 3), GOLD if k else BLACK, .85 if k else .25); t.done()
        if k: t.glow(16, 32, 15, "#ffe070", .35)
        a.add(n, t)
    t = Tile(2, 2); t.box(4, 34, 56, 6, 20, WOOD, .5); m = t.e(28, 18, 17, 14) | (t.r(30, 18, 16, 28) & (t.X < 45 - .1 * (t.Y - 18))) | t.e(38, 46, 7, 5); t.put(m, GOLD, .6); m = t.e(28, 18, 13.5, 10.5) | t.r(34, 22, 8, 22); t.put(m, WASH, .75); t.put(t.line(28, 18, 28, 11, 2) | t.line(28, 18, 36, 30, 2), BLACK, .2); a.add("melting clock", t.done())
    t = Tile(1, 2); t.pipe_v(14, 30, 32, 4, LEAF, .5); t.put(t.e(8, 48, 7, 3) | t.e(24, 42, 7, 3), LEAF, .6); [t.ball(16 + 9 * np.cos(k * .785), 18 + 9 * np.sin(k * .785), 5, 5, TRIP, .5) for k in range(8)]; t.ball(16, 18, 7, 6, WASH, .7); t.ball(17, 18, 3, 3.4, AZ, .5); t.flat(t.r(16, 17, 2, 3), "#0c0818"); a.add("staring flower", t.done())
    t = Tile(1, 2); t.pipe_v(12, 34, 26, 9, WASH, .55); m = t.e(16, 30, 14, 19) & (t.Y < 35); t.put(m, TRIP, .42 - .02 * (t.X - 14)); [t.put(m & t.e(x, y, r, r), WASH, .8) for x, y, r in ((9, 26, 3), (19, 19, 3.4), (24, 30, 2.6), (14, 32, 2))]; a.add("dream mushroom", t.done())
    a.add("barrel", barrel()); a.add("crate", crate())

    def demo(Demo):
        d = Demo(a, 30, 22)
        d.terrain("Sand", [(0, 0, 30, 22)]); d.terrain("Sea", [(0, 17, 30, 5), (0, 14, 5, 4)], "Ground2"); d.terrain("Island grass", [(0, 0, 30, 11), (18, 10, 12, 3)], "Ground2"); d.terrain("Cobbles", [(6, 7, 17, 5), (12, 0, 4, 9)], "Ground2")
        d.fill("aisle runner", 14, 8, 1, 4, "Upper")
        d.put("chapel", 11, 0); d.put("white house", 0, 2); d.put("dome house", 19, 2); d.put("bell tower", 26, 1)
        d.put("palm tree", 6, 11); d.put("palm tree", 25, 11); d.put("palm tree", 7, 1); d.put("fountain", 17, 8)
        d.put("banquet table", 7, 8); d.put("wedding cake", 12, 8)
        d.put("fruit stall", 1, 9); d.put("amphora", 5, 6); d.put("amphora", 0, 7)
        d.fill("dock planks", 12, 15, 3, 7, "Upper"); d.put("mooring post", 11, 17); d.put("mooring post", 15, 17); d.put("rowboat", 16, 18); d.put("parasol", 18, 13); d.put("five-day sundial", 22, 10); d.put("barrel", 10, 13); d.put("barrel", 9, 13); d.put("crate", 9, 14)
        [d.put("day stone lit" if i < 3 else "day stone unlit", 23 + i, 8) for i in range(5)]
        d.put("petals", 13, 9, "Upper"); d.put("petals", 15, 10, "Upper"); d.put("shells", 22, 14, "Ground2"); d.put("shells", 6, 15, "Ground2"); d.put("guitar on a stand", 11, 12); d.put("staring flower", 21, 13)
        d.person("$Cracen", 13, 13, 3); d.person("$Crono", 14, 13, 3)
        return d
    return a, demo
