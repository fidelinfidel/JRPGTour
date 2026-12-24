"""Axelrod's two walking sheets: with a clipboard, and with the ban hammer.

The body is the same VX Ace generator body as Fidel's, recoloured; the head is
drawn from scratch (character grids, one character per pixel, see PALETTE) and
the props are drawn on top. The right-facing row mirrors the left-facing one.

Usage (from the project root):
    python tools/sprites/axelrod_art.py [--preview DIR]

Writes $Axelrod.png and $Axelrod_Hammer.png (96x128: down, left, right, up).
Refuses to overwrite a sheet that was edited by hand (see guard.py).
"""
import argparse
import os
import sys

from PIL import Image, ImageOps

sys.path.insert(0, os.path.dirname(__file__))
import guard  # noqa: E402
import make_sprites as ms  # noqa: E402

S = 32
PALETTE = {
    "#": (14, 12, 14),
    # hair and beard
    "H": (34, 31, 27), "h": (66, 60, 54), "m": (92, 62, 48), "q": (122, 70, 46),
    # skin
    "S": (244, 178, 132), "s": (224, 150, 106), "d": (190, 116, 82), "D": (112, 62, 44),
    # glasses and eyes
    "g": (48, 50, 58), "w": (246, 246, 250), "e": (112, 66, 34),
    # clipboard
    "C": (176, 116, 62), "c": (112, 68, 36), "P": (250, 248, 240), "p": (150, 160, 180),
    # hammer
    "M": (206, 212, 226), "N": (150, 158, 180), "n": (92, 98, 122), "R": (224, 52, 56), "r": (150, 28, 40),
}
# Trousers and shoes are a guess: the reference only shows his head and shoulder.
BODY = {
    "hair": ms.BASES["Deformed.png"]["hair"],
    "shirt": [(20, 30, 58), (40, 66, 118), (62, 100, 160), (88, 130, 190), (122, 162, 214)],
    "torso_leather": [(40, 66, 118), (62, 100, 160), (88, 130, 190)],
    "pants": [(24, 24, 30), (54, 54, 64), (82, 84, 96), (112, 114, 126)],
    "shoes": [(46, 32, 26), (76, 54, 42), (106, 78, 60)],
}
SKIN = {(255, 217, 173): "S", (235, 179, 133): "s", (212, 140, 82): "d", (117, 62, 45): "D"}

# (x of the first column, first row, grid)
FRONT = (7, 1, """
......#######......
....##HHhhhHH##....
...#HHhhhhhhhHH#...
..#HHhhHHHHHhhHH#..
..#HHHHsSSSsHHHH#..
.#HHHsSSSSSSSsHHH#.
.#HHsSSSSSSSSSsHH#.
.#HHSSSSSSSSSSSHH#.
.#HsHHHHSSSHHHHsH#.
.#HSSSSSSSSSSSSSH#.
.#HgggggSSSgggggH#.
#dHgwwegggggewwgHd#
#dHgwwegsSsgewwgHd#
.#HgggggsSsgggggH#.
.#HHsSSmmmmmSSsHH#.
.#HHHmmqqqqqmmHHH#.
..#HHHHsHHHsHHHH#..
...#HhHHHHHHHhH#...
....##HHHHHHH##....
""")
LEFT = (6, 1, """
.....#########......
...##HHhhhhhHH##....
..#sHHhhhhhhhhHH#...
.#SsHHHhhhhhhhHHH#..
.#SSsHHHHhhhhHHHH#..
.#SSSSsHHHHhhHHHHH#.
.#SSSSSsHHHHHHHHHH#.
.#SSSSSSsHHHHHHHHH#.
.#HHHHSSsHHHHHHHHH#.
.#SSSSSSsHHHHHHHHH#.
.gggggSSHHHHHHHHHH#.
.gewwgggggssdHHHHH#.
#gewwgSsHHSsdHHHHH#.
#gggggSsHHssdHHHH#..
.#SmmmSHHHHHHHHH#...
.#mqqmHHHHHHHHH#....
.#HHsHHHHHHHHH#.....
..#HHhHHHHHH##......
...##HHHHHH#........
""")
BACK = (7, 1, """
......#######......
....##HHhhhHH##....
...#HHhhhhhhhHH#...
..#HHhhhhhhhhhHH#..
..#HHHhhhhhhhHHH#..
.#HHHHHhhhhhHHHHH#.
.#HHHHHHhhhHHHHHH#.
.#HHHHHHHHHHHHHHH#.
.#HHHHHHHHHHHHHHH#.
.#HHHHHHHHHHHHHHH#.
.#HHHHHHHHHHHHHHH#.
#dHHHHHHHHHHHHHHHd#
#dHHHHHHHHHHHHHHHd#
.#HHHHHHHHHHHHHHH#.
..#HHHHHHHHHHHHH#..
...#HdsssssssdH#...
....#ddsssssdd#....
""")
# Props. "under" ones go behind the body.
CLIP_FRONT = (17, 19, """
..nnn..
#cNMNc#
#PPPPP#
#PpppP#
#PPPPP#
#PppPP#
#PPPPP#
#ccccc#
""")
CLIP_LEFT = (7, 19, """
.nn...
#cNc#.
#PPPc#
#PpPc#
.#PPPc#
.#PpPc#
.#cccc#
""")
CLIP_BACK = (5, 20, """
#ccc
#CCC
#CCC
#CCC
#CCC
#ccc
""")
HAMMER_FRONT = (22, 3, """
.########.
#MMRRMMN#.
#MNRRNNn#.
#MNRRNNn#.
#NNrrNnn#.
#Nnrrnnn#.
.########.
...#Cc#...
...#Cc#...
...#Cc#...
...#Cc#...
...#Cc#...
...#Cc#...
...#Cc#...
...#Cc#...
...#Cc#...
...#Cc#...
...#Cc#...
...#Cc#...
..#Cc#....
..#Cc#....
..#Cc#....
...##.....
""")
HAMMER_LEFT = (21, 5, """
.#########
#MMRRMMMN#
#MNRRNNNn#
#MNRRNNNn#
#NNrrNNnn#
#Nnrrnnnn#
.#########
....#Cc#..
...#Cc#...
...#Cc#...
..#Cc#....
..#Cc#....
.#Cc#.....
.#Cc#.....
#Cc#......
#Cc#......
#Cc#......
""")


def stamp(im, part, only_empty=False, dx=0, dy=0):
    x0, y0, text = part
    for y, r in enumerate(text.strip("\n").split("\n"), y0 + dy):
        for x, c in enumerate(r, x0 + dx):
            if c != "." and 0 <= x < S and 0 <= y < S and not (only_empty and im.getpixel((x, y))[3]):
                im.putpixel((x, y), PALETTE[c] + (255,))


def body(row, col):
    """The recoloured generator body with its head removed."""
    base = Image.open(os.path.join(ms.CHARS, "Deformed.png")).convert("RGBA")
    ox, oy = ms.frame_origin(0, row, col)
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    for y in range(17, S):
        if row == ms.LEFT:                      # one hand is busy: only the legs swing
            ox = ms.frame_origin(0, row, col if y >= 28 else 1)[0]
        for x in range(S):
            p = base.getpixel((ox + x, oy + y))
            if p[3]:
                c = ms.recolour(p, y, BODY, ms.BASES["Deformed.png"])
                im.putpixel((x, y), (PALETTE[SKIN[c]] if c in SKIN else c) + (255,))
    return im


def hand(im, x0, y0):
    """A fist closed over whatever is held."""
    for y, r in enumerate(("#SS#", "#Ss#", "#sd#"), y0):
        for x, c in enumerate(r, x0):
            im.putpixel((x, y), PALETTE[c] + (255,))


def frame(row, col, prop):
    if row == ms.RIGHT:
        return ImageOps.mirror(frame(ms.LEFT, col, prop))
    im = body(row, col)
    hammer = prop == "hammer"
    bob = 0 if col == 1 else -1                 # the prop bounces with the step
    if row == ms.DOWN or (row == ms.UP and hammer):   # clear the empty hand the prop's fist replaces
        for y in range(22, 28):
            for x in range(22, S) if row == ms.DOWN else range(0, 10):
                im.putpixel((x, y), (0, 0, 0, 0))
        for x in range(23, S) if row == ms.DOWN else range(0, 9):       # close off the sleeve
            if im.getpixel((x, 21))[3]:
                im.putpixel((x, 21), PALETTE["#"] + (255,) if im.getpixel((x, 20))[3] else (0, 0, 0, 0))
    if row == ms.DOWN:
        stamp(im, FRONT)
        if hammer:
            stamp(im, HAMMER_FRONT, dy=bob)
            hand(im, 24, 21 + bob)
        else:
            stamp(im, CLIP_FRONT, dy=bob)
            hand(im, 22, 23 + bob)
    elif row == ms.LEFT:
        if hammer:
            stamp(im, HAMMER_LEFT, dy=bob)
            hand(im, 20, 20 + bob)
        stamp(im, LEFT)
        if not hammer:
            stamp(im, CLIP_LEFT, dy=bob)
            hand(im, 11, 23 + bob)
    else:
        stamp(im, BACK)
        if hammer:
            x0, y0, t = HAMMER_FRONT
            t = "\n".join(r[::-1] for r in t.strip("\n").split("\n"))
            stamp(im, (0, y0, t), dy=bob)
            hand(im, 4, 21 + bob)
        else:
            stamp(im, CLIP_BACK, only_empty=True, dy=bob)
    return im


def sheet(prop):
    out = Image.new("RGBA", (96, 128), (0, 0, 0, 0))
    for row in range(4):
        for col in range(3):
            out.paste(frame(row, col, prop), (col * S, row * S))
    return out


def preview(sheets, folder):
    bg = (110, 146, 96, 255)
    c = Image.new("RGBA", (96 * 2 + 40, 128), bg)
    c.alpha_composite(sheets[0]); c.alpha_composite(sheets[1], (96, 0))
    for i, n in enumerate(("$Cracen.png", "$Fidel.png")):
        c.alpha_composite(Image.open(os.path.join(ms.CHARS, n)).convert("RGBA").crop((32, 0, 64, 32)), (198, i * 32))
    c.resize((c.width * 6, c.height * 6), Image.NEAREST).save(os.path.join(folder, "axelrod_sheet.png"))
    frames = []
    for col in (0, 1, 2, 1):
        f = Image.new("RGBA", (160, 80), bg)
        for k, sh in enumerate(sheets):
            for row in range(4):
                f.alpha_composite(sh.crop((col * S, row * S, col * S + S, row * S + S)), (row * 40 + 4, k * 40 + 4))
        frames.append(f.resize((960, 480), Image.NEAREST).convert("RGB"))
    frames[0].save(os.path.join(folder, "axelrod_walk.gif"), save_all=True, append_images=frames[1:], duration=180, loop=0)


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("--preview")
    a = ap.parse_args()
    outs = [("$Axelrod.png", sheet("clipboard")), ("$Axelrod_Hammer.png", sheet("hammer"))]
    for n, _ in outs:
        guard.check_writable(os.path.join(ms.CHARS, n))
    for n, sh in outs:
        p = os.path.join(ms.CHARS, n)
        sh.save(p)
        guard.record(p)
        print("wrote", p)
    if a.preview:
        preview([sh for _, sh in outs], a.preview)
