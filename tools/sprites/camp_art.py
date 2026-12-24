"""Draws the camp props that come and go with their owner, and MisterJRPG's sword swing.

    python tools/sprites/camp_art.py [--preview FILE]

Each is a "$" character sheet of 3 frames x 4 directions, with cells bigger than a tile (centred, standing on
the bottom edge):
    $!Camp_Dummy         leaning left, upright, leaning right: Pattern makes it wobble
    $!Camp_Weights       ManaDryad's barbell and kettlebell
    $!Camp_Coffee        Deformed's coffee pot, steaming
    $MisterJRPG_Attack   sword raised, slashing, low; facing right (the "left" row faces left)
"""
import argparse
import os
import sys

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [HERE, os.path.join(HERE, "..", "tiles"), os.path.join(HERE, "..", "tiles", "areas")]
import guard  # noqa: E402
from tilekit import Tile, ramp  # noqa: E402
from common import BLACK, BRASS, STEEL, WOOD, WHITE, RED  # noqa: E402

CHARS = os.path.join(guard.ROOT, "assets", "graphics", "Characters")
STRAW = ramp("#5c3a18", "#d0a048", "#fff0a0")
CREAM = ramp("#6c5048", "#e0d0b0", "#fffae0")
SACK = ramp("#50341c", "#b88850", "#f0d090")


def dummy(lean):
    t = Tile(2, 2)
    foot, top = (32, 61), (32 + lean * 9, 26)

    def at(k, side=0):      # k: 0 at the foot, 1 at the head; side: along the arms
        return (foot[0] + (top[0] - foot[0]) * k + side, foot[1] + (top[1] - foot[1]) * k + side * lean * .24)
    t.put(t.e(32, 61, 8, 2.2), WOOD, .4)
    t.put(t.line(*foot, *at(.9), 4), WOOD, .5)
    t.put(t.line(*at(.62, -12), *at(.62, 12), 4), WOOD, .55)
    for s in (-13, 13):
        t.ball(*at(.62, s), 3, 3, STRAW, .55, .15)
    body = t.e(*at(.46), 7, 9)
    t.ball(*at(.46), 7, 9, SACK, .5, .08)
    for k in (.3, .64):
        t.put(t.r(at(k)[0] - 8, at(k)[1], 17, 1) & body, WOOD, .3)
    x, y = at(.46)
    t.put((t.e(x, y, 3.6, 3.6) & ~t.e(x, y, 2.2, 2.2)) | t.e(x, y, .8, .8), RED, .5)
    x, y = (round(v) for v in at(.98))
    t.ball(x, y, 6.4, 6.2, SACK, .58, .06)
    for dx in (-3, 2):      # stitched crosses for eyes
        for i, j in ((0, 0), (2, 0), (1, 1), (0, 2), (2, 2)):
            t.flat(t.r(x + dx + i - 1, y + j - 2, 1, 1), "#1a1014")
    t.flat(t.r(x - 2, y + 3, 5, 1), "#1a1014")
    for i in range(-2, 3):
        t.put(t.line(x + i, y - 5, x + i * 2, y - 9, 1.2), STRAW, .6 + .08 * i)
    return t.done()


def weights(_):
    t = Tile(2, 1)
    t.put(t.line(19, 23, 44, 23, 3), STEEL, .75)
    for x, h in ((17, 5), (20, 7), (39, 7), (42, 5)):
        t.put(t.rr(x, 23 - h, 3, 2 * h, 1), BLACK, .55 - .03 * (t.Y - 23))
        t.put(t.r(x, 23 - h + 1, 1, 2 * h - 3), STEEL, .7)
    t.put(t.e(52, 20, 4, 4) & ~t.e(52, 20, 2.2, 2.2), STEEL, .6)
    t.ball(52, 26, 5, 4.6, RED, .5)
    return t.done()


def coffee(f):
    t = Tile(1, 2)
    t.ball(16, 60, 9, 3, STEEL, .3, .1)
    t.put(t.poly([(12, 47), (20, 47), (22, 60), (10, 60)]), STEEL, .62 - .04 * (t.X - 15))
    t.put(t.r(10, 56, 12, 2) & (t.px[..., 3] > 0), RED, .5)
    t.put(t.poly([(12, 47), (16, 44), (20, 47)]), STEEL, .8)
    t.put(t.r(15, 42, 2, 2), BLACK, .5)
    t.put(t.line(11, 52, 7, 48, 2), STEEL, .6)
    t.put(t.e(22, 52, 4, 4.4) & ~t.e(22, 52, 2.2, 2.6) & (t.X > 20), BLACK, .5)
    t.done()
    for x, y, k in ((7, 45, 0), (16, 39, 2)):
        for i in range(10):
            t.flat(t.r(round(x + 1.5 * np.sin(i * .9 - f * 2.1 + k)), y - i, 1, 1), "#f4f0e8", .85 - .06 * i)
    return t


def swing(f):
    """MisterJRPG with his sword out: his own standing sprite, the hilt off his back, an arm and a blade drawn on."""
    man = np.array(Image.open(os.path.join(CHARS, "$MisterJRPG.png")).convert("RGBA")).astype(float)[64:96, 32:64]
    man[10:18, 3:8, 3] = 0
    man[14:18, 3:9, 3] = 0
    t = Tile(2, 2)
    dx = (-1, 2, 2)[f]
    t.px[32:64, 16 + dx:48 + dx] = man
    hand, tip = (((43, 45), (37, 20)), ((44, 54), (61, 50)), ((42, 57), (56, 62)))[f]
    if f == 1:       # the cut, a bright crescent from above his head to the blade
        arc = t.e(37, 50, 25, 24) & ~t.e(33, 53, 25, 25) & (t.X > 40) & (t.Y < 51)
        t.flat(arc, "#d8f0ff", .8)
        t.flat(arc & t.e(38, 49, 24, 23) & ~t.e(35, 51, 25, 24), "#ffffff")
    s = Tile(2, 2)
    ux, uy = np.array(tip, float) - hand
    n = np.hypot(ux, uy)
    ux, uy = ux / n, uy / n
    s.put(s.line(hand[0] + ux * 4, hand[1] + uy * 4, *tip, 3), STEEL, .7)
    s.put(s.line(hand[0] + ux * 4 - uy * .8, hand[1] + uy * 4 + ux * .8, tip[0] - uy * .5, tip[1] + ux * .5, 1), WHITE, .95)
    gx, gy = hand[0] + ux * 3, hand[1] + uy * 3
    s.put(s.line(gx - uy * 3.5, gy + ux * 3.5, gx + uy * 3.5, gy - ux * 3.5, 2.2), BRASS, .7)
    s.put(s.line(hand[0] - ux * 2.5, hand[1] - uy * 2.5, gx, gy, 2), WOOD, .4)
    s.put(s.line(32 + dx, 54, hand[0], hand[1], 4.4), CREAM, .6)            # sleeve
    s.flat(s.e(*hand, 2.4, 2.4), "#f8c898")
    s.outline()
    m = s.px[..., 3] > 0
    t.px[m] = s.px[m]
    return t


def sheet(draw, mirrored=False):
    cells = [draw(f).px for f in range(3)]
    row = np.concatenate(cells, 1)
    left = np.concatenate([c[:, ::-1] for c in cells], 1) if mirrored else row
    return Image.fromarray(np.clip(np.concatenate([row, left, row, row], 0), 0, 255).astype(np.uint8), "RGBA")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--preview")
    a = ap.parse_args()
    sheets = {"$!Camp_Dummy": sheet(lambda f: dummy(f - 1)), "$!Camp_Weights": sheet(weights),
              "$!Camp_Coffee": sheet(coffee), "$MisterJRPG_Attack": sheet(swing, True)}
    if a.preview:
        out = Image.new("RGBA", (384, 128), (150, 112, 70, 255))
        for s, x, y in zip(sheets.values(), (0, 192, 0, 192), (0, 0, 64, 64)):
            h = s.height // 4
            out.alpha_composite(s.crop((0, 0, s.width, h)), (x, y + 64 - h))
        out.resize((1536, 512), 0).convert("RGB").save(a.preview)
    for name, im in sheets.items():
        path = os.path.join(CHARS, name + ".png")
        guard.check_writable(path)
        im.save(path)
        guard.record(path)
        print(name, im.size)


if __name__ == "__main__":
    main()
