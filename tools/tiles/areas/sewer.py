"""The city sewers: slimy brick tunnels, sludge channels, and far too much plumbing."""
import numpy as np
import tilekit
from tilekit import Tile, ramp, noise, T, beat, flow, ripple
from common import *

BRICK = ramp("#14181c", "#4c5c54", "#a4b498")
FLAG = ramp("#17161c", "#5a5652", "#a8a290")
MOSS = ramp("#14281c", "#4c7c30", "#b4d45c")
SLUDGE = ramp("#22180c", "#6c5a1e", "#c4b848")
PORC = ramp("#5c6480", "#d4dce4", "#ffffff")
GOLD = ramp("#402008", "#d09824", "#fff4a0")


def build(Area):
    a = Area("sewer", "Sewers")
    flag = Tile(1, 1, 5)
    for i, (x, y, w, h) in enumerate(((0, 0, 16, 16), (16, 0, 16, 10), (16, 10, 16, 12), (0, 16, 16, 16), (16, 22, 16, 10))):
        flag.panel(x, y, w, h, FLAG, [.46, .4, .5, .42, .47][i], .08, seed=i, fall=0)
    slab = Tile(1, 1, 3)
    slab.panel(0, 0, 32, 32, BRICK, .36, .1, fall=0)
    slab.put(slab.line(6, 9, 13, 14, 1) | slab.line(13, 14, 12, 20, 1), BRICK, .12)
    a.terrain("Brick walkway", flag, bands=((3, "#94a488", .75), (4, "#0c1014", .7)), radius=4)
    a.terrain("Slab floor", slab, bands=((2, "#0c1014", .55),), radius=3)
    a.terrain("Sludge", liquid(SLUDGE, 5, .45), bank=(BRICK, 11), bands=((2, "#a4b498", .8), (4, "#1a1408", .7), (6, "#1a1408", .3)), radius=5, solid=True)
    a.terrain("Slime", ground(MOSS, 8, .5, 5), cut=3, wob=2.4, radius=12, bands=((1.5, "#14281c", .8), (3, "#d8f07c", .4)))

    def fl(name, fn):
        t = Tile(1, 1, len(a.objects) + 1); fn(t); a.add(name, t, walk=True)
    fl("floor grate", lambda t: (t.panel(3, 3, 26, 26, DSTEEL, .5), [t.put(t.r(6 + i * 5, 6, 3, 20), BLACK, .06) for i in range(4)]))
    fl("round drain", lambda t: (t.put(t.e(15.5, 16, 12, 10), DSTEEL, .55), t.put(t.e(15.5, 16, 9.5, 7.6), BLACK, .1), [t.put(t.r(8 + i * 5, 9, 2, 14) & t.e(15.5, 16, 9.5, 7.6), DSTEEL, .5) for i in range(4)]))
    fl("green footprints", lambda t: [t.flat(t.e(x, y, 2.4, 3.6) | t.e(x, y - 5, 1.6, 1.4), "#7ca83c", .7) for x, y in ((9, 26), (20, 18), (10, 10))])
    fl("puddle", lambda t: (t.flat(t.e(16, 17, 12, 7), "#2c3020", .7), t.flat(t.e(16, 17, 10, 5.4), "#98a040", .55), t.flat(t.r(10, 14, 6, 1), "#e8f0a0", .8)))
    fl("fish bones", lambda t: (t.put(t.line(6, 17, 22, 15, 1.6), WHITE, .7), [t.put(t.line(9 + i * 4, 12, 10 + i * 4, 20, 1), WHITE, .6) for i in range(4)], t.put(t.e(25, 15, 4, 3.4), WHITE, .7), t.flat(t.r(25, 14, 2, 2), "#1a1014")))
    t = Tile(1, 3)
    t.planks_h(3, 0, 26, 96, WOOD, 8, .5); t.panel(3, 0, 3, 96, DWOOD, .5); t.panel(26, 0, 3, 96, DWOOD, .4)
    a.add("plank bridge upright", t.done(), walk=True)
    t = Tile(3, 1)
    t.planks_v(0, 4, 96, 24, WOOD, 8, .5); t.panel(0, 4, 96, 3, DWOOD, .6); t.panel(0, 25, 96, 3, DWOOD, .4)
    a.add("plank bridge", t.done(), walk=True)

    def bw(t): t.bricks(0, 0, 96, 64, BRICK, 16, 8, .46, .09, .1, 7); t.dim(t.r(0, 44, 96, 20), .82); t.stains(0, 4, 96, 50, "#1c2414", 14, length=20)
    wall_set(a, "brick wall", bw, CONC, BRICK)

    def mw(t):
        bw(t)
        h = 14 + 8 * noise(64, 96, 4, 8)[5] + 5 * noise(64, 96, 6, 4)[9]
        t.put(t.Y < h[None, :], MOSS, .62 - .018 * t.Y, .12)
        for x in range(5, 92, 13): t.put(t.r(x, 10, 2, 12 + (x * 7) % 17), MOSS, .5)
        t.put(t.Y > 60 - .5 * h[None, :], MOSS, .4, .1)
    wall_set(a, "mossy wall", mw, CONC)

    def outflow(t, seed, sludge=True):
        t.bricks(0, 0, 96, 64, BRICK, 16, 8, .46, .09, .1, 7); t.panel(0, 0, 96, 5, CONC, .7)
        t.put(t.e(48, 32, 27, 25), CONC, .62 - .008 * (t.Y - 8)); t.put(t.e(48, 32, 22, 20), STEEL, .3); t.put(t.e(48, 33, 19.5, 17.5), BLACK, .06)
        if sludge:
            m = (abs(t.X - 48) < 14 + .06 * (t.Y - 34)) & (t.Y > 38)
            t.put(m, SLUDGE, .45 + .22 * np.sin(t.X * .9 + 2 * np.sin(t.X * .3)) - .001 * t.Y + .1 * flow(t, 16), .03)
            t.ball(48, 39, 14, 4, SLUDGE, .65); t.ball(40, 92, 12 + beat(), 4, SLUDGE, .85); t.ball(56, 92, 12 - beat(), 4, SLUDGE, .85)
        else:
            for x in range(33, 66, 8): t.pipe_v(x, 14, 38, 3, STEEL, .5)
    t = Tile(3, 3); outflow(t, 1); a.add("sludge outflow", t, solid=3)
    t = Tile(3, 2); outflow(t, 1, False); a.add("barred pipe", t, solid=2)
    t = Tile(3, 3); t.bricks(0, 0, 96, 96, BRICK, 16, 8, .46, .09, .1, 7); t.panel(0, 0, 96, 5, CONC, .7)
    t.put(arch(t, 14, 14, 68, 84), CONC, .55, .1); t.put(arch(t, 21, 21, 54, 80), BLACK, .16 - .0016 * t.Y); a.add("tunnel arch", t, solid=0, flag=0x00)

    t = Tile(3, 1); t.pipe_h(0, 8, 96, 14, TEALP, .5, (0, 46, 92)); a.add("copper pipe", t.done(outline=False))
    t = Tile(1, 2); t.pipe_v(8, 0, 34, 15, TEALP, .5, (0, 30)); t.put(t.e(15.5, 35, 8, 4), BLACK, .1)
    for i, (y, r) in enumerate(((44, 2.6), (52, 2))): t.ball(15, y + 2 * tilekit.FRAME, r, r + 1, SLUDGE, .6)
    t.ball(15, 60, 8 + beat(), 2.6, SLUDGE, .6); a.add("dripping pipe", t.done(), solid=1)
    t = Tile(2, 2); t.panel(0, 12, 64, 48, STEEL, .4); t.put(t.r(4, 16, 56, 40), BLACK, .06)
    for x in range(6, 58, 9): t.pipe_v(x, 14, 44, 5, STEEL, .5)
    t.panel(0, 34, 64, 5, STEEL, .5); a.add("sluice gate", t.done(), solid=2)
    t = Tile(1, 1); t.box(8, 18, 16, 5, 7, STEEL, .45); t.put(t.line(16, 20, 23, 7, 3), STEEL, .7); t.ball(23, 6, 3.4, 3.4, RED, .6); a.add("lever", t.done())
    t = Tile(1, 2); t.panel(12, 34, 8, 12, DSTEEL, .5); t.panel(9, 20, 14, 16, DSTEEL, .5); t.flat(t.r(11, 22, 10, 12), "#d8f07c"); t.put(t.r(15, 22, 2, 12), DSTEEL, .4); t.done(); t.glow(16, 28, 15, "#c8f060", .4); a.add("wall lamp", t, solid=0, flag=0)
    t = Tile(1, 3)
    for y in range(4, 94, 8): t.put(t.r(8, y, 16, 3), RUST, .6); t.put(t.r(8, y + 2, 16, 1), RUST, .1)
    t.pipe_v(6, 0, 96, 4, RUST, .5); t.pipe_v(23, 0, 96, 4, RUST, .5); a.add("rusty ladder", t, flag=0x20)
    t = Tile(2, 4)
    m = t.poly([(20, 0), (44, 0), (62, 118), (2, 118)]) | t.e(32, 118, 30, 8); t.flat(m, "#f4f0b0", .2); t.flat(t.poly([(26, 0), (38, 0), (50, 118), (14, 118)]), "#fffce0", .2)
    a.add("manhole light", t, solid=0)

    # the good stuff
    for i, n in enumerate(("poop small", "poop", "poop heap")): a.add(n, poop(i))
    def toilet(rp, seat):
        t = Tile(1, 2); t.box(5, 14, 22, 5, 17, rp, .55); t.put(t.r(13, 13, 5, 2), BRASS, .7)
        t.ball(16, 48, 8, 9, rp, .5); t.panel(10, 52, 12, 8, rp, .45); t.put(t.e(16, 40, 12, 7.5), seat, .6); t.put(t.e(16, 40, 8.6, 4.6), rp, .3); t.put(t.e(16, 41.5, 6.6, 3), BLUE, .6)
        return t
    a.add("toilet", toilet(PORC, PORC).done())
    t = toilet(GOLD, GOLD).done()
    for x, y in ((6, 12), (27, 30), (24, 52)): t.flat(t.r(x - 2, y, 5, 1) | t.r(x, y - 2, 1, 5), "#ffffff")
    a.add("golden toilet", t)
    t = Tile(1, 1)
    for x, y in ((9, 22), (21, 22), (15, 11)): t.drum(x, y, 5.6, 6, PORC, .6, 2.6); t.put(t.e(x, y, 2, 1), DWOOD, .4)
    a.add("toilet paper", t.done())
    t = Tile(1, 1); t.pipe_v(15, 3, 18, 3, WOOD, .6); t.ball(16, 24, 7, 6, RED, .55); t.dim(t.r(8, 27, 17, 3), .6); a.add("plunger", t.done())
    t = Tile(1, 1); t.ball(14, 22, 10, 6, GOLD, .6); t.ball(20, 12, 6, 6, GOLD, .65); t.flat(t.r(21, 10, 2, 2), "#1a1014"); t.put(t.e(27, 13, 3.4, 1.8), RUST, .8); a.add("rubber duck", t.done())
    t = Tile(3, 4, 4)
    for cx, cy, rx, ry in ((48, 108, 44, 14), (48, 92, 38, 13), (47, 74, 31, 12), (50, 57, 24, 11), (47, 41, 17, 9), (50, 27, 11, 8), (54, 15, 5, 8)): t.ball(cx, cy, rx, ry, POOP, .5)
    t.put(t.r(22, 66, 52, 30), RED, .42 - .003 * (t.Y - 66)); t.panel(20, 92, 56, 9, GOLD, .5); t.panel(16, 72, 8, 30, GOLD, .5); t.panel(72, 72, 8, 30, GOLD, .5)
    for x in (20, 76): t.ball(x, 70, 6, 5, GOLD, .65)
    a.add("poop throne", t.done(), solid=2)
    t = Tile(3, 4, 5); t.drum(48, 98, 42, 14, CONC, .5, 14); t.put(t.e(48, 98, 36, 10.5), SLUDGE, .5 + .1 * ripple(t, .3, 1.3)); t.pipe_v(41, 62, 34, 15, CONC, .5); t.drum(48, 60, 24, 6, CONC, .52, 8); t.put(t.e(48, 60, 19, 5.6), SLUDGE, .55 + .1 * ripple(t))
    for cx, cy, rx, ry in ((48, 54, 15, 6), (48, 45, 11, 5.4), (48, 36, 7, 5), (50, 27, 3, 5)): t.ball(cx, cy, rx, ry, POOP, .55)
    for x in (27, 69): t.put(t.r(x, 62, 3, 34), SLUDGE, .7 + .16 * flow(t, 10))
    a.add("sludge fountain", t.done(), solid=2)
    t = Tile(1, 2); t.pipe_v(14, 26, 34, 4, STEEL, .5); t.flat(t.poly([(16, 2), (30, 28), (2, 28)]), "#1c1a20"); t.flat(t.poly([(16, 6), (27, 26), (5, 26)]), "#ffc85c")
    for cx, cy, rx, ry in ((16, 23, 5, 2), (16, 19.5, 3.4, 1.8), (16, 16, 1.6, 2)): t.ball(cx, cy, rx, ry, POOP, .45)
    a.add("warning sign", t.done())
    a.add("barrel", barrel()); a.add("crate", crate(DWOOD, .55))
    t = Tile(1, 1); t.drum(15, 9, 9, 16, MOSS, .5); t.put(t.e(15, 9, 7, 2.4), SLUDGE, .75); t.ball(24, 27, 6, 3, SLUDGE, .6); t.put(t.r(21, 10, 4, 16), SLUDGE, .6 + .14 * flow(t)); a.add("leaking drum", t.done())
    t = Tile(1, 1)
    for x, y, r in ((10, 16, 7), (21, 12, 5.4), (22, 23, 4)): t.pipe_v(int(x) - 1, int(y), 11 if y < 20 else 5, 4, PORC, .5); t.ball(x, y, r, r * .62, PURPLE, .6); t.put(t.r(x - 3, y - 2, 2, 2) | t.r(x + 2, y, 2, 1), PORC, .8)
    a.add("sewer mushrooms", t.done())
    t = Tile(2, 1); t.ball(20, 22, 13, 7, POOPG, .45); t.ball(44, 21, 12, 8, SLUDGE, .5)
    for x, y in ((14, 18), (24, 22), (42, 17), (49, 23)): t.put(t.e(x, y, 2, 1.4), SLUDGE, .9)
    a.add("sludge mounds", t.done())
    t = Tile(4, 4, 8); t.bricks(0, 0, 128, 128, BRICK, 16, 8, .44, .08, .1, 9); t.panel(0, 0, 128, 6, CONC, .7)
    t.put(arch(t, 16, 18, 96, 112), CONC, .55, .08); m = arch(t, 24, 26, 80, 104); t.put(m, RUST, .42, .08)
    for y in (52, 100): t.put(m & t.r(0, y, 128, 7), STEEL, .5 - .03 * (t.Y - y))
    t.put(m & (abs(t.X - 63.5) < 1), BLACK, .05); t.rivets([(x, y + 2) for x in range(28, 100, 10) for y in (52, 100)], STEEL)
    for cx, cy, rx, ry in ((64, 88, 15, 5), (64, 80, 11, 5), (64, 72, 7, 4.4), (66, 65, 3, 4)): t.ball(cx, cy, rx, ry, GOLD, .5)
    a.add("boss door", t, solid=4)
    t = Tile(2, 2); t.box(4, 22, 56, 14, 22, DWOOD, .5); t.panel(6, 44, 5, 16, DWOOD, .4); t.panel(52, 44, 5, 16, DWOOD, .4)
    t.drum(18, 20, 6, 8, STEEL, .5); t.put(t.e(18, 20, 4.6, 1.6), SLUDGE, .7); t.put(t.e(40, 28, 11, 4.6), PORC, .7)
    for cx, cy, rx, ry in ((40, 26, 6, 2.6), (40, 22, 3.6, 2.4), (41, 18, 1.8, 2)): t.ball(cx, cy, rx, ry, POOP, .5)
    a.add("dinner table", t.done())

    def demo(Demo):
        d = Demo(a, 24, 18)
        d.terrain("Brick walkway", [(0, 0, 24, 18)])
        d.terrain("Slab floor", [(0, 13, 9, 5)])
        d.terrain("Sludge", [(0, 7, 24, 3), (13, 3, 3, 15)])
        d.terrain("Slime", [(1, 4, 4, 2), (2, 3, 2, 3), (18, 12, 4, 3), (17, 13, 3, 3)], "Ground2")
        d.wall("brick wall", 0, 0, 8); d.wall("mossy wall", 8, 0, 5); d.wall("brick wall", 16, 0, 8)
        d.put("sludge outflow", 13, 0, "Ground2"); d.put("barred pipe", 4, 0, "Ground2"); d.put("tunnel arch", 19, 0, "Ground2") 
        d.put("plank bridge upright", 6, 7, "Ground2"); d.put("plank bridge", 13, 13, "Ground2"); d.put("plank bridge upright", 20, 7, "Ground2")
        d.put("wall lamp", 1, 0); d.put("wall lamp", 10, 0); d.put("wall lamp", 17, 0)
        d.put("toilet", 9, 3); d.put("toilet paper", 10, 4); d.put("plunger", 8, 4); d.put("poop throne", 9, 12); d.put("golden toilet", 3, 13); d.put("rubber duck", 5, 15)
        d.put("poop heap", 21, 4); d.put("poop", 17, 5); d.put("poop small", 18, 6); d.put("poop", 2, 11); d.put("sludge fountain", 18, 13); d.put("warning sign", 7, 11)
        d.put("barrel", 0, 3); d.put("barrel", 1, 3); d.put("barrel", 0, 4); d.put("leaking drum", 11, 5); d.put("sewer mushrooms", 22, 11); d.put("crate", 23, 17); d.put("dinner table", 0, 16); d.put("manhole light", 4, 9)
        d.put("green footprints", 7, 5, "Ground2"); d.put("puddle", 11, 10, "Ground2"); d.put("floor grate", 5, 12, "Ground2"); d.put("fish bones", 8, 16, "Ground2")
        d.person("$Cracen", 5, 11); d.person("$Crono", 4, 11)
        return d
    return a, demo


TEALP = ramp("#0c2420", "#3c806c", "#b0e0bc")
POOPG = ramp("#1c160c", "#5c4c20", "#a89048")
