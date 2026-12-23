"""The hill town and the professor's lab: sunny small-town streets, shop fronts, an arcade, a police
station, and a laboratory with a tree in it."""
import numpy as np
from tilekit import Tile, ramp, noise, T
from common import *

LAWN = ramp("#1c5038", "#58a840", "#c0e868")
PAVE = ramp("#54505c", "#b0a8a4", "#f0e8d8")
ROADC = ramp("#24242e", "#54545e", "#8c8c90")
DIRT = ramp("#54341c", "#c08c50", "#f0d090")
BRK = ramp("#40141c", "#b04c38", "#f0a070")
CREAM = ramp("#6c5048", "#e0c898", "#fffae0")
SKYB = ramp("#1c3870", "#58a0d8", "#d0f4ff")
YEL = ramp("#5c3008", "#e8b028", "#fff8a0")
PINKR = ramp("#58183c", "#e06890", "#ffd0d8")
LEAF = ramp("#0c3428", "#2c8840", "#a0dc50")
SEA = ramp("#103868", "#3484c8", "#c0f4ff")


def tree(t, cx, cy, r, base, rp=LEAF, seed=1):
    t.pipe_v(int(cx - 5), int(cy + r * .5), int(base - cy - r * .5), 10, WOOD, .45)
    t.put(t.poly([(cx - 9, base), (cx - 4, base - 9), (cx + 5, base - 9), (cx + 10, base)]), WOOD, .42)
    rs = np.random.RandomState(seed)
    t.ball(cx, cy, r * .82, r * .74, rp, .22)
    pts = [(rs.uniform(0, 6.28), rs.uniform(.55, .76)) for _ in range(5)] + [(k / 13 * 6.28, rs.uniform(.66, .78)) for k in range(13)]
    pts += [(rs.uniform(0, 6.28), rs.uniform(.05, .6)) for _ in range(20)]
    for an, q in sorted(pts, key=lambda p: -np.sin(p[0]) * p[1]):   # low clumps first, sunlit top ones last
        x, y = cx + r * q * np.cos(an), cy + r * .88 * q * np.sin(an)
        t.ball(x, y, r * .27, r * .22, rp, .46 - .2 * (x - cx) / r - .24 * (y - cy) / r, .1)


def build(Area):
    a = Area("suburb", "Hill town")
    a.terrain("Lawn", ground(LAWN, 31, .5, 0, 16))
    a.terrain("Pavement", tex(lambda t: [t.panel(i * 16, j * 16, 16, 16, PAVE, .52, .04, fall=0) for i in range(2) for j in range(2)]), bands=((2, "#f0e8d8", .8), (4, "#7c7478", .8)), radius=4)
    a.terrain("Road", tex(lambda t: t.put(t.r(0, 0, 32, 32), ROADC, .45 + .03 * noise(32, 32, 3, 4) + .04 * noise(32, 32, 4))), bands=((3, "#d8d0c4", 1), (5, "#24242e", .55)), radius=8)
    a.terrain("Dirt path", ground(DIRT, 33, .5, 7), cut=2, wob=1.8, radius=10, bands=((1.5, "#54341c", .6), (3, "#54341c", .2)))
    a.terrain("Pond", liquid(SEA, 6), cut=1, wob=1.2, radius=12, bands=((2, "#f0d090", 1), (4, "#8c6c40", .9), (5, "#e8fcff", .8)), solid=True)
    a.terrain("Lab floor", tex(lambda t: t.panel(0, 0, 32, 32, WHITE, .58, .02, fall=0)), bands=((2, "#7c94a8", .9), (3, "#ffffff", .8)), radius=3)

    def fl(name, fn, **k):
        t = Tile(1, 1, len(a.objects) + 1); fn(t); a.add(name, t, walk=True, **k)
    fl("road line", lambda t: t.flat(t.r(4, 14, 24, 4), "#fff0a0"))
    fl("crossing", lambda t: [t.flat(t.r(4 + i * 16, 0, 8, 32), "#f4f0e8", .92) for i in range(2)])
    def flowers(t, cs):
        r = np.random.RandomState(9)
        for i in range(8):
            x, y = 4 + (i % 4) * 7 + r.randint(3), 7 + (i // 4) * 13 + r.randint(5); t.put(t.r(x, y + 1, 1, 5), LEAF, .4); t.flat(t.r(x - 1, y - 1, 3, 3), cs[i % len(cs)]); t.flat(t.r(x, y, 1, 1), "#fff8a0")
    fl("flowers warm", lambda t: flowers(t, ("#ff6858", "#ffb040"))); fl("flowers cool", lambda t: flowers(t, ("#ff90c8", "#ffffff", "#a890ff")))
    fl("arcade carpet", lambda t: (t.put(t.r(0, 0, 32, 32), PURPLE, .2), [t.flat(q, c) for q, c in ((t.line(3, 6, 10, 10, 2), "#ff5cb0"), (t.e(22, 8, 4, 4) & ~t.e(22, 8, 2, 2), "#5cf0ff"), (t.poly([(8, 20), (14, 28), (3, 28)]), "#ffc85c"), (t.line(20, 24, 28, 20, 2), "#a0ff70"))]))

    def front(t, x, y, w, h, wall, L=.5):
        t.bricks(x, y, w, h, wall, 8, 5, L, .05, .22, 4)
    def shop(word, wall, trim, ink, deco, seed, cw=6):
        W = cw * 32; t = Tile(cw, 5, seed); front(t, 6, 48, W - 12, 110, wall); t.box(2, 18, W - 4, 26, 8, trim, .5); t.panel(0, 14, W, 6, trim, .7)
        t.panel(16, 46, W - 32, 24, trim, .42); bigtext(t, word, W / 2, 53, ink)
        x0 = W // 2 - 20; t.panel(x0 - 3, 96, 46, 62, STEEL, .55)
        for x in (x0, x0 + 21): t.put(t.r(x, 100, 19, 58), GLASS, .7 - .006 * (t.Y - 100)); t.put(t.r(x, 100, 19, 58) & (abs(t.X + t.Y - x - 126) < 3), WHITE, .9, alpha=.6); t.panel(x + (15 if x == x0 else 1), 126, 3, 10, BRASS, .6)
        for x in (14, W - 14 - 46): t.window(x, 96, 46, 44, WHITE, GLASS, None, cross=False); deco(t, x + 4, 100)
        m = t.poly([(12, 78), (W - 12, 78), (W - 4, 92), (4, 92)]); t.put(m, trim, np.where((t.X // 10) % 2 == 0, .62, .3) - .01 * (t.Y - 78)); t.put(m & ((t.X // 10) % 2 == 1), WHITE, .72); t.dim(t.r(8, 92, W - 16, 4), .7)
        t.panel(6, 152, W - 12, 6, CONC, .5); return t
    def cabs(t, x, y):
        for i, c in enumerate(("#ff5cb0", "#5cf0ff", "#a0ff70")): t.put(t.r(x + 1 + i * 13, y + 8, 10, 28), NAVYC, .4); t.flat(t.r(x + 3 + i * 13, y + 12, 6, 6), c)
    def bottles(t, x, y):
        for j in range(2):
            t.put(t.r(x, y + 16 + j * 16, 38, 2), WOOD, .6)
            for i in range(6): t.put(t.r(x + 2 + i * 6, y + 8 + j * 16, 4, 8), [RED, WHITE, GREEN, BLUE, YEL][(i + j) % 5], .55)
    def buns(t, x, y):
        for j in range(2):
            t.put(t.r(x, y + 16 + j * 16, 38, 2), WOOD, .6); [t.ball(x + 6 + i * 12, y + 13 + j * 16, 5, 3.6, DIRT, .5) for i in range(3)]
    a.add("arcade", shop("ARCADE", PURPLE, PINKR, "#ffffff", cabs, 1).done(), solid=3)
    a.add("drugstore", shop("DRUGSTORE", CREAM, GREEN, "#ffffff", bottles, 2).done(), solid=3)
    a.add("bakery", shop("BREAD", BRK, PINKR, "#ffffff", buns, 3).done(), solid=3)
    t = Tile(7, 6, 4); front(t, 6, 62, 212, 126, SKYB, .52); t.box(2, 24, 220, 32, 10, CONC, .5); t.panel(58, 58, 108, 24, BLUE, .4); bigtext(t, "POLICE", 112, 65, "#ffffff")
    t.panel(84, 104, 56, 84, CONC, .6)
    for x in (88, 113): t.panel(x, 110, 23, 78, BLUE, .45); t.put(t.r(x + 3, 114, 17, 26), GLASS, .7)
    for x in (18, 50, 148, 182): t.window(x, 104, 26, 32, WHITE, GLASS)
    for x in (76, 146): t.ball(x, 96, 5, 6, SKYB, .75); t.panel(x - 2, 102, 5, 4, BLACK, .5)
    t.ball(112, 44, 9, 9, YEL, .6); t.box(104, 12, 16, 4, 8, DSTEEL, .5); t.ball(108, 10, 4, 4, RED, .7); t.ball(116, 10, 4, 4, BLUE, .7); t.panel(6, 182, 212, 6, CONC, .5); a.add("police station", t.done(), solid=3)

    def house(roof, wall, seed):
        t = Tile(5, 5, seed); t.panel(12, 74, 136, 82, wall, .58, .02)
        for y in range(80, 152, 6): t.put(t.r(13, y, 134, 1), wall, .4)
        m = t.poly([(0, 82), (22, 18), (138, 18), (160, 82)]); S = .52 - .002 * (t.Y - 18); S = np.where((t.Y - 18) % 8 == 7, .22, S); S = np.where(((t.X + ((t.Y - 18) // 8 % 2) * 6) % 12 == 0) & ((t.Y - 18) % 8 < 7), .3, S); t.put(m, roof, S, .05); t.put(t.r(22, 18, 116, 2), roof, .85); t.dim(t.r(12, 82, 136, 5), .65)
        t.box(108, 4, 16, 5, 24, BRK, .5); door(t, 66, 108, 26, 48, roof, WHITE); t.put(t.r(72, 114, 14, 9), GLASS, .7); t.put(t.r(78, 114, 2, 9), roof, .5)
        for x in (22, 108): t.window(x, 100, 30, 28, WHITE, GLASS); t.box(x - 1, 128, 32, 3, 5, WOOD, .5); [t.flat(t.r(x + 2 + i * 6, 125, 3, 3), ("#ff6858", "#ffd050")[i % 2]) for i in range(5)]
        t.panel(58, 152, 42, 6, CONC, .6); return t.done()
    a.add("house red", house(RED, CREAM, 5), solid=3); a.add("house blue", house(BLUE, WHITE, 6), solid=3); a.add("house green", house(GREEN, PINKR, 7), solid=3)
    t = Tile(5, 6, 8); t.box(6, 60, 148, 24, 104, WHITE, .5); t.put(t.e(80, 62, 46, 40) & (t.Y < 72), WHITE, .72 - .005 * (t.X - 34)); t.put(t.poly([(74, 22), (86, 22), (96, 66), (64, 66)]), NAVYC, .2); t.put(t.line(80, 50, 104, 20, 8), STEEL, .6); t.put(t.line(80, 50, 104, 20, 3), STEEL, .85)
    for x in (18, 108): t.window(x, 102, 34, 30, STEEL, GLASS, "#a8f0c0")
    t.panel(60, 112, 40, 76, STEEL, .5); t.panel(63, 116, 16, 72, STEEL, .65); t.panel(81, 116, 16, 72, STEEL, .62); t.panel(6, 90, 148, 5, GREEN, .5); t.ball(80, 100, 7, 7, LEAF, .6); t.panel(6, 182, 148, 6, CONC, .5); a.add("laboratory", t.done(), solid=3)

    t = Tile(3, 4); tree(t, 47, 46, 42, 124, seed=2); a.add("big tree", t.done())
    t = Tile(2, 3); tree(t, 31, 34, 28, 92, seed=3); a.add("tree", t.done())
    t = Tile(2, 3); t.pipe_v(27, 72, 20, 9, WOOD, .45)
    for k in range(4): y = 80 - k * 18; w = 28 - k * 5; t.put(t.poly([(32 - w, y), (32, y - 30), (32 + w, y)]) | t.e(32, y - 1, w, 4), LEAF, .5 - (t.X - 32) / w * .22 - .1 * np.sin(t.X * 1.3), .1)
    a.add("pine", t.done())
    t = Tile(1, 1); t.ball(16, 19, 13, 10, LEAF, .5, .1); a.add("bush", t.done())
    t = Tile(3, 1); t.box(0, 4, 96, 10, 16, LEAF, .45, .2); a.add("hedge", t.done(outline=False))
    t = Tile(3, 1); 
    for x in range(2, 96, 8): t.panel(x, 8, 5, 21, WHITE, .7); t.put(t.poly([(x, 8), (x + 2.5, 3), (x + 5, 8)]), WHITE, .85)
    for y in (13, 22): t.put(t.r(0, y, 96, 3), WHITE, .5)
    a.add("picket fence", t.done())
    t = Tile(1, 2); t.pipe_v(14, 36, 24, 4, WOOD, .5); t.box(5, 22, 21, 6, 12, BLUE, .5); t.panel(24, 18, 3, 9, RED, .6); a.add("mailbox", t.done())
    t = Tile(1, 1); t.pipe_v(11, 10, 17, 10, RED, .5); t.ball(16, 9, 6, 5, RED, .6); t.ball(8, 17, 3, 3, RED, .6); t.ball(24, 17, 3, 3, RED, .5); t.panel(8, 25, 16, 4, RED, .5); a.add("hydrant", t.done())
    t = Tile(2, 1); t.planks_h(4, 4, 56, 9, WOOD, 4, .6); t.planks_h(3, 15, 58, 6, WOOD, 3, .5); t.panel(8, 21, 4, 9, BLACK, .5); t.panel(52, 21, 4, 9, BLACK, .5); a.add("bench", t.done())
    t = Tile(1, 3); t.box(3, 8, 26, 6, 80, RED, .5); t.put(t.r(7, 24, 18, 44), GLASS, .6); t.panel(7, 45, 18, 2, RED, .6); t.panel(15, 24, 2, 44, RED, .6); t.panel(6, 15, 20, 7, WHITE, .8); t.panel(12, 50, 8, 12, BLACK, .5); a.add("phone booth", t.done())
    t = Tile(1, 3); t.pipe_v(14, 36, 54, 5, DSTEEL, .5); t.box(8, 4, 17, 4, 32, BLACK, .5); [t.ball(16, 13 + i * 9, 3.6, 3.6, rp, .65) for i, rp in enumerate((RED, YEL, GREEN))]; a.add("traffic light", t.done())
    t = Tile(1, 3); t.pipe_v(14, 26, 62, 4, DSTEEL, .5); t.drum(16, 87, 6, 4, DSTEEL, .5); t.ball(16, 16, 9, 10, YEL, .75); t.panel(9, 25, 14, 4, DSTEEL, .5); t.done(); t.glow(16, 16, 15, "#fff0a0", .2); a.add("street lamp", t)
    def car(rp):
        t = Tile(3, 2); t.put(t.rr(3, 28, 90, 24, 8), rp, .5 - .012 * (t.Y - 34), .02); t.put(t.poly([(18, 30), (28, 10), (66, 10), (80, 30)]), rp, .65); t.put(t.poly([(23, 29), (31, 14), (45, 14), (45, 29)]) | t.poly([(49, 29), (49, 14), (64, 14), (74, 29)]), GLASS, .6)
        for x in (24, 72): t.ball(x, 52, 9, 8, BLACK, .5); t.ball(x, 52, 4, 4, STEEL, .6)
        t.flat(t.r(4, 34, 4, 5), "#fff4a0"); t.flat(t.r(88, 34, 4, 5), "#ff5040"); t.panel(48, 34, 6, 2, WHITE, .7); return t.done()
    a.add("car blue", car(BLUE)); a.add("car yellow", car(YEL))
    t = Tile(2, 1); 
    for x in (13, 50): t.put(t.e(x, 21, 9, 9) & ~t.e(x, 21, 7, 7), BLACK, .4)
    t.put(t.line(13, 21, 24, 9, 2.4) | t.line(24, 9, 43, 10, 2.4) | t.line(43, 10, 32, 21, 2.4) | t.line(32, 21, 13, 21, 2) | t.line(24, 9, 32, 21, 2) | t.line(50, 21, 42, 6, 2.4), RED, .6); t.put(t.r(20, 5, 9, 3) | t.r(38, 4, 8, 2), BLACK, .5); a.add("bicycle", t.done())
    t = Tile(1, 1); t.drum(15, 8, 9, 18, STEEL, .5); t.put(t.e(15, 7, 9, 4), STEEL, .7); a.add("trash can", t.done()); a.add("barrel", barrel()); a.add("crate", crate())
    t = Tile(3, 5, 4); 
    for x1, x2 in ((22, 8), (74, 88), (48, 48)): t.put(t.line(x1, 70, x2, 154, 5), STEEL, .5)
    t.put(t.line(16, 110, 80, 134, 2) | t.line(80, 110, 16, 134, 2), STEEL, .6); t.drum(48, 30, 40, 40, SKYB, .5, 9); t.put(t.poly([(6, 30), (48, 2), (90, 30)]) | t.e(48, 30, 42, 9), RED, .55 - .005 * (t.X - 48)); t.put(t.e(48, 54, 9, 9), YEL, .7); a.add("water tower", t.done())
    # arcade / drugstore / police / lab interiors
    def cab(rp, sc):
        t = Tile(1, 2); t.box(4, 8, 24, 6, 48, rp, .45); t.flat(t.r(6, 9, 20, 5), sc); t.panel(6, 18, 20, 17, BLACK, .3); t.flat(t.r(8, 20, 16, 13), "#141030")
        for i in range(5): t.flat(t.r(9 + (i * 5) % 13, 21 + (i * 3) % 10, 3, 2), sc)
        t.panel(4, 36, 24, 7, rp, .75); t.put(t.r(9, 34, 2, 5), BLACK, .6); t.flat(t.r(8, 32, 4, 3), "#ff4040"); t.flat(t.r(17, 38, 2, 2), "#ffe060"); t.flat(t.r(21, 38, 2, 2), "#60e0ff"); t.panel(12, 47, 8, 7, BLACK, .4); return t.done()
    for n, rp, c in (("arcade cabinet red", RED, "#ffe060"), ("arcade cabinet blue", BLUE, "#5cf0ff"), ("arcade cabinet purple", PURPLE, "#ff70c0")): a.add(n, cab(rp, c))
    t = Tile(2, 2); t.box(4, 4, 56, 7, 49, PINKR, .5); t.put(t.r(8, 14, 48, 26), GLASS, .75); [t.ball(13 + (i * 11) % 40, 36 - (i % 3) * 3, 5, 4, [YEL, BLUE, RED, GREEN, WHITE][i % 5], .6) for i in range(9)]; t.pipe_v(34, 12, 11, 2, STEEL, .5); t.put(t.line(35, 23, 30, 29, 2) | t.line(35, 23, 40, 29, 2), STEEL, .7); t.panel(8, 44, 20, 12, BLACK, .3); t.flat(t.r(44, 46, 4, 4), "#ff4040"); a.add("claw machine", t.done())
    t = Tile(3, 2); t.box(3, 14, 90, 30, 14, BLUE, .5); t.put(t.r(8, 18, 80, 22), WHITE, .75); t.put(t.r(47, 18, 2, 22), RED, .5); t.put(t.e(48, 29, 7, 6) & ~t.e(48, 29, 5, 4), RED, .5); t.ball(18, 28, 4, 3, RED, .6); t.ball(77, 31, 4, 3, GREEN, .6); a.add("air hockey", t.done())
    def shelf(seed):
        t = Tile(3, 2, seed); t.box(2, 2, 92, 6, 54, WHITE, .45); r = np.random.RandomState(seed)
        for j in range(3):
            t.flat(t.r(5, 11 + j * 17, 86, 13), "#54587a"); t.put(t.r(3, 24 + j * 17, 90, 3), WHITE, .75); x = 6
            while x < 86: w = r.randint(4, 8); h = r.randint(7, 12); t.panel(x, 24 + j * 17 - h, w, h, [RED, WHITE, GREEN, BLUE, YEL, PINKR][r.randint(6)], .55, 0); x += w + 1
        return t
    a.add("shop shelf", shelf(3).done()); a.add("shop shelf B", shelf(8).done())
    t = Tile(2, 2); t.box(4, 2, 56, 6, 52, STEEL, .5); [(t.put(t.r(x, 12, 24, 44), GLASS, .55), [t.put(t.r(x + 2 + i * 5, 17 + j * 13, 3, 8), [RED, GREEN, YEL, BLUE][(i + j) % 4], .6) for i in range(4) for j in range(3)], t.put(t.r(x, 12, 24, 44) & (abs(t.X + t.Y - x - 40) < 3), WHITE, .9, alpha=.5)) for x in (7, 33)]; a.add("drinks fridge", t.done())
    t = Tile(3, 2); t.box(0, 16, 96, 14, 30, CREAM, .5); t.put(t.r(0, 31, 96, 3), GREEN, .5); t.box(58, 6, 22, 6, 12, STEEL, .5); t.flat(t.r(61, 13, 12, 3), "#a0ff70"); a.add("shop counter", t, flag=0x8F)
    t = Tile(3, 3); t.panel(0, 2, 96, 6, STEEL, .6); t.panel(0, 86, 96, 7, STEEL, .5); [t.pipe_v(x, 6, 82, 5, STEEL, .5) for x in range(2, 94, 10)]; t.panel(0, 44, 96, 5, STEEL, .6); a.add("cell bars", t.done(outline=False))
    t = Tile(2, 3, 3); t.drum(32, 84, 27, 6, STEEL, .5); t.put(t.r(7, 16, 50, 68), GLASS, .6, alpha=.45); tree(t, 32, 40, 17, 80, seed=4); t.put(t.r(7, 16, 4, 66) | t.r(50, 16, 2, 66), WHITE, .9, alpha=.6); t.drum(32, 14, 27, 5, STEEL, .5); a.add("tree in a tank", t.done())
    t = Tile(3, 2); t.box(2, 22, 92, 12, 24, WHITE, .5); t.panel(6, 38, 26, 16, WHITE, .4); [(t.put(t.poly([(x - 2, 10), (x + 2, 10), (x + 7, 26), (x - 7, 26)]), GLASS, .75), t.put(t.poly([(x - 4, 19), (x + 4, 19), (x + 7, 26), (x - 7, 26)]), rp, .6)) for x, rp in ((16, GREEN), (34, PINKR), (52, YEL))]; t.panel(68, 6, 20, 19, STEEL, .5); t.flat(t.r(70, 8, 16, 13), "#103828"); t.flat(t.r(72, 11, 9, 1) | t.r(72, 14, 12, 1), "#a0ff70"); a.add("lab bench", t.done())
    t = Tile(2, 2); t.panel(3, 2, 58, 58, WOOD, .45); r = np.random.RandomState(5)
    for j in range(3):
        t.flat(t.r(6, 6 + j * 18, 52, 14), "#2a1410"); x = 7
        while x < 54: w = r.randint(3, 6); h = r.randint(9, 14); t.panel(x, 20 + j * 18 - h, w, h, [RED, GREEN, BLUE, BRASS, PURPLE][r.randint(5)], .5, 0); x += w
        t.put(t.r(4, 20 + j * 18, 56, 3), WOOD, .65)
    a.add("bookcase", t.done(), solid=2)

    def demo(Demo):
        d = Demo(a, 30, 21)
        d.terrain("Lawn", [(0, 0, 30, 21)]); d.terrain("Pavement", [(0, 9, 30, 6)]); d.terrain("Road", [(0, 10, 30, 4)], "Ground2"); [d.put("road line", x, 12, "Upper") for x in range(0, 30, 2) if x not in (12, 14)]; d.fill("crossing", 12, 10, 3, 4, "Upper")
        d.terrain("Dirt path", [(21, 15, 2, 6), (14, 18, 8, 2)], "Ground2"); d.terrain("Pond", [(24, 17, 6, 4)], "Ground2"); d.terrain("Pavement", [(0, 8, 30, 2)])
        d.put("arcade", 0, 4, "Ground2"); d.put("drugstore", 6, 4, "Ground2"); d.put("police station", 12, 3, "Ground2"); d.put("house red", 20, 4, "Ground2"); d.put("laboratory", 25, 3, "Ground2")
        for i, x in enumerate((0, 3, 9, 18)): d.put("big tree" if i % 2 else "tree", x, 0)
        d.put("pine", 6, 1); d.put("pine", 21, 1)
        d.put("house blue", 1, 15, "Ground2"); d.put("bakery", 8, 15, "Ground2"); d.put("car yellow", 3, 11); d.put("car blue", 22, 11); d.put("street lamp", 5, 7); d.put("street lamp", 19, 7); d.put("phone booth", 12, 7); d.put("traffic light", 11, 7); d.put("mailbox", 7, 8); d.put("hydrant", 10, 14); d.put("trash can", 16, 9); d.put("bench", 15, 15); d.put("bicycle", 17, 14)
        d.put("picket fence", 14, 20); d.put("picket fence", 17, 20); d.put("tree", 19, 15); d.put("bush", 6, 19); d.put("bush", 0, 19); d.put("barrel", 14, 16); d.put("barrel", 14, 17); d.put("flowers warm", 16, 17, "Ground2"); d.put("flowers cool", 17, 17, "Ground2"); d.put("tree", 26, 14); d.put("flowers cool", 23, 15, "Ground2")
        d.person("$Cracen", 13, 12); d.person("$Crono", 14, 12)
        return d
    return a, demo


NAVYC = ramp("#080814", "#22223c", "#5c5c88")
