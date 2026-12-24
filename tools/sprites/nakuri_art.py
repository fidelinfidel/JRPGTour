"""Nakuri's walking sheets, from the user's own work-in-progress sheet.

$Nakuri_Small.png puts his sheet's own 16x16 heads and bodies together at their
real size. $Nakuri.png is the same design redrawn at the size of the rest of
the cast (character grids; front and back are left halves, mirrored).

Usage (from the project root):
    python tools/sprites/nakuri_art.py [--preview DIR]
"""
import argparse
import os
import sys

from PIL import Image, ImageOps

sys.path.insert(0, os.path.dirname(__file__))
import cast_art as ca  # noqa: E402
import guard  # noqa: E402
import make_sprites as ms  # noqa: E402

SOURCE = os.path.join(guard.ROOT, "art", "sprites", "nakuri_wip_sheet.png")
S = 32
# (head, [step, stand, step]) as row letter + column on the source sheet
SMALL = {ms.DOWN: ("A1", ["B4", "B3", "B5"]), ms.RIGHT: ("A0", ["B1", "B0", "B2"]), ms.UP: ("A2", ["C0", "B6", "C1"])}


def small(row, col):
    if row == ms.LEFT:
        return ImageOps.mirror(small(ms.RIGHT, col))
    src = Image.open(SOURCE).convert("RGBA")

    def tile(name):
        x, y = int(name[1]) * 16, (ord(name[0]) - 65) * 16
        return src.crop((x, y, x + 16, y + 16))
    head, bodies = SMALL[row]
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    im.alpha_composite(tile(bodies[col]), (8, 16))
    im.alpha_composite(tile(head), (8, 8 if col == 1 else 9))
    return im


# ------------------------------------------------- the same design at the cast's size
PAL = {"#": (40, 40, 40), "F": (231, 209, 165), "f": (173, 124, 87), "G": (64, 216, 112), "t": (56, 144, 104),
       "D": (48, 122, 70), "w": (248, 248, 248), "p": (232, 96, 176)}      # his sheet's own colours
FRONT = """
.....##.........
....#FF#........
....#FFf#.......
....#FFf#..#####
....#FFff##ttttt
....#FFff#tttGGG
.....#FFf#tDDDDD
.....#FFf#GGGGGG
.....#FFf#tttttt
..##.#Fff#DDDDDD
..#G##ffD#GGGGGG
..#tGG##DDGGGGGG
...#ttGGGGtttttt
...##DttDDDDDDDD
..#FFf#fFFFFFFFF
...#FFfFFwwwFFFF
....#FFFwwwt#FFF
....#fFFwwwt#FFF
...#FFfFFwwt#FFp
....##fFFFFFFFpp
......#ffFFFFFFF
.......##ffFFfff
......#fF##ttGGG
.....#FFf#ttGGtt
.....#FFf#tGGttt
....#FFf##ttttDD
....#FF##ffttDDD
.....##.#FFfDDD#
........#FFFf#..
.......#FFFFf#..
.......#FFfFf#..
........#####...
"""
BACK = """
.....##.........
....#FF#........
....#FFf#.......
....#FFf#..#####
....#FFff##ttttt
....#FFff#tttttt
.....#FFf#tttttt
.....#FFf#GGtttt
.....#FFf#tGGttt
..##.#Fff#ttGGGG
..#G##ffD#tttttt
..#GGG##DGGGGGGG
...#tGGGGGGGtttt
...##DtttttDDDDD
..#Ff#DDttttGGGG
...#Ff##DDtttttt
....#Fff###DDDDD
....#FFffFf#####
...#FfFFffFFfFFf
....##fFffFffFff
......#ffFffFfff
.......##fffffff
......#fF##GGGGG
.....#FFf#tGtttt
.....#FFf#tttttt
....#FFf##tttttt
....#FF##DtttttF
.....##.#fDDDDFF
........#Fff##fF
.......#FFff#.##
.......#FFff#...
........####....
"""
SIDE = """
...................##
..........##......#FF#
.........#Ff#....#FFf#
.........#fff##.#FFFf#
........#f#tttt##FFff#
........##ttGGt#FFFf#
.......#tttGGt#FFFff#
......#ttDDDDD#FFff#
.....#ttGGGGGG#FFf#D#
.....#GGGtttttt#ff#tt#
....#DDDDDDDDDDD##tGt#
...#GGGGGGGGGGGDDtGGt#
...#ttttttttGGGGGGGt#
....####DDDDDttttttD#
.....#FwwwFF###DDDD#
.....#wwt#wFFFf####
....#Fwwt#wFFFFff#
...#ppwwt#wFFFfFFf#
...#pFFwwwFFFfFfff#
....#FFFFFFFfFFf##
.....##fFFFfff##
.......####fff#
.........#tGGt##
........#tGG#FF#
........#tGG#FFf#
........#ttG#FFf#
........#ttt#FF##f#
........#DDDt##D#Ff#
........#FFfDDDf#ff#
.......#FFFf#ff###
......#FFFFf#ff#
.......#########
"""
STRIDE = {
    -1: [".......#FFfDDDff#f#", "......#FFf#..#fff#", ".....#FFFf#..#ff#", "......####....##"],
    1: ["........#ffDDFFf#f#", ".......#ff#.#FFf#", "......#fff#.#FFFf#", ".......###...####"],
}


def big(row, col):
    if row == ms.RIGHT:
        return ImageOps.mirror(big(ms.LEFT, col))
    text = {ms.DOWN: FRONT, ms.LEFT: SIDE, ms.UP: BACK}[row]
    g = text.strip("\n").split("\n")
    g = [r.ljust(S, ".") if row == ms.LEFT else r + r[::-1] for r in g]
    assert len(g) == S and all(len(r) == S for r in g), [i for i, r in enumerate(g) if len(r) != S]
    foot = col - 1
    if foot and row == ms.LEFT:
        g[28:] = [r.ljust(S, ".") for r in STRIDE[foot]]
    elif foot:                                  # lift one foot, lean over the other
        half = slice(0, 16) if foot < 0 else slice(16, S)
        rows = [list(r) for r in g]
        for y in range(28, S):
            rows[y][half] = list(g[y + 1][half]) if y < S - 1 else ["."] * 16
        for y in range(22):
            rows[y] = list(g[y][1:] + "." if foot > 0 else "." + g[y][:-1])
        g = rows
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    for y, r in enumerate(g):
        for x, c in enumerate(r):
            if c != ".":
                im.putpixel((x, y), PAL[c] + (255,))
    return im


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("--preview")
    a = ap.parse_args()
    outs = []
    for name, make in (("$Nakuri_Small.png", small), ("$Nakuri.png", big)):
        sh = Image.new("RGBA", (96, 128), (0, 0, 0, 0))
        for row in range(4):
            for col in range(3):
                sh.paste(make(row, col), (col * S, row * S))
        outs.append((os.path.join(ms.CHARS, name), sh))
    for p, _ in outs:
        guard.check_writable(p)
    for p, sh in outs:
        sh.save(p)
        guard.record(p)
        print("wrote", p)
    if a.preview:
        ca.preview([sh for _, sh in outs], "nakuri", a.preview, beside=("$Miza_Waltz.png", "$Deformed.png", "Nakuri.png"))
