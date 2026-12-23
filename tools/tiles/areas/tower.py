"""The finale: a purple streaming tower. Broadcast studios, server halls, a call floor of cubicles, and
government offices where nothing gets approved."""
import numpy as np
from tilekit import Tile, ramp, noise, T
from common import *

VIO = ramp("#140a2c", "#5c34a4", "#bc94ff")
DVIO = ramp("#0a0618", "#2c1c54", "#7858b8")
NAVY = ramp("#080814", "#22223c", "#5c5c88")
GREYT = ramp("#26263a", "#8c8ca4", "#eceaf8")
BEIGE = ramp("#3a2c30", "#b4a08c", "#f4e8cc")
LEAF = ramp("#0c2820", "#2c8048", "#94dc78")
CY, MAG, LIM, AMB = "#64f0ff", "#ff64d8", "#98ff80", "#ffd060"


def build(Area):
    a = Area("tower", "Purple tower")
    def carpet(t):
        t.put(t.r(0, 0, 32, 32), DVIO, .52 + .04 * (((t.X // 2 + t.Y // 2) % 2)), .05)
        for x, y in ((4, 6), (20, 22)): t.put(t.r(x, y, 7, 5) | t.r(x + 1, y + 5, 2, 2), DVIO, .68)
    a.terrain("Purple carpet", tex(carpet), bands=((2, "#0a0618", .8), (4, "#9468e0", .8), (5, "#0a0618", .4)), radius=4)
    def gloss(t):
        t.panel(0, 0, 32, 32, NAVY, .42, .02, fall=0)
        for k in (6, 10): t.put(t.r(2, 2, 28, 28) & (abs((t.X + t.Y) - 3 * k) < 1.5), NAVY, .62)
    a.terrain("Studio floor", tex(gloss), bands=((1, "#8c70d8", .9), (3, "#080814", .7)), radius=3)
    def lino(t):
        for i in range(2):
            for j in range(2): t.panel(i * 16, j * 16, 16, 16, BEIGE, .62 if (i + j) % 2 else .54, .05, fall=0)
    a.terrain("Office lino", tex(lino), bands=((2, "#54424c", .9), (3, "#f4e8cc", .5)), radius=3)
    def glowgrid(t):
        t.put(t.r(0, 0, 32, 32), DVIO, .22, .04); t.flat(t.r(0, 0, 32, 1) | t.r(0, 0, 1, 32), "#b478ff", .85); t.flat(t.r(0, 1, 32, 1) | t.r(1, 0, 1, 32) | t.r(0, 31, 32, 1) | t.r(31, 0, 1, 32), "#7c48d8", .6)
    a.terrain("Light grid", tex(glowgrid), bands=((2, "#f0d8ff", .95), (4, "#a060ff", .6)), radius=3)
    def stars(f):
        t = Tile(1, 1); t.put(t.r(0, 0, 32, 32), ramp("#06040e", "#120a28", "#2c1858"), .4 + .25 * noise(32, 32, 3, 16), .05)
        for i, (x, y) in enumerate(((4, 7), (19, 3), (27, 16), (11, 21), (22, 28))): t.flat(t.r(x, y, 1, 1) | (t.r(x - 1, y, 3, 1) | t.r(x, y - 1, 1, 3) if (i + f) % 4 == 0 else t.r(x, y, 1, 1)), "#e8d8ff", .9)
        return t
    a.terrain("Night sky", [stars(f) for f in range(4)], bank=(DVIO, 18), bands=((2, "#bc94ff", .95), (3, "#0a0618", .8)), radius=3, solid=True)

    def fl(name, fn, **k):
        t = Tile(1, 1, len(a.objects) + 1); fn(t); a.add(name, t, walk=True, **k)
    fl("cable run", lambda t: [t.flat(abs(t.Y - (12 + k * 3 + 2 * np.sin(t.X / 32 * 2 * np.pi + k))) < 1, c) for k, c in enumerate(("#08080f", "#5c34a4", "#205868"))])
    fl("queue arrow", lambda t: t.flat(t.poly([(16, 6), (27, 17), (20, 17), (20, 26), (12, 26), (12, 17), (5, 17)]), "#ffd060", .85))
    fl("loose papers", lambda t: [(t.flat(t.poly(q), "#eceaf8"), t.flat(t.line(q[0][0] + 2, q[0][1] + 3, q[1][0] - 2, q[1][1] + 3, 1), "#8c8ca4")) for q in ([(4, 6), (13, 4), (15, 14), (6, 16)], [(17, 14), (27, 16), (25, 27), (15, 25)])])
    fl("floor light", lambda t: (t.flat(t.e(15.5, 16, 9, 7), "#a060ff", .35), t.put(t.e(15.5, 16, 6, 4.6), WHITE, .85)))

    def studio(t):
        for x in range(0, 96, 32):
            t.panel(x, 0, 32, 50, VIO, .4, .03, seed=x + 1); t.panel(x + 4, 9, 24, 30, VIO, .34, .02, seed=x)
        t.flat(t.r(0, 43, 96, 5), "#b478ff"); t.flat(t.r(0, 44, 96, 2), "#f4e4ff"); t.dim(t.r(0, 48, 96, 2), .6)
    wall_set(a, "studio wall", studio, VIO, NAVY)
    def office(t):
        t.put(t.r(0, 0, 96, 64), BEIGE, .66 - .002 * t.Y, .03); t.put(t.r(0, 38, 96, 3), DVIO, .55)
        t.put(t.r(0, 41, 96, 23), BEIGE, .45, .03)
        for x in range(0, 96, 16): t.put(t.r(x, 42, 1, 16), BEIGE, .25)
    wall_set(a, "office wall", office, GREYT, DVIO)
    def glassw(t):
        t.put(t.r(0, 0, 96, 64), ramp("#0c0820", "#3c2c78", "#9c8ce8"), .3 + .005 * t.Y)
        r = np.random.RandomState(4)
        for x in range(2, 94, 8):
            h = r.randint(10, 34); t.put(t.r(x, 60 - h, 7, h), DVIO, .16)
            for y in range(62 - h, 56, 4): 
                if r.rand() > .35: t.flat(t.r(x + 1 + r.randint(4), y, 1, 2), "#ffd890", .9)
        for x in range(0, 96, 32): t.put((t.X + t.Y * .6 > x + 14) & (t.X + t.Y * .6 < x + 20) & t.r(0, 0, 96, 64), WHITE, .9, alpha=.14); t.panel(x, 0, 3, 64, STEEL, .55)
        t.panel(0, 30, 96, 2, STEEL, .5)
    wall_set(a, "city window", glassw, STEEL, STEEL)

    t = Tile(1, 2); t.box(3, 4, 26, 6, 50, NAVY, .4)
    for j in range(7): t.panel(6, 13 + j * 6, 20, 5, NAVY, .28); [t.flat(t.r(8 + i * 3, 15 + j * 6, 2, 1), [LIM, CY, MAG, LIM, "#33334c"][(i * 3 + j * 2) % 5]) for i in range(5)]
    a.add("server rack", t.done())
    t = Tile(3, 2, 3)
    for k in range(3):
        x = k * 32; t.box(x + 1, 4, 30, 6, 50, NAVY, .4)
        for j in range(7): t.panel(x + 4, 13 + j * 6, 24, 5, NAVY, .28); [t.flat(t.r(x + 6 + i * 3, 15 + j * 6, 2, 1), [CY, LIM, "#33334c", MAG, AMB][(i * 2 + j * 3 + k) % 5]) for i in range(7)]
    a.add("server bank", t.done())
    def screen(t, x, y, w, h, fn): t.panel(x, y, w, h, NAVY, .4); t.flat(t.r(x + 2, y + 2, w - 4, h - 4), "#181030"); fn(x + 2, y + 2, w - 4, h - 4)
    def chat(t, x, y, w, h):
        r = np.random.RandomState(x + w)
        for j in range(3, h - 2, 4):
            c = [CY, MAG, LIM, AMB, "#ff8c70"][r.randint(5)]; n = r.randint(3, 6); t.flat(t.r(x + 2, y + j, n, 2), c); t.flat(t.r(x + 3 + n, y + j, r.randint(3, max(4, w - n - 6)), 1), "#c8c0e0")
    t = Tile(4, 3); screen(t, 2, 4, 124, 76, lambda x, y, w, h: (t.put(t.r(x, y, 82, h), VIO, .3 + .003 * (t.Y - y)), t.put(t.e(x + 41, y + h, 26, 24) & t.r(x, y, 82, h), VIO, .7), t.ball(x + 41, y + 34, 13, 15, SKINC, .5), t.flat(t.r(x + 34, y + 32, 4, 3) | t.r(x + 44, y + 32, 4, 3), "#1a1014"), t.flat(t.r(x + 5, y + 5, 24, 9), "#ff3050"), t.text("LIVE", x + 7, y + 7, "#ffffff"), chat(t, x + 83, y, 37, h)))
    for x in (24, 96): t.panel(x, 80, 8, 14, STEEL, .45)
    t.done(); a.add("live screen", t, solid=1)
    t = Tile(2, 3); screen(t, 4, 4, 56, 84, lambda x, y, w, h: chat(t, x, y, w, h)); t.panel(18, 88, 28, 6, STEEL, .5); t.done(); a.add("chat screen", t)
    t = Tile(3, 2); t.box(2, 26, 92, 12, 22, VIO, .42); t.flat(t.r(4, 42, 88, 2), "#b478ff"); screen(t, 28, 4, 34, 24, lambda x, y, w, h: chat(t, x, y, w, h)); screen(t, 64, 8, 24, 20, lambda x, y, w, h: t.put(t.r(x, y, w, h), VIO, .6))
    t.panel(34, 30, 24, 5, WHITE, .6); t.put(t.line(12, 32, 12, 16, 2) | t.line(12, 16, 22, 12, 2), STEEL, .6); t.ball(24, 13, 4, 5, BLACK, .6); t.ball(70, 33, 3, 2, WHITE, .6); a.add("streaming desk", t.done())
    t = Tile(1, 2); t.pipe_v(14, 38, 18, 4, STEEL, .5); t.put(t.line(6, 60, 16, 54, 3) | t.line(26, 60, 16, 54, 3), BLACK, .5); t.rr(4, 4, 24, 34, 8); t.put(t.rr(4, 4, 24, 34, 8), VIO, .5); t.put(t.r(8, 8, 3, 28) | t.r(21, 8, 3, 28), BLACK, .3); t.box(5, 34, 22, 8, 5, VIO, .5); a.add("gaming chair", t.done(), solid=1)
    t = Tile(1, 2); t.pipe_v(15, 26, 30, 3, STEEL, .5); t.put(t.line(6, 61, 16, 50, 2) | t.line(26, 61, 16, 50, 2), STEEL, .5); m = t.e(16, 15, 13, 13) & ~t.e(16, 15, 8.5, 8.5); t.flat(m, "#fff4e0"); t.done(); t.glow(16, 15, 16, "#fff0ff", .22); a.add("ring light", t)
    t = Tile(1, 2); t.pipe_v(14, 30, 26, 4, BLACK, .6); t.put(t.line(4, 61, 16, 44, 3) | t.line(28, 61, 16, 44, 3), BLACK, .6); t.box(4, 14, 20, 5, 13, BLACK, .55); t.panel(22, 17, 8, 9, STEEL, .5); t.ball(9, 11, 4.4, 4.4, BLACK, .6); t.ball(18, 10, 4.4, 4.4, BLACK, .6); t.flat(t.r(6, 21, 2, 2), "#ff3050"); a.add("broadcast camera", t.done())
    t = Tile(2, 2); t.box(4, 24, 56, 10, 26, BEIGE, .5); t.panel(8, 38, 20, 18, BEIGE, .4); screen(t, 20, 6, 26, 21, lambda x, y, w, h: t.put(t.r(x, y, w, h), BLUE, .6)); t.panel(24, 28, 18, 4, WHITE, .5)
    for k in range(5): t.put(t.r(49, 27 - k * 2, 9, 2), WHITE, .8 if k % 2 else .5)
    a.add("cubicle desk", t.done())
    t = Tile(3, 1); t.panel(0, 4, 96, 24, GREYT, .5); t.panel(0, 2, 96, 4, STEEL, .6)
    for x in (32, 64): t.dim(t.r(x, 6, 1, 22), .5)
    t.flat(t.r(12, 11, 7, 8), AMB); t.flat(t.r(21, 13, 6, 6), MAG); t.flat(t.r(70, 11, 9, 10), "#eceaf8"); a.add("cubicle wall", t.done(outline=False))
    t = Tile(4, 3); t.panel(0, 0, 128, 92, BEIGE, .45); t.put(t.r(0, 0, 128, 92), GLASS, .6, alpha=.0); t.panel(0, 0, 128, 14, DVIO, .5)
    for k in range(3):
        x = 5 + k * 41; t.panel(x, 16, 36, 40, STEEL, .5); t.put(t.r(x + 3, 19, 30, 34), GLASS, .72 - .006 * (t.Y - 16)); t.put(t.r(x + 3, 19, 30, 34) & (abs(t.X + t.Y - x - 50) < 3), WHITE, .8, alpha=.5); t.put(t.r(x + 10, 47, 16, 6), BLACK, .2)
        t.flat(t.r(x + 12, 3, 12, 8), "#1a1014"); t.text("123"[k:k + 1] if k < 2 else "7", x + 16, 5, "#ff5060")
    t.box(0, 56, 128, 8, 28, WOOD, .45); a.add("government counter", t.done(outline=False), solid=3)
    t = Tile(1, 2); t.pipe_v(13, 30, 28, 6, RED, .5); t.drum(16, 57, 8, 3, RED, .5); t.rr(5, 8, 22, 24, 6); t.put(t.rr(5, 8, 22, 24, 6), RED, .5); t.panel(9, 13, 14, 8, BLACK, .3); t.text("99" if "9" in "" else "77", 11, 15, "#ff8060"); t.panel(11, 25, 10, 7, WHITE, .8); a.add("ticket machine", t.done())
    t = Tile(3, 1)
    for x in (5, 47, 89): t.pipe_v(x - 2, 6, 20, 5, STEEL, .55); t.drum(x, 27, 5, 1, STEEL, .5)
    for x0 in (5, 47): t.put(t.r(x0 + 3, 9, 36, 3), VIO, .6)
    a.add("queue barrier", t.done())
    t = Tile(1, 2); t.box(4, 10, 24, 6, 44, GREYT, .45)
    for j in range(3): t.panel(6, 18 + j * 14, 20, 12, GREYT, .45); t.panel(12, 22 + j * 14, 8, 2, BLACK, .4)
    t.panel(12, 4, 18, 8, WHITE, .7); a.add("filing cabinet", t.done())
    t = Tile(2, 3); 
    r = np.random.RandomState(4)
    for k in range(34): t.panel(6 + r.randint(5), 90 - k * 2, 24, 2, WHITE, .75 if k % 2 else .5)
    for k in range(20): t.panel(33 + r.randint(4), 90 - k * 2, 24, 2, WHITE, .75 if k % 2 else .5)
    t.put(t.r(8, 60, 24, 4), RED, .5); a.add("paperwork stack", t.done())
    t = Tile(1, 2); t.box(6, 30, 20, 5, 25, WHITE, .5); t.drum(16, 12, 8, 16, BLUE, .6, 3); t.panel(10, 38, 5, 4, BLUE, .5); t.panel(17, 38, 5, 4, RED, .5); a.add("water cooler", t.done())
    t = Tile(1, 2); t.box(3, 40, 26, 6, 15, WOOD, .5); t.box(6, 12, 20, 6, 24, BLACK, .5); t.panel(10, 24, 12, 10, STEEL, .3); t.drum(16, 30, 4, 4, WHITE, .7); t.flat(t.r(20, 19, 3, 2), "#ff5060"); a.add("coffee machine", t.done())
    t = Tile(1, 2); t.drum(16, 46, 9, 11, WHITE, .5)
    for k in range(9): an = -np.pi * (k + .5) / 9; x, y = 16 + 13 * np.cos(an), 34 + 24 * np.sin(an); t.put(t.poly([(14, 46), (x - 3, y + 6), (x, y), (x + 3, y + 7), (18, 46)]), LEAF, .4 + .05 * (k % 4))
    a.add("office plant", t.done())
    t = Tile(3, 3); t.panel(2, 0, 92, 94, STEEL, .5); 
    for x in (10, 48): t.panel(x, 16, 38, 78, STEEL, .62, .02); t.put(t.r(x, 16, 38, 78) & (abs(t.X + t.Y - x - 60) < 5), WHITE, .9, alpha=.3)
    t.flat(t.r(36, 3, 24, 9), "#1a1014"); t.flat(t.poly([(42, 10), (45, 4), (48, 10)]), AMB); t.flat(t.poly([(50, 5), (56, 5), (53, 11)]), "#58425c"); a.add("elevator", t, solid=3)
    t = Tile(3, 2); t.box(3, 12, 90, 8, 22, VIO, .45); t.box(3, 34, 90, 12, 12, VIO, .5); t.dim(t.r(48, 14, 1, 32), .6); t.box(0, 26, 9, 6, 28, VIO, .4); t.box(87, 26, 9, 6, 28, VIO, .4); a.add("lounge sofa", t.done())
    t = Tile(4, 2); t.box(4, 14, 120, 24, 14, DWOOD, .5); 
    for x in (22, 52, 82): t.panel(x, 18, 18, 13, WHITE, .7); t.put(t.r(x + 3, 21, 11, 1) | t.r(x + 3, 24, 8, 1), GREYT, .3)
    t.panel(12, 50, 8, 10, DWOOD, .4); t.panel(108, 50, 8, 10, DWOOD, .4); a.add("meeting table", t.done())
    # floating reaction bubbles on pedestals
    def holo(n, col, face):
        t = Tile(1, 2); t.box(6, 48, 20, 5, 9, NAVY, .5); t.done(shadow=False); t.flat(t.poly([(10, 49), (22, 49), (30, 30), (2, 30)]), col, .18)
        face(t); t.glow(16, 18, 17, col, .16); a.add(n, t)
    holo("holo heart", MAG, lambda t: t.put(t.e(11, 14, 6.4, 6) | t.e(21, 14, 6.4, 6) | t.poly([(5, 17), (27, 17), (16, 30)]), ramp("#a02090", "#ff64d8", "#ffe0f8"), .75 - .02 * t.Y))
    holo("holo laugh", AMB, lambda t: (t.ball(16, 18, 12, 12, ramp("#b07010", "#ffd060", "#fffbd8"), .6), t.flat(t.r(9, 14, 5, 2) | t.r(18, 14, 5, 2), "#3a1c10"), t.flat(t.e(16, 21, 7, 5.4) & (t.Y > 20), "#7c2030")))
    holo("holo cry", CY, lambda t: (t.ball(16, 18, 12, 12, ramp("#2070b0", "#64c8ff", "#e8fcff"), .55), t.flat(t.r(9, 15, 4, 3) | t.r(19, 15, 4, 3), "#10284c"), t.flat(t.e(16, 26, 5, 3) & (t.Y < 26), "#10284c"), t.flat(t.r(10, 19, 2, 8) | t.r(20, 19, 2, 8), "#ffffff", .8)))
    t = Tile(2, 2); t.pipe_v(29, 40, 18, 7, STEEL, .5); t.drum(32, 58, 12, 2, STEEL, .5); m = t.e(30, 24, 23, 19) & (t.X + .8 * t.Y < 62); t.put(m, WHITE, .72 - .012 * t.X, .03); t.put(t.line(24, 20, 46, 8, 2), STEEL, .6); t.ball(47, 8, 3.4, 3.4, RED, .6); a.add("satellite dish", t.done())
    t = Tile(3, 3); 
    for x in (2, 80): t.box(x, 8, 14, 5, 80, VIO, .45); t.flat(t.r(x + 5, 20, 4, 56), CY)
    t.box(2, 2, 92, 6, 10, VIO, .5); t.flat(t.r(16, 11, 64, 2), MAG); t.done(); a.add("scanner gate", t, solid=0)
    t = Tile(1, 2); t.box(5, 46, 22, 5, 11, DWOOD, .5); t.put(t.r(13, 34, 6, 12), GOLDR, .5); t.put(t.poly([(6, 10), (26, 10), (22, 28), (16, 34), (10, 28)]), GOLDR, .65 - .02 * (t.X - 14)); t.put((t.e(6, 17, 5, 6) & ~t.e(6, 17, 3, 4)) | (t.e(26, 17, 5, 6) & ~t.e(26, 17, 3, 4)), GOLDR, .5); a.add("trophy", t.done())
    t = Tile(3, 3); t.box(2, 34, 92, 20, 38, DVIO, .42); t.put(t.poly([(14, 60), (82, 60), (76, 90), (20, 90)]), VIO, .4); t.put(t.poly([(40, 66), (60, 74), (40, 84)]), WHITE, .8); t.pipe_v(46, 14, 22, 3, STEEL, .5); t.ball(47, 12, 4, 5, BLACK, .6); t.pipe_v(38, 18, 18, 2, STEEL, .5); t.ball(39, 17, 3, 4, BLACK, .6); a.add("speech podium", t.done())
    # tower exterior
    t = Tile(6, 8, 5); t.box(14, 70, 164, 14, 170, DVIO, .46); t.box(38, 32, 116, 10, 34, DVIO, .52); t.box(62, 12, 68, 7, 16, DVIO, .55); t.pipe_v(94, 0, 14, 4, STEEL, .6); t.ball(95.5, 2, 3, 3, RED, .8)
    r = np.random.RandomState(8)
    for j in range(8):
        for i in range(10):
            c = [None, "#ffd890", "#b478ff", None, CY][r.randint(5)]; x, y = 22 + i * 15, 92 + j * 14
            if 66 < x < 116 and y > 170: continue
            t.put(t.r(x, y, 10, 8), GLASS, .3); 
            if c: t.flat(t.r(x, y, 10, 8), c, .85)
            t.put(t.r(x, y, 10, 1), DVIO, .1)
    for i in range(7): t.flat(t.r(46 + i * 15, 48, 10, 12), "#b478ff"); t.flat(t.r(46 + i * 15, 48, 10, 2), "#f4e4ff")
    t.flat(t.r(14, 84, 164, 2) | t.r(38, 42, 116, 2) | t.r(14, 206, 164, 2), "#d0a0ff"); t.panel(68, 178, 56, 76, STEEL, .5)
    for x in (72, 97): t.put(t.r(x, 184, 23, 70), GLASS, .6 - .004 * (t.Y - 184)); t.put(t.r(x, 184, 23, 70) & (abs(t.X + t.Y - x - 210) < 4), WHITE, .9, alpha=.5)
    t.panel(60, 170, 72, 9, VIO, .6); a.add("tower front", t.done(), solid=3)
    a.add("barrel", barrel(VIO, STEEL)); a.add("crate", crate(GREYT, .5))

    def demo(Demo):
        d = Demo(a, 28, 20)
        d.terrain("Studio floor", [(0, 0, 28, 20)]); d.terrain("Purple carpet", [(1, 4, 11, 6)]); d.terrain("Office lino", [(16, 2, 12, 10)]); d.terrain("Light grid", [(12, 2, 4, 18)]); d.terrain("Night sky", [(0, 15, 9, 5), (3, 14, 4, 2)])
        d.wall("studio wall", 0, 0, 6); d.wall("city window", 6, 0, 6); d.wall("studio wall", 12, 0, 4); d.wall("office wall", 16, 0, 12)
        d.put("live screen", 1, 1); d.put("chat screen", 5, 1); d.put("streaming desk", 3, 5); d.put("gaming chair", 4, 6); d.put("ring light", 2, 5); d.put("broadcast camera", 7, 7); d.put("lounge sofa", 8, 3); d.put("office plant", 11, 3)
        d.put("server bank", 0, 10); d.put("server bank", 3, 10); d.put("server rack", 6, 10)
        d.put("government counter", 17, 1); d.put("queue barrier", 17, 5); d.put("queue barrier", 20, 5); d.put("ticket machine", 22, 2); d.put("filing cabinet", 24, 1); d.put("filing cabinet", 25, 1); d.put("paperwork stack", 26, 1); d.put("coffee machine", 27, 4); d.put("water cooler", 27, 6)
        for x in (17, 20, 23): d.put("cubicle wall", x, 7); d.put("cubicle desk", x, 8)
        d.put("queue arrow", 18, 6, "Ground2"); d.put("loose papers", 25, 5, "Ground2")
        d.put("holo heart", 11, 9); d.put("holo laugh", 16, 12); d.put("holo cry", 11, 12); d.put("scanner gate", 12, 13); d.put("tower front", 21, 12, "Ground2"); d.put("satellite dish", 18, 16); d.put("trophy", 17, 17); d.put("barrel", 10, 17); d.put("barrel", 10, 18)
        d.put("cable run", 6, 9, "Ground2")
        d.person("$Cracen", 13, 10, 3); d.person("$Crono", 14, 10, 3)
        return d
    return a, demo


GOLDR = ramp("#402008", "#d09824", "#fff4a0")
