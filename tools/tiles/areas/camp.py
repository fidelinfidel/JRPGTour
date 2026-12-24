"""The party's camp: a clearing in the woods with a fire, a tent and logs to sit on."""
import numpy as np
from tilekit import Tile, ramp, noise, beat
from common import *

GRASS = ramp("#173c34", "#3f8040", "#9ccc5c")
DIRT = ramp("#4a2e1c", "#a87846", "#e4c084")
LEAF = ramp("#0a2c2a", "#27703c", "#8cc850")
PINE = ramp("#08242a", "#1f5c40", "#6cac58")
CANVAS = ramp("#54301c", "#cc9450", "#fff0bc")
CLOTH = ramp("#30102c", "#a83c50", "#ffa888")
ROCK = ramp("#262834", "#747884", "#d0d0cc")
IRON = ramp("#08080e", "#30303c", "#80889c")
YEL = ramp("#5c3008", "#e8b028", "#fff8a0")


def firelight(t, cx, cy):
    """Warm light on the ground; the same wherever it is drawn, so tiles of it join up."""
    t.glow(cx, cy, 78 + 3 * beat(), "#ffb050", .22)


def pine(t, cx, base, h, w, rp=PINE):
    t.pipe_v(int(cx - 4), int(base - h * .22), int(h * .22), 8, WOOD, .4)
    n = 5
    for k in range(n):
        y = base - h * .16 - k * h * .165
        hw = w * (1 - k * .17)
        m = t.poly([(cx - hw, y), (cx, y - h * .3), (cx + hw, y)]) | t.e(cx, y - 1, hw, 3 + 2 * (1 - k / n))
        m &= ~((t.Y > y - 1) & (np.sin(t.X * 1.1 + k) > .2))         # ragged branch tips
        t.put(m, rp, .52 - (t.X - cx) / w * .24 - .05 * np.sin(t.X * 1.3) - .016 * (t.Y - y + h * .3) + .04 * k, .1)


def log(t, x, y, w, L=.5):
    t.put(t.rr(x, y, w, 13, 5), WOOD, L + .4 * np.cos(((t.Y - y) / 13 - .25) * 3.4) - .16, .12)
    for k in range(3):
        t.put(t.r(x + 6 + k * (w - 16) // 3, y + 3 + k * 3, (w - 16) // 4, 1), WOOD, .18)
    t.put(t.e(x + w - 5, y + 6, 4.6, 6.3), WOOD, .8)
    t.put(t.e(x + w - 5, y + 6, 3, 4.2) & ~t.e(x + w - 5, y + 6, 1.8, 2.8), WOOD, .5)


def build(Area):
    a = Area("camp", "Camp")
    a.terrain("Grass", ground(GRASS, 71, .5, 0, 15))
    a.terrain("Trodden dirt", ground(DIRT, 73, .5, 6), cut=2, wob=2, radius=12,
              bands=((1.5, "#4a2e1c", .55), (3.5, "#4a2e1c", .2)))

    def fl(name, fn, cw=1, ch=1):
        t = Tile(cw, ch, len(a.objects) + 1)
        fn(t)
        a.add(name, t, walk=True)

    def tuft(t, pts):
        for x, y in pts:
            for i, h in ((-3, 4), (-1, 7), (1, 8), (3, 5)):
                t.put(t.line(x, y, x + i, y - h, 1.2), GRASS, .75 if i > 0 else .4)
    fl("grass tufts", lambda t: tuft(t, ((9, 14), (22, 25))))

    def flowers(t):
        for i, (x, y) in enumerate(((6, 9), (15, 13), (25, 8), (10, 23), (22, 24))):
            t.put(t.r(x, y + 1, 1, 5), LEAF, .4)
            t.flat(t.r(x - 1, y - 1, 3, 3), ("#ffffff", "#ffd860", "#d8a0ff")[i % 3])
            t.flat(t.r(x, y, 1, 1), "#ff9838")
    fl("wild flowers", flowers)
    fl("pebbles", lambda t: [t.ball(x, y, r, r * .7, ROCK, .55) for x, y, r in ((8, 12, 3), (20, 9, 2), (24, 22, 3.4), (13, 25, 2))])
    fl("fire glow", lambda t: firelight(t, 95, 95), 6, 6)

    def catbed(t):
        t.ball(15.5, 19, 14, 10, CLOTH, .45)
        t.put(t.e(15.5, 18, 10, 6.5), WHITE, .3 + .02 * (t.Y - 10), .1)
        t.put(t.e(15.5, 20, 9, 4.6), WHITE, .58, .1)
        for x in (4, 26):
            t.put(t.line(x, 15, x, 23, 1), CLOTH, .85)
        t.done()
    fl("cat bed", catbed)

    t = Tile(2, 4); pine(t, 31, 122, 118, 29); a.add("tall pine", t.done())
    t = Tile(2, 3); pine(t, 31, 92, 90, 27, LEAF); a.add("pine", t.done())
    t = Tile(1, 1); t.ball(16, 19, 14, 11, LEAF, .48, .14)
    for x, y in ((9, 14), (20, 11), (24, 20), (13, 23)):
        t.ball(x, y, 5, 4, LEAF, .62 - y * .008, .1)
    a.add("bush", t.done())
    t = Tile(1, 1); t.ball(8, 22, 7, 6, ROCK, .5, .08); t.ball(20, 18, 10, 9, ROCK, .55, .08); a.add("rocks", t.done())
    t = Tile(1, 1); t.drum(15, 11, 10, 14, WOOD, .45); t.put(t.e(15, 11, 6, 2.4) & ~t.e(15, 11, 4, 1.4), WOOD, .4); a.add("stump", t.done())
    t = Tile(2, 1); log(t, 3, 12, 58); a.add("log seat", t.done())

    # the tent: canvas over a ridge pole, its front flaps tied open
    t = Tile(4, 4, 9)
    t.put(t.poly([(4, 118), (36, 22), (92, 22), (124, 118)]), CANVAS, .56 - .0035 * (t.X - 64) - .0016 * (t.Y - 60)
          + .05 * np.sin(t.X * .23 + t.Y * .03), .04)
    t.put(t.r(36, 20, 57, 4), CANVAS, .9)
    front = t.poly([(20, 120), (64, 30), (108, 120)])
    t.put(front, CANVAS, .7 - .004 * (t.X - 64) - .0012 * (t.Y - 30) + .05 * np.sin(t.X * .5 + t.Y * .1), .04)
    t.put(t.line(20, 120, 64, 30, 3) | t.line(64, 30, 108, 120, 3), CLOTH, .6)
    t.put(t.poly([(42, 121), (64, 60), (86, 121)]), IRON, .1 + .0022 * (t.Y - 60))
    t.put(t.poly([(46, 121), (64, 108), (82, 121)]), CLOTH, .35)                     # a bedroll inside
    t.put(t.poly([(42, 121), (64, 58), (56, 92), (50, 121)]), CANVAS, .82, .04)
    t.put(t.poly([(86, 121), (64, 58), (72, 92), (78, 121)]), CANVAS, .5, .04)
    for x in (53, 74):
        t.put(t.r(x - 1, 92, 5, 3), CLOTH, .7)
    t.pipe_v(62, 18, 14, 4, WOOD, .5)
    wave = int(round(2 * beat()))
    t.put(t.poly([(65, 6), (84, 11 + wave), (65, 17)]), CLOTH, .6); t.pipe_v(62, 4, 18, 3, WOOD, .6)
    for x1, x2 in ((30, 3), (98, 124)):
        t.put(t.line(x1, 60, x2, 122, 1.2), WOOD, .75)
        t.put(t.r(x2 - 1, 118, 3, 7), WOOD, .5)
    a.add("tent", t.done(), solid=2)

    # the fire, with a pot hanging from a tripod
    t = Tile(2, 3, 5)
    for i in range(9):
        an = i / 9 * 6.28
        t.ball(31 + 21 * np.cos(an), 79 + 9 * np.sin(an), 5.5, 4.5, ROCK, .5, .06)
    t.put(t.e(31, 79, 16, 6), IRON, .12)
    t.put(t.line(18, 82, 44, 75, 6), WOOD, .4); t.put(t.line(18, 75, 44, 82, 6), WOOD, .5)
    t.outline()
    flame(t, 23, 76, 1.25); flame(t, 39, 76, 1.25); flame(t, 31, 78, 1.9)
    t.put(t.line(31, 14, 8, 84, 3.4) | t.line(31, 14, 54, 84, 3.4), WOOD, .5)
    t.put(t.line(31, 16, 31, 34, 1.4), IRON, .8)
    t.ball(31, 45, 13, 11, IRON, .5); t.put(t.e(31, 37, 11, 3.4), IRON, .8); t.put(t.e(31, 37, 9, 2.4), CLOTH, .62)
    t.put(t.line(31, 14, 27, 8, 3) | t.line(31, 14, 35, 8, 3), WOOD, .6)
    for k, x in enumerate((26, 35)):
        y = 31 - ((k * 9 + 5 * _frame()) % 20)
        t.flat(t.e(x + 1.6 * beat(k), y, 2.4, 2), "#f4f0e8", .55)
    t.outline()
    lit = Tile(2, 3); firelight(lit, 31, 63 + 0)
    under = lit.px.copy()
    top = t.px[..., 3:4] / 255
    t.px = np.concatenate([t.px[..., :3] * top + under[..., :3] * (1 - top), np.maximum(t.px[..., 3:4], under[..., 3:4])], 2)
    a.add("campfire", t, solid=1)

    t = Tile(2, 2)
    for j, n in enumerate((4, 3, 2)):
        for i in range(n):
            x, y = 9 + j * 7 + i * 14.5, 53 - j * 11
            t.ball(x, y, 7, 6.4, WOOD, .5); t.put(t.e(x, y, 5, 4.4), WOOD, .8); t.put(t.e(x, y, 3, 2.6) & ~t.e(x, y, 1.6, 1.2), WOOD, .5)
    a.add("firewood", t.done())
    a.add("barrel", barrel()); a.add("crate", crate())
    # Fidel's worktop: a plank on two crates with his board, knife and jars
    t = Tile(2, 2); t.panel(6, 34, 18, 24, WOOD, .42); t.panel(40, 34, 18, 24, WOOD, .42); t.box(1, 22, 62, 9, 5, WOOD, .6)
    t.panel(8, 23, 19, 6, CANVAS, .7); t.ball(14, 24, 4, 3, RED, .6); t.put(t.line(20, 26, 26, 24, 1.4), STEEL, .9)
    for x, rp in ((36, RED), (44, YEL), (52, GREEN)):
        t.panel(x, 13, 6, 12, rp, .55); t.panel(x, 11, 6, 3, STEEL, .7)
    a.add("worktop", t.done())
    t = Tile(1, 2); t.pipe_v(14, 26, 36, 4, WOOD, .5); t.put(t.line(15, 27, 24, 22, 2.6), WOOD, .6); t.panel(19, 25, 9, 12, IRON, .5)
    t.outline(); t.flat(t.r(21, 28, 5, 7), "#ffd070"); t.shadow(); t.glow(23, 31, 14 + beat(1), "#ffc860", .25); a.add("lantern", t)
    t = Tile(1, 1); t.ball(15, 18, 10, 10, GREEN, .45, .05); t.panel(8, 19, 14, 8, GREEN, .5); t.put(t.rr(5, 6, 20, 6, 3), CLOTH, .6); a.add("backpack", t.done())

    def demo(Demo):
        d = Demo(a, 17, 13)
        d.terrain("Grass", [(0, 0, 17, 13)]); d.terrain("Trodden dirt", [(4, 4, 9, 6), (7, 10, 3, 3)], "Ground2")
        for x in range(0, 17, 2): d.put("tall pine" if x % 4 else "pine", x, -1 if x % 4 else 0)
        d.put("fire glow", 5, 3); d.put("campfire", 7, 4); d.put("tent", 2, 1); d.put("log seat", 7, 8); d.put("firewood", 12, 4); d.put("worktop", 10, 5)
        d.put("cat bed", 5, 7); d.put("lantern", 12, 7); d.put("stump", 4, 9); d.put("rocks", 13, 9); d.put("bush", 2, 9); d.put("backpack", 6, 4)
        d.put("barrel", 14, 5); d.put("crate", 15, 5); d.put("grass tufts", 2, 7); d.put("wild flowers", 14, 8); d.put("pebbles", 9, 9)
        d.person("$Cracen", 8, 9, 3); d.person("$Crono", 5, 7)
        return d
    return a, demo


def _frame():
    import tilekit
    return tilekit.FRAME
