"""The big city: an industrial town living under a steel ceiling. Rust, pipes, neon, and poop."""
import numpy as np
from tilekit import Tile, ramp, noise, T
from common import *

MUD = ramp("#1a1518", "#4a4142", "#857a70")
ASPH = ramp("#15161e", "#3a3c48", "#6e7280")
SICK = ramp("#0c2a28", "#2c8c60", "#c8ff9c")
OLIVE = ramp("#1a1e18", "#5a6448", "#b4b884")
TEAL = ramp("#0c2028", "#2f6c70", "#98d4c4")
CYAN, PINK, AMBER, LIME = "#5cf0ff", "#ff5cb0", "#ffc85c", "#a0ff70"


def build(Area):
    a = Area("city", "Big city")

    # -- ground --
    def plate(t, L=.42):
        t.put(t.r(0, 0, T, T), DSTEEL, L + .05 * noise(T, T, 8, 8), .05)
        for x, y in ((0, 0),):
            t.panel(x, y, 32, 32, DSTEEL, L, .05, fall=0)
        t.rivets([(3, 3), (27, 3), (3, 27), (27, 27)], STEEL)

    def asphalt(t):
        t.put(t.r(0, 0, T, T), ASPH, .42 + .07 * noise(T, T, 9, 8) + .08 * noise(T, T, 10))

    a.terrain("Packed dirt", ground(MUD, 14, .42, 6), wob=1.2, bands=((2, "#1a1518", .5), (4, "#1a1518", .22)), cut=1)
    a.terrain("Steel deck", tex(plate), bands=((1, "#aab4c0", .8), (3, "#565f6e", .7), (4, "#0c0d15", .6)), radius=4)
    a.terrain("Road", tex(asphalt), bands=((3, "#8c8a8c", .9), (4, "#0e0f16", .8)), radius=5)
    a.terrain("Toxic puddle", liquid(SICK), cut=2, bands=((2, "#0c1418", .85), (4, "#b8ff90", .35)), wob=1.5,
              radius=10, solid=True)
    a.terrain("Shaft", tex(lambda t: t.put(t.r(0, 0, T, T), ramp("#050509", "#0a0b14", "#141826"), .4, .3)),
              bank=(DSTEEL, 16), bands=((2, "#d8a83c", .95), (3, "#0a0a10", 1)), radius=3, solid=True)

    # -- floor pieces --
    def fl(name, fn, **k):
        t = Tile(1, 1, len(a.objects) + 1)
        fn(t)
        a.add(name, t, walk=True, **k)

    fl("deck", plate)

    def tread(t):
        plate(t, .38)
        for y in range(3, 30, 6):
            for x in range(3, 30, 6):
                k = ((x + y) // 6) % 2
                t.put(t.line(x + (0 if k else 3), y, x + (3 if k else 0), y + 3, 1.4), STEEL, .55)
    fl("tread deck", tread)

    def grate(t):
        t.put(t.r(0, 0, T, T), BLACK, .08)
        for i in range(0, 32, 4):
            t.put(t.r(i, 0, 2, 32), DSTEEL, .5)
            t.put(t.r(i, 0, 1, 32), DSTEEL, .75)
        for i in range(0, 32, 8):
            t.put(t.r(0, i, 32, 2), DSTEEL, .62)
        t.panel(0, 0, 32, 2, DSTEEL, .6)
    fl("grate", grate)

    def hazard(t):
        plate(t)
        m = t.r(0, 11, 32, 10)
        t.flat(m, "#d8a83c")
        t.flat(m & (((t.X + t.Y) % 16) < 8), "#1c1a20")
        t.dim(t.r(0, 20, 32, 1), .5)
        t.put(m, DSTEEL, .3, alpha=.18)
    fl("hazard strip", hazard)

    def manhole(t):
        t.put(t.e(15.5, 16, 13, 10.5), DSTEEL, .25)
        t.put(t.e(15.5, 15.5, 11.5, 9), STEEL, .42 + .12 * ((t.X // 3 + t.Y // 3) % 2))
        t.put(t.r(10, 15, 3, 2) | t.r(18, 15, 3, 2), BLACK, .1)
    fl("manhole", manhole)

    def cracks(t):
        for p in ((4, 6, 13, 12), (13, 12, 11, 20), (13, 12, 23, 15), (23, 15, 28, 24), (11, 20, 16, 28)):
            t.flat(t.line(*p, 1.2), "#0c0b12", .75)
    fl("cracks", cracks)

    def roadline(t):
        t.flat(t.r(4, 14, 24, 4) & (noise(T, T, 3) > -.7), "#c8b468", .8)
    fl("road line", roadline)

    def cables(t):
        for k, c in enumerate(("#101018", "#5c2030", "#1c3048")):
            y = 11 + k * 4 + 2.5 * np.sin(t.X / 32 * 2 * np.pi + k)
            t.flat(abs(t.Y - y) < 1.2, c)
            t.flat(abs(t.Y - y + 1) < .5, "#606878", .7)
    fl("floor cables", cables)

    def litter(t):
        t.flat(t.poly([(5, 9), (12, 7), (13, 13), (7, 15)]), "#c4bca8")
        t.flat(t.r(7, 10, 4, 1), "#807868")
        t.put(t.r(20, 19, 7, 4), RED, .55)
        t.put(t.r(20, 19, 7, 1), RED, .9)
        t.put(t.e(12, 24, 3, 2), STEEL, .6)
    fl("litter", litter)

    # -- walls --
    def platewall(t):
        for x in range(0, 96, 32):
            t.panel(x, 0, 32, 34, DSTEEL, .5, seed=x + 1)
            t.panel(x, 34, 32, 30, DSTEEL, .4, seed=x + 2)
            t.rivets([(x + 3, 9), (x + 27, 9), (x + 3, 29), (x + 27, 29), (x + 3, 38), (x + 27, 38)], STEEL)
        t.stains(0, 8, 96, 50, "#8a4a2c", 16, length=16)
    wall_set(a, "plate wall", platewall, STEEL, DSTEEL)

    def tinwall(t):
        for i, (x, w, rp) in enumerate(((0, 26, RUST), (26, 22, OLIVE), (48, 28, STEEL), (76, 20, RUST))):
            t.corrugated(x, 0, w, 64, rp, 4, .42, seed=i)
            t.dim(t.r(x, 0, 1, 64), .4)
        t.panel(30, 24, 20, 16, WOOD, .45)
        t.rivets([(32, 26), (46, 26), (32, 36), (46, 36)], STEEL)
        t.stains(0, 4, 96, 50, "#241016", 14, length=18)
    wall_set(a, "tin wall", tinwall, RUST, MUD)

    def concwall(t):
        t.put(t.r(0, 0, 96, 64), CONC, .42 + .1 * noise(64, 96, 3, 16) - .0018 * t.Y, .07)
        for y in (21, 42):
            t.put(t.r(0, y, 96, 1), CONC, .15)
            t.put(t.r(0, y + 1, 96, 1), CONC, .7)
        for x in range(8, 96, 16):
            t.put(t.r(x, 13, 2, 2) | t.r(x, 34, 2, 2), CONC, .12)
        t.stains(0, 8, 96, 40, "#2c2a30", 18, length=22, alpha=.35)
    wall_set(a, "concrete wall", concwall, STEEL, CONC)

    # -- pipes --
    t = Tile(3, 1); t.pipe_h(0, 8, 96, 14, RUST, .5, (0, 46, 92)); a.add("rusty pipe", t.done(outline=False))
    t = Tile(1, 3); t.pipe_v(9, 0, 96, 14, RUST, .5, (0, 46, 92)); a.add("rusty pipe upright", t.done(outline=False), solid=1)
    t = Tile(3, 2); t.pipe_h(0, 10, 96, 40, TEAL, .45, (0, 46, 92)); t.stains(0, 24, 96, 24, "#8a4a2c", 14, length=14)
    a.add("main pipe", t.done(outline=False), solid=2)
    t = Tile(1, 2); t.pipe_v(9, 28, 36, 14, STEEL, .45, (28, 58)); t.put(t.r(14, 18, 4, 12), STEEL, .5)
    t.put(t.e(16, 15, 12, 8) & ~t.e(16, 15, 8.5, 5), RED, .62 - .02 * (t.Y - 8)); t.put(t.line(6, 15, 26, 15, 2) | t.line(16, 8, 16, 22, 2), RED, .5)
    t.ball(16, 15, 3, 3, STEEL, .6); a.add("valve", t.done())
    t = Tile(1, 2); t.panel(4, 36, 24, 22, STEEL, .4)
    for i in range(4): t.put(t.r(7, 40 + i * 4, 18, 2), BLACK, .1)
    for i in range(30):
        w = 3 + i * .22
        t.flat(t.e(16 + 3 * np.sin(i * .35), 36 - i * 1.15, w, 2.4), "#dfe8ea", .10)
    a.add("steam vent", t.done())

    # -- buildings --
    def door(t, x, y, w, h, rp=RUST, lit=None):
        t.panel(x - 2, y - 2, w + 4, h + 2, DSTEEL, .6)
        t.panel(x, y, w, h, rp, .42)
        t.panel(x + 3, y + 4, w - 6, 9, rp, .3)
        if lit:
            t.flat(t.r(x + 4, y + 5, w - 8, 7), lit, .85)
        t.ball(x + w - 4, y + h // 2 + 3, 1.6, 1.6, BRASS, .6)

    def roof(t, x, y, w, h, rp, over=3):
        t.corrugated(x, y, w, h, rp, 8, .52, seed=x + y)
        t.put(t.r(x, y, w, 2), rp, .9)
        t.put(t.r(x, y + h - 2, w, 2), rp, .15)
        t.dim(t.r(x + over, y + h, w - 2 * over, 4), .5)

    def shack(rp1, rp2, awn, lit, seed):
        t = Tile(4, 4, seed)
        t.corrugated(8, 44, 112, 82, rp1, 4, .42, seed)
        t.corrugated(8, 44, 40, 82, rp2, 4, .4, seed + 1)
        t.panel(56, 92, 30, 20, WOOD, .4, seed=seed)
        t.stains(8, 50, 112, 60, "#241016", 14, seed, length=20)
        roof(t, 2, 16, 124, 32, awn)
        t.panel(20, 22, 34, 14, rp2, .55, seed=seed)
        t.rivets([(22, 24), (50, 24), (22, 32), (50, 32)], STEEL)
        door(t, 88, 82, 24, 44, WOOD)
        t.window(16, 66, 30, 24, DWOOD, GLASS, lit)
        t.pipe_v(66, 0, 26, 9, STEEL, .5, (0,))
        t.box(96, 8, 20, 6, 12, STEEL, .5)
        t.panel(8, 122, 112, 5, DSTEEL, .35)
        return t.done()
    a.add("shack rust", shack(RUST, STEEL, OLIVE, AMBER, 3), solid=2)
    a.add("shack teal", shack(TEAL, OLIVE, RUST, None, 8), solid=2)

    def shop(word, rp, ink, seed, awn):
        t = Tile(5, 5, seed)
        t.panel(6, 44, 148, 114, rp, .4, seed=seed)
        for x in (6, 78, 146):
            t.panel(x, 44, 8, 114, DSTEEL, .5)
            t.rivets([(x + 3, y) for y in range(54, 150, 16)], STEEL)
        t.box(2, 14, 156, 22, 14, DSTEEL, .45)
        t.pipe_h(14, 2, 60, 10, RUST, .5, (14, 40, 70))
        t.box(112, 0, 32, 8, 16, STEEL, .5)
        for i in range(4): t.put(t.r(116, 11 + i * 3, 24, 1), BLACK, .1)
        t.sign(26, 54, 108, 26, "", BLACK, ink)
        s = word
        t.glow(80, 67, 44, ink, .35)
        big = Tile(5, 5)
        big.text(s, 0, 0, ink)
        n = t.textw(s)
        for y in range(5):
            for x in range(n):
                if big.px[y, x, 3]:
                    t.flat(t.r(80 - n + x * 2, 62 + y * 2, 2, 2), ink)
                    t.flat(t.r(80 - n + x * 2, 62 + y * 2, 1, 1), "#ffffff", .7)
        t.window(18, 98, 52, 34, STEEL, GLASS, ink, cross=False)
        for x in (26, 38, 50, 60): t.put(t.r(x, 118, 5, 12) | t.r(x + 1, 114, 3, 4), BLACK, .25)
        door(t, 96, 106, 34, 52, DSTEEL, ink)
        m = t.poly([(12, 88), (142, 88), (150, 100), (4, 100)])
        t.put(m, awn, .55 + .25 * (((t.X // 10) % 2)) - .015 * (t.Y - 88))
        t.dim(t.r(8, 100, 138, 4), .55)
        t.stains(6, 60, 148, 80, "#10101a", 14, seed, length=16)
        return t.done()
    a.add("neon bar", shop("BAR", PURPLE, PINK, 5, RED), solid=3)
    a.add("item shop", shop("ITEM", TEAL, CYAN, 6, BLUE), solid=3)
    a.add("gear shop", shop("GEAR", RUST, AMBER, 7, OLIVE), solid=3)

    def block(seed, rp):
        t = Tile(4, 6, seed)
        t.box(4, 8, 120, 20, 164, rp, .42)
        r = np.random.RandomState(seed)
        for j in range(4):
            t.panel(4, 58 + j * 32, 120, 4, DSTEEL, .5)
            for i in range(4):
                lit = [None, AMBER, None, "#9ad8ff", None][r.randint(5)]
                t.window(12 + i * 28, 34 + j * 32, 20, 20, DSTEEL, GLASS, lit)
        door(t, 52, 154, 24, 38, DSTEEL)
        t.pipe_v(116, 10, 180, 7, RUST, .5, (30, 90, 150))
        t.box(20, 0, 24, 8, 12, STEEL, .5)
        t.put(t.r(88, 0, 2, 20) | t.r(82, 4, 14, 1) | t.r(84, 9, 10, 1), STEEL, .6)
        t.stains(4, 30, 120, 130, "#1a1218", 26, seed, length=26, alpha=.35)
        return t.done()
    a.add("tenement", block(4, CONC), solid=3)
    a.add("tenement rust", block(9, RUST), solid=3)

    # power plant: a round tank with glowing windows
    t = Tile(4, 6, 2)
    t.drum(63, 34, 52, 140, TEAL, .42, 14, DSTEEL)
    t.put(t.e(63, 34, 38, 9), BLACK, .15); t.glow(63, 34, 40, LIME, .55)
    for y in (66, 106, 146):
        m = t.r(11, y, 105, 7)
        t.put(m, STEEL, .5 + .42 * np.cos(((t.X - 11) / 105 - .3) * 3.4) - .1)
        t.put(t.r(11, y + 6, 105, 1), STEEL, .1)
    for x in (30, 54, 78):
        t.rr(x, 80, 18, 20, 5); m = t.rr(x, 80, 18, 20, 5); t.put(m, BLACK, .2)
        m = t.rr(x + 2, 82, 14, 16, 4); t.put(m, SICK, .9 - .03 * (t.Y - 80))
    t.pipe_v(2, 60, 124, 12, RUST, .5, (60, 110, 178)); t.pipe_v(112, 80, 104, 12, RUST, .5, (80, 130, 178))
    t.stains(14, 50, 98, 110, "#8a4a2c", 24, length=22)
    a.add("reactor tank", t.done(), solid=3)

    # support pillar that holds the ceiling up
    t = Tile(3, 6, 3)
    t.panel(22, 0, 52, 176, DSTEEL, .42)
    for y in range(0, 176, 44):
        t.put(t.line(26, y + 4, 69, y + 40, 5) | t.line(69, y + 4, 26, y + 40, 5), STEEL, .4)
        t.panel(18, y, 60, 7, STEEL, .5)
    for x in (18, 70): t.panel(x, 0, 8, 176, STEEL, .5)
    t.box(8, 162, 80, 10, 20, CONC, .45)
    m = t.r(8, 172, 80, 8); t.flat(m, "#d8a83c"); t.flat(m & (((t.X + t.Y) % 16) < 8), "#1c1a20")
    a.add("support pillar", t.done(), solid=2)

    # temple / town hall
    t = Tile(7, 7, 6)
    t.panel(20, 70, 184, 150, CONC, .5)
    t.put(t.poly([(6, 72), (112, 14), (218, 72)]), CONC, .62 - .002 * (t.X - 20) , .05)
    t.put(t.poly([(28, 68), (112, 24), (196, 68)]), DSTEEL, .3, .05)
    t.ball(112, 50, 13, 13, SICK, .55); t.glow(112, 50, 24, LIME, .4)
    t.put(t.e(112, 50, 15, 15) & ~t.e(112, 50, 12.5, 12.5), BRASS, .62)
    t.panel(6, 70, 212, 14, CONC, .65)
    for x in (24, 56, 142, 174):
        t.panel(x, 84, 26, 8, CONC, .7)
        t.pipe_v(x + 4, 92, 108, 18, CONC, .5)
        for k in range(3): t.dim(t.r(x + 7 + k * 5, 94, 1, 104), .75)
        t.panel(x, 198, 26, 10, CONC, .6)
    m = t.rr(90, 104, 44, 120, 20) & (t.Y < 208); t.put(m, BRASS, .5)
    m = t.rr(94, 108, 36, 120, 16) & (t.Y < 208); t.put(m, DWOOD, .4); t.put(m & (abs(t.X - 111.5) < 1), BLACK, .1)
    for x in (104, 116): t.ball(x, 164, 2.4, 2.4, BRASS, .6)
    for i in range(3): t.box(12 - i * 4, 206 + i * 6, 200 + i * 8, 3, 3, CONC, .55 - i * .04)
    t.pipe_v(208, 60, 146, 11, RUST, .5, (60, 120)); t.pipe_h(150, 84, 60, 9, RUST, .5, (150, 200))
    a.add("temple front", t.done(), solid=4)

    # -- street props --
    t = Tile(1, 3); t.pipe_v(13, 18, 70, 5, DSTEEL, .5); t.drum(15, 84, 6, 5, DSTEEL, .5)
    t.panel(5, 8, 22, 9, DSTEEL, .5); t.flat(t.r(7, 15, 18, 3), "#fff0b0"); t.done()
    t.glow(16, 18, 15, AMBER, .45); a.add("street lamp", t)
    t = Tile(1, 2); t.box(5, 6, 22, 6, 50, RED, .45); t.panel(8, 16, 12, 26, GLASS, .5)
    for j in range(4):
        for i, c in enumerate((CYAN, PINK, LIME)): t.flat(t.r(9 + i * 4, 18 + j * 6, 2, 4), c)
        t.put(t.r(8, 22 + j * 6, 12, 1), STEEL, .7)
    t.panel(21, 18, 4, 8, STEEL, .6); t.panel(8, 48, 14, 6, BLACK, .3); a.add("vending machine", t.done())
    t = Tile(2, 2); t.box(5, 22, 54, 12, 26, GREEN, .38); t.panel(5, 22, 27, 12, GREEN, .5); t.panel(32, 22, 27, 12, GREEN, .5)
    for x in (13, 26, 39, 52): t.dim(t.r(x, 36, 2, 22), .6)
    t.ball(20, 20, 8, 5, BLACK, .5); t.ball(12, 60, 3, 3, BLACK, .5); t.ball(52, 60, 3, 3, BLACK, .5)
    t.stains(5, 34, 54, 22, "#8a4a2c", 7); a.add("dumpster", t.done())
    a.add("barrel", barrel()); a.add("crate", crate())
    t = Tile(1, 1); t.drum(15, 8, 9, 17, OLIVE, .5); 
    for y in (13, 20): t.put(t.r(6, y, 19, 2), OLIVE, .85 - .03 * (t.X - 6))
    t.flat(t.poly([(15, 13), (20, 21), (10, 21)]), "#ffc85c"); t.flat(t.r(15, 16, 1, 3), "#1a1014"); a.add("oil drum", t.done())
    t = Tile(1, 1); t.ball(11, 21, 8, 7, BLACK, .6); t.ball(21, 23, 7, 6, BLACK, .55); t.put(t.r(10, 11, 3, 4), BLACK, .8); a.add("bin bags", t.done())
    t = Tile(3, 2, 5)
    r = np.random.RandomState(6)
    t.put(t.poly([(4, 60), (22, 30), (44, 14), (70, 26), (92, 60)]), MUD, .35, .2)
    for i in range(38):
        y = r.randint(18, 56); half = 4 + (y - 14) * .85; x = 47 + r.uniform(-half, half) * .95
        rp = [STEEL, RUST, DSTEEL, OLIVE, TEAL][r.randint(5)]
        k = r.randint(3)
        if k == 0: t.panel(int(x) - 4, y - 3, r.randint(6, 13), r.randint(4, 8), rp, .55)
        elif k == 1: t.ball(x, y, r.uniform(3, 5), r.uniform(3, 4), rp, .5)
        else: t.put(t.line(x - 5, y + r.randint(-4, 5), x + 5, y + r.randint(-4, 5), 2.4), rp, .6)
    a.add("scrap heap", t.done())
    t = Tile(3, 2); 
    for x in (0, 46, 92): t.pipe_v(x, 14, 46, 4, STEEL, .55)
    m = t.r(2, 18, 92, 40) & ((((t.X + t.Y) % 6) < 1) | (((t.X - t.Y) % 6) < 1)); t.put(m, STEEL, .5)
    t.pipe_h(0, 15, 96, 3, STEEL, .6); a.add("chain fence", t.done(outline=False))
    t = Tile(4, 3); 
    for x in (22, 98): t.panel(x, 50, 7, 44, DSTEEL, .45)
    t.panel(4, 6, 120, 50, STEEL, .5); t.panel(8, 10, 112, 42, PURPLE, .35, fall=.4)
    t.put(t.e(36, 34, 15, 13), PURPLE, .7); t.put(t.e(36, 31, 9, 9), SKINC, .6); t.flat(t.r(31, 29, 4, 3) | t.r(37, 29, 4, 3), "#1a1014")
    t.drum(84, 26, 11, 16, WHITE, .62, 4); t.put(t.e(84, 26, 8.5, 2.6), DWOOD, .4); t.put(t.e(97, 32, 5, 6) & ~t.e(97, 32, 2.5, 3.5), WHITE, .6)
    for k in (78, 85, 91): t.flat(t.r(k, 13, 1, 4) | t.r(k + 1, 17, 1, 3), "#ffffff", .7)
    a.add("billboard", t.done())
    t = Tile(5, 3, 4); t.box(2, 20, 156, 16, 52, TEAL, .42); t.put(t.r(2, 60, 156, 6), BRASS, .6)
    for i in range(4): t.window(12 + i * 26, 40, 20, 18, STEEL, GLASS, AMBER, cross=False)
    t.panel(118, 38, 26, 48, STEEL, .5); t.panel(120, 40, 11, 44, TEAL, .5); t.panel(132, 40, 10, 44, TEAL, .5)
    for x in (22, 50, 104, 140): t.ball(x, 89, 6, 5, BLACK, .5)
    t.stains(2, 38, 156, 44, "#8a4a2c", 16, length=14); a.add("train car", t.done(), solid=2)
    t = Tile(1, 3)
    for y in range(4, 94, 8): t.put(t.r(7, y, 18, 3), STEEL, .6); t.put(t.r(7, y + 2, 18, 1), STEEL, .15)
    t.pipe_v(5, 0, 96, 4, STEEL, .5); t.pipe_v(24, 0, 96, 4, STEEL, .5); a.add("steel ladder", t, flag=0x20)
    t = Tile(3, 2)
    for i in range(8): t.panel(4, i * 8, 88, 8, STEEL, .62 - i * .035)
    t.panel(0, 0, 6, 64, DSTEEL, .5); t.panel(90, 0, 6, 64, DSTEEL, .5); a.add("steel stairs", t, walk=True)
    for word, ink, n in (("BAR", PINK, "neon sign bar"), ("INN", LIME, "neon sign inn")):
        t = Tile(1, 2); t.panel(6, 4, 20, 54, BLACK, .3)
        for i, c in enumerate(word): t.text(c, 16 - len(FONTW(c)) // 2, 11 + i * 15, ink)
        t.done(); t.glow(16, 30, 26, ink, .22); a.add(n, t, solid=0)
    for i, n in enumerate(("poop small", "poop", "poop heap")): a.add(n, poop(i))
    t = Tile(1, 2); t.pipe_v(14, 26, 34, 4, STEEL, .5); t.put(t.e(16, 16, 13, 13), WHITE, .8); t.put(t.e(16, 16, 13, 13) & ~t.e(16, 16, 10, 10), RED, .55)
    for cx, cy, rx, ry in ((16, 20, 6, 2.6), (16, 16, 4, 2.4), (16, 12, 2, 2.2)): t.ball(cx, cy, rx, ry, POOP, .5)
    t.put(t.line(8, 8, 24, 24, 2.6), RED, .55); a.add("no poop sign", t.done())

    # -- interiors --
    t = Tile(3, 2); t.planks_h(0, 14, 96, 14, WOOD, 7, .62); t.panel(0, 28, 96, 32, DWOOD, .42)
    for x in range(4, 96, 23): t.panel(x, 33, 19, 21, DWOOD, .35)
    t.put(t.r(0, 27, 96, 2), BRASS, .7); t.put(t.r(0, 56, 96, 2), BRASS, .5); a.add("bar counter", t, flag=0x8F)
    t = Tile(3, 2); t.panel(0, 2, 96, 60, DWOOD, .32)
    for j in range(2):
        t.flat(t.r(4, 8 + j * 26, 88, 19), "#120c18"); t.put(t.r(2, 27 + j * 26, 92, 4), WOOD, .6)
        for i in range(10):
            rp = [GREEN, RED, BRASS, BLUE, PURPLE, GLASS][(i * 5 + j) % 6]; x = 7 + i * 8.6
            t.panel(int(x), 15 + j * 26, 5, 12, rp, .5); t.put(t.r(int(x) + 1, 10 + j * 26, 3, 5), rp, .6)
    a.add("bottle shelf", t, solid=2)
    t = Tile(1, 1); t.pipe_v(14, 14, 12, 4, STEEL, .5); t.drum(16, 26, 6, 1, STEEL, .5); t.drum(16, 12, 8, 3, RED, .5); a.add("bar stool", t.done(), solid=0)
    t = Tile(2, 2); t.drum(32, 26, 24, 5, DWOOD, .5, 12, WOOD); t.pipe_v(29, 42, 12, 7, DSTEEL, .5)
    t.drum(24, 20, 3, 6, GLASS, .6); t.drum(40, 24, 3.4, 4, BRASS, .6); a.add("round table", t.done())
    t = Tile(3, 2); t.box(4, 12, 88, 8, 24, RED, .42); t.box(4, 34, 88, 14, 12, RED, .46)
    for x in (33, 62): t.dim(t.r(x, 14, 1, 34), .55)
    t.box(0, 26, 10, 6, 30, RED, .4); t.box(86, 26, 10, 6, 30, RED, .4); a.add("couch", t.done())
    t = Tile(1, 2); t.box(3, 6, 26, 10, 50, STEEL, .4); t.box(5, 9, 22, 10, 2, WHITE, .6); t.panel(3, 24, 26, 34, OLIVE, .5); t.panel(3, 24, 26, 6, OLIVE, .7); a.add("cot", t.done())
    t = Tile(3, 3, 2); t.box(2, 50, 92, 14, 28, DSTEEL, .42)
    for i, (x, w, c) in enumerate(((8, 36, CYAN), (50, 40, LIME))):
        t.panel(x, 14, w, 34, BLACK, .4); t.flat(t.r(x + 3, 17, w - 6, 26), "#0a1828")
        for k in range(6): t.flat(t.r(x + 5, 20 + k * 4, 6 + (k * 7 + i * 5) % (w - 14), 1), c)
    for x in range(12, 84, 5): t.put(t.r(x, 55, 3, 2) | t.r(x, 59, 3, 2), STEEL, .7)
    for i in range(6): t.flat(t.r(10 + i * 14, 72, 3, 3), [LIME, AMBER, PINK][i % 3])
    t.done(); t.glow(26, 32, 24, CYAN, .15); a.add("control console", t)
    t = Tile(2, 2); t.box(3, 20, 58, 10, 30, STEEL, .5); t.put(t.e(17, 25, 8, 3) | t.e(46, 25, 8, 3), BLACK, .2); t.panel(8, 36, 22, 18, BLACK, .3); t.panel(36, 36, 20, 18, STEEL, .4)
    t.drum(17, 16, 9, 8, DSTEEL, .5); a.add("stove", t.done())
    t = Tile(3, 2, 7); t.planks_h(3, 5, 90, 54, PURPLE, 6, .4, joints=False); t.put(t.r(3, 5, 90, 54) & ~t.r(7, 9, 82, 46), BRASS, .5)
    t.stains(8, 10, 80, 40, "#1a0c38", 10); a.add("worn rug", t, walk=True)

    def demo(Demo):
        d = Demo(a, 28, 20)
        d.terrain("Packed dirt", [(0, 0, 28, 20)])
        d.terrain("Road", [(0, 13, 28, 4)]); d.fill("road line", 0, 14, 28, 1, "Ground2")
        for x in range(1, 28, 2): d.layers["Ground2"].pop((x, 14), None)
        d.terrain("Steel deck", [(0, 0, 28, 3), (18, 3, 10, 6)]); d.fill("tread deck", 19, 4, 3, 3); 
        d.wall("plate wall", 0, 0, 28)
        d.terrain("Toxic puddle", [(1, 18, 6, 2), (3, 17, 3, 2)], "Ground2")
        d.put("tenement", 0, 5, "Ground2"); d.put("neon bar", 4, 7, "Ground2"); d.put("item shop", 9, 7, "Ground2"); d.put("reactor tank", 22, 2, "Ground2"); d.put("shack rust", 14, 8, "Ground2")
        d.put("main pipe", 14, 2, "Ground2"); d.put("main pipe", 17, 2, "Ground2"); d.put("support pillar", 19, 7)
        d.put("street lamp", 9, 10); d.put("vending machine", 18, 10); d.put("dumpster", 23, 9); d.put("scrap heap", 24, 16)
        d.put("billboard", 13, 16); d.put("chain fence", 18, 17); d.put("chain fence", 21, 17); d.put("barrel", 25, 11); d.put("barrel", 26, 11); d.put("oil drum", 25, 12)
        d.put("poop heap", 10, 15); d.put("poop", 8, 13); d.put("poop small", 16, 13); d.put("no poop sign", 12, 14); d.put("bin bags", 21, 12)
        d.fill("manhole", 5, 14, 1, 1, "Ground2"); d.put("litter", 19, 15, "Ground2"); d.put("cracks", 22, 14, "Ground2"); d.put("cracks", 3, 12, "Ground2")
        d.person("$Cracen", 13, 14); d.person("$Crono", 14, 14)
        return d
    return a, demo


def FONTW(c):
    from tilekit import FONT
    return FONT[c].split()[0]
