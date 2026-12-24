"""Miza_Waltz's walking sheet, drawn from scratch as pixel art.

Each facing is a character grid (one character per pixel, see PALETTE). FRONT
and BACK hold the left half only and are mirrored. Step frames are made from
the standing pose: he waddles, so the head sways over the planted foot.

Usage (from the project root):
    python tools/sprites/miza_art.py [--preview DIR]

Writes $Miza_Waltz.png (walking) and $Miza_Reading.png (sitting on the floor
with his purple book; the third frame lowers his head a pixel, so he breathes)
to assets/graphics/Characters. Both are 96x128: down, left, right, up. Refuses
to overwrite a sheet that was edited by hand (see guard.py).
"""
import argparse
import os
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
import guard  # noqa: E402

OUT = os.path.join(guard.ROOT, "assets", "graphics", "Characters", "$Miza_Waltz.png")
READING = OUT.replace("Waltz", "Reading")
S = 32
PALETTE = {
    "#": (28, 34, 66),     # outline
    "W": (255, 255, 255),  # fur, hair and hat
    "w": (216, 232, 250),
    "v": (164, 196, 236),
    "B": (40, 156, 255),   # nose, belly, ears, tail, hair tips
    "b": (20, 104, 208),
    "L": (142, 210, 255),
    "P": (252, 236, 196),  # book: pages, cover
    "V": (190, 136, 228),
    "U": (142, 84, 186),
    "u": (88, 44, 124),
}

FRONT = """
................
......##........
.....#WW#..#####
.....#BWW##WWWWW
.....#BBWWWWWWWW
.....#BWWWWWWWWW
.....#WWWWWWWWWW
....#WWWW#WWWWWW
....#WWW#W#WWWWW
....#WW#WWW#WWWW
....#wWWWWWWWWWW
....#vwwWWWWWWWW
....#vvvww######
...#WW####vwwvww
...#WWWw#WwWWwWW
..#WWWw#WW##WWWW
..#WWw##W#WW#WWW
..#WBw#WW#WW#WLB
..#BB#WWWW##WWBB
...#B##wWWWWWWbb
....#..###vvvvvv
.......#WW#WWWWW
......#WWw#WWWBB
......#WW##WWBBB
......#Wv##WWBBB
.......##.#wWBBB
..........#wWWbb
..........#wWWWW
..........#WWWw#
..........#WWWv#
..........######
................
"""
BACK = """
................
......##........
.....#WW#..#####
.....#WWW##WWWWW
.....#wWWWWWWWWW
.....#wWWWWWWWWW
.....#WWWWWWWWWW
....#WWWWWWWWWWW
....#WWWWWWWWWWW
....#WWWWWWWWWWW
....#wWWWWWWWWWW
....#vwwWWWWWWWW
....#vvvww######
...#WW####WWwWWW
...#WWWwWWWWwWWW
..#WWWwWWWWwWWWW
..#WWWwWWWwWWWWw
..#WBwWWBwWWWBwW
...#BB#BBB#WBB#B
...#B#.#B#w#B#w#
....#...#wWW#WWW
.......#WW#WWWWW
......#WWw#WWWWW
......#WW##WWWWW
......#Wv##WWW##
.......##.#wW#LB
..........#wW#BB
..........#wWW#b
..........#WWWw#
..........#WWWv#
..........######
................
"""
SIDE = """
.
.........#.......##
........#W#.####.#WW#
........#WW#WWWW#BWW#
.......#WWWWWWWW#BBWW#
......#WWWWWWWWW#BWWWW#
......#WWWWWWWWWWWWWWWw#
.....#WWW#WWWWWWWWWWWWwv#
.....#WW#W#WWWWWWWWWWWwv#
.....#W#WWW#WWWWWWWWWWwv#
.....#WWWWWWWWWWWWWWWwwv#
.....#wwWWWWWWWWWWWWwwvv#
......#vwwwwwwwwwwwwvvv#
.......################
.......#WwWww#WWWwWWWWw#
.......#WW#WW#WWwWWWwWw#
......#BW#W#W#WWwWWWwWB#
.....#LBW#W#W#WBwWWBwBB#
.....#BbWW#WWW#BB#WBB#B#
......##WWWWWw#B#v#B#.#
.......##vvvvvv##..#
.........#WWWWWWWw#
.........#BWWWWWWw#
........#BBWWWWWWv#
........#BBWWWWWWv###
........#BBWWWWWWv#LB#
........#bWWWWWWWv#Bb#
.........#WWWWWWv###
.........#WWW#wwv#
.........#WWv#wvv#
.........#########
.
"""
# Side view: near arm (pasted over the body) and striding legs (rows 27-30).
ARMS = {
    0: {22: (12, "#WW#"), 23: (12, "#WW#"), 24: (12, "#WW#"), 25: (12, "#wv#"), 26: (13, "##")},
    1: {22: (11, "#WWW"), 23: (10, "#WWW#"), 24: (9, "#WWW#"), 25: (8, "#wv#"), 26: (9, "##")},
    -1: {22: (12, "WWW#"), 23: (12, "#WWW#"), 24: (13, "#WWW#"), 25: (15, "#wv#"), 26: (16, "##")},
}
STRIDE = {
    # the near leg is white, the far leg is shaded
    1: ["........#wwWWWWWv###", "........#wv#.#WWw#", ".......#wvv#.#WWWv#", ".......#####.######"],
    -1: ["........#WWWWWWWv###", "........#WWW#.#ww#", ".......#WWWv#.#wvv#", ".......######.#####"],
}

# Sitting with the book: drawn from row 23 down, under a lowered head.
SIT_FRONT = """
......########..
......#PPPPPPPP#
....###VVVVVVVVu
...#WW#VUUUUUUUu
...#WWW#UUUUUUUu
.#######UUUUUUUu
#WWWW##UUUUUUUUu
#WvWvW##########
.######.........
"""
SIT_BACK = """
................
........#wWWWWWW
........#wWWWWWW
.......#WWWWWWWW
.......#WWWWWW##
.......#WWWWW#LB
.......#wWWWW#BB
........#wwwww#b
.........#######
"""
SIT_SIDE = """
...###
...#PP#.#WWWWWWw#
...#VPP#.#WWWWWWw#
....#VPP#WWWWWWWw#
.##.#UVPw#WW##WWWv###
#WW#.#UVP#WWWW#WWv#LB#
#WWv###########WWv#Bb#
#WvWWWWWWWWWWWWWwv###
.#################
"""
LOOK_DOWN = {"front": "..#WWw##W####WWW", "side": "......#BW###W#WWwWWWwWB#"}   # lowered eyelids (row 16)


def grid(text, mirror):
    rows = [r.ljust(S // 2 if mirror else S, ".") for r in text.strip("\n").split("\n")]
    rows = [list(r + r[::-1]) if mirror else list(r) for r in rows]
    assert len(rows) == S and all(len(r) == S for r in rows), [(i, len(r)) for i, r in enumerate(rows)]
    return rows


def step(rows, foot):
    """Front/back step: lift one foot (-1 = left of the picture, 1 = right) and lean over the other."""
    g = [r[:] for r in rows]
    cols = range(0, 16) if foot < 0 else range(16, 32)
    for x in cols:                              # the lifted leg is a row shorter
        g[28][x], g[29][x], g[30][x] = rows[29][x], rows[30][x], "."
    for y in range(21):                         # the head sways the other way
        g[y] = [rows[y][x + foot] if 0 <= x + foot < S else "." for x in range(S)]
    arm = range(5, 10) if foot > 0 else range(22, 27)   # the opposite arm swings up
    for y in range(21, 26):
        for x in arm:
            g[y][x] = rows[y + 1][x]
    return g


def side(stride):
    g = grid(SIDE, False)
    if stride:
        for y, r in enumerate(STRIDE[stride], 27):
            g[y] = list(r.ljust(S, "."))
    for y, (x0, pat) in ARMS[stride].items():
        for i, c in enumerate(pat):
            g[y][x0 + i] = c
    return g


def sitting(head, body, mirror, low, lids=None):
    """A seated frame: the standing head, 3 rows lower (4 on the out-breath), over a seated body."""
    h = grid(head, mirror)
    if lids:
        h[16] = list(lids + lids[::-1]) if mirror else list(lids.ljust(S, "."))
    g = [["."] * S for _ in range(S)]
    drop = 4 if low else 3
    for y in range(21):
        g[y + drop] = h[y]
    for y, r in enumerate(body.strip("\n").split("\n"), 23):
        row = r + r[::-1] if mirror else r
        for x, c in enumerate(row):
            if c != ".":
                g[y] = g[y][:x] + [c] + g[y][x + 1:]
    return g


def picture(g):
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    for y, r in enumerate(g):
        for x, c in enumerate(r):
            if c != ".":
                im.putpixel((x, y), PALETTE[c] + (255,))
    return im


def compose(rows):
    out = Image.new("RGBA", (S * 3, S * 4), (0, 0, 0, 0))
    for y, row in enumerate(rows):
        for x, g in enumerate(row):
            out.paste(picture(g), (x * S, y * S))
    return out


def reading():
    lows = (False, False, True)
    left = [sitting(SIDE, SIT_SIDE, False, l, LOOK_DOWN["side"]) for l in lows]
    return compose([[sitting(FRONT, SIT_FRONT, True, l, LOOK_DOWN["front"]) for l in lows], left,
                    [[r[::-1] for r in g] for g in left], [sitting(BACK, SIT_BACK, True, l) for l in lows]])


def sheet():
    f, b = grid(FRONT, True), grid(BACK, True)
    left = [side(1), side(0), side(-1)]
    rows = [[step(f, -1), f, step(f, 1)], left, [[r[::-1] for r in g] for g in left], [step(b, -1), b, step(b, 1)]]
    return compose(rows)


def preview(sh, folder, name="miza_sheet", gif="miza_walk", speed=180):
    chars = os.path.dirname(OUT)
    bg = (112, 104, 120, 255)
    c = Image.new("RGBA", (96 * 2 + 8, 128), bg)
    c.alpha_composite(sh)
    for i, n in enumerate(("$Cracen.png", "$Fidel.png")):   # size beside the others
        c.alpha_composite(Image.open(os.path.join(chars, n)).convert("RGBA").crop((32, 0, 64, 32)), (104 + i * 64, 0))
    c.alpha_composite(sh.crop((32, 0, 64, 32)), (136, 0))
    c.resize((c.width * 6, c.height * 6), Image.NEAREST).save(os.path.join(folder, name + ".png"))
    frames = []
    for col in (0, 1, 2, 1):
        f = Image.new("RGBA", (160, 40), bg)
        for row in range(4):
            f.alpha_composite(sh.crop((col * S, row * S, col * S + S, row * S + S)), (row * 40 + 4, 4))
        frames.append(f.resize((960, 240), Image.NEAREST).convert("RGB"))
    frames[0].save(os.path.join(folder, gif + ".gif"), save_all=True, append_images=frames[1:], duration=speed, loop=0)


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("--preview")
    a = ap.parse_args()
    outs = [(OUT, sheet()), (READING, reading())]
    for path, _ in outs:
        guard.check_writable(path)
    for path, sh in outs:
        sh.save(path)
        guard.record(path)
        print("wrote", path)
    if a.preview:
        preview(outs[0][1], a.preview)
        preview(outs[1][1], a.preview, "miza_reading", "miza_reading", 270)
